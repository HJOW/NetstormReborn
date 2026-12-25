using Netstorm.Client.Input;

namespace Netstorm.Client.Tests; // 원본 ESC 분기의 관문과 효과 순서를 검사한다.

/// <summary>ESC 글자 입력의 선택·커서·메뉴 분기다.</summary>
public sealed class GameMenuEscapeTests
{
    /// <summary>다른 키와 놓기는 어떤 현재 월드 효과도 조회하지 않는다.</summary>
    [Fact]
    public void OtherAndReleaseEventsDoNotTouchWorld()
    {
        var hooks = new GameMenuEscapeHooks();
        Assert.False(GameMenuEscape.Dispatch(new InputEvent(0x1a, 0, 0), hooks));
        Assert.False(GameMenuEscape.Dispatch(new InputEvent(0x1b | InputCode.Release, 0, 0), hooks));
    }

    /// <summary>브리핑·로딩은 월드 조회 없이 소비하고 다른 상위 팝업은 후속 분배에 남긴다.</summary>
    [Fact]
    public void BlockedAndOtherPopupPreserveGateOrder()
    {
        var hooks = new GameMenuEscapeHooks { Blocked = () => true };
        Assert.True(GameMenuEscape.Dispatch(new InputEvent(0x1b, 0, 0), hooks));
        hooks.Blocked = () => false; hooks.WorldAvailable = () => false;
        hooks.PopupEmpty = () => throw new InvalidOperationException("월드 없는 팝업 조회");
        Assert.False(GameMenuEscape.Dispatch(new InputEvent(0x1b, 0, 0), hooks));
        hooks.Blocked = () => false; hooks.WorldAvailable = () => true; hooks.PopupEmpty = () => false;
        Assert.False(GameMenuEscape.Dispatch(new InputEvent(0x1b, 0, 0), hooks));
    }

    /// <summary>모달 창이 떠 있으면 월드 효과 없이 창 처리 장치의 결과를 그대로 돌려준다. 2026-12-25 DN 2.466에서 추가했다.</summary>
    /// <param name="handled">창 처리 장치가 ESC를 소비했는지다.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OpenDialogUsesOnlyDialogHandler(bool handled)
    {
        int calls = 0;
        var hooks = new GameMenuEscapeHooks
        { Blocked = () => false, WorldAvailable = () => true, PopupEmpty = () => false, CloseDialog = () => { calls++; return handled; } };
        Assert.Equal(handled, GameMenuEscape.Dispatch(new InputEvent(0x1b, 0, 0), hooks));
        Assert.Equal(1, calls);
    }

    /// <summary>선택 정리 뒤 잡은 커서는 취소·팝업 닫기, 빈 커서는 메뉴 토글을 실행한다.</summary>
    [Theory]
    [InlineData(0u, "selection,lock,cancel,close")]
    [InlineData(1u, "selection,lock,toggle")]
    public void CursorAndMenuFollowOriginalOrder(uint lockDepth, string expected)
    {
        var trace = new List<string>(); var hooks = new GameMenuEscapeHooks
        {
            Blocked = () => false, WorldAvailable = () => true, PopupEmpty = () => true,
            ResetSelection = () => trace.Add("selection"), CursorLockDepth = () => { trace.Add("lock"); return lockDepth; },
            CancelCursor = () => trace.Add("cancel"), ClosePopups = () => trace.Add("close"), ToggleMenu = () => trace.Add("toggle")
        };
        Assert.True(GameMenuEscape.Dispatch(new InputEvent(0x1b, 0, 0), hooks)); Assert.Equal(expected, string.Join(',', trace));
    }

    /// <summary>선택한 효과가 없으면 이미 수행한 선택 정리를 되돌리지 않는다.</summary>
    [Fact]
    public void MissingSelectedActionKeepsEarlierSelection()
    {
        int selected = 0; var hooks = new GameMenuEscapeHooks
        { Blocked = () => false, WorldAvailable = () => true, PopupEmpty = () => true, ResetSelection = () => selected++, CursorLockDepth = () => 1 };
        Assert.Throws<InvalidOperationException>(() => GameMenuEscape.Dispatch(new InputEvent(0x1b, 0, 0), hooks)); Assert.Equal(1, selected);
    }
}
