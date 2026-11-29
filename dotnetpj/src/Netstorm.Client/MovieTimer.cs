// SDK의 벽시계 대기를 게임 시각과 구분한다.
namespace Netstorm.Client;

/// <summary>같은 SDK+39c/+408/+40c/+410의 DWORD 물리다.</summary>
public sealed class MovieTimerState
{
    /// <summary>대기를 건너뛰는 fast 플래그다.</summary>
    public uint Fast;
    /// <summary>이미 준비된 현재 프레임이다. NextFrame은0을 쓴다.</summary>
    public uint Ready;
    /// <summary>10µs 단위의 현재 기한이며 ffffffff는 최초다.</summary>
    public uint Due = uint.MaxValue;
    /// <summary>10µs 단위의 원래 프레임 간격이다.</summary>
    public uint Interval;
}
/// <summary>대기가 선택된 경우만 읽는 실제 밀리초와 서비스다.</summary>
public sealed class MovieTimerHooks
{
    /// <summary>현재 timeGetTime 입력이다.</summary>
    public Func<uint>? Milliseconds { get; init; }
    /// <summary>대기 중 실행하는 실제 서비스 경계다.</summary>
    public Action? Yield { get; init; }
}
/// <summary>MovieTimer.cpp의 unsigned 비교·100배 감김·최초/늦은 기한을 보존한다.</summary>
public static class MovieTimer
{
    /// <summary>도달한 실제 장치만 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("영상 SDK 시계의 선택된 장치 미연결");
    /// <summary>대기이면true다. 준비/fast는 시각을 읽지 않고 간격0은 ready를 쓰지 않는다.</summary>
    public static bool Wait(MovieTimerState state, MovieTimerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (state.Fast != 0 || state.Ready != 0) return false;
        uint now = unchecked(Need(hooks.Milliseconds)() * 100);
        if (state.Due == uint.MaxValue) { state.Due = unchecked(now + state.Interval); Need(hooks.Yield)(); return true; }
        if (now < state.Due) { Need(hooks.Yield)(); return true; }
        uint next = unchecked(state.Due + state.Interval), late = unchecked(now - next); state.Due = next;
        if (late > state.Interval) state.Due = unchecked(now + state.Interval);
        if (state.Interval != 0) state.Ready = 1;
        return false;
    }
}
