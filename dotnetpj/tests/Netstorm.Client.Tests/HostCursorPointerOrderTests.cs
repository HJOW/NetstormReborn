using Netstorm.Client.Gump;
using Netstorm.Client.Input;

// 실제 메뉴 트리의 포인터·이동·카메라 효과 순서를 관찰한다.
namespace Netstorm.Client.Tests;

/// <summary>포인터 공통 통지와 커서 갱신·Pan의 원문 순서다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>Pan이 소비해도 포인터 통지와 커서 갱신은 먼저 실행된다.</summary>
    [Fact]
    public void PointerBroadcastAndCursorUpdatePrecedeCameraPan()
    {
        var (_, menu, router, _) = CursorInputMenuScene(); var tree = menu.Tree; var events = new List<string>();
        uint token = tree.AllocateNode(new GumpCreateNode { Flags = 0x101 });
        int index = Array.FindIndex(tree.Create.Entries, 1, item => item == 0); Assert.True(index > 0);
        tree.Create.Entries[index] = token; tree.Create.Count++;
        var before = tree.FrameHooks.Broadcast;
        tree.FrameHooks.Broadcast = (current, code, first, second) => { if (current == token) events.Add("broadcast"); else before?.Invoke(current, code, first, second); };
        router.CursorPosition = (_, _) => events.Add("pointer"); router.OverlayHandled = _ => events.Add("overlay");
        router.CursorAfterOverlay = _ => events.Add("cursor");
        router.CameraPan = _ => { events.Add("pan"); return true; };
        Assert.Null(router.NotifyPointer(new InputEvent(0, 100, 200)));
        Assert.Equal(new[] { "pointer", "broadcast", "overlay", "cursor", "pan" }, events);
        events.Clear(); Assert.Null(router.NotifyPointer(new InputEvent(InputCode.Outside, 100, 200))); Assert.Equal(new[] { "cursor", "pan" }, events); Assert.True(router.CameraPanConsumed);
    }
}
