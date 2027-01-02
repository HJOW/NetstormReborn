using Netstorm.Client.Display;

// 영상도 현재 실제 화면·음향·시계/갱신 정지와 같은 Gump 수명을 빌린다.
namespace Netstorm.Client.Host;

/// <summary>UberEditor.inc::MovieDevices의 장기 실제 Game 장치 접합이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 트리에서 반복 재생하는 영상 singleton 소유자다.</summary>
    private HostMovieControls? _nativeMovies;
    /// <summary>조회만으로 영상/장치를 생성하거나 진행하지 않는다.</summary>
    public HostMovieControls? NativeMovies => _nativeMovies;
    /// <summary>실제 Client 화면/음향이 준비된 뒤 첫 호출에서만 영상 공통 장치를 구성한다.</summary>
    private HostMovieControls EnsureNativeMovies()
    {
        if (_nativeMovies is not null) return _nativeMovies;
        var menu = _mainMenu ?? throw new InvalidOperationException("영상의 실제 Gump 트리 없음"); var screen = _driver.Screen;
        _nativeMovies = new(menu.Tree, new()
        {
            Now = _surfaceGlobals.WallSeconds, Milliseconds = () => _clock.Milliseconds, Audio = true, Mute = _options.MuteAudio,
            Changed = () => _menuDirty = true, Invalidate = (rect, flags) => NativeRenderer.Invalidate(rect, flags),
            ClearAndPresent = () => { screen.Clear(new(0, 0, screen.Width, screen.Height), 0); screen.Update(new(0, 0, screen.Width, screen.Height)); },
            Devices = new()
            {
                CapturePalette = palette => screen.Palette.CopyTo(palette), ApplyPalette = palette => screen.SetPalette(0, 256, palette, true),
                ShutdownSound = () => NativeStateAudio.CloseDevice(), MuteSound = () => NativeStateAudio.PushMute(), UnmuteSound = () => NativeStateAudio.PopMute(), SoundEnabled = () => NativeStateAudio.SoundEnabled,
                RestoreSound = quality => { var options = NativeStateAudio.ReadOptions() with { Quality = checked((int)quality) }; _ = NativeStateAudio.Initialize(OperatingSystem.IsWindows() ? WindowsSdlWindow.NativeHandle(Window.Handle) : Window.Handle, options); },
                PauseUpdates = _localState.PauseMovieUpdates, PauseGame = paused => { if (paused) PushNativeGamePause(); else PopNativeGamePause(); },
                ShowCursor = SetNativeCursorVisible, RefreshCursor = () => { if (_cursor is { } cursor) cursor.Set(cursor.Kind); SetNativeCursorVisible(true); },
                Clear = (rect, color) => screen.Clear(rect, unchecked((byte)color)), Black = () => screen.Colors().Basic[0],
                Redraw = _ => { _menuDirty = true; NativeRenderer.InvalidateAll(); }, Assertion = line => ErrorLog.Note("MovieGump 원문 진단 줄: " + line),
            },
        });
        return _nativeMovies;
    }
    /// <summary>현재 게임 디렉터리 기준 실제 파일을 열며 원문의 열기 실패를 그대로false로 반환한다.</summary>
    /// <param name="path">실제로 재생할 영상 경로다.</param>
    /// <param name="subtitles">이번 재생에만 붙일 번역 자막이다. 없으면 null이다.</param>
    public bool OpenNativeMovie(string path, IntroSubtitles? subtitles = null)
    {
        var startup = _startup ?? throw new InvalidOperationException("영상 실제 파일 디렉터리 없음");
        string actual = Path.IsPathRooted(path) ? path : Path.Combine(startup.Files.BaseDirectory, path); return EnsureNativeMovies().Open(actual, subtitles);
    }
    /// <summary>영어 영상으로 바뀐 네 언어의 자막을 읽는다. 읽지 못하면 기록하고 자막 없이 재생한다.</summary>
    /// <param name="requested">설정의 introMovie 경로다.</param>
    /// <param name="selected">실제로 재생할 경로다.</param>
    /// <returns>자막이 필요 없거나 읽지 못했으면 null이다.</returns>
    /// <remarks>영상을 열 때마다 새로 읽어 언어를 바꾼 뒤의 재생에도 맞는다. 2026-12-29 DN 2.494(DN-SUB-01)에서 추가했다.</remarks>
    private static IntroSubtitles? LoadIntroSubtitles(string requested, string selected)
    {
        if (IntroSubtitles.LanguageFor(requested, selected) is not { } language) return null;
        string file = Path.Combine(AppContext.BaseDirectory, IntroSubtitles.RelativeFile.Replace('/', Path.DirectorySeparatorChar));
        try { return IntroSubtitles.Load(File.ReadAllBytes(file), language); }
        catch (Exception error) { ErrorLog.Note("인트로 자막을 읽지 못해 자막 없이 재생: " + file + " " + error); return null; }
    }
}
