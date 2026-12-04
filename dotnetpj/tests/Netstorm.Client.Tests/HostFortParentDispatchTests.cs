using Netstorm.Client.Host;

// State 번호의 실제 부모 종류 판정을 검증한다.
namespace Netstorm.Client.Tests;

// H-1f2b State1/2/6 부모 라우팅을 검사한다. 2026-12-02 H-1f2에서 추가됐다.
public sealed class HostFortParentDispatchTests
{
    /// <summary>원문 ParentState 분기와 같은 종류로 가른다. 2026-12-02 H-1f2에서 추가됐다.</summary>
    [Theory]
    [InlineData(39, ClientHostGame.NativeFortParentKind.Intro)]
    [InlineData(40, ClientHostGame.NativeFortParentKind.Intro)]
    [InlineData(42, ClientHostGame.NativeFortParentKind.Intro)]
    [InlineData(3, ClientHostGame.NativeFortParentKind.Menu)]
    [InlineData(1, ClientHostGame.NativeFortParentKind.Editor)]
    [InlineData(2, ClientHostGame.NativeFortParentKind.Editor)]
    [InlineData(6, ClientHostGame.NativeFortParentKind.BattleReturn)]
    [InlineData(0, ClientHostGame.NativeFortParentKind.Unconnected)]
    [InlineData(4, ClientHostGame.NativeFortParentKind.Unconnected)]
    [InlineData(5, ClientHostGame.NativeFortParentKind.Unconnected)]
    [InlineData(7, ClientHostGame.NativeFortParentKind.Unconnected)]
    [InlineData(19, ClientHostGame.NativeFortParentKind.Unconnected)]
    [InlineData(20, ClientHostGame.NativeFortParentKind.MetaConnection)]
    [InlineData(27, ClientHostGame.NativeFortParentKind.MetaConnection)]
    [InlineData(28, ClientHostGame.NativeFortParentKind.MetaLogin)]
    [InlineData(29, ClientHostGame.NativeFortParentKind.MetaConnected)]
    [InlineData(30, ClientHostGame.NativeFortParentKind.MetaConnected)]
    [InlineData(32, ClientHostGame.NativeFortParentKind.MetaConnected)]
    [InlineData(33, ClientHostGame.NativeFortParentKind.MetaPeer)]
    [InlineData(34, ClientHostGame.NativeFortParentKind.MetaSearch)]
    [InlineData(35, ClientHostGame.NativeFortParentKind.MetaSearch)]
    [InlineData(36, ClientHostGame.NativeFortParentKind.MetaFound)]
    [InlineData(37, ClientHostGame.NativeFortParentKind.MetaLaunch)]
    [InlineData(38, ClientHostGame.NativeFortParentKind.MetaLocalAddress)]
    [InlineData(43, ClientHostGame.NativeFortParentKind.Unconnected)]
    [InlineData(255, ClientHostGame.NativeFortParentKind.Unconnected)]
    public void NativeFortParentKindFollowsOriginalDispatchOrder(uint selected, ClientHostGame.NativeFortParentKind expected)
    {
        Assert.Equal(expected, ClientHostGame.ClassifyNativeFortParent(selected));
    }
}
