// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 ScreenModeTransitionHooks, ScreenModeTransition 형식이 있다.
namespace Netstorm.Client.Display;

/// <summary>화면 모드 전환이 쓰는 실제 장치다.</summary>
public sealed class ScreenModeTransitionHooks
{
    /// <summary>현재 화면 모드 비트를 읽는다.</summary>
    public required Func<uint> Current { get; init; }

    /// <summary>모드를 바꾼다. 지원하지 않으면 예외를 낸다.</summary>
    public required Action<uint> Change { get; init; }

    /// <summary>실패를 기록한다.</summary>
    public required Action<string> Diagnostic { get; init; }

    /// <summary>다음 실행의 전체화면 여부를 저장한다.</summary>
    public required Action<int> Remember { get; init; }

    /// <summary>메타맵을 다시 그리게 한다.</summary>
    public required Action Refresh { get; init; }
}

/// <summary>모드 전환, 실패 복구, 다음 실행 모드 저장을 한 순서로 묶는다.</summary>
/// <remarks>근거: cpppj ScreenModeTransition.cpp의 TransitionScreenMode다. 2026-12-25 DN 2.471에서 Alt+Enter 전환이 저장되지 않던 것을 고치며 추가했다.</remarks>
public static class ScreenModeTransition
{
    /// <summary>실패했을 때 남기는 원문 기록이다.</summary>
    public const string FailureText = "screen mode change failed.\n";

    /// <summary>모드를 바꾸고, 실패하면 이전 모드로 돌린 뒤 실제 결과를 저장한다.</summary>
    /// <param name="requested">바라는 모드 비트다. 전체화면이 아니면 전체화면 전용 비트를 지운다.</param>
    /// <param name="hooks">실제 장치다.</param>
    /// <remarks>사용법: Alt+Enter·F11·F12·화면 설정 메뉴가 모두 이 함수를 거친다. 복구까지 실패하면 그 예외를 그대로 낸다.</remarks>
    public static void Run(uint requested, ScreenModeTransitionHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint previous = hooks.Current();
        if ((requested & 1u) == 0) requested = (requested & 0xffffffabu) | 2u;
        if (requested != hooks.Current())
        {
            try { hooks.Change(requested); }
            catch (InvalidOperationException)
            {
                hooks.Diagnostic(FailureText);
                hooks.Change(previous);
            }
        }

        hooks.Remember((int)(hooks.Current() & 1u));
        hooks.Refresh();
    }
}
