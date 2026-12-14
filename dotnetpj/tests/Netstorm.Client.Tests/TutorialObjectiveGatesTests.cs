using Netstorm.Client.Mission;

namespace Netstorm.Client.Tests; // 제품 가림 관문의 원문 대응을 검사한다.

/// <summary>cpp UpdateTutorialObjective(UberGump.cpp 2156행)의 일곱 관문이 DN 표시 판정과 같은 순서로 동작하는지 확인한다.
/// 2026-12-15 2.191 DN-TUT-3a에서 팝업·메뉴 관문을 포함해 추가했다.</summary>
public sealed class TutorialObjectiveGatesTests
{
    /// <summary>가림이 하나도 없는 실제 미션 진행 상태다.</summary>
    private static TutorialObjectiveGates.Conditions Clear() => new(
        EditionOk: true,
        Guided: true,
        FramePresent: true,
        DialogOpen: false,
        HtmlOpen: false,
        GameMenuOpen: false,
        MenusOpen: false);

    /// <summary>맑은 진행에서는 문구를 표시한다.</summary>
    [Fact]
    public void ClearConditionsDisplay()
    {
        Assert.True(TutorialObjectiveGates.ShouldDisplay(Clear()));
    }

    /// <summary>10.78이 아니면 표시하지 않는다.</summary>
    [Fact]
    public void WrongEditionHides()
    {
        Assert.False(TutorialObjectiveGates.ShouldDisplay(Clear() with { EditionOk = false }));
    }

    /// <summary>안내 대상 미션이 아니면 표시하지 않는다.</summary>
    [Fact]
    public void UnguidedHides()
    {
        Assert.False(TutorialObjectiveGates.ShouldDisplay(Clear() with { Guided = false }));
    }

    /// <summary>묶인 튜토리얼 프레임이 없으면 표시하지 않는다.</summary>
    [Fact]
    public void MissingFrameHides()
    {
        Assert.False(TutorialObjectiveGates.ShouldDisplay(Clear() with { FramePresent = false }));
    }

    /// <summary>알림 대화창이 열리면 숨긴다.</summary>
    [Fact]
    public void OpenDialogHides()
    {
        Assert.False(TutorialObjectiveGates.ShouldDisplay(Clear() with { DialogOpen = true }));
    }

    /// <summary>HTML 진행·안내 창이 열리면 숨긴다.</summary>
    [Fact]
    public void OpenHtmlHides()
    {
        Assert.False(TutorialObjectiveGates.ShouldDisplay(Clear() with { HtmlOpen = true }));
    }

    /// <summary>게임 메뉴가 열리면 숨긴다.</summary>
    [Fact]
    public void OpenGameMenuHides()
    {
        Assert.False(TutorialObjectiveGates.ShouldDisplay(Clear() with { GameMenuOpen = true }));
    }

    /// <summary>호스트 팝업·조각 메뉴(상단 하위 메뉴·지식 카드·오브젝트 메뉴)가 열리면 숨긴다. 원본 popup_ 갈래다.</summary>
    [Fact]
    public void OpenMenusHide()
    {
        Assert.False(TutorialObjectiveGates.ShouldDisplay(Clear() with { MenusOpen = true }));
    }
}
