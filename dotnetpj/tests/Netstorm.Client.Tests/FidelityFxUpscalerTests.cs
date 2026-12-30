using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 FidelityFxUpscalerTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>FSR 3.1을 쓸 크기인지와 화면마다 옮길 표본 위치를 확인한다. 실제 확대는 창에서 확인한다.</summary>
/// <remarks>2026-12-28 DN-FSR31-3·4(2.491)에서 추가했다.</remarks>
public sealed class FidelityFxUpscalerTests
{
    /// <summary>확대일 때만, 그리고 세 배까지만 쓴다.</summary>
    [Theory]
    [InlineData(1920, 1080, true)]
    [InlineData(2560, 1440, true)]
    [InlineData(3840, 2160, true)]
    [InlineData(1280, 720, false)]
    [InlineData(1000, 562, false)]
    [InlineData(3842, 2161, false)]
    public void FitsOnlyUpToThreeTimes(int width, int height, bool expected) =>
        Assert.Equal(expected, FidelityFxUpscaler.Fits(1280, 720, width, height));

    /// <summary>지터 개수가 SDK 문서의 배율별 값과 같다.</summary>
    [Theory]
    [InlineData(1920, 18)]
    [InlineData(2560, 32)]
    [InlineData(3840, 72)]
    public void PhaseCountFollowsRatio(int width, int expected) => Assert.Equal(expected, FidelityFxUpscaler.PhaseCount(1280, width));

    /// <summary>한 바퀴의 표본이 픽셀 안에 겹치지 않고 고르게 퍼진다.</summary>
    [Fact]
    public void JitterCoversThePixelEvenly()
    {
        var seen = new HashSet<(float, float)>(); float sumX = 0, sumY = 0; int count = FidelityFxUpscaler.PhaseCount(1280, 2560);
        // 한 바퀴의 모든 표본을 모은다.
        for (int phase = 1; phase <= count; phase++)
        {
            (float x, float y) = FidelityFxUpscaler.JitterAt(phase);
            Assert.InRange(x, -0.5f, 0.4999f); Assert.InRange(y, -0.5f, 0.4999f);
            Assert.True(seen.Add((x, y))); sumX += x; sumY += y;
        }
        Assert.InRange(sumX / count, -0.03f, 0.03f); Assert.InRange(sumY / count, -0.03f, 0.03f);
        Assert.Equal((0f, 1f / 3 - 0.5f), FidelityFxUpscaler.JitterAt(1));
    }
}
