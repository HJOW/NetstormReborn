using Netstorm.Client.Display;

// 실제 Screen/음향/정지와 같은 영상 배열의 수명을 원문 순서로 유지한다.
namespace Netstorm.Client;

/// <summary>같은 MovieGump가 소유하는 재생 상태와 시작 전 BGR0 팔레트다.</summary>
public sealed class MovieLifecycleState
{
    /// <summary>현재 옵션/내부 사각형/새 팔레트의 실제 상태다.</summary>
    public readonly MoviePlaybackState Playback = new();
    /// <summary>시작 전 실제1024BYTE이며 종료 장치가0/255번을 수정할 수 있다.</summary>
    public readonly ScreenColor[] SavedPalette = new ScreenColor[256];
}
/// <summary>원문 begin/end/draw에서 선택된 실제 화면·음향·정지 장치다.</summary>
public sealed class MovieLifecycleHooks
{
    /// <summary>현재 실제 스트림의 열림이다.</summary>
    public Func<bool>? IsOpen { get; init; }
    /// <summary>현재 원시 픽셀 버퍼의 존재다.</summary>
    public Func<bool>? HasBuffer { get; init; }
    /// <summary>현재 소리 옵션이다.</summary>
    public Func<bool>? SoundEnabled { get; init; }
    /// <summary>원문 assert 줄 번호를 기록하고 복귀할 수 있다.</summary>
    public Action<uint>? Assertion { get; init; }
    /// <summary>현재 화면의256색 BGR0를 같은 배열에 작성한다.</summary>
    public Action<ScreenColor[]>? CapturePalette { get; init; }
    /// <summary>현재 Client 소리 장치 종료다.</summary>
    public Action? ShutdownSound { get; init; }
    /// <summary>현재 Client 음소거 깊이 취득이다.</summary>
    public Action? MuteSound { get; init; }
    /// <summary>실제 영상 버퍼 연결이다.</summary>
    public Action? BindBuffer { get; init; }
    /// <summary>현재 Client 음소거 깊이 반납이다.</summary>
    public Action? UnmuteSound { get; init; }
    /// <summary>현재 커서 표시 복원이다.</summary>
    public Action? RefreshCursor { get; init; }
    /// <summary>현재 영상 폭/높이의 원래 unsigned DWORD 비트다.</summary>
    public Func<ScreenPoint>? VideoSize { get; init; }
    /// <summary>현재 Gump 배율이 적용된 창 치수다.</summary>
    public Func<(float Width, float Height)>? WindowSize { get; init; }
    /// <summary>현재 Gump idle 등록/반납이다.</summary>
    public Action<bool>? Idle { get; init; }
    /// <summary>현재 갱신 정지 깊이다.</summary>
    public Action<bool>? PauseUpdates { get; init; }
    /// <summary>현재 게임 시계 정지 깊이다.</summary>
    public Action<bool>? PauseGame { get; init; }
    /// <summary>현재 커서 보임이다.</summary>
    public Action<bool>? ShowCursor { get; init; }
    /// <summary>실제 가상 재그리기 요청이다.</summary>
    public Action<bool>? Redraw { get; init; }
    /// <summary>현재 Gump 경계다.</summary>
    public Func<ScreenRect>? Bounds { get; init; }
    /// <summary>현재 화면의 exclusive clip이다.</summary>
    public Func<ScreenRect>? Clip { get; init; }
    /// <summary>종료의 잠금 Clear다.</summary>
    public Action<ScreenRect, uint>? Clear { get; init; }
    /// <summary>Draw 중 clip의 여백 Fill이다.</summary>
    public Action<ScreenRect, uint>? Fill { get; init; }
    /// <summary>현재 실제 배열을 복사 없이 화면 팔레트에 적용한다.</summary>
    public Action<ScreenColor[]>? ApplyPalette { get; init; }
    /// <summary>소리 옵션이 비영일 때 음질3으로 다시 연다.</summary>
    public Action<uint>? RestoreSound { get; init; }
    /// <summary>현재 검정색 번호다.</summary>
    public Func<uint>? Black { get; init; }
    /// <summary>현재 버퍼의 원래 폭/높이를 재표본화 없이 복사한다.</summary>
    public Action<ScreenPoint, ScreenPoint>? Blit { get; init; }
}
/// <summary>MovieLifecycle.cpp의 시작·종료·원시 영상 표시와 현재값 재조회를 보존한다.</summary>
public static class MovieLifecycle
{
    /// <summary>도달한 실제 장치만 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("MovieGump 시작/종료/표시의 실제 장치 미연결");
    /// <summary>CRT signed64 절삭 뒤 하위DWORD다. 비정상 범위는0이다.</summary>
    private static int Ftol(double value) => !double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0 ? 0 : unchecked((int)(long)value);
    /// <summary>Draw의 음수 차이도 unsigned 논리 우측 이동하는 원문 중앙 위치다.</summary>
    private static int Center(int first, int last, int size) => unchecked(first + (int)((unchecked((uint)last - (uint)size - (uint)first)) >> 1));
    /// <summary>팔레트·음향·버퍼·현재 치수·idle·두 정지 깊이를 원문 순서로 취득한다.</summary>
    public static void Begin(MovieLifecycleState state, MovieLifecycleHooks hooks)
    {
        if (!Need(hooks.IsOpen)()) Need(hooks.Assertion)(0xe6);
        Need(hooks.CapturePalette)(state.SavedPalette); Need(hooks.ShutdownSound)(); Need(hooks.MuteSound)();
        if (!Need(hooks.HasBuffer)()) Need(hooks.Assertion)(0x102);
        Need(hooks.BindBuffer)(); ScreenPoint size = Need(hooks.VideoSize)(); state.Playback.Image = new(0, 0, size.X, size.Y);
        size = Need(hooks.VideoSize)(); var window = Need(hooks.WindowSize)();
        int y = Ftol(((double)window.Height - unchecked((uint)size.Y)) * .5), x = Ftol(((double)window.Width - unchecked((uint)size.X)) * .5);
        var rect = state.Playback.Image; state.Playback.Image = new(unchecked(rect.Left + x), unchecked(rect.Top + y), unchecked(rect.Right + x), unchecked(rect.Bottom + y));
        Need(hooks.Idle)(true); if (state.Playback.Freeze != 0) { Need(hooks.PauseUpdates)(true); Need(hooks.PauseGame)(true); } Need(hooks.ShowCursor)(false);
    }
    /// <summary>화면·팔레트·음향·idle·두 정지·커서를 현재값으로 반납하며 앞선 효과를 되돌리지 않는다.</summary>
    public static void End(MovieLifecycleState state, MovieLifecycleHooks hooks)
    {
        ScreenRect bounds = Need(hooks.Bounds)(); Need(hooks.Clear)(bounds, 0); Need(hooks.ApplyPalette)(state.SavedPalette);
        if (Need(hooks.SoundEnabled)()) Need(hooks.RestoreSound)(3);
        Need(hooks.UnmuteSound)(); Need(hooks.Idle)(false); Need(hooks.Redraw)(false);
        if (state.Playback.Freeze != 0) { Need(hooks.PauseUpdates)(false); Need(hooks.PauseGame)(false); } Need(hooks.RefreshCursor)();
    }
    /// <summary>현재 clip 여백을 채우고 대기 팔레트 적용 뒤 원시 영상을 중앙에 복사한다.</summary>
    public static void Draw(MovieLifecycleState state, MovieLifecycleHooks hooks)
    {
        if (!Need(hooks.IsOpen)()) Need(hooks.Assertion)(0x205);
        ScreenRect bounds = Need(hooks.Bounds)(), source = state.Playback.Image;
        var image = new ScreenRect(unchecked(source.Left + bounds.Left), unchecked(source.Top + bounds.Top), unchecked(source.Right + bounds.Left), unchecked(source.Bottom + bounds.Top));
        ScreenRect clip = Need(hooks.Clip)(); var combined = new ScreenRect(Math.Min(clip.Left, image.Left), Math.Min(clip.Top, image.Top), Math.Max(clip.Right, image.Right), Math.Max(clip.Bottom, image.Bottom));
        if (combined != image) Need(hooks.Fill)(clip, Need(hooks.Black)());
        if (state.Playback.PalettePending != 0) { Need(hooks.ApplyPalette)(state.Playback.Palette); state.Playback.PalettePending = 0; }
        if (Need(hooks.HasBuffer)()) { ScreenPoint size = Need(hooks.VideoSize)(); Need(hooks.Blit)(new(Center(bounds.Left, bounds.Right, size.X), Center(bounds.Top, bounds.Bottom, size.Y)), size); }
    }
}
