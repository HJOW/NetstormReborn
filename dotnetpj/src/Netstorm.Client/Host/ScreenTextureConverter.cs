using Netstorm.Client.Display;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ScreenTextureConverter 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 8비트 논리 화면의 변경 사각형을 RGBA 바이트로 바꾼다. MonoGame 호스트가 텍스처에 올리기 전의 순수 변환이다.
/// 원본 GDI BitBlt 자리에 인덱스를 현재 팔레트로 푼다. 알파는 항상 255(불투명)다.
/// 근거: cpppj/src/client/Screen.cpp 의 004a1800 창 복사. (R1-2a, 2026-10-28)
/// </summary>
public static class ScreenTextureConverter
{
    /// <summary>RGBA 한 픽셀의 바이트 수.</summary>
    public const int BytesPerPixel = 4;

    /// <summary>
    /// 변경 사각형 안의 인덱스를 현재 팔레트의 RGB와 불투명 알파로 푼다. 행 간격은 화면의 값을 쓴다.
    /// 사각형은 화면 안으로 잘라야 하며(빈 사각형은 거부), 결과는 위→아래·왼쪽→오른쪽 RGBA 행이다.
    /// </summary>
    /// <param name="screen">변환할 논리 화면.</param>
    /// <param name="rect">화면 안으로 잘린 변경 사각형.</param>
    public static byte[] ConvertToRgba(Screen screen, ScreenRect rect)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ScreenRect bounds = new(0, 0, screen.Width, screen.Height);
        ScreenRect clipped = ScreenGeometry.ClipScreenRect(rect, bounds);
        if (clipped.Right <= clipped.Left || clipped.Bottom <= clipped.Top
            || clipped.Left != rect.Left || clipped.Top != rect.Top
            || clipped.Right != rect.Right || clipped.Bottom != rect.Bottom)
        {
            throw new ArgumentOutOfRangeException(nameof(rect), "호스트 텍스처 변환은 화면 안의 비어 있지 않은 사각형이어야 합니다");
        }
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;
        var output = new byte[(long)width * height * BytesPerPixel];
        ConvertToRgba(screen, rect, output);
        return output;
    }

    /// <summary>
    /// 호출자가 재사용하는 버퍼에 위와 같은 RGBA를 채운다. DX12 전체 화면 업로드에서 매 프레임 큰 배열을
    /// 새로 할당하지 않도록 버퍼 길이 검사 뒤 같은 변환과 제목 합성을 수행한다.
    /// </summary>
    /// <param name="screen">변환할 논리 화면.</param>
    /// <param name="rect">화면 안으로 잘린 변경 사각형.</param>
    /// <param name="output">길이가 width*height*4인 RGBA 버퍼.</param>
    /// <remarks>2026-12-22 DN-GFX-2에서 DirectX 12 출력의 프레임 할당을 줄이기 위해 추가했다.</remarks>
    public static void ConvertToRgba(Screen screen, ScreenRect rect, byte[] output)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(output);
        ScreenRect bounds = new(0, 0, screen.Width, screen.Height);
        ScreenRect clipped = ScreenGeometry.ClipScreenRect(rect, bounds);
        if (clipped.Right <= clipped.Left || clipped.Bottom <= clipped.Top
            || clipped.Left != rect.Left || clipped.Top != rect.Top
            || clipped.Right != rect.Right || clipped.Bottom != rect.Bottom)
        {
            throw new ArgumentOutOfRangeException(nameof(rect), "호스트 텍스처 변환은 화면 안의 비어 있지 않은 사각형이어야 합니다");
        }
        int width = rect.Right - rect.Left;
        int height = rect.Bottom - rect.Top;
        if ((long)output.Length != (long)width * height * BytesPerPixel)
            throw new ArgumentException("RGBA 버퍼 길이가 변환 사각형과 다르다", nameof(output));
        ReadOnlySpan<byte> pixels = screen.Pixels;
        ReadOnlySpan<ScreenColor> palette = screen.Palette;
        // 픽셀마다 팔레트 구조체를 읽지 않도록 RGBA 값 256개를 먼저 만든다. 결과는 같다.
        // 2026-12-19 2.317에서 프레임 시간을 줄이려고 바꿨다.
        Span<uint> colors = stackalloc uint[256];
        // 없는 팔레트 칸은 검정이다.
        for (int index = 0; index < colors.Length; index++)
            colors[index] = index < palette.Length
                ? palette[index].Red | (uint)palette[index].Green << 8 | (uint)palette[index].Blue << 16 | 0xff000000u
                : 0xff000000u;
        Span<uint> target = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(output.AsSpan());
        // 인덱스→RGBA를 줄마다 푼다
        for (int y = 0; y < height; y++)
        {
            ReadOnlySpan<byte> source = pixels.Slice((rect.Top + y) * screen.Pitch + rect.Left, width);
            Span<uint> row = target.Slice(y * width, width);
            // 행의 색 번호를 RGBA 색으로 바꾼다.
            for (int x = 0; x < source.Length; x++) row[x] = colors[source[x]];
        }
        screen.TitleLayer.CompositeRgba(output, rect);
    }
}
