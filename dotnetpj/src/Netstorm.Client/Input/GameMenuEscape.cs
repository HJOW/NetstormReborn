namespace Netstorm.Client.Input; // 월드의 원본 ESC 글자 사건과 메뉴 토글 순서다.

/// <summary>게임 ESC가 현재 월드에서 선택하는 실제 조회·효과다.</summary>
public sealed class GameMenuEscapeHooks
{
    /// <summary>브리핑 또는 로딩 중이라 ESC를 소비만 하는지 조회한다.</summary>
    public Func<bool>? Blocked { get; set; }
    /// <summary>현재 실제 미션 또는 준비된 메타 월드가 있는지 조회한다.</summary>
    public Func<bool>? WorldAvailable { get; set; }
    /// <summary>현재 별도 상위 팝업이 비어 있는지 조회한다.</summary>
    public Func<bool>? PopupEmpty { get; set; }
    /// <summary>모달 창이 떠 있을 때 ESC를 처리한다. 처리했으면 참이고, 없으면 ESC를 뒤의 분배에 남긴다.</summary>
    /// <remarks>근거: cpppj UberGump.cpp의 `ClientPhase::Dialog`→`Tell Blank`와 옵션 창 위의 `ToggleGameMenu`다. 2026-12-25 DN 2.466에서 추가했다.</remarks>
    public Func<bool>? CloseDialog { get; set; }
    /// <summary>정지 중에도 현재 선택을 정리한다.</summary>
    public Action? ResetSelection { get; set; }
    /// <summary>현재 커서의 실제 잠금 깊이다.</summary>
    public Func<uint>? CursorLockDepth { get; set; }
    /// <summary>잡은 커서를 원본 상태 정리로 취소한다.</summary>
    public Action? CancelCursor { get; set; }
    /// <summary>같은 현재 sticky 팝업을 닫는다.</summary>
    public Action? ClosePopups { get; set; }
    /// <summary>같은 serial의 게임 메뉴를 열거나 닫는다.</summary>
    public Action? ToggleMenu { get; set; }
}

/// <summary>cpppj UberGump.cpp의 미션·메타 월드 ESC 분기다.</summary>
public static class GameMenuEscape
{
    /// <summary>선택된 효과만 요구하며 누락을 성공으로 대신하지 않는다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("게임 ESC의 실제 장치 미연결");

    /// <summary>ESC 글자 누름에만 브리핑·월드·선택·커서·메뉴를 원본 순서로 처리한다.</summary>
    /// <param name="input">같은 실제 입력 사건이다.</param>
    /// <param name="hooks">현재 월드와 UI를 빌리는 장치다.</param>
    /// <returns>이 분기에서 사건을 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, GameMenuEscapeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (!GameMenuCommands.IsEscapeKeyPress(input)) return false;
        if (Need(hooks.Blocked)()) return true;
        if (!Need(hooks.WorldAvailable)()) return false;
        if (!Need(hooks.PopupEmpty)()) return hooks.CloseDialog?.Invoke() == true;
        Need(hooks.ResetSelection)();
        if (Need(hooks.CursorLockDepth)() == 0) { Need(hooks.CancelCursor)(); Need(hooks.ClosePopups)(); }
        else Need(hooks.ToggleMenu)();
        return true;
    }
}
