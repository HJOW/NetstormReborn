using Netstorm.Client.Input;

// 공통 GUI와 활성 커서 뒤의 편집 객체 취득 입력 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 메뉴 입력 분배기의 편집 취득 관문을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>정지·뗌·다른 입력은 넘기고 활성 커서 내려놓기가 취득보다 먼저 소비한다.</summary>
    [Fact]
    public void EditorPickupInputFollowsCursorAndPauseGates()
    {
        var (_, _, router, _) = CursorInputMenuScene(); bool paused = true, drop = false; int pickups = 0, drops = 0;
        router.CursorInputPaused = () => paused;
        router.CursorDrop = _ => { drops++; return drop; };
        router.WorldObjectPickup = _ => { pickups++; return true; };
        Assert.False(router.Dispatch(new(InputCode.LeftButton, 500, 500))); Assert.Equal((0, 0), (drops, pickups));
        paused = false; drop = true;
        Assert.False(router.Dispatch(new(InputCode.LeftButton, 500, 500))); Assert.Equal((1, 0), (drops, pickups));
        drop = false;
        Assert.False(router.Dispatch(new(InputCode.LeftButton | InputCode.Release, 500, 500)));
        Assert.False(router.Dispatch(new(InputCode.RightButton, 500, 500))); Assert.Equal(0, pickups);
        Assert.False(router.Dispatch(new(InputCode.LeftButton | InputCode.Outside, 500, 500))); Assert.Equal(1, pickups);
    }

    /// <summary>정지 중 F8 누름은 커서 관문보다 먼저 처리하고 키 뗌과 다른 키는 전달하지 않는다.</summary>
    [Fact]
    public void EditorViewKeyRunsBeforePauseAndOnlyForF8Press()
    {
        var (_, _, router, _) = CursorInputMenuScene(); var events = new List<string>();
        router.CursorInputPaused = () => { events.Add("pause"); return true; };
        router.EditorViewKey = input => { events.Add("F8:" + input.Code); return true; };
        Assert.False(router.Dispatch(new(0x770000, 10, 20)));
        Assert.Equal(new[] { "F8:7798784" }, events);
        events.Clear();
        Assert.False(router.Dispatch(new(0x770000 | InputCode.Release, 10, 20)));
        Assert.DoesNotContain(events, item => item.StartsWith("F8:"));
        events.Clear();
        Assert.False(router.Dispatch(new(0x710000, 10, 20)));
        Assert.DoesNotContain(events, item => item.StartsWith("F8:"));
    }
}
