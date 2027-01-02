using Netstorm.Client.Display;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 UpscalerOptionTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>업스케일링 방법의 설정 해석·명령·표기를 확인한다.</summary>
/// <remarks>2026-12-28 DN-FSR31-5(2.491)에서 추가했다.</remarks>
public sealed class UpscalerOptionTests
{
    /// <summary>fsr1은 FSR 1.0, dlss는 DLSS이고 없거나 모르는 값은 기본값 FSR 3.1이다.</summary>
    [Theory]
    [InlineData(null, Upscaler.Fsr31)]
    [InlineData("", Upscaler.Fsr31)]
    [InlineData("xess", Upscaler.Fsr31)]
    [InlineData(" DLSS ", Upscaler.Dlss)]
    [InlineData("fsr31", Upscaler.Fsr31)]
    [InlineData(" FSR1 ", Upscaler.Fsr1)]
    public void ParsesStoredValue(string? value, Upscaler expected) => Assert.Equal(expected, UpscalerOption.Parse(value));

    /// <summary>저장된 방법을 쓸 수 없을 때 그 선택만 FSR 1.0으로 바꾸고, 고른 적이 없거나 쓸 수 있으면 그대로 둔다.</summary>
    /// <remarks>2027-01-01 DN-FSR31-6(2.521)에서 추가했다.</remarks>
    [Theory]
    [InlineData("fsr31", false, "fsr1")]
    [InlineData(" FSR31 ", false, "fsr1")]
    [InlineData("dlss", false, "fsr1")]
    [InlineData("fsr1", false, null)]
    [InlineData(null, false, null)]
    [InlineData("", false, null)]
    [InlineData("  ", false, null)]
    [InlineData("fsr31", true, null)]
    [InlineData("dlss", true, null)]
    [InlineData(null, true, null)]
    [InlineData("xess", false, "fsr1")]
    public void ReplacesOnlyStoredUnavailableValue(string? stored, bool available, string? expected) =>
        Assert.Equal(expected, UpscalerOption.ReplaceUnavailable(stored, _ => available));

    /// <summary>저장된 그 방법을 쓸 수 있는지만 본다. 다른 방법이 되는지는 결과에 영향을 주지 않는다.</summary>
    /// <remarks>2027-01-02 DN-DLSS-2(2.527)에서 추가했다.</remarks>
    [Fact]
    public void ReplacementAsksOnlyAboutTheStoredMethod()
    {
        Assert.Equal("fsr1", UpscalerOption.ReplaceUnavailable("dlss", method => method != Upscaler.Dlss));
        Assert.Null(UpscalerOption.ReplaceUnavailable("dlss", method => method == Upscaler.Dlss));
        Assert.Null(UpscalerOption.ReplaceUnavailable("fsr31", method => method == Upscaler.Fsr31));
    }

    /// <summary>메뉴가 만든 Tell 대상은 같은 방법으로 되읽히고 다른 대상은 무시한다.</summary>
    [Fact]
    public void TargetRoundTrips()
    {
        // 모든 선택지를 왕복한다.
        foreach (Upscaler upscaler in UpscalerOption.Choices) Assert.Equal(upscaler, UpscalerOption.ParseTarget(UpscalerOption.Target(upscaler)));
        Assert.Null(UpscalerOption.ParseTarget("Patch1101.SetUpscaler(xess)"));
        Assert.Null(UpscalerOption.ParseTarget("Patch1101.SetGraphicsApi(vulkan)"));
    }

    /// <summary>메뉴의 모든 선택지가 기술 이름과 판을 함께 보인다. 저장값 dlss는 DLSS 4.5로 읽힌다.</summary>
    /// <remarks>2027-01-03 2.530에서 추가했다.</remarks>
    [Fact]
    public void NamesShowVersions()
    {
        Assert.Equal(["FSR 3.1", "DLSS 4.5", "FSR 1.0"], UpscalerOption.Choices.Select(UpscalerOption.Name));
        Assert.Equal("DLSS 4.5", UpscalerOption.Name(UpscalerOption.Parse("dlss")));
    }

    /// <summary>여섯 언어의 메뉴 표기가 비지 않고 서로 다르다.</summary>
    [Fact]
    public void LabelsDifferByLanguage()
    {
        uint[] languages = [0, ProductPresentation.FrenchLanguage, ProductPresentation.GermanLanguage, ProductPresentation.SpanishLanguage, ProductPresentation.JapaneseLanguage, ProductPresentation.KoreanLanguage];
        Assert.Equal(languages.Length, languages.Select(UpscalerOption.MenuLabel).Where(label => label.Length != 0).Distinct().Count());
    }
}
