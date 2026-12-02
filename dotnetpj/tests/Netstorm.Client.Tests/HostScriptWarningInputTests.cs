using System.Reflection;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

namespace Netstorm.Client.Tests; // 스크립트 경고 명령의 실제 메뉴 입력 분배를 검증한다.

/// <summary>원문 Warning 명령이 같은 문자열 고리와 메시지 경계에 도달하는지 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>문자열, 빈 문자열과 NULL을 구별하고 뗌 비트도 같은 원문 분기에 전달한다.</summary>
    [Fact]
    public void ScriptWarningDispatchPreservesStringAndNull()
    {
        var (_, _, router, changes) = CursorInputMenuScene();
        var ring = (ScriptStringRing)typeof(HostMenuInput).GetField("_strings", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(router)!;
        var messages = new List<string?>(); router.ScriptWarning = messages.Add;
        uint text = ring.Store("경고"), empty = ring.Store(""); int before = changes();
        Assert.False(router.Dispatch(new(ScriptCommand.ScriptWarning, 0, unchecked((int)text))));
        Assert.False(router.Dispatch(new(ScriptCommand.ScriptWarning | InputCode.Release, 0, unchecked((int)empty))));
        Assert.False(router.Dispatch(new(ScriptCommand.ScriptWarning, 0, 0)));
        Assert.Equal(new string?[] { "경고", "", null }, messages); Assert.Equal(before + 3, changes());
    }

    /// <summary>경고 게시판이 연결되지 않으면 명령을 조용히 버리지 않는다.</summary>
    [Fact]
    public void ScriptWarningRequiresActualMessageConsumer()
    {
        var (_, _, router, _) = CursorInputMenuScene();
        Assert.Throws<InvalidOperationException>(() => router.Dispatch(new(ScriptCommand.ScriptWarning, 0, 0)));
    }
}
