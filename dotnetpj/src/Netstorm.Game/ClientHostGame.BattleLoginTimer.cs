using Netstorm.Core.Original;

// 일반 로그인 타이머의 실제 진행 창/현재 serial·사용자 저장·즉시 카메라/중단 부모를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>CampaignClientServices.cpp의 진행·파일·일반 초기화/간헐천·카메라/중단 효과이며 나머지 큰 효과는 상위 Game 조립에서 결합한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 값/시각/파일을 읽지 않고 선택된 같은 Game/Session의 UI·저장·진단 장치만 만든다.</summary>
    public MissionLoginTimerHooks CreateNativeGeneralBattleLoginTimerEffects(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        return new()
        {
            Progress = () => UpdateNativeGeneralBattleLoginProgress(session),
            CloseProgress = () => CloseNativeGeneralBattleLoginProgress(session),
            // 타이머가 일반 시작·사제 갱신·Begin 소비를 마친 경계에서만 이 Session의 복구 저장을 허용한다(2026-12-22 2.378).
            SaveReconnect = () => { session.ReconnectCheckpointReady = true; WriteNativeSavedState(session); },
            InitializeGeneral = () => InitializeNativeGeneralBattleStart(session),
            CreateInitialGeysers = () => { RequireNativeGeneralBattleFortSession(session); session.GenerateWorldGeysers(); },
            ResetCamera = () => ResetNativeGeneralBattleCamera(session),
            AbortBattle = () => AbortNativeGeneralBattle(session),
            ServerAssertion = () => WriteNativeGeneralBattleLoginAssertion("server"),
            Log = (_, text) => WriteNativeDiagnosticLog(29, text),
        };
    }
    /// <summary>원문 고향 선택 안에서 즉시 Commit하고 같은 적재 깊이의 표면·입자·음향 뷰를 먼저 공개한다.</summary>
    public void ResetNativeGeneralBattleCamera(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        ConfigureMissionCameraViewport(session);
        session.ResetGeneralBattleCamera(_driver.Screen.Width, _driver.Screen.Height, () =>
        {
            var view = _gameplay.Camera.RendererView; int beforeX = view.Pixels[0], beforeY = view.Pixels[1]; uint beforeZoom = view.Zoom;
            session.CommitCameraNow();
            if (beforeX != view.Pixels[0] || beforeY != view.Pixels[1] || beforeZoom != view.Zoom)
            {
                PublishNativeCameraWorldView(session); _menuDirty = true;
            }
        });
    }
    /// <summary>현재 상태·결과·모드를 원문 중단 부모에 빌리고 선행 쓰기 뒤 같은 사용자 복구 파일을 실제 삭제한다.</summary>
    public void AbortNativeGeneralBattle(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        RawBattleLeave.PrepareAbort(new()
        {
            State = _localState.State, AbortPending = _localState.AbortPending, Outcome = _stateResources.Music.ResultStateBox,
            MissionPost = () => _gameplay.World.MissionPost, Editor = () => _gameplay.World.Editor,
            Metamap = () => _surfaceGlobals.Storage.OwnerMode.Challenge, Battle = () => _surfaceGlobals.Storage.OwnerMode.Battle,
        }, () =>
        {
            var startup = _startup ?? throw new InvalidOperationException("일반 전투 중단의 실제 시작 파일 장치 없음");
            _ = SavedStateFiles.DeleteSavedStateFile(startup.Files.BaseDirectory, _staticStrings.FileNames(),
                Path.Combine(UserDataRoot.Resolve().Saves(), "!state.dat"));
        });
    }
    /// <summary>추가 벽시각을 조회하지 않고 현재 Frame.wall/번역으로 서식화한 뒤 실제 반환 serial을 같은 전역에 쓴다.</summary>
    public void UpdateNativeGeneralBattleLoginProgress(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        string body = session.GeneralBattleLogin.Timer.ProgressText(_clientClock.Frame.Value.Wall, TranslateNativeChatText);
        _localState.LoginProgressSerial.Value = ShowNativeLoginWaiting(body);
    }
    /// <summary>현재 LoginProgressSerial의 창만 닫고 그 DWORD를0으로 만들며 다른 transient serial은 덮지 않는다.</summary>
    public void CloseNativeGeneralBattleLoginProgress(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        (_htmlMenus ?? throw new InvalidOperationException("일반 로그인 종료의 실제 HTML 메뉴 없음"))
            .CloseHtmlSerial(_localState.LoginProgressSerial, () => _menuDirty = true);
        _nativeLoadingActive = false;
    }
}
