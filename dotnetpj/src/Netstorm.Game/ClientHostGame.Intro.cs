using Netstorm.Core.Original;

// 같은 Game의 실제 타이틀·영상·인트로 State와 기본 부팅을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>UberEditor.inc의 인트로39~42와 ClientTitleBitmaps의 실제 Host 장치다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>Session보다 오래 사는 같은 타이틀 이미지 owner다.</summary>
    private HostTitleBitmaps? _nativeTitleBitmaps;
    /// <summary>같은 실제 SDL 플랫폼 pump다. 첫 타이틀에서만 결합한다.</summary>
    private MonoGameEventPump? _nativeTitlePump;
    /// <summary>관측은 타이틀을 생성/실행하지 않는다.</summary>
    public HostTitleBitmaps? NativeTitleBitmaps => _nativeTitleBitmaps;
    /// <summary>동기 타이틀에서도 실제 같은 출력 텍스처를 그리고 GPU 창에 표시한다. 프레임 관측/번호는 진행하지 않는다.</summary>
    private void PresentNativeTitleWindow()
    {
        if (_batch is null || _output is null) throw new InvalidOperationException("타이틀의 실제 GPU 출력 장치 미설치");
        PresentNativeImmediate();
    }
    /// <summary>현재 실제 SDL 메시지를 처리하고 같은 입력 큐에 현재 키/마우스를 넣는다.</summary>
    private void PumpNativeTitleMessages()
    {
        // 메인 프레임 밖 동기 대기에서도 고정 시계의 벽시각 기한을 전진시킨다. 일반 OS 시계에는 효과가 없다.
        _clock.Advance();
        (_nativeTitlePump ??= new(this)).Pump(); PumpKeyboard(); PumpMouse();
        if (_nativeTitlePump.TakeExposure() && _nativeTitleBitmaps?.Active == true) _nativeTitleBitmaps.Redraw();
    }
    /// <summary>State42에서 같은 실제 파일·팔레트·표면·프레임 시각·입력 장치를 처음 결합한다.</summary>
    private void RunNativeTitleBitmaps()
    {
        _ = _startup ?? throw new InvalidOperationException("실제 타이틀 파일 소유자 없음");
        _nativeTitleBitmaps ??= new(_driver.Screen, _staticStrings.FileNames(), ReadNativeBackgroundGif,
            (path, clear) => LoadNativeStartupPalette(_driver.Screen, path, clear), new()
            {
                Pump = PumpNativeTitleMessages, Input = () => _driver.Input.Pop(true).Code,
                Game = () => _clientClock.Clock.GameSeconds(_clock.Milliseconds), Wall = _surfaceGlobals.WallSeconds,
                SetGameSeconds = value => _clientClock.GameTime.Value = value, Display = PresentNativeTitleWindow,
            });
        _nativeTitleBitmaps.Run();
    }
    /// <summary>같은 장기 분배기의39~42만 실제 장치로 실행한다. State39를 전체 Fort 준비로 대체하지 않는다.</summary>
    private LocalMissionParentResult InstallNativeIntroState()
    {
        var startup = _startup ?? throw new InvalidOperationException("Native 인트로 실제 설정 없음");
        var dispatcher = _nativeStateDispatcher ?? throw new InvalidOperationException("Native 인트로 같은 분배기 없음");
        return NativeIntroState.Install(new()
        {
            State = _localState.State, PendingName = _stateResources.FortNames.PendingMemory,
            SetFort = value => _surfaceGlobals.Storage.OwnerMode.Fort = value, SetServer = value => _gameplay.Authority.Server = value, SetBoss = value => _gameplay.Authority.Boss = value,
        }, new()
        {
            Cleanup = () => CleanupNativeWorld(0), HideChatInput = () => NativeChatWindows.Geometry.SetInputVisible(NativeChatWindows.CurrentRoot, 0), HideChat = HideNativeCommandWindow,
            Core = () => { _gameplay.Player.FortMode = true; _gameplay.CoreData.Select(_gameplay.Player, 0, 1, 1); },
            Renderer = InitializeNativeRendererView, Hud = () => ApplyNativeHudMode(1), MoviePath = () => RawIntroMenu.ResolveIntroMovie(startup.Configuration.PathSpec("introMovie"), startup.Files.Exists),
            MarkIntro = () => startup.Configuration.Set("intro", "1"), OpenMovie = path => { _ = OpenNativeMovie(path, LoadIntroSubtitles(startup.Configuration.PathSpec("introMovie"), path)); }, MovieActive = () => _nativeMovies?.Active == true,
            Request = dispatcher.Request, TitleCursor = SetNativeCursorVisible, TitleSplash = RunNativeTitleBitmaps,
            RestoreTitlePalette = () =>
            {
                ErrorLog.Note("Native title initpalette 29"); string fort = startup.Configuration.PathSpec("fortPal"), path = startup.Configuration.PathSpec("GamePalSpec", fort);
                LoadNativeStartupPalette(_driver.Screen, path, 1);
            },
        });
    }
}
