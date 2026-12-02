using Netstorm.Client.Input;

// 포인터 overlay의 모달·선택·포커스·활성 커서 관문을 실제 메뉴 트리로 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>원문 포인터 overlay 선택과 뒤 이행을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 dialog는 다른 차단보다 우선하며 미호출이어도 커서 후속은 실행한다.</summary>
    [Theory]
    [InlineData(0u, false, false, false, true, true)]
    [InlineData(1u, false, false, false, true, false)]
    [InlineData(0u, true, false, false, true, false)]
    [InlineData(0u, false, true, false, true, false)]
    [InlineData(0u, false, false, false, false, false)]
    [InlineData(1u, true, true, true, false, true)]
    public void PointerOverlayUsesCurrentModeFocusCursorAndDialog(uint mode, bool active, bool focused, bool dialog, bool hostAllowed, bool expected)
    {
        var (_, menu, router, _) = CursorInputMenuScene(); var events = new List<string>();
        router.PointerSelectionMode = () => mode; router.PointerCursorActive = () => active; router.PointerHostOverlayAllowed = () => hostAllowed;
        menu.Tree.LifeState.Focus = focused ? 1u : 0u; menu.Tree.LifeState.CurrentDialog = dialog ? 1u : 0u;
        router.OverlayHandled = _ => events.Add("overlay"); router.CursorAfterOverlay = _ => events.Add("cursor");
        uint? result = router.NotifyPointer(new InputEvent(0, -1000, -1000));
        Assert.Equal(expected, result.HasValue); Assert.Equal(expected ? new[] { "overlay", "cursor" } : new[] { "cursor" }, events);
    }
}
