using Netstorm.Client.Host;
using Xunit;

// 설정 파일의 실행 우선순위 판정을 원문과 비교한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj PlanNativeThreadPriority와 같은 우선순위 선택을 확인한다.</summary>
/// <remarks>2026-12-27 2.485 DN-EXP-F-06에서 추가했다.</remarks>
public sealed class FramePacingTests
{
    /// <summary>원하는 단계와 현재 우선순위의 조합마다 바꿀 값이 같다. -99는 바꾸지 않음을 뜻한다.</summary>
    /// <param name="wanted">설정값이다.</param>
    /// <param name="current">운영 체제의 현재 우선순위다.</param>
    /// <param name="expected">바꿀 값이다.</param>
    [Theory]
    [InlineData(0, 0, -99)]
    [InlineData(0, 1, 0)]
    [InlineData(0, 15, 0)]
    [InlineData(1, 0, 1)]
    [InlineData(1, 2, -99)]
    [InlineData(2, 1, 15)]
    [InlineData(2, 15, -99)]
    [InlineData(7, 0, 0)]
    public void PriorityPlanMatchesOriginal(int wanted, int current, int expected) =>
        Assert.Equal(expected, ClientHostGame.PlanThreadPriority(wanted, current) ?? -99);
}
