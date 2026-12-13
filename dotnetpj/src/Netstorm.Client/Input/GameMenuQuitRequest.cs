namespace Netstorm.Client.Input; // 종료 요청의 원본 모드 관문과 확인창 선택이다.

/// <summary>종료 요청이 현재 시점에 읽는 모드와 실제 확인·명령 장치다.</summary>
public sealed class GameMenuQuitRequestHooks
{
    /// <summary>현재 편집 모드를 읽는다.</summary>
    public Func<uint>? Editor { get; set; }
    /// <summary>현재 포트 모드를 읽는다.</summary>
    public Func<uint>? Fort { get; set; }
    /// <summary>현재 메타맵 모드를 읽는다.</summary>
    public Func<uint>? Challenge { get; set; }
    /// <summary>선택된 실제 확인 Tell을 표시한다.</summary>
    public Action<string>? Tell { get; set; }
    /// <summary>확인 없이 나갈 수 있는 모드의 실제 종료 명령을 예약한다.</summary>
    public Action<uint, int, int>? Queue { get; set; }
}

/// <summary>cpppj GameMenuActions의 RequestQuitApp 분기다.</summary>
public static class GameMenuQuitRequest
{
    /// <summary>선택된 효과만 요구하고 미연결을 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("종료 요청의 실제 장치 미연결");

    /// <summary>종료 요청 누름은 현재 모드별 확인이나 실제 종료 명령을 고른다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <param name="hooks">같은 현재 모드·확인창·입력 큐다.</param>
    /// <returns>종료 요청을 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, GameMenuQuitRequestHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if ((input.Code & 0x03ffffffu) != 0x02000094u) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        if (Need(hooks.Editor)() != 0) Need(hooks.Tell)("QuitEditMode");
        else if (Need(hooks.Fort)() == 0 && Need(hooks.Challenge)() == 0) Need(hooks.Tell)("QuitAbandon");
        else Need(hooks.Queue)(0x02000001u, 0, 99);
        return true;
    }
}
