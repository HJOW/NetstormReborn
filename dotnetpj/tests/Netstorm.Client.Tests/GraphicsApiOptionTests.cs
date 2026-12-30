using Netstorm.Client.Display;
using Xunit;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 GraphicsApiOptionTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>그래픽 API 선택지의 설정 해석·명령·시도 순서·문구를 검사한다.</summary>
/// <remarks>2026-12-22 DN-GFX-7에서 추가했다.</remarks>
public sealed class GraphicsApiOptionTests
{
    /// <summary>누락·무효 값은 Vulkan이고 "directx12"만 DirectX 12다.</summary>
    [Theory]
    [InlineData(null, GraphicsApi.Vulkan)]
    [InlineData("", GraphicsApi.Vulkan)]
    [InlineData("opengl", GraphicsApi.Vulkan)]
    [InlineData("vulkan", GraphicsApi.Vulkan)]
    [InlineData(" DirectX12 ", GraphicsApi.DirectX12)]
    public void ParsesStoredValue(string? value, GraphicsApi expected) => Assert.Equal(expected, GraphicsApiOption.Parse(value));

    /// <summary>메뉴가 만든 Tell 대상은 같은 API로 되읽히고 다른 대상은 무시한다.</summary>
    [Fact]
    public void TargetRoundTrips()
    {
        // 두 선택지를 모두 왕복한다.
        foreach (GraphicsApi api in GraphicsApiOption.Choices) Assert.Equal(api, GraphicsApiOption.ParseTarget(GraphicsApiOption.Target(api)));
        Assert.Null(GraphicsApiOption.ParseTarget("Patch1101.SetGraphicsApi(opengl)"));
        Assert.Null(GraphicsApiOption.ParseTarget("Patch1101.SetFrameQuality(1)"));
    }

    /// <summary>Vulkan 요청만 DirectX 12를 복구 후보로 둔다.</summary>
    [Fact]
    public void OrderFallsBackOnlyFromVulkan()
    {
        Assert.Equal([GraphicsApi.Vulkan, GraphicsApi.DirectX12], GraphicsApiOption.Order(GraphicsApi.Vulkan));
        Assert.Equal([GraphicsApi.DirectX12], GraphicsApiOption.Order(GraphicsApi.DirectX12));
    }

    /// <summary>안내 본문은 요청한 API와 실제 출력 이름을 담고 대체 API가 없으면 OpenGL을 적는다.</summary>
    [Fact]
    public void FallbackBodyNamesBothOutputs()
    {
        // 언어마다 두 이름이 모두 들어가야 한다.
        foreach (uint language in new uint[] { 0, ProductPresentation.FrenchLanguage, ProductPresentation.GermanLanguage,
            ProductPresentation.SpanishLanguage, ProductPresentation.JapaneseLanguage, ProductPresentation.KoreanLanguage })
        {
            string fallback = GraphicsApiOption.FallbackBody(language, GraphicsApi.Vulkan, GraphicsApi.DirectX12);
            Assert.Contains("Vulkan", fallback);
            Assert.Contains("DirectX 12", fallback);
            Assert.Contains("OpenGL", GraphicsApiOption.FallbackBody(language, GraphicsApi.DirectX12, null));
        }
    }
}
