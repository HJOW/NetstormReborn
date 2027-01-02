using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

// 완성된 2D 화면에서 시간 누적형 업스케일러(FSR 3.1)가 요구하는 입력을 만든다.
namespace Netstorm.Client.Host;

/// <summary>
/// 연속한 두 화면과 카메라 이동량으로 픽셀별 움직임·깊이·반응 마스크를 만든다.
/// 사용법: 프레임마다 <see cref="Build"/>를 부르고 같은 크기의 <see cref="Motion"/>·<see cref="Reactive"/>·<see cref="Depth"/>를 업로드한다.
/// </summary>
/// <remarks>
/// 게임은 8비트 그림을 합성한 화면 한 장만 만들므로 3D 엔진의 자료가 없다. 스프라이트를 추적하는 대신 이전 화면과 직접 맞춰 본다.
/// 같은 자리나 카메라만큼 옮긴 자리에서 색이 같으면 그 이동이 맞고, 유닛은 8×8 칸 단위로 가까운 이동을 찾는다. 끝내 설명되지 않는 픽셀은
/// 반응 마스크로 표시해 누적하지 않게 한다. 2026-12-27 DN-FSR31-2(2.490)에서 추가했다.
/// </remarks>
public sealed class TemporalUpscaleInputs
{
    /// <summary>유닛 이동을 찾는 정사각 칸의 한 변이다.</summary>
    public const int BlockSize = 8;
    /// <summary>한 프레임에 찾는 유닛 이동의 최대 픽셀이다.</summary>
    public const int SearchRadius = 4;
    /// <summary>화면 위에 고정된 메뉴·글자의 깊이다. 0이 가장 가깝다.</summary>
    public const float FixedDepth = 0.25f;
    /// <summary>카메라를 따라 움직이는 월드의 깊이다.</summary>
    public const float WorldDepth = 0.75f;
    /// <summary>설명되지 않는 픽셀의 비율이 이 값을 넘으면 장면이 바뀐 것으로 보고 누적을 버린다.</summary>
    private const double ResetShare = 0.6;

    /// <summary>앞 프레임과 현재 프레임의 RGBA 화소다.</summary>
    private uint[] _previous = [], _current = [];
    /// <summary>직전 프레임의 카메라 픽셀 좌표다.</summary>
    private int _cameraX, _cameraY;

    /// <summary>현재 폭이다.</summary>
    public int Width { get; private set; }
    /// <summary>현재 높이다.</summary>
    public int Height { get; private set; }
    /// <summary>현재 픽셀에서 이전 위치까지의 X·Y 이동(픽셀)을 번갈아 담는다. R16G16_FLOAT 텍스처로 올린다.</summary>
    public Half[] Motion { get; private set; } = [];
    /// <summary>누적하지 말아야 할 정도다. 0은 완전 누적, 255는 현재 색만 쓴다. R8_UNORM 텍스처로 올린다.</summary>
    public byte[] Reactive { get; private set; } = [];
    /// <summary>고정 표시와 월드의 앞뒤 관계다. R32_FLOAT 텍스처로 올린다.</summary>
    public float[] Depth { get; private set; } = [];
    /// <summary>이전 누적을 버려야 하면 참이다. 첫 화면, 크기 변경, 장면 전환에서 선다.</summary>
    public bool Reset { get; private set; } = true;
    /// <summary>마지막 화면에서 설명되지 않은 픽셀 수다. 진단과 시험이 읽는다.</summary>
    public int UnmatchedPixels { get; private set; }

    /// <summary>새 화면의 입력을 만들고 이 화면을 다음 비교 기준으로 보관한다.</summary>
    /// <param name="pixels">RGBA 바이트 화면이다. 길이는 폭×높이×4다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="cameraX">월드 카메라의 X 픽셀이다. 월드가 없는 화면은 항상 같은 값을 준다.</param>
    /// <param name="cameraY">월드 카메라의 Y 픽셀이다.</param>
    public void Build(ReadOnlySpan<byte> pixels, int width, int height, int cameraX, int cameraY)
    {
        ReadOnlySpan<uint> current = MemoryMarshal.Cast<byte, uint>(pixels);
        if (width <= 0 || height <= 0 || current.Length != width * height) throw new ArgumentException("업스케일 입력의 화면 크기 불일치", nameof(pixels));
        bool resized = width != Width || height != Height;
        if (resized)
        {
            Width = width; Height = height; int count = width * height;
            _previous = new uint[count]; _current = new uint[count]; Motion = new Half[count * 2]; Reactive = new byte[count]; Depth = new float[count];
        }
        current.CopyTo(_current);
        int dx = cameraX - _cameraX, dy = cameraY - _cameraY; _cameraX = cameraX; _cameraY = cameraY;
        // 화면을 벗어나는 순간 이동은 이어 볼 부분이 없다.
        bool jumped = Math.Abs((long)dx) >= width || Math.Abs((long)dy) >= height;
        if (resized || jumped)
        {
            Clear(); Reset = true; UnmatchedPixels = current.Length;
        }
        else
        {
            UnmatchedPixels = MatchBlocks(dx, dy);
            Reset = UnmatchedPixels > current.Length * ResetShare;
        }
        (_previous, _current) = (_current, _previous);
    }

    /// <summary>비교할 이전 화면이 없을 때 움직임 없음과 현재 색만 쓰는 상태로 채운다.</summary>
    private void Clear()
    {
        Array.Clear(Motion); Array.Fill(Reactive, (byte)255); Array.Fill(Depth, WorldDepth);
    }

    /// <summary>칸마다 카메라 이동, 고정, 유닛 이동 순서로 맞춰 본다. 칸 줄은 서로 겹치지 않아 여러 스레드가 나눠 처리한다.</summary>
    /// <param name="dx">카메라가 이번에 움직인 X다.</param>
    /// <param name="dy">카메라가 이번에 움직인 Y다.</param>
    /// <returns>어느 이동으로도 설명되지 않은 픽셀 수다.</returns>
    private int MatchBlocks(int dx, int dy)
    {
        int unmatched = 0;
        // 칸 줄마다 왼쪽에서 오른쪽으로 처리하고 줄의 결과를 더한다.
        Parallel.For(0, (Height + BlockSize - 1) / BlockSize, row =>
        {
            int top = row * BlockSize, count = 0;
            // 한 줄의 칸을 차례로 맞춘다.
            for (int left = 0; left < Width; left += BlockSize)
                count += MatchBlock(_current, left, top, Math.Min(left + BlockSize, Width), Math.Min(top + BlockSize, Height), dx, dy);
            Interlocked.Add(ref unmatched, count);
        });
        return unmatched;
    }

    /// <summary>한 칸의 픽셀마다 이동을 정한다. 남은 픽셀이 있을 때만 가까운 유닛 이동을 찾는다.</summary>
    private int MatchBlock(ReadOnlySpan<uint> current, int left, int top, int right, int bottom, int dx, int dy)
    {
        if (right - left == BlockSize && (FillMatching(current, left, top, bottom, dx, dy, WorldDepth) || FillMatching(current, left, top, bottom, 0, 0, FixedDepth))) return 0;
        int remaining = 0;
        // 배경과 고정 표시를 먼저 정한다. 카메라가 멈췄으면 두 경우가 같다.
        for (int y = top; y < bottom; y++)
            // 블록의 픽셀마다 카메라 이동 또는 정지와 일치하는지 먼저 판정한다.
            for (int x = left; x < right; x++)
            {
                int at = y * Width + x;
                if (Same(current[at], x, y, dx, dy)) Set(at, dx, dy, 0, WorldDepth);
                else if (Same(current[at], x, y, 0, 0)) Set(at, 0, 0, 0, FixedDepth);
                else { Set(at, dx, dy, 255, WorldDepth); remaining++; }
            }
        if (remaining == 0) return 0;
        int bestX = 0, bestY = 0, best = 0;
        // 카메라 이동 주변의 작은 이동 가운데 남은 픽셀을 가장 많이 설명하는 것을 고른다. 같으면 짧은 이동이 이긴다.
        for (int oy = -SearchRadius; oy <= SearchRadius; oy++)
            // 주변의 작은 이동 후보 중 남은 픽셀을 가장 많이 설명하는 것을 고른다.
            for (int ox = -SearchRadius; ox <= SearchRadius; ox++)
            {
                int count = 0;
                // 이 이동으로 색이 맞는 남은 픽셀을 센다.
                for (int y = top; y < bottom; y++)
                    // 후보 이동을 적용했을 때 색이 맞는 남은 픽셀 수를 센다.
                    for (int x = left; x < right; x++)
                        if (Reactive[y * Width + x] != 0 && Same(current[y * Width + x], x, y, dx + ox, dy + oy)) count++;
                if (count > best || (count == best && count > 0 && ox * ox + oy * oy < bestX * bestX + bestY * bestY)) { best = count; bestX = ox; bestY = oy; }
            }
        // 우연히 같은 색 몇 점을 이동으로 보지 않도록 남은 픽셀의 절반 이상이 맞아야 한다.
        if (best * 2 < remaining || best < 4) return remaining;
        // 고른 이동으로 설명되는 픽셀만 누적에 다시 넣는다.
        for (int y = top; y < bottom; y++)
            // 블록의 픽셀마다 카메라 이동 또는 정지와 일치하는지 먼저 판정한다.
            for (int x = left; x < right; x++)
            {
                int at = y * Width + x;
                if (Reactive[at] != 0 && Same(current[at], x, y, dx + bestX, dy + bestY)) { Set(at, dx + bestX, dy + bestY, 0, WorldDepth); remaining--; }
            }
        return remaining;
    }

    /// <summary>칸 전체가 준 이동과 같으면 한 번에 기록한다. 대부분의 배경과 메뉴판이 이 길로 끝난다.</summary>
    /// <returns>기록했으면 참이다. 거짓이면 아무것도 바꾸지 않았다.</returns>
    private bool FillMatching(ReadOnlySpan<uint> current, int left, int top, int bottom, int dx, int dy, float depth)
    {
        if (left + dx < 0 || left + dx + BlockSize > Width || top + dy < 0 || bottom + dy > Height) return false;
        // 줄마다 여덟 픽셀을 함께 비교하고 하나라도 다르면 픽셀별 처리로 넘긴다.
        for (int y = top; y < bottom; y++)
            if (Vector256.Create(current.Slice(y * Width + left, BlockSize)) != Vector256.Create(_previous.AsSpan((y + dy) * Width + left + dx, BlockSize))) return false;
        Span<uint> motion = MemoryMarshal.Cast<Half, uint>(Motion.AsSpan());
        uint packed = (uint)BitConverter.HalfToUInt16Bits((Half)dx) | (uint)BitConverter.HalfToUInt16Bits((Half)dy) << 16;
        // 확인한 줄을 같은 값으로 채운다.
        for (int y = top; y < bottom; y++)
        {
            motion.Slice(y * Width + left, BlockSize).Fill(packed); Reactive.AsSpan(y * Width + left, BlockSize).Clear(); Depth.AsSpan(y * Width + left, BlockSize).Fill(depth);
        }
        return true;
    }

    /// <summary>이전 화면의 옮긴 자리에 같은 색이 있는지 본다. 화면 밖은 다르다고 본다.</summary>
    private bool Same(uint color, int x, int y, int mx, int my)
    {
        int px = x + mx, py = y + my;
        return (uint)px < (uint)Width && (uint)py < (uint)Height && _previous[py * Width + px] == color;
    }

    /// <summary>한 픽셀의 결과를 기록한다.</summary>
    private void Set(int at, int mx, int my, byte reactive, float depth)
    {
        Motion[at * 2] = (Half)mx; Motion[at * 2 + 1] = (Half)my; Reactive[at] = reactive; Depth[at] = depth;
    }

    /// <summary>눈으로 볼 진단 그림을 만든다. 회색은 원래 화면, 빨강은 누적하지 않음, 파랑은 고정 표시, 초록은 카메라와 다른 이동이다.</summary>
    /// <param name="pixels">같은 화면의 RGBA 바이트다.</param>
    /// <param name="cameraMoveX">이번 카메라 이동 X다.</param>
    /// <param name="cameraMoveY">이번 카메라 이동 Y다.</param>
    /// <returns>같은 크기의 RGBA 바이트다.</returns>
    public byte[] Visualize(ReadOnlySpan<byte> pixels, int cameraMoveX, int cameraMoveY)
    {
        byte[] result = new byte[pixels.Length];
        // 픽셀마다 어두운 회색 위에 분류 색을 더한다.
        for (int at = 0; at < Reactive.Length; at++)
        {
            int gray = (pixels[at * 4] + pixels[at * 4 + 1] * 2 + pixels[at * 4 + 2]) / 8;
            bool unit = Reactive[at] == 0 && Depth[at] == WorldDepth && ((float)Motion[at * 2] != cameraMoveX || (float)Motion[at * 2 + 1] != cameraMoveY);
            result[at * 4] = (byte)(Reactive[at] != 0 ? 255 : gray);
            result[at * 4 + 1] = (byte)(unit ? 255 : gray);
            result[at * 4 + 2] = (byte)(Depth[at] == FixedDepth && Reactive[at] == 0 ? 200 : gray);
            result[at * 4 + 3] = 255;
        }
        return result;
    }
}
