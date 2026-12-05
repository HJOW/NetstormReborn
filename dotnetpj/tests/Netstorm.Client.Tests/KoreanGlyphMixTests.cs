using Netstorm.Client.Display;

// 원본 글꼴과 갈무리11 확장 글리프의 혼합 판정·측정을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>
/// 1.795의 혼합 규칙이 숫자·영문·공백·문장 부호는 원본 전진 폭, 한글만12칸 갈무리11을 쓰고
/// 기준선을 두 값 중 큰 쪽으로 잡는지 확인한다.
/// </summary>
public sealed class KoreanGlyphMixTests
{
    /// <summary>혼합 문장의 폭과 기준선, 원본/확장 판정을 검사한다.</summary>
    [Fact]
    public void MixedTextUsesOriginalAsciiAndTwelvePixelKoreanCells()
    {
        // 원본 글꼴은 현재 검사에서 문자당5px, 기준선9줄로 둔다.
        int Advance(char _) => 5;
        KoreanTextMetrics ascii = KoreanGlyphMix.Measure("SP 123", Advance, 9);
        Assert.Equal(new KoreanTextMetrics(30, 9), ascii);
        Assert.All("SP 123", value => Assert.True(KoreanGlyphMix.IsOriginal(value)));
        KoreanTextMetrics korean = KoreanGlyphMix.Measure("가나", Advance, 9);
        Assert.Equal(new KoreanTextMetrics(24, KoreanFontFamily.BaselineAbove), korean);
        Assert.All("가나", value => Assert.Equal(GlyphSource.Extended, KoreanGlyphMix.Classify(value)));
        KoreanTextMetrics mixed = KoreanGlyphMix.Measure("A 가", Advance, 9);
        Assert.Equal(5 + 5 + 12, mixed.Width); Assert.Equal(12, mixed.BaselineAbove);
        // 라틴-1 글자는 원본 글꼴로 남고 큰 원본 기준선은 확장 기준선보다 크면 유지된다.
        Assert.True(KoreanGlyphMix.IsOriginal('é'));
        Assert.Equal(30, KoreanGlyphMix.Measure("é", Advance, 30).BaselineAbove);
    }
}
