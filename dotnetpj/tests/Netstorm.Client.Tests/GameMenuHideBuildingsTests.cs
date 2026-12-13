using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 게임 메뉴와 F2가 공유하는 건물 표시 상태를 검사한다.

/// <summary>현재 숨김·갱신 값과 정지 관문의 차이를 검증한다.</summary>
public sealed class GameMenuHideBuildingsTests
{
    /// <summary>메뉴 명령은 기존 비영 값을 0으로 바꾸고 뗌은 상태를 보존한다.</summary>
    [Fact]
    public void MenuTogglesActualValuesAndIgnoresRelease()
    {
        var hidden = new UIntBox { Value = 9 }; var redraw = new UIntBox();
        Assert.True(GameMenuHideBuildings.Dispatch(new InputEvent(0x020000f1u, 0, 0), hidden, redraw));
        Assert.Equal(0u, hidden.Value); Assert.Equal(1u, redraw.Value);
        redraw.Value = 0; Assert.True(GameMenuHideBuildings.Dispatch(new InputEvent(0x820000f1u, 0, 0), hidden, redraw));
        Assert.Equal(0u, hidden.Value); Assert.Equal(0u, redraw.Value);
        Assert.False(GameMenuHideBuildings.Dispatch(new InputEvent(0x020000f2u, 0, 0), null!, null!));
    }

    /// <summary>F2는 정지 중에는 소비만 하며 메뉴 명령은 같은 상태를 계속 전환한다.</summary>
    [Fact]
    public void PausedF2AndMenuUseSameCurrentState()
    {
        var hidden = new UIntBox(); var redraw = new UIntBox();
        Assert.True(ViewKeyInput.Dispatch(new InputEvent(0x710000u, 0, 0), hidden, redraw, new() { Paused = () => true }));
        Assert.Equal(0u, hidden.Value); Assert.Equal(0u, redraw.Value);
        Assert.True(GameMenuHideBuildings.Dispatch(new InputEvent(0x020000f1u, 0, 0), hidden, redraw));
        Assert.Equal(1u, hidden.Value); Assert.Equal(1u, redraw.Value);
        Assert.True(ViewKeyInput.Dispatch(new InputEvent(0x710000u, 0, 0), hidden, redraw, new() { Paused = () => false }));
        Assert.Equal(0u, hidden.Value);
    }
}
