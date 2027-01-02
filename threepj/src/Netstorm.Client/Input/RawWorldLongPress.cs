// 월드 지도 길게 누르기 사실 조회를 담는다.
using Netstorm.Client.Display;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 RawWorldLongPress 형식이 있다.
namespace Netstorm.Client.Input;

// cpppj UberGump::LongPressAt의 월드 갈래(미션 MapView·입력 모드·Pick)만 읽는다.
public static class RawWorldLongPress
{
    /// <summary>월드 지도 안의 길게 누르기 사실을 만든다. 선택·메뉴·통신은 실행하지 않는다.</summary>
    /// <param name="evt">누름 좌표와 수정 키를 담은 입력 사건이다.</param>
    /// <param name="view">현재 월드 지도 영역이다.</param>
    /// <param name="inputMode">현재 월드 입력 모드다. 0이 아니면 선택 해제/취소 대상이다.</param>
    /// <param name="paused">현재 정지 여부다.</param>
    /// <param name="modal">월드 입력을 막는 모달이 열려 있으면 참이다.</param>
    /// <param name="pieceHeld">조각을 든 상태면 참이다. 이때 오른쪽은 회전이므로 Pick하지 않는다.</param>
    /// <param name="special">현재 로컬 특수 선택 값이다. Ctrl 강제 Pick 판정에 사용한다.</param>
    /// <param name="editor">현재 편집 모드다. Ctrl 강제 Pick 판정에 사용한다.</param>
    /// <param name="pick">Ctrl 강제를 반영한 실제 객체 선택이다. 유효 SID 또는 0을 돌려준다.</param>
    /// <returns>판정에 필요한 사실만 채운다.</returns>
    /// <remarks>사용법은 길게 누르기 판정 때 실제 Pick 관문만 읽는다. 근거: cpppj src/client/UberGump.cpp 2001~2003행이다. 2026-12-14 R6-G5c3a에서 추가했다.</remarks>
    public static LongPressFacts QueryWorldLongPressFacts(InputEvent evt, ScreenRect view, uint inputMode, bool paused, bool modal, bool pieceHeld, uint special, uint editor, Func<InputEvent, uint, uint> pick)
    {
        ArgumentNullException.ThrowIfNull(pick);
        var facts = new LongPressFacts();
        if (!(view.Left <= evt.X && evt.X < view.Right && view.Top <= evt.Y && evt.Y < view.Bottom))
        {
            return facts;
        }

        facts.Surface = LongPressSurface.World;
        facts.InputMode = inputMode;
        facts.PieceHeld = pieceHeld;
        facts.Paused = paused;
        facts.Modal = modal;
        if (paused || modal)
        {
            return facts;
        }

        if (inputMode != 0 || pieceHeld)
        {
            return facts;
        }

        bool control = (evt.Code & InputCode.Control) != 0;
        uint force = control && (special != 0 || editor != 0) ? 1u : 0u;
        facts.PickedObject = pick(evt, force) != 0;
        return facts;
    }
}
