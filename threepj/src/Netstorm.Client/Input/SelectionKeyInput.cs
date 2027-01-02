using Netstorm.Core.Original;

// 원본 일반 키 부모의 정지 관문과 Home/사제/다음 유닛 명령 경로를 실제 입력에 연결한다.
namespace Netstorm.Client.Input;

// 선택 몸체와 메뉴 큐의 서로 다른 실행 경계를 보존한다.
public sealed class SelectionKeyInputHooks
{
    /// <summary>004d96b6의 공통 정지 관문이며 실제 선택 몸체보다 먼저 읽는다.</summary>
    /// <remarks>사용법은 H/N/P/R/F4/F5/F6 처리 전에 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<bool>? Paused { get; init; }

    /// <summary>현재 005429ac·005429d4·00542974의 원문 Home/사제/지식 명령 ID를 조회한다.</summary>
    /// <remarks>사용법은 Home·F5·F6 예약 때 원문 주소로 조회한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, uint>? Command { get; init; }

    /// <summary>F5의 두 인자는 같은 현재 00540c70 DWORD다.</summary>
    /// <remarks>사용법은 F5 View 예약 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? LocalOwner { get; init; }

    /// <summary>View 명령의 같은 일반 FIFO 입력이다.</summary>
    /// <remarks>사용법은 Home·F5·F6 예약 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint, uint>? Queue { get; init; }

    /// <summary>N과 Ctrl+F5는 원문 Shift 비트 전체를 기존 004da880 몸체에 전달한다.</summary>
    /// <remarks>사용법은 다음 유닛 선택 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Next { get; init; }

    /// <summary>P/R는 기존 참여 조회·누적 카운터 몸체로 전달한다.</summary>
    /// <remarks>사용법은 사제 선택 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? Priest { get; init; }
}

// 확인한 H/N/P/R/F4/F5/F6만 처리하며 정지·금지 수정키도 소비한다. 뗌·다른 명령은 거짓이다.
public static class SelectionKeyInput
{
    /// <summary>도달한 실제 장치만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="callback">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("선택 키의 실제 장치 미연결");

    /// <summary>직접 Home 호출을 원문의 일반 View 큐로 바꾸고 N/P/R의 입력 부모 정지 관문을 복원한다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="hooks">같은 Client/World의 현재 상태 장치다.</param>
    /// <returns>소비했으면 참이고 뗌·다른 키·마우스면 거짓이다.</returns>
    /// <remarks>사용법은 공통 GUI·모달 뒤의 실제 입력 분배에서 호출한다. 원문은 Alt를 별도 거부 조건으로 쓰지 않는다. 2026-12-07 H-1f3a3c에서 추가됐고 cpppj/src/client/SelectionKeyInput.cpp와 같다.</remarks>
    public static bool DispatchSelectionKeyInput(InputEvent input, SelectionKeyInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint key = input.Code & 0x03ffffffu;
        bool home = key == (uint)'H' || key == (uint)'h';
        bool next = key == (uint)'N' || key == (uint)'n';
        bool priest = key == (uint)'P' || key == (uint)'p' || key == (uint)'R' || key == (uint)'r';
        // 문자 하위 16비트만 비교해 일반 명령이나 마우스를 키로 오인하지 않는다.
        if ((input.Code & InputCode.Release) != 0 || (!home && !next && !priest && key != 0x730000u && key != 0x740000u && key != 0x750000u)) return false;
        if (Need(hooks.Paused)()) return true;
        if (key == 0x750000u)
        {
            // 원문 4d9a00의 F6는 공통 정지 뒤 수정키를 검사하고 일반 ShowTechnology 명령만 예약한다.
            if ((input.Code & (InputCode.Shift | InputCode.Control)) != 0) return true;
            uint command = Need(hooks.Command)(0x00542974u);
            Need(hooks.Queue)(command, 0, 0);
        }
        else if (next || (key == 0x740000u && (input.Code & InputCode.Control) != 0)) Need(hooks.Next)(input.Code & InputCode.Shift);
        else if (priest) Need(hooks.Priest)();
        else if (home || key == 0x730000u)
        {
            if (key == 0x730000u && (input.Code & (InputCode.Shift | InputCode.Control)) != 0) return true;
            uint command = Need(hooks.Command)(0x005429acu);
            Need(hooks.Queue)(command, 0, 0);
        }
        else
        {
            uint owner = Need(hooks.LocalOwner)();
            uint command = Need(hooks.Command)(0x005429d4u);
            Need(hooks.Queue)(command, owner, owner);
        }
        return true;
    }
}
