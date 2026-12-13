namespace Netstorm.Client.Input; // 현재 게임 메뉴의 원본 정지 명령 효과를 분리한다.

/// <summary>정지 명령이 호출 시점에 조회하는 전역과 실제 효과다.</summary>
public sealed class GameMenuPauseHooks
{
    /// <summary>현재 미션 모드를 읽는다.</summary>
    public Func<uint>? Mission { get; set; }
    /// <summary>현재 편집 모드를 읽는다.</summary>
    public Func<uint>? Editor { get; set; }
    /// <summary>현재 실제 시계의 정지 여부를 읽는다.</summary>
    public Func<bool>? Paused { get; set; }
    /// <summary>정지 또는 재개 상태를 현재 메시지 게시판에 표시한다.</summary>
    public Action<bool>? Status { get; set; }
    /// <summary>현재 커서 상태를 원본 방식으로 취소한다.</summary>
    public Action? CancelCursor { get; set; }
    /// <summary>현재 게임 시계에 정지 깊이를 추가한다.</summary>
    public Action? PauseClock { get; set; }
    /// <summary>현재 게임 시계의 정지 깊이를 반납한다.</summary>
    public Action? ResumeClock { get; set; }
    /// <summary>현재 음향에 음소거 깊이를 추가한다.</summary>
    public Action? MuteSound { get; set; }
    /// <summary>현재 음향의 음소거 깊이를 반납한다.</summary>
    public Action? ResumeSound { get; set; }
}

/// <summary>cpppj GameMenuActions의 Pause 분기를 실제 장치 효과 순서대로 실행한다.</summary>
public static class GameMenuPause
{
    /// <summary>선택한 효과의 실제 장치가 없으면 명시적으로 실패한다.</summary>
    private static T Need<T>(T? action) where T : Delegate => action ?? throw new InvalidOperationException("게임 정지의 실제 장치 미연결");

    /// <summary>정지 명령과 뗌·모드 관문을 처리하고 선택한 효과를 실행한다.</summary>
    /// <param name="input">일반 Gump가 소비하지 않은 실제 입력이다.</param>
    /// <param name="hooks">같은 현재 세션과 시계·음향을 빌리는 장치다.</param>
    /// <returns>정지 명령을 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, GameMenuPauseHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if ((input.Code & 0x03ffffffu) != 0x020000cfu) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        if (Need(hooks.Mission)() == 0 && Need(hooks.Editor)() == 0) return true;
        bool paused = Need(hooks.Paused)(); Need(hooks.Status)(!paused);
        if (paused) { Need(hooks.ResumeClock)(); Need(hooks.ResumeSound)(); }
        else { Need(hooks.CancelCursor)(); Need(hooks.PauseClock)(); Need(hooks.MuteSound)(); }
        return true;
    }
}
