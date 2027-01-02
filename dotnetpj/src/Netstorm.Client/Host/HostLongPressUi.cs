// 왼쪽 누름 좌표의 UI 대상 조회다(11.01 추가, 터치·펜 환경용).
// 최상위 적중을 자식 우선으로 검사하며 비활성 버튼·끌기/입력 UI는 원래 동작을 우선한다.
// 근거: cpppj RawButtonControls::LongPressAt·UiFacts 판정(CP1452·CP1454, 계약 2.6~2.7절).
// 대상 조회는 입력 부작용을 실행하지 않는다.
// 2026-12-07 DN-LPRC-2c용으로 추가했다.
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 LongPressUiHit, HostLongPressUiQuery, HostLongPressUiHit 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>왼쪽 누름 좌표 아래 UI 적중의 조회 결과다. 토큰과 생성 일련번호로 보류 중 대상 교체를 구별한다.</summary>
/// <param name="Present">UI 적중이 있으면 참이다.</param>
/// <param name="RightEffect">오른쪽 누름이 실제로 동작하면 참이다.</param>
/// <param name="Excluded">누르는 동안 의미가 있어 원래 동작을 우선하면 참이다.</param>
/// <param name="Token">적중한 노드 토큰.</param>
/// <param name="Serial">적중한 노드 생성 일련번호.</param>
public readonly record struct LongPressUiHit(bool Present, bool RightEffect, bool Excluded, uint Token, uint Serial);

/// <summary>
/// 왼쪽 누름 좌표의 UI 사실을 채우는 조회 장치다.
/// 캡처·조각·모달 관문과 적중 분류를 묶으며 실제 트리 조회는 호출자가 갈고리로 넣는다.
/// </summary>
public sealed class HostLongPressUiQuery
{
    /// <summary>점 아래 최상위 UI 적중을 돌려준다. 없으면 비어 있다.</summary>
    public Func<int, int, LongPressUiHit>? Hit { get; set; }

    /// <summary>다른 Gump가 이미 포인터를 캡처 중인가(진행 중인 끌기).</summary>
    public Func<bool>? IsCaptured { get; set; }

    /// <summary>조각(다리 등)을 든 상태인가(커서 드롭 미리보기 활성). 이때 오른쪽은 회전이다.</summary>
    public Func<bool>? HoldsPiece { get; set; }

    /// <summary>좌표의 UI 사실을 만든다. 설정·물리 표식은 펌프가 덧쓴다.</summary>
    /// <param name="x">누름 X 좌표.</param>
    /// <param name="y">누름 Y 좌표.</param>
    /// <returns>보류 판정에 바로 쓰는 사실이다.</returns>
    public LongPressFacts Query(int x, int y)
    {
        var facts = new LongPressFacts { Surface = LongPressSurface.None };
        // 다른 Gump가 이미 포인터를 캡처 중이면 변환하지 않는다.
        if (IsCaptured?.Invoke() == true) { facts.Captured = true; return facts; }
        // 조각을 든 상태의 오른쪽 클릭은 회전이므로 변환하지 않는다(D11).
        if (HoldsPiece?.Invoke() == true) { facts.PieceHeld = true; return facts; }
        LongPressUiHit hit = Hit?.Invoke(x, y) ?? default;
        if (!hit.Present) return facts;
        facts.Surface = LongPressSurface.Ui;
        facts.UiRightEffect = hit.RightEffect;
        facts.UiExcluded = hit.Excluded;
        return facts;
    }
}

/// <summary>실제 공통 트리에서 왼쪽 누름 좌표의 UI 적중을 조회한다.</summary>
public static class HostLongPressUiHit
{
    /// <summary>점 아래 최상위 노드를 자식 우선으로 분류한다. 입력 부작용을 일으키지 않는다.</summary>
    /// <param name="tree">조회할 실제 공통 트리.</param>
    /// <param name="point">논리 화면 점.</param>
    /// <param name="hasRightTag">다중 줄 위젯의 오른쪽 태그 적중 판정. 스크롤 본문이 없으면 null이다.</param>
    /// <returns>도움말·오른쪽 동작 대상이면 효과, 끌기/입력 UI면 제외다.</returns>
    public static LongPressUiHit Hit(GumpButtonTree tree, ScreenPoint point, Func<uint, ScreenPoint, bool>? hasRightTag)
    {
        // 최상위 적중을 자식 우선으로 검사한다. 모달 안의 UI는 모달 안에서만 인정한다.
        uint token = tree.Events.Pick(point, 0);
        if (token == 0) return default;
        uint dialog = tree.LifeState.CurrentDialog;
        if (dialog != 0 && !IsUnder(tree, token, dialog)) return default;
        if (tree.Node(token) is not { } node) return default;
        uint serial = node.Serial;
        // 누르는 동안 의미가 있는 문자 입력은 원래 동작을 우선한다.
        if (node is TextEntryGumpNode) return new LongPressUiHit(true, false, true, token, serial);
        // 슬라이더·화살표·손잡이 끌기는 누르는 동안 의미가 있어 원래 동작을 우선한다.
        if (node is ScrollGumpNode || node is ScrollGumpThumbNode) return new LongPressUiHit(true, false, true, token, serial);
        // 오른쪽 태그 조각 적중은 오른쪽 동작 대상이다.
        if (node is ScrollingTextGumpNode && hasRightTag?.Invoke(token, point) == true)
            return new LongPressUiHit(true, true, false, token, serial);
        // 비활성 버튼은 도움말이 있어도 대상이 아니다. UI 위이므로 뒤의 월드도 보지 않는다.
        if (node is ButtonGumpNode button && ButtonGump.IsDisabled(button)) return new LongPressUiHit(true, false, false, token, serial);
        // 도움말 문자열이 있으면 오른쪽 누름이 도움말 메뉴를 연다.
        if (node.AlternateTextPointer != 0) return new LongPressUiHit(true, true, false, token, serial);
        // 도움말 없는 버튼은 오른쪽 사건을 받는 쪽이 없으므로 보류하지 않고 바로 누른다. 보류하면 뗄 때 누름과 뗌이 한 프레임에 처리돼 눌린 그림이 보이지 않는다.
        // 근거: cpppj RawButtonControls::LongPressAt. 2027-01-02 DN 2.528에서 사용자 제보로 고쳤다.
        if (node is ButtonGumpNode) return new LongPressUiHit(true, false, false, token, serial);
        return default;
    }

    // 토큰이 대화 상자 아래에 있는가. 손상 순환은 같은 적중에서 멈춘다.
    private static bool IsUnder(GumpButtonTree tree, uint token, uint dialog)
    {
        // 현재 부모 링크를 따라가며 손상 순환만 거부한다.
        var seen = new HashSet<uint>();
        // 부모 링크를 따라 올라가며 토큰이 대화창 아래에 있는지 확인한다.
        for (uint current = token; current != 0; current = tree.Node(current)?.Parent ?? 0)
        {
            if (!seen.Add(current)) break;
            if (current == dialog) return true;
        }
        return false;
    }
}
