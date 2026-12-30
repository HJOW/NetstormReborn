using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 공통1280 폭 정책의 출력/논리 분리와 할당 전 복구를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 GPU 성공과 구별해 목록/설정/입력 크기의 정책만 검사한다.</summary>
public sealed class ScreenResolutionPolicyTests
{
    /// <summary>FSR12개는 실제 가용성에 따라 허용하고 원래 네 화면비의1280 입력으로 바꾼다.</summary>
    [Theory]
    [InlineData(1920, 1080, 720)]
    [InlineData(1920, 1200, 800)]
    [InlineData(1920, 1440, 960)]
    [InlineData(1920, 1536, 1024)]
    [InlineData(2560, 1440, 720)]
    [InlineData(2560, 1600, 800)]
    [InlineData(2560, 1920, 960)]
    [InlineData(2560, 2048, 1024)]
    [InlineData(3840, 2160, 720)]
    [InlineData(3840, 2400, 800)]
    [InlineData(3840, 2880, 960)]
    [InlineData(3840, 3072, 1024)]
    public void OutputRequiresActualFsrAndKeepsAspect(int width, int height, uint logicalHeight)
    {
        Assert.True(ScreenResolutions.IsFsr(width, height)); Assert.False(ScreenResolutions.IsSupported(width, height));
        Assert.True(ScreenResolutions.IsSupported(width, height, true)); Assert.Equal((1280u, logicalHeight), ScreenResolutions.LogicalSize(width, height));
        Assert.Equal(((uint)width, (uint)height), ScreenResolutions.Normalize(width, height, true));
        Assert.Equal((1280u, logicalHeight), ScreenResolutions.Normalize(width, height, false));
    }
    /// <summary>옛 큰 크기/잘못된 작은 크기/거리 동률을 CPP 정책의 정해진 결과와 대조한다.</summary>
    [Theory]
    [InlineData(1366, 768, 1280, 720)]
    [InlineData(1600, 900, 1280, 720)]
    [InlineData(1600, 1000, 1280, 800)]
    [InlineData(1600, 1200, 1280, 960)]
    [InlineData(1600, 1280, 1280, 1024)]
    [InlineData(1600, 950, 1280, 720)]
    [InlineData(1000, 700, 1024, 768)]
    [InlineData(0, 768, 1024, 768)]
    [InlineData(-1, 1080, 1024, 768)]
    [InlineData(1920, -1, 1024, 768)]
    public void UnsupportedSavedSizesRecoverBeforeAllocation(long width, long height, uint expectedWidth, uint expectedHeight) =>
        Assert.Equal((expectedWidth, expectedHeight), ScreenResolutions.Normalize(width, height, false));
    /// <summary>최초 호스트가 옛 설정을 실제 Screen 할당 전 복구하며 정상 명시 축의 우선순위도 보존한다.</summary>
    [Fact]
    public void StartupUsesOnePolicyForAllocatedAndSavedDimensions()
    {
        var config = new ConfigInterface(null); config.SetInt("SCREENW", 3840); config.SetInt("SCREENH", 2160);
        var options = HostOptions.Parse([]); options.ApplyStartupConfiguration(config, false);
        Assert.Equal(1280, options.Width); Assert.Equal(720, options.Height); Assert.Equal(1280, config.GetInt("SCREENW")); Assert.Equal(720, config.GetInt("SCREENH"));
        Assert.Equal(0, config.GetInt("fsr1"));
        // FSR이 가능한 환경은 표시 크기를 남기고 같은 화면비의 1280 폭으로 렌더링한다.
        config.SetInt("SCREENW", 3840); config.SetInt("SCREENH", 2160);
        var output = HostOptions.Parse([]); output.ApplyStartupConfiguration(config, true);
        Assert.Equal((1280, 720, 3840, 2160), (output.Width, output.Height, output.DisplayWidth, output.DisplayHeight));
        Assert.Equal(3840, config.GetInt("SCREENW")); Assert.Equal(1, config.GetInt("fsr1"));
        var explicitOptions = HostOptions.Parse(["--width", "800", "--height", "600"]); explicitOptions.ApplyStartupConfiguration(config);
        Assert.Equal(800, explicitOptions.Width); Assert.Equal(600, explicitOptions.Height); Assert.Equal(800, config.GetInt("SCREENW")); Assert.Equal(600, config.GetInt("SCREENH"));
    }

    /// <summary>FSR 출력 12개와 기본 7개 사이를 오가며 저장한 값은 다시 실행해도 표시/논리 크기와 FSR 선택이 맞는다.</summary>
    /// <remarks>2026-12-19 2.321에서 DN-RES-4용으로 추가했다.</remarks>
    [Fact]
    public void SavedSizesRoundTripBetweenBasicAndFsr()
    {
        var config = new ConfigInterface(null);
        // 모든 조합을 두 방향으로 저장하고 다시 읽는다.
        foreach (var output in ScreenResolutions.FsrChoices)
            // FSR 해상도와 기본 해상도의 모든 조합을 시험한다.
            foreach (var basic in ScreenResolutions.Choices)
                // 출력, 기본, 출력 크기를 차례로 저장해 다시 읽어 확인한다.
                foreach (var size in new[] { output, basic, output })
                {
                    config.SetInt("SCREENW", (int)size.Width); config.SetInt("SCREENH", (int)size.Height);
                    var options = HostOptions.Parse([]); options.ApplyStartupConfiguration(config, true);
                    var logical = ScreenResolutions.LogicalSize(size.Width, size.Height);
                    Assert.Equal(((int)size.Width, (int)size.Height), (options.DisplayWidth, options.DisplayHeight));
                    Assert.Equal(((int)logical.Width, (int)logical.Height), (options.Width, options.Height));
                    Assert.Equal(ScreenResolutions.IsFsr(size.Width, size.Height) ? 1 : 0, config.GetInt("fsr1"));
                }
    }

    /// <summary>다시 실행에는 저장한 크기를 덮는 인자와 자동 조작 인자를 넘기지 않는다.</summary>
    /// <remarks>2026-12-19 2.321에서 추가했다.</remarks>
    [Fact]
    public void RestartDropsSizeAndAutomationArguments()
    {
        Assert.Equal(["--window", "--set", "autoDemo=0", "--handle", "A"], HostRestartArguments.Filter(
            ["--window", "--width", "800", "--height", "600", "--set", "SCREENW=800;autoDemo=0;screenh=600", "--ui-script", "a.tsv", "--handle", "A"]));
        Assert.Empty(HostRestartArguments.Filter(["--set", "SCREENW=640;SCREENH=480"]));
        // 저장한 그래픽 모드를 덮는 --set 항목도 넘기지 않는다. 2026-12-22 DN-GFX-7
        Assert.Equal(["--set", "autoDemo=0"], HostRestartArguments.Filter(["--set", "graphicsApi=vulkan;upscaler=fsr1;autoDemo=0"]));
    }
}
