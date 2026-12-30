// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 GlyphSource, KoreanTextMetrics, KoreanGlyphMix 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>한 문자를 그릴 때 원본 8비트 글꼴과 외부 갈무리11 중 어느 쪽을 쓰는지 구분한다.</summary>
public enum GlyphSource
{
    /// <summary>원본 .chfnt 글리프를 쓴다. Windows-1252로 나타낼 수 있는 문자다.</summary>
    Original,
    /// <summary>외부 갈무리11 비트맵 글리프를 쓴다. 확장 문자다.</summary>
    Extended,
}

/// <summary>혼합 문장의 현재 전진 폭과 기준선 줄 수다.</summary>
/// <param name="Width">문장 전체 전진 폭(픽셀)이다.</param>
/// <param name="BaselineAbove">문장에서 가장 큰 기준선 위 줄 수다.</param>
public readonly record struct KoreanTextMetrics(int Width, int BaselineAbove);

/// <summary>
/// 원본 글꼴과 갈무리11 확장 글리프를 섞어 쓰는 판정·측정 규칙이다.
/// 사용법: <see cref="IsOriginal"/>이 참인 문자는 기존 .chfnt 전진 폭을, 거짓인 문자는 12칸 갈무리11 전진 폭을 더하고
/// 기준선은 두 값 중 큰 쪽을 쓴다. 그리기 장치는 아직 이 결과를 소비하지 않는다.
/// 2026-12-05 1.795에서 공통 계약(숫자·영문·공백·문장 부호는 원본, 확장 글자만 갈무리11)을 DN에 옮겼다.
/// </summary>
public static class KoreanGlyphMix
{
    /// <summary>한 문자를 원본 글꼴로 그릴 수 있는지 판정한다.</summary>
    /// <param name="value">현재 문자다.</param>
    /// <returns>Windows-1252 표현 범위(제어/ASCII/라틴-1)면 참이다.</returns>
    public static bool IsOriginal(char value) => value <= 0xFF;

    /// <summary>한 문자의 글리프 출처를 돌려준다.</summary>
    /// <param name="value">현재 문자다.</param>
    public static GlyphSource Classify(char value) => IsOriginal(value) ? GlyphSource.Original : GlyphSource.Extended;

    /// <summary>혼합 문장의 전진 폭과 기준선을 계산한다.</summary>
    /// <param name="text">현재 표시 문장이다.</param>
    /// <param name="originalAdvance">원본 글꼴의 문자 전진 폭 조회다.</param>
    /// <param name="originalBaseline">원본 글꼴의 기준선 위 줄 수다.</param>
    /// <param name="extendedAdvance">확장 글자의 칸 전진 폭이며 기본은 갈무리11 계약12다.</param>
    /// <param name="extendedBaseline">확장 글자의 기준선 위 줄 수이며 기본은12다.</param>
    /// <returns>문장 폭과 가장 큰 기준선이다.</returns>
    public static KoreanTextMetrics Measure(string text, Func<char, int> originalAdvance, int originalBaseline,
        int extendedAdvance = KoreanFontFamily.CellWidth, int extendedBaseline = KoreanFontFamily.BaselineAbove)
    {
        ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(originalAdvance);
        int width = 0, baseline = originalBaseline;
        // 각 문자를 원본/확장으로 구분해 전진 폭을 더하고 기준선을 갱신한다.
        foreach (char value in text)
        {
            if (IsOriginal(value)) width += originalAdvance(value);
            else { width += extendedAdvance; if (extendedBaseline > baseline) baseline = extendedBaseline; }
        }
        return new(width, baseline);
    }
}
