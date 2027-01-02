// 튜토리얼 목표 표시의 원본 관문 판정 영역이다.
namespace Netstorm.Client.Mission;

/// <summary>원본 UpdateTutorialObjective의 표시 관문을 DN 소유 읽기로 옮긴 판정이다.
/// 근거: cpppj/src/client/UberGump.cpp 2156행의 판본·세션·안내·월드·국면·팝업·대화창·HTML·지식·도움말·게임 메뉴 조건(CP1372).
/// 진행 판정·타이머·난수·SP를 바꾸지 않으며 현재 프레임에 표시해도 되는지만 답한다.
/// 2026-12-15 2.191 DN-TUT-3a에서 가림/복원 관문(팝업·메뉴)을 잇기 위해 추가했다.</summary>
public static class TutorialObjectiveGates
{
    /// <summary>표시 판정에 쓰는 현재 소유 상태다.</summary>
    /// <param name="EditionOk">원본 10.78 판본인지. 아니면 표시하지 않는다.</param>
    /// <param name="Guided">현재 Guide의 안내 대상 미션인지. 아니면 표시하지 않는다.</param>
    /// <param name="FramePresent">현재 세션·Guide와 묶인 튜토리얼 프레임이 있는지. 없으면 표시하지 않는다.</param>
    /// <param name="DialogOpen">알림 대화창이 열려 있는지. 열려 있으면 숨긴다.</param>
    /// <param name="HtmlOpen">HTML 진행·안내 창이 열려 있는지. 열려 있으면 숨긴다.</param>
    /// <param name="GameMenuOpen">게임 메뉴가 열려 있는지. 열려 있으면 숨긴다.</param>
    /// <param name="MenusOpen">호스트 팝업·조각 메뉴(상단 하위 메뉴·지식 카드·오브젝트 메뉴)가 열려 있는지. 열려 있으면 숨긴다.
    /// 원본 popup_ 갈래에 대응한다. 2026-12-15 2.191 DN-TUT-3a에서 추가했다.</param>
    public sealed record Conditions(
        bool EditionOk,
        bool Guided,
        bool FramePresent,
        bool DialogOpen,
        bool HtmlOpen,
        bool GameMenuOpen,
        bool MenusOpen);

    /// <summary>현재 조건에서 목표 문구를 표시해도 되는지 판정한다.</summary>
    /// <param name="conditions">현재 소유 상태에서 읽은 관문 값이다.</param>
    /// <returns>모두 맑으면 참, 하나라도 가림이면 거짓이다.</returns>
    public static bool ShouldDisplay(in Conditions conditions)
    {
        // 원본과 같은 순서로 가림 조건을 확인한다. 하나라도 어긋나면 지운다.
        if (!conditions.EditionOk) return false;
        if (!conditions.Guided) return false;
        if (!conditions.FramePresent) return false;
        if (conditions.DialogOpen) return false;
        if (conditions.HtmlOpen) return false;
        if (conditions.GameMenuOpen) return false;
        if (conditions.MenusOpen) return false;
        return true;
    }
}
