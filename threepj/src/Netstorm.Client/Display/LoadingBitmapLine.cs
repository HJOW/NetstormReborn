// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 LoadingBitmapLine 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>로딩 화면 한 줄을 외부 비트맵 글꼴로 만든 결과다. 글자 픽셀만 네모로 가진다.</summary>
/// <param name="Width">줄의 전체 전진 폭이다.</param>
/// <param name="Height">줄 높이다. 글꼴 크기에 배율을 곱한 값이다.</param>
/// <param name="Ink">흰색으로 채울 네모의 왼쪽·위·한 변 길이다. 줄의 왼쪽 위가 원점이다.</param>
/// <remarks>근거: cpppj ClientMain.cpp의 LoadingBitmapLine·MakeLoadingBitmapLine. 한국어 로딩 문구를 화면의 다른 글자처럼 갈무리11로 그리려고
/// 2026-12-26 DN 2.475(DN-CP1579-1-01)에서 추가했다.</remarks>
public sealed record LoadingBitmapLine(int Width, int Height, IReadOnlyList<(int Left, int Top, int Size)> Ink)
{
    /// <summary>획을 지키는 정수 배율의 상한이다.</summary>
    private const int MaximumScale = 16;

    /// <summary>한 줄을 요청 높이에 가장 가까운 정수 배율로 만든다.</summary>
    /// <param name="font">외부 비트맵 글꼴이다.</param>
    /// <param name="text">번역된 문구다.</param>
    /// <param name="requestedHeight">원본 20포인트의 픽셀 높이다.</param>
    /// <returns>글꼴에 없는 글자가 하나라도 있으면 null이다. 호출자는 줄 전체를 종전 글꼴로 그린다.</returns>
    public static LoadingBitmapLine? Create(EmbeddedBitmapFont font, string text, int requestedHeight)
    {
        ArgumentNullException.ThrowIfNull(font); ArgumentNullException.ThrowIfNull(text);
        var ink = new List<(int Left, int Top, int Size)>();
        int width = 0, height = 0;
        // 번역문 순서대로 글자를 놓는다.
        foreach (char character in text)
        {
            if (font.Glyph(character) is not { } glyph) return null;
            int scale = Math.Clamp((requestedHeight + glyph.Ppem / 2) / glyph.Ppem, 1, MaximumScale);
            // 글자 픽셀 하나를 배율 크기의 네모 하나로 옮긴다.
            for (int index = 0; index < glyph.Width * glyph.Height; index++)
            {
                if (glyph.Pixels[index] == 0) continue;
                ink.Add((width + (glyph.BearingX + index % glyph.Width) * scale, (glyph.Ppem - glyph.BearingY + index / glyph.Width) * scale, scale));
            }
            width += glyph.Advance * scale;
            height = Math.Max(height, glyph.Ppem * scale);
        }
        return new(width, height, ink);
    }
}
