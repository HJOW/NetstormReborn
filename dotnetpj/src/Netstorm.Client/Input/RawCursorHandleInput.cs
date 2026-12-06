// 활성 커서의 좌클릭/좌우키/우클릭/ESC 분기를 같은 실제 내려놓기·회전·취소 몸체에 연결한다.
namespace Netstorm.Client.Input;

// 원문 RawCampaignCursor::HandleInput의 실제 몸체 없는 분기만 수행한다.
public static class RawCursorHandleInput
{
    /// <summary>원문 왼쪽 화살표 키 코드다.</summary>
    /// <remarks>사용법은 회전 분기 때 비교한다. 가상 키 0x25를 16비트 왼쪽으로 민 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint LeftArrowCommand = 0x250000u;

    /// <summary>원문 오른쪽 화살표 키 코드다.</summary>
    /// <remarks>사용법은 회전 분기 때 비교한다. 가상 키 0x27을 16비트 왼쪽으로 민 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint RightArrowCommand = 0x270000u;

    /// <summary>원문 ESC 키 문자 코드다.</summary>
    /// <remarks>사용법은 취소 분기 때 비교한다. 아래 16비트의 글자 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint EscapeCharacter = 0x1bu;

    /// <summary>원문 4d9bbb..4d9c2e의 활성 커서 분기다.</summary>
    /// <param name="evt">이번 입력 사건이다.</param>
    /// <param name="lockDepth">조각을 든 깊이이며 0이 아니면 아무것도 소비하지 않는다.</param>
    /// <param name="rotateMode">현재 회전 모드이며 0이 아니면 우클릭이 반대 방향으로 돈다.</param>
    /// <param name="drop">실제 내려놓기 본체다.</param>
    /// <param name="rotate">실제 회전 본체다.</param>
    /// <param name="cancel">실제 취소 본체다.</param>
    /// <param name="closePopups">팝업 닫기 효과다.</param>
    /// <returns>소비하면 참이다.</returns>
    /// <remarks>사용법은 공통 release 필터 뒤 호출한다. 잠금·뗌이면 거짓을 돌리고 좌클릭 내려놓기·우클릭/좌우키 회전·ESC 취소+팝업 닫기를 원문 순서로 수행한다. 큐 outside를 별도로 거부하지 않는다. cpppj client/RawCampaignCursor.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchCursorHandleInput(InputEvent evt, uint lockDepth, uint rotateMode, Action drop, Action<int> rotate, Action cancel, Action closePopups)
    {
        ArgumentNullException.ThrowIfNull(drop);
        ArgumentNullException.ThrowIfNull(rotate);
        ArgumentNullException.ThrowIfNull(cancel);
        ArgumentNullException.ThrowIfNull(closePopups);
        if (lockDepth != 0 || (evt.Code & InputCode.Release) != 0)
        {
            return false;
        }

        switch (evt.Code & 0x03ffffffu)
        {
            case InputCode.LeftButton:
                drop();
                return true;
            case InputCode.RightButton:
                rotate(rotateMode != 0 ? -2 : 2);
                return true;
            case LeftArrowCommand:
                rotate(-2);
                return true;
            case RightArrowCommand:
                rotate(2);
                return true;
            case EscapeCharacter:
                cancel();
                closePopups();
                return true;
            default:
                return false;
        }
    }
}
