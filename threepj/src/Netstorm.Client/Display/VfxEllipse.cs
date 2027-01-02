// cpppj/src/client/VFXEllipse.cpp의 실제 DWORD 타원 윤곽과 퇴화 선이다.
namespace Netstorm.Client.Display;

/// <summary>원본 두 정수 구간을 8비트 표면과 반개방 clip에 출력한다.</summary>
public static class VfxEllipse
{
    /// <summary>손상 입력의 비수렴을 구별하는 호스트 반복 한도다.</summary>
    private const int IterationLimit = 1000000;
    /// <summary>DWORD의 원문 산술 오른쪽 시프트다.</summary>
    private static uint Sar(uint value) => (value >> 1) | (value & 0x80000000u);
    /// <summary>현재 clip 안의 한 픽셀만 색 하위 바이트로 쓴다.</summary>
    private static void Pixel(Span<byte> pixels, int pitch, ScreenRect clip, uint x, uint y, uint color)
    {
        int sx = unchecked((int)x), sy = unchecked((int)y); if (sx >= clip.Left && sx < clip.Right && sy >= clip.Top && sy < clip.Bottom) pixels[sy * pitch + sx] = unchecked((byte)color);
    }
    /// <summary>원문 순서의 네 대칭점을 쓰며 반복 상한을 확인한다.</summary>
    private static void Plot(Span<byte> pixels, int pitch, ScreenRect clip, uint cx, uint cy, uint x, uint y, uint color, ref int iterations)
    {
        if (++iterations > IterationLimit) throw new ArgumentOutOfRangeException(nameof(iterations), "VFX 타원 반복 범위 초과");
        Pixel(pixels, pitch, clip, unchecked(cx + x), unchecked(cy + y), color); Pixel(pixels, pitch, clip, unchecked(cx + x), unchecked(cy - y), color);
        Pixel(pixels, pitch, clip, unchecked(cx - x), unchecked(cy + y), color); Pixel(pixels, pitch, clip, unchecked(cx - x), unchecked(cy - y), color);
    }
    /// <summary>signed 반경과 DWORD 감김을 보존하고 0 반경은 기존 VFX 선으로 그린다.</summary>
    public static void Draw(Span<byte> pixels, int pitch, int height, ScreenRect clip, ScreenPoint center, int radiusX, int radiusY, uint color)
    {
        if (pitch < 1 || height < 1 || (long)pitch * height > pixels.Length) throw new ArgumentException("VFX 타원 표면 용량 오류", nameof(pixels));
        clip = ScreenGeometry.ClipScreenRect(clip, new(0, 0, pitch, height)); if (clip.Left >= clip.Right || clip.Top >= clip.Bottom) return;
        unchecked
        {
            uint cx = (uint)center.X, cy = (uint)center.Y, rx = (uint)radiusX, ry = (uint)radiusY;
            if (radiusX == 0 || radiusY == 0) { VfxLine.DrawVfxLine(pixels, pitch, height, clip, new((int)(cx - rx), (int)(cy - ry)), new((int)(cx + rx), (int)(cy + ry)), color); return; }
            uint a = rx * rx, b = ry * ry, x = 0, y = ry, dx = 0, dy = a * 2u * ry, decision = (a >> 2) + b - a * ry; int iterations = 0;
            // 첫 구간은 signed 차분이 음수인 동안 원문 순서로 진행한다.
            while ((int)(dx - dy) < 0)
            {
                Plot(pixels, pitch, clip, cx, cy, x, y, color, ref iterations); if ((int)decision >= 0) { y--; dy -= a * 2u; decision -= dy; } x++; dx += b * 2u; decision += dx + b;
            }
            uint difference = a - b; decision += Sar(Sar(difference) + difference - dx - dy);
            // 두 번째 구간은 음수 반경도 최소 한 번 점을 그린 뒤 판단한다.
            do
            {
                Plot(pixels, pitch, clip, cx, cy, x, y, color, ref iterations); if ((int)decision < 0) { x++; dx += b * 2u; decision += dx; } y--; dy -= a * 2u; decision -= dy - a;
            } while ((int)y >= 0);
        }
    }
}
