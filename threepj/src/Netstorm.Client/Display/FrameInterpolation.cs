using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Netstorm.Client.Display; // 원본 게임의 난수·객체·프로세스와 무관한 표시 전용 계산이다.

/// <summary>
/// 완성된 화면 두 장에서 표시 전용 중간 그림을 만든다. 논리 버퍼·팔레트·시계는 수정하지 않는다.
/// 사용법: 원본 한 프레임을 다 그린 뒤 <see cref="Push"/>하고 <see cref="Midpoint"/>, <see cref="Current"/> 순서로 표시한다.
/// 근거: cpppj client/FrameInterpolation.cpp(제품1390). 2026-12-19 2.317에서 "향상" 출력 모드용으로 추가했다.
/// </summary>
public sealed class FrameInterpolation
{
    /// <summary>작은 스프라이트와 화면 경계를 구별할 이동 격자의 픽셀 폭이다.</summary>
    private const int Block = 8;
    /// <summary>최종 화면의 불투명 알파다. 색은 아래 바이트부터 R, G, B이며 알파는 최상위 바이트다.</summary>
    private const uint Opaque = 0xff000000u;

    /// <summary>원본 두 시각의 색과 표시 전용 중간 색이다.</summary>
    private uint[] _previous = [], _current = [], _midpoint = [];
    /// <summary>팔레트만 바뀐 정지 그림을 실제 이동과 구별하는 색 번호 사본이다.</summary>
    private byte[] _previousIndices = [], _indices = [];

    /// <summary>격자마다 정한 양방향 이동이다. 정지 격자는 Still이 참이다. 두 배 층의 중간 그림이 같은 이동을 쓴다.</summary>
    private (Flow Forward, Flow Backward, bool Still)[] _flows = [];
    /// <summary>마지막 Push가 중간 그림을 만든 방법이다.</summary>
    private MidpointKind _kind;

    /// <summary>중간 그림을 만든 방법이다. 현재 그림 복사, 두 그림의 평균, 격자별 이동 세 가지다.</summary>
    private enum MidpointKind { Copy, Average, Flow }

    /// <summary>현재 그림의 가로·세로다. <see cref="Reset"/> 직후에는 0이다.</summary>
    public int Width { get; private set; }
    /// <summary>현재 그림의 세로다.</summary>
    public int Height { get; private set; }
    /// <summary>같은 크기의 이전 그림이 있어 보간할 수 있는지다.</summary>
    public bool HasHistory { get; private set; }
    /// <summary>중간 시각의 그림이다. 다음 Push/Reset까지 유효하다.</summary>
    public uint[] Midpoint => _midpoint;
    /// <summary>현재 시각의 그림이다.</summary>
    public uint[] Current => _current;

    /// <summary>모드·장면·크기 전환 때 이전 장면과 섞이지 않도록 이력을 버린다.</summary>
    public void Reset()
    {
        Width = Height = 0; HasHistory = false;
        _previous = []; _current = []; _midpoint = []; _previousIndices = []; _indices = [];
    }

    /// <summary>한 시각의 색 번호와 확정 색을 복사한다. 크기 변경·첫 입력은 원본 그림 그대로 시작한다.</summary>
    /// <param name="indices">8비트 논리 화면이다. 줄 간격은 <paramref name="pitch"/>다.</param>
    /// <param name="pitch">논리 화면의 줄 간격이다.</param>
    /// <param name="width">화면 폭이다.</param>
    /// <param name="height">화면 높이다.</param>
    /// <param name="colors">같은 시각의 표시 색이며 폭×높이 개다(팔레트·타이틀 합성 뒤).</param>
    public void Push(ReadOnlySpan<byte> indices, int pitch, int width, int height, ReadOnlySpan<uint> colors)
    {
        if (width < 1 || height < 1 || width > 16384 || height > 16384 || pitch < width
            || indices.Length < (long)pitch * (height - 1) + width || colors.Length != (long)width * height)
            throw new ArgumentException("출력 보간의 실제 화면 범위 오류");
        bool same = Width == width && Height == height && _current.Length != 0;
        int count = width * height;
        if (!same) Reset();
        (_previous, _current) = (_current, _previous);
        (_previousIndices, _indices) = (_indices, _previousIndices);
        if (_current.Length != count) _current = new uint[count];
        if (_indices.Length != count) _indices = new byte[count];
        if (_midpoint.Length != count) _midpoint = new uint[count];
        Width = width; Height = height; HasHistory = same;
        // 줄 여백을 뺀 실제 화면만 복사한다.
        for (int y = 0; y < height; y++) indices.Slice(y * pitch, width).CopyTo(_indices.AsSpan(y * width));
        colors.CopyTo(_current);
        _kind = MidpointKind.Copy;
        if (!same) { _current.CopyTo(_midpoint, 0); return; }
        // 정지 화면은 재탐색하지 않고 원본을 그대로 쓴다.
        if (_previous.AsSpan().SequenceEqual(_current)) { _current.CopyTo(_midpoint, 0); return; }
        if (_previousIndices.AsSpan().SequenceEqual(_indices))
        {
            // 색 번호 그림이 같으면 팔레트 효과만 보간하고 가짜 이동을 만들지 않는다.
            _kind = MidpointKind.Average;
            // 모든 화소를 앞 그림과 현재 그림의 평균색으로 채운다.
            for (int index = 0; index < count; index++) _midpoint[index] = Average(_previous[index], _current[index]);
            return;
        }
        _kind = MidpointKind.Flow;
        Interpolate(width, height);
    }

    /// <summary>
    /// 마지막 <see cref="Push"/>에서 정한 격자별 이동을 배율이 있는 같은 두 그림에 적용한다. 이동을 다시 찾지 않으므로 논리 그림과 같은 방향으로 움직인다.
    /// 사용법: 논리 그림을 Push한 뒤 같은 두 시각의 두 배 그림을 넘긴다.
    /// </summary>
    /// <param name="previous">이전 시각의 두 배 그림이다. 이력이 없으면 읽지 않는다.</param>
    /// <param name="current">현재 시각의 두 배 그림이다.</param>
    /// <param name="output">중간 그림을 받을 같은 크기의 버퍼다.</param>
    /// <remarks>2026-12-25 DN-ENH-2에서 「향상된 에셋」과 「출력 프레임 향상」을 함께 켤 때 선명도가 번갈아 바뀌지 않도록 추가했다.</remarks>
    public void ScaledMidpoint(uint[] previous, uint[] current, uint[] output)
    {
        // 두 배 그림의 확대 배율이다.
        const int scale = EnhancedLayer.Scale;
        int width = Width * scale, height = Height * scale, count = width * height;
        if (count == 0 || current.Length != count || output.Length != count || _kind != MidpointKind.Copy && previous.Length != count)
            throw new ArgumentException("향상 중간 그림의 크기 오류");
        if (_kind == MidpointKind.Copy) { current.CopyTo(output, 0); return; }
        // 두 배 그림에서 이동 흐름을 적용하는 격자 한 변의 화소 수다.
        const int block = Block * scale;
        int columns = (Width + Block - 1) / Block;
        // 격자 행마다 자기 출력 행만 쓴다.
        Parallel.For(0, (Height + Block - 1) / Block, row =>
        {
            int top = row * block, bottom = Math.Min(top + block, height);
            if (_kind == MidpointKind.Average)
            {
                // 팔레트만 바뀐 그림은 같은 위치의 두 색을 섞는다.
                for (int index = top * width; index < bottom * width; index++) output[index] = Average(previous[index], current[index]);
                return;
            }
            // 한 행의 격자를 왼쪽부터 처리한다.
            for (int column = 0; column < columns; column++)
            {
                int left = column * block, length = Math.Min(block, width - left);
                (Flow forward, Flow backward, bool still) = _flows[row * columns + column];
                // 논리 이동의 절반은 두 배 그림에서 정수 칸이므로 반 픽셀 표본이 필요 없다.
                bool inside = left - forward.X >= 0 && left - backward.X >= 0 && left + length - forward.X <= width && left + length - backward.X <= width
                    && top - forward.Y >= 0 && top - backward.Y >= 0 && bottom - forward.Y <= height && bottom - backward.Y <= height;
                // 격자의 각 행을 채운다.
                for (int y = top; y < bottom; y++)
                {
                    int target = y * width + left;
                    if (still) { Array.Copy(current, target, output, target, length); continue; }
                    // 화면 안이면 두 행을 바로 읽고, 밖을 읽으면 가장자리 색을 쓴다.
                    for (int x = 0; x < length; x++)
                        output[target + x] = inside
                            ? Average(previous[(y - forward.Y) * width + left - forward.X + x], current[(y - backward.Y) * width + left - backward.X + x])
                            : Average(Pixel(previous, width, height, left + x - forward.X, y - forward.Y), Pixel(current, width, height, left + x - backward.X, y - backward.Y));
                }
            }
        });
    }

    /// <summary>이동 격자마다 양방향 이동을 추정해 중간 그림을 만든다.</summary>
    private void Interpolate(int width, int height)
    {
        uint[] previous = _previous, current = _current, midpoint = _midpoint;
        int columns = (width + Block - 1) / Block; // 이동 기록의 행 간격이다.
        if (_flows.Length != columns * ((height + Block - 1) / Block)) _flows = new (Flow, Flow, bool)[columns * ((height + Block - 1) / Block)];
        var flows = _flows;
        Flow global = GlobalFlow(previous, current, width, height); // 화면 전체 이동은 후보일 뿐이며 블록이 정확히 맞을 때만 쓴다.
        // 격자 행마다 자기 행의 중간 그림만 쓰고 두 원본은 읽기만 하므로 행을 나눠 처리해도 결과가 같다.
        // 2026-12-19 2.322에서 화면 전체가 움직일 때 한 장에 45~63ms가 걸려 병렬로 바꿨다.
        Parallel.For(0, (height + Block - 1) / Block, row =>
        {
            int top = row * Block;
            // 한 행의 블록을 실제 폭까지만 처리한다.
            for (int left = 0; left < width; left += Block)
            {
                int cx = left + Block / 2, cy = top + Block / 2;
                if (Cost(previous, current, width, height, cx, cy, default, uint.MaxValue) == 0)
                {
                    int copy = Math.Min(Block, width - left);
                    flows[row * columns + left / Block] = (default, default, true);
                    // 정지 조각은 반 픽셀 표본을 계산하지 않는다.
                    for (int y = top; y < Math.Min(top + Block, height); y++) Array.Copy(current, y * width + left, midpoint, y * width + left, copy);
                    continue;
                }
                var reverse = new Flow(-global.X, -global.Y);
                bool previousUniform = Uniform(previous, width, height, cx, cy), currentUniform = Uniform(current, width, height, cx, cy);
                Flow forward = previousUniform && currentUniform ? default
                    : Cost(previous, current, width, height, cx, cy, global, uint.MaxValue) == 0 ? global : FindFlow(previous, current, width, height, cx, cy);
                Flow backward = previousUniform && currentUniform ? default
                    : Cost(current, previous, width, height, cx, cy, reverse, uint.MaxValue) == 0 ? reverse : FindFlow(current, previous, width, height, cx, cy);
                // 새로 드러나거나 가려진 단색 배경은 반대 방향의 실제 윤곽을 따른다.
                if (previousUniform && !currentUniform) forward = new(-backward.X, -backward.Y);
                else if (!previousUniform && currentUniform) backward = new(-forward.X, -forward.Y);
                flows[row * columns + left / Block] = (forward, backward, false);
                int right = Math.Min(left + Block, width), bottom = Math.Min(top + Block, height);
                if (((forward.X | forward.Y | backward.X | backward.Y) & 1) == 0
                    && left - forward.X / 2 >= 0 && left - backward.X / 2 >= 0 && right - forward.X / 2 <= width && right - backward.X / 2 <= width
                    && top - forward.Y / 2 >= 0 && top - backward.Y / 2 >= 0 && bottom - forward.Y / 2 <= height && bottom - backward.Y / 2 <= height)
                {
                    // 정수 중간 위치는 두 그림의 행을 직접 읽어 평균한다.
                    for (int y = top; y < bottom; y++)
                    {
                        int first = (y - forward.Y / 2) * width + left - forward.X / 2, second = (y - backward.Y / 2) * width + left - backward.X / 2;
                        // 블록의 열을 차례로 섞는다.
                        for (int x = 0; x < right - left; x++) midpoint[y * width + left + x] = Average(previous[first + x], current[second + x]);
                    }
                    continue;
                }
                // 반 픽셀 위치가 필요하거나 화면 밖을 읽는 블록이다.
                for (int y = top; y < bottom; y++)
                {
                    // 각 열을 두 위치의 중간 색으로 만든다.
                    for (int x = left; x < right; x++)
                        midpoint[y * width + x] = Average(HalfPixel(previous, width, height, x * 2 - forward.X, y * 2 - forward.Y),
                            HalfPixel(current, width, height, x * 2 - backward.X, y * 2 - backward.Y));
                }
            }
        });
    }

    /// <summary>격자의 이동량이다. 중간 그림을 만들 때만 쓰고 원본 좌표에는 쓰지 않는다.</summary>
    /// <param name="X">가로 이동 픽셀이다.</param>
    /// <param name="Y">세로 이동 픽셀이다.</param>
    private readonly record struct Flow(int X, int Y);

    /// <summary>RGB 세 채널의 절대 차를 더한다.</summary>
    private static uint Difference(uint first, uint second) =>
        (uint)(Math.Abs((int)(first & 255) - (int)(second & 255)) + Math.Abs((int)((first >> 8) & 255) - (int)((second >> 8) & 255))
            + Math.Abs((int)((first >> 16) & 255) - (int)((second >> 16) & 255)));

    /// <summary>화면 밖 좌표는 가장자리 픽셀을 읽는다.</summary>
    private static uint Pixel(uint[] image, int width, int height, int x, int y) =>
        image[Math.Clamp(y, 0, height - 1) * width + Math.Clamp(x, 0, width - 1)];

    /// <summary>8×8 블록의 색 오차 합을 구한다. <paramref name="maximum"/>을 넘으면 남은 행을 읽지 않는다.</summary>
    private static uint Cost(uint[] source, uint[] target, int width, int height, int x, int y, Flow flow, uint maximum)
    {
        uint cost = 0;
        if (Sse2.IsSupported && x >= 4 && y >= 4 && x + 4 <= width && y + 4 <= height
            && x + flow.X >= 4 && y + flow.Y >= 4 && x + flow.X + 4 <= width && y + flow.Y + 4 <= height)
        {
            ref byte from = ref Bytes(source);
            ref byte to = ref Bytes(target);
            // 경계 안의 여덟 행은 네 픽셀씩 두 번 SIMD 절대차로 더한다. 알파 차는 0이다.
            for (int dy = -4; dy < 4; dy++)
            {
                nint first = (nint)(((y + dy) * width + x - 4) * 4), second = (nint)(((y + dy + flow.Y) * width + x + flow.X - 4) * 4);
                var low = Sse2.SumAbsoluteDifferences(Vector128.LoadUnsafe(ref from, (nuint)first), Vector128.LoadUnsafe(ref to, (nuint)second));
                var high = Sse2.SumAbsoluteDifferences(Vector128.LoadUnsafe(ref from, (nuint)(first + 16)), Vector128.LoadUnsafe(ref to, (nuint)(second + 16)));
                var sum = Sse2.Add(low.AsInt64(), high.AsInt64());
                cost += (uint)(sum.GetElement(0) + sum.GetElement(1));
                if (cost > maximum) return cost;
            }
            return cost;
        }
        // 경계 블록이거나 SIMD가 없는 플랫폼은 한 픽셀씩 읽는다.
        for (int dy = -4; dy < 4; dy++)
        {
            // 한 행의 여덟 열이다.
            for (int dx = -4; dx < 4; dx++)
            {
                cost += Difference(Pixel(source, width, height, x + dx, y + dy), Pixel(target, width, height, x + dx + flow.X, y + dy + flow.Y));
                if (cost > maximum) return cost;
            }
        }
        return cost;
    }

    /// <summary>색 배열의 첫 바이트 참조를 돌려준다. SIMD 읽기에 쓴다.</summary>
    private static ref byte Bytes(uint[] image) => ref System.Runtime.CompilerServices.Unsafe.As<uint, byte>(ref MemoryMarshal.GetArrayDataReference(image));

    /// <summary>단색 블록은 이동 방향을 구별할 수 없으므로 윤곽이 있는지 확인한다.</summary>
    private static bool Uniform(uint[] image, int width, int height, int x, int y)
    {
        uint center = Pixel(image, width, height, x, y);
        // 블록의 모든 행을 확인한다.
        for (int dy = -4; dy < 4; dy++)
        {
            // 모든 열에서 색 변화를 찾는다.
            for (int dx = -4; dx < 4; dx++)
                if (Pixel(image, width, height, x + dx, y + dy) != center) return false;
        }
        return true;
    }

    /// <summary>정지 블록은 즉시 돌려주고 나머지는 16→1픽셀 간격으로 이동을 좁혀 찾는다.</summary>
    private static Flow FindFlow(uint[] source, uint[] target, int width, int height, int x, int y)
    {
        uint unchanged = Cost(source, target, width, height, x, y, default, uint.MaxValue);
        if (unchanged == 0) return default;
        Flow best = default; uint bestCost = unchanged;
        // 큰 카메라 이동부터 작은 스프라이트 이동까지 같은 방식으로 좁힌다.
        foreach (int step in (ReadOnlySpan<int>)[16, 8, 4, 2, 1])
        {
            Flow center = best;
            // 현재 중심 주변의 세 행이다.
            for (int dy = -1; dy <= 1; dy++)
            {
                // 현재 중심 주변의 세 열이다.
                for (int dx = -1; dx <= 1; dx++)
                {
                    var candidate = new Flow(center.X + dx * step, center.Y + dy * step);
                    uint cost = Cost(source, target, width, height, x, y, candidate, bestCost);
                    if (cost < bestCost || cost == bestCost && candidate.X * candidate.X + candidate.Y * candidate.Y < best.X * best.X + best.Y * best.Y)
                    { best = candidate; bestCost = cost; }
                }
            }
        }
        // 대응 근거가 약하면 위치를 꾸미지 않고 같은 좌표의 색을 섞는다.
        return (ulong)bestCost * 5 < (ulong)unchanged * 4 ? best : default;
    }

    /// <summary>화면 전체가 함께 움직일 때의 이동을 드문 표본으로 예측한다.</summary>
    private static Flow GlobalFlow(uint[] source, uint[] target, int width, int height)
    {
        // 32행 간격 등의 표본 화소로 이동 흐름 후보의 색 차이 합을 구한다.
        uint SampleCost(Flow flow, uint maximum)
        {
            uint sum = 0;
            // 화면의 일정한 행 간격이다.
            for (int y = 16; y < height; y += 32)
            {
                // 일정한 열 간격이다.
                for (int x = 16; x < width; x += 32)
                {
                    sum += Difference(Pixel(source, width, height, x, y), Pixel(target, width, height, x + flow.X, y + flow.Y));
                    if (sum > maximum) return sum;
                }
            }
            return sum;
        }
        Flow best = default;
        uint minimum = SampleCost(best, uint.MaxValue);
        if (minimum == 0) return best;
        // 후보 흐름의 차이가 지금 최솟값보다 작으면 최적 흐름으로 바꾼다.
        void Try(Flow flow)
        {
            uint value = SampleCost(flow, minimum);
            if (value < minimum) { minimum = value; best = flow; }
        }
        // 작은 이동을 1픽셀 단위로 찾는다.
        // 가로세로 ±4화소 범위의 작은 이동을 1화소 간격으로 시험한다.
        for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) Try(new(x, y));
        if (minimum == 0) return best;
        // 방향키 32픽셀 이동을 포함한 큰 카메라 이동이다.
        // ±32화소 범위를 4화소 간격으로 훑어 큰 카메라 이동을 찾는다.
        for (int y = -32; y <= 32; y += 4) for (int x = -32; x <= 32; x += 4) Try(new(x, y));
        Flow center = best;
        // 큰 이동 주변을 다듬는다.
        // 찾은 큰 이동 주변 ±3화소를 1화소 간격으로 다듬는다.
        for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++) Try(new(center.X + x, center.Y + y));
        return best;
    }

    /// <summary>두 배 좌표의 반 픽셀 위치를 네 이웃의 색으로 섞는다.</summary>
    private static uint HalfPixel(uint[] image, int width, int height, int x2, int y2)
    {
        x2 = Math.Clamp(x2, 0, (width - 1) * 2); y2 = Math.Clamp(y2, 0, (height - 1) * 2);
        int x = x2 / 2, y = y2 / 2, fx = x2 & 1, fy = y2 & 1;
        if (fx == 0 && fy == 0) return image[y * width + x];
        uint a = Pixel(image, width, height, x, y), b = Pixel(image, width, height, x + 1, y),
            c = Pixel(image, width, height, x, y + 1), d = Pixel(image, width, height, x + 1, y + 1);
        int wa = (2 - fx) * (2 - fy), wb = fx * (2 - fy), wc = (2 - fx) * fy, wd = fx * fy;
        uint result = Opaque;
        // 색 세 채널을 같은 정수 반올림으로 계산한다.
        for (int shift = 0; shift <= 16; shift += 8)
        {
            uint sum = ((a >> shift) & 255) * (uint)wa + ((b >> shift) & 255) * (uint)wb
                + ((c >> shift) & 255) * (uint)wc + ((d >> shift) & 255) * (uint)wd;
            result |= ((sum + 2) / 4) << shift;
        }
        return result;
    }

    /// <summary>채널 사이의 올림을 막은 RGB 평균이며 알파는 불투명이다.</summary>
    private static uint Average(uint first, uint second) =>
        (((first & 0x00fefefeu) >> 1) + ((second & 0x00fefefeu) >> 1) + (first & second & 0x00010101u)) | Opaque;
}
