using System.Buffers.Binary;
using System.Runtime.InteropServices;
using CursorBitmap = Netstorm.Assets.CursorBitmap;
using Netstorm.Client.Display;

// 원본의 32x32 팔레트 DIB 커서 캡처를 실제 Windows 장치로 수행한다.
namespace Netstorm.Client.Host;

/// <summary>원본 커서 리소스와 현재 화면 팔레트로 소프트웨어 그림을 만든다.</summary>
public static class WindowsSoftwareCursorCapture
{
    /// <summary>커서 리소스를 Windows 커서 핸들로 생성한다.</summary>
    [DllImport("user32.dll", SetLastError = true)] private static extern nint CreateIconFromResourceEx(byte[] bits, uint size, [MarshalAs(UnmanagedType.Bool)] bool icon, uint version, int width, int height, uint flags);
    /// <summary>생성한 커서 핸들을 반납한다.</summary>
    [DllImport("user32.dll", SetLastError = true)] private static extern bool DestroyCursor(nint cursor);
    /// <summary>원본 크기로 커서를 DIB에 그린다.</summary>
    [DllImport("user32.dll", SetLastError = true)] private static extern bool DrawIconEx(nint dc, int x, int y, nint icon, int width, int height, uint step, nint brush, uint flags);
    /// <summary>메모리 장치 컨텍스트를 만든다.</summary>
    [DllImport("gdi32.dll", SetLastError = true)] private static extern nint CreateCompatibleDC(nint dc);
    /// <summary>팔레트가 딸린 DIB와 픽셀 주소를 만든다.</summary>
    [DllImport("gdi32.dll", SetLastError = true)] private static extern nint CreateDIBSection(nint dc, byte[] info, uint usage, out nint bits, nint section, uint offset);
    /// <summary>DIB를 컨텍스트에 선택하고 이전 객체를 돌려준다.</summary>
    [DllImport("gdi32.dll", SetLastError = true)] private static extern nint SelectObject(nint dc, nint item);
    /// <summary>임시 DIB를 반납한다.</summary>
    [DllImport("gdi32.dll", SetLastError = true)] private static extern bool DeleteObject(nint item);
    /// <summary>임시 컨텍스트를 반납한다.</summary>
    [DllImport("gdi32.dll", SetLastError = true)] private static extern bool DeleteDC(nint dc);
    /// <summary>지연된 GDI 그리기를 완료한다.</summary>
    [DllImport("gdi32.dll")] private static extern bool GdiFlush();

    /// <summary>리소스와 256색을 원본의 배경 103 위에 그려 왼쪽 위 색을 투명하게 만든다.</summary>
    /// <param name="resource">핫스팟이 앞에 붙은 원본 RT_CURSOR 바이트다.</param>
    /// <param name="palette">현재 화면의 BGRX 256색이다.</param>
    /// <returns>32x32 인덱스 그림과 현재 커서 핫스팟이다.</returns>
    public static (IndexedImage Image, ScreenPoint Hotspot) Capture(byte[] resource, ReadOnlySpan<ScreenColor> palette)
    {
        ArgumentNullException.ThrowIfNull(resource);
        if (palette.Length != 256) throw new ArgumentException("소프트웨어 커서에 256색 팔레트가 필요합니다", nameof(palette));
        CursorBitmap parsed = CursorBitmap.Parse(resource);
        if (parsed.Width != 32 || parsed.Height != 32) throw new ArgumentException("원본 소프트웨어 커서는 32x32여야 합니다", nameof(resource));
        if (!OperatingSystem.IsWindows()) return Portable(parsed, palette);
        byte[] info = new byte[40 + 256 * 4];
        BinaryPrimitives.WriteInt32LittleEndian(info, 40); BinaryPrimitives.WriteInt32LittleEndian(info.AsSpan(4), 32); BinaryPrimitives.WriteInt32LittleEndian(info.AsSpan(8), -32);
        BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(12), 1); BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(14), 8);
        // 현재 화면의 BGR을 DIB 색 표에 같은 순서로 기록한다.
        for (int i = 0; i < 256; i++) { info[40 + i * 4] = palette[i].Blue; info[41 + i * 4] = palette[i].Green; info[42 + i * 4] = palette[i].Red; }
        nint icon = 0, dc = 0, bitmap = 0, old = 0;
        try
        {
            icon = CreateIconFromResourceEx(resource, checked((uint)resource.Length), false, 0x00030000, 32, 32, 0);
            if (icon == 0) throw new InvalidOperationException($"커서 리소스 생성 실패: {Marshal.GetLastWin32Error()}");
            dc = CreateCompatibleDC(0); if (dc == 0) throw new InvalidOperationException($"커서 장치 생성 실패: {Marshal.GetLastWin32Error()}");
            bitmap = CreateDIBSection(dc, info, 0, out nint bits, 0, 0);
            if (bitmap == 0 || bits == 0) throw new InvalidOperationException($"커서 DIB 생성 실패: {Marshal.GetLastWin32Error()}");
            old = SelectObject(dc, bitmap); if (old == 0 || old == -1) throw new InvalidOperationException($"커서 DIB 선택 실패: {Marshal.GetLastWin32Error()}");
            byte[] pixels = new byte[1024]; Array.Fill(pixels, (byte)103); Marshal.Copy(pixels, 0, bits, pixels.Length);
            if (!DrawIconEx(dc, 0, 0, icon, 32, 32, 0, 0, 3)) throw new InvalidOperationException($"커서 DIB 그리기 실패: {Marshal.GetLastWin32Error()}");
            _ = GdiFlush(); Marshal.Copy(bits, pixels, 0, pixels.Length); byte[] opacity = new byte[pixels.Length];
            // 원본처럼 첫 픽셀과 같은 인덱스만 투명하게 만든다.
            for (int i = 0; i < pixels.Length; i++) opacity[i] = pixels[i] == pixels[0] ? (byte)0 : (byte)255;
            return (new IndexedImage { Width = 32, Height = 32, Indices = pixels, Opacity = opacity }, new ScreenPoint(parsed.HotX, parsed.HotY));
        }
        finally
        {
            if (dc != 0 && old != 0 && old != -1) _ = SelectObject(dc, old);
            if (bitmap != 0) _ = DeleteObject(bitmap);
            if (dc != 0) _ = DeleteDC(dc);
            if (icon != 0) _ = DestroyCursor(icon);
        }
    }

    /// <summary>GDI 없이 흑백 커서를 같은 배경 번호 위에 그린다.</summary>
    /// <param name="cursor">읽은 32x32 커서다.</param>
    /// <param name="palette">현재 256색 팔레트다.</param>
    /// <returns>색 번호 그림과 핫스팟이다.</returns>
    /// <remarks>검정·흰색은 가장 가까운 팔레트 번호로 바꾸고, 반전 픽셀은 배경색을 뒤집어 찾는다. 2026-12-27 R10-02(2.489)에서 추가했다.</remarks>
    private static (IndexedImage Image, ScreenPoint Hotspot) Portable(CursorBitmap cursor, ReadOnlySpan<ScreenColor> palette)
    {
        // 커서의 투명 배경을 나타내는 팔레트 번호다.
        const byte background = 103;
        // 세 색 차이의 제곱합이 가장 작은 첫 번호를 찾는다.
        static byte Nearest(ReadOnlySpan<ScreenColor> colors, int red, int green, int blue)
        {
            int best = 0, distance = int.MaxValue;
            // 팔레트 전체에서 색 거리가 가장 가까운 번호를 찾는다.
            for (int i = 0; i < colors.Length; i++)
            {
                int r = colors[i].Red - red, g = colors[i].Green - green, b = colors[i].Blue - blue, d = r * r + g * g + b * b;
                if (d < distance) { best = i; distance = d; }
            }
            return (byte)best;
        }
        byte black = Nearest(palette, 0, 0, 0), white = Nearest(palette, 255, 255, 255);
        byte inverted = Nearest(palette, 255 - palette[background].Red, 255 - palette[background].Green, 255 - palette[background].Blue);
        byte[] pixels = new byte[1024], opacity = new byte[1024];
        // SDL 커서의 두 비트(data, mask)는 (1,1) 검정, (0,1) 흰색, (0,0) 투명, (1,0) 반전이다.
        for (int i = 0; i < pixels.Length; i++)
        {
            int bit = 0x80 >> i % 8; bool data = (cursor.Data[i / 8] & bit) != 0, mask = (cursor.Mask[i / 8] & bit) != 0;
            pixels[i] = mask ? data ? black : white : data ? inverted : background;
        }
        // 배경색과 같은 픽셀은 투명, 나머지는 불투명으로 표시한다.
        for (int i = 0; i < pixels.Length; i++) opacity[i] = pixels[i] == pixels[0] ? (byte)0 : (byte)255;
        return (new IndexedImage { Width = 32, Height = 32, Indices = pixels, Opacity = opacity }, new ScreenPoint(cursor.HotX, cursor.HotY));
    }
}
