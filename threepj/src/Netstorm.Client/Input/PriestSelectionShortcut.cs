// 원본 P/R 키의 사제 조회·첫 선택·반복 가운데 명령과 같은 장기 DWORD를 연결한다.
namespace Netstorm.Client.Input;

// 화면 좌표 재클릭 대신 실제 참여 조회와 입력 큐 경계를 정의한다.
public sealed class PriestSelectionShortcutHooks
{
    /// <summary>00540c70의 현재 로컬 소유자다.</summary>
    /// <remarks>사용법은 조회와 반복 View 예약 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? LocalOwner { get; init; }

    /// <summary>005429d4의 현재 사제 보기 명령이다.</summary>
    /// <remarks>사용법은 반복 선택의 View 예약 때 조회한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? ViewCommand { get; init; }

    /// <summary>00494f10의 실제 살아 있는 사제·운반체·제단 참여 조회다.</summary>
    /// <remarks>사용법은 현재 소유자로 후보를 조회할 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, uint>? Find { get; init; }

    /// <summary>004d5c90의 세 인자 선택이다.</summary>
    /// <remarks>사용법은 후보 확정 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint, uint>? Select { get; init; }

    /// <summary>00452fe0의 일반 명령 큐다.</summary>
    /// <remarks>사용법은 반복 선택의 View 예약 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint, uint>? Queue { get; init; }

    /// <summary>건설 준비 조각(생산 칸·메뉴에서 집은 건물·유닛)이 커서에 붙어 있는지 조회한다. 실제 커서 잠금 깊이 0과 미리보기 SID 비영이다.</summary>
    /// <remarks>사용법은 사제 선택 전에 조각 취소를 먼저 판단할 때 조회한다. 선택 사항이며 CancelPiece와 함께 있을 때만 쓴다. 10차 NB20에서 원문 결함(사제 선택 뒤 조각 잔류) 수정을 위해 추가됐고 2026-12-07 H-1f3a3c에서 이식했다.</remarks>
    public Func<bool>? PieceHeld { get; init; }

    /// <summary>붙어 있는 조각을 원문 취소 00446e70(우클릭과 같은 반환 경로)으로 돌려놓는다.</summary>
    /// <remarks>사용법은 조각이 붙어 있을 때 사제 선택 전에 호출한다. 선택 사항이며 PieceHeld와 함께 있을 때만 쓴다. 10차 NB20에서 추가됐고 2026-12-07 H-1f3a3c에서 이식했다.</remarks>
    public Action? CancelPiece { get; init; }
}

// 004d9884..004d98e1: 조회 전 selected 캡처→변경 시 count0→Select 후 현재 count 증가, 같고 비0이면 View 큐다.
public static class PriestSelectionShortcut
{
    /// <summary>도달한 명령 장치만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="callback">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("사제 선택 단축키의 실제 장치 미연결");

    /// <summary>P/R 키를 처리한다. 조회 전 선택 SID를 캡처하고, 후보가 다르면 반복 카운터를 0으로 두며, 같고 카운터가 비0이면 View 명령을 큐에 넣는다.</summary>
    /// <param name="selected">Client 수명의 현재 선택 SID이며 호출자가 보관한다.</param>
    /// <param name="repeated">Client 수명의 누적 카운터(005caf40)이며 호출자가 보관한다.</param>
    /// <param name="hooks">같은 현재 Session의 조회·선택 장치다.</param>
    /// <remarks>사용법은 P/R 키에서 호출한다. 조회가 현재 선택을 바꿔도 비교는 조회 전에 캡처한 SID를 쓴다. 조각 장치가 둘 다 있으면 원문 10.78 호출 순서 앞에 취소를 먼저 수행한다(NB20). 2026-12-07 H-1f3a3c에서 이식했고 cpppj/src/client/PriestSelectionShortcut.cpp와 같다.</remarks>
    public static void SelectPriestByKey(ref uint selected, ref uint repeated, PriestSelectionShortcutHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.PieceHeld is not null && hooks.CancelPiece is not null && hooks.PieceHeld()) hooks.CancelPiece();
        uint owner = Need(hooks.LocalOwner)();
        uint previous = selected;
        uint candidate = Need(hooks.Find)(owner);
        if (candidate != previous) repeated = 0;
        else if (repeated != 0)
        {
            uint currentOwner = Need(hooks.LocalOwner)();
            uint command = Need(hooks.ViewCommand)();
            Need(hooks.Queue)(command, currentOwner, currentOwner);
            return;
        }
        Need(hooks.Select)(candidate, 0, 1);
        repeated++;
    }
}
