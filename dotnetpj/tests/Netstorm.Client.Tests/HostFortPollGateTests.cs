using Netstorm.Client.Host;

// Fort 진입 Poll 게이트의 next 분류를 검증한다.
namespace Netstorm.Client.Tests;

// H-1f2e3 Fort Poll 게이트를 검사한다. 2026-12-02 H-1f2에서 추가됐다.
public sealed class HostFortPollGateTests
{
    /// <summary>원문 PollEditorState의 fort 분류와 같은 next만 실제 부모 Poll로 보낸다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(6, true)]
    [InlineData(0, false)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(5, false)]
    [InlineData(7, false)]
    [InlineData(19, false)]
    [InlineData(20, false)]
    [InlineData(38, false)]
    [InlineData(39, false)]
    [InlineData(42, false)]
    [InlineData(43, false)]
    [InlineData(255, false)]
    public void NativeFortPollGateFollowsOriginalFortOrder(uint next, bool expected)
    {
        Assert.Equal(expected, ClientHostGame.ShouldPollNativeFortParent(next));
    }
}
