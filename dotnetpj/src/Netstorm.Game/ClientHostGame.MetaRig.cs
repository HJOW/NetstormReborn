using Netstorm.Client.Display;

// 같은 Client의 현재 화면과 UI를 장기 섬 Rig 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 섬 애니메이터가 사용하는 실제 Client 장치 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>매 호출 현재 화면과 메뉴를 조회하며 같은 장기 Host의 섬 Rig를 얻는다.</summary>
    private ClientMetaRigDevices NativeMetaDevices() => new(_surfaceGlobals, _challenge,
            () => new MetaProjectionView(_gameplay.Camera.RendererView, NativeMapView(), _driver.Screen.Width, _driver.Screen.Height),
            () => (_mainMenu ?? throw new InvalidOperationException("메타 Rig 현재 Gump 장치 미설치")).Tree);
    /// <summary>같은 장기 Host에서 지정 부모의 섬 Rig를 얻는다.</summary>
    public NativeIslandRig AcquireNativeIslandRig(uint sid, float height, uint kill) => NativeMetaDevices().Acquire(sid, height, kill);
    /// <summary>현재 참가자 기록과 같은 실제 Rig의 목표 좌표를 갱신한다.</summary>
    private void MoveNativeMetaParticipant(ReadOnlyMemory<byte> participant) => NativeMetaDevices().MoveParticipant(participant);
    /// <summary>같은 현재 장기 표시 실행기로 특정 객체의 가상 갱신을 실행한다.</summary>
    public void RefreshNativeMetaObject(uint sid) => NativeMetaDevices().RefreshObject(sid);
    /// <summary>현재 화면 플래그와 투영을 읽어 지정 전투만 갱신한다.</summary>
    public void UpdateNativeMetaBattle(uint battle) => NativeMetaDevices().UpdateBattle(battle, _driver.Screen.Flags);
    /// <summary>현재 게임의 실제 전투 공장·표시·Rig와 진단 장치를 준비한다.</summary>
    private ClientMetaBattleObjects NativeMetaBattleObjects() => new ClientMetaBattleObjects(_surfaceGlobals, _challenge,
        () => new MetaProjectionView(_gameplay.Camera.RendererView, NativeMapView(), _driver.Screen.Width, _driver.Screen.Height),
        () => (_mainMenu ?? throw new InvalidOperationException("메타 전투의 현재 Gump 장치 미설치")).Tree,
        text => ErrorLog.Note("메타 전투 원문 진단 9: " + text));
    /// <summary>현재 게임의 전투 생성 장치를 0x23 수신에 제공한다.</summary>
    private ClientMetaBattleCreateHooks NativeMetaBattleCreateDevices() => NativeMetaBattleObjects().Hooks();
    /// <summary>현재 게임의 전투 객체를 실제 Rig로 위쪽 하차시킨다.</summary>
    private void LeaveNativeMetaBattle(uint sid) => NativeMetaBattleObjects().Leave(sid);
    /// <summary>현재 게임의 참가자 객체를 지정한 방향으로 실제 Rig 하차시킨다.</summary>
    private void LeaveNativeMetaParticipant(uint sid, bool downward) => NativeMetaBattleObjects().LeaveParticipant(sid, downward);
    /// <summary>현재 게임의 참가자 객체를 자기 여부에 맞춰 실제 Rig로 입장시킨다.</summary>
    private void EnterNativeMetaParticipant(uint sid, bool self) => NativeMetaBattleObjects().EnterParticipant(sid, self);
    /// <summary>현재 참가자의 실제 카메라 Rig에 인트로 높이 목표를 적용한다.</summary>
    private void StartNativeMetaIntroCamera() => new ClientMetaCameraRigDevices(_surfaceGlobals, _challenge, _localState,
        () => (_startup ?? throw new InvalidOperationException("메타 카메라의 실제 배경 소유자 미설치")).Cloud).StartIntro();
    /// <summary>현재 UI와 화면 getter를 실제 참가자 표시 장치에 연결한다.</summary>
    private ClientMetaParticipantDevices NativeParticipantDevices() => new(_surfaceGlobals, _challenge, _localState,
            () => (_mainMenu ?? throw new InvalidOperationException("메타 참가자 현재 Gump 장치 미설치")).Tree,
            () => _htmlText ?? throw new InvalidOperationException("메타 참가자 현재 문자 장치 미설치"),
            () => _driver.Screen,
            () => new MetaProjectionView(_gameplay.Camera.RendererView, NativeMapView(), _driver.Screen.Width, _driver.Screen.Height),
            TranslateNativeChatText);
    /// <summary>지정 참가자와 원본 하위 BYTE 마스크를 현재 실제 UI·문자 장치로 갱신한다.</summary>
    public void UpdateNativeMetaParticipant(uint participant, uint mask) => NativeParticipantDevices().Update(participant, unchecked((byte)mask));
    /// <summary>현재 UI와 같은 공유 NSInfo를 원본 순서로 재표시한다.</summary>
    public void RefreshNativeMetaNsInfo()
    {
        _ = _mainMenu ?? throw new InvalidOperationException("메타 NSInfo의 현재 Gump 장치 미설치");
        NativeParticipantDevices().RefreshNsInfo(_nsInfoGlobals);
    }
    /// <summary>현재 Session의 World 표시를 준비하고 같은 장기 CS의 메타 주기를 실행한다.</summary>
    public void PollNativeMetaDisplay()
    {
        var startup=_startup ?? throw new InvalidOperationException("메타 주기의 실제 시작 장치 미설치");
        var devices=new ClientMetaPollDevices(_surfaceGlobals,_challenge,_localState,_nsInfoGlobals,startup.Cloud,
            ()=>(_mainMenu??throw new InvalidOperationException("메타 주기의 현재 Gump 장치 미설치")).Tree,
            ()=>_htmlText??throw new InvalidOperationException("메타 주기의 현재 문자 장치 미설치"),
            ()=>_driver.Screen,()=>new MetaProjectionView(_gameplay.Camera.RendererView,NativeMapView(),_driver.Screen.Width,_driver.Screen.Height),
            ()=>NativeRenderer,TranslateNativeChatText);
        devices.PollCurrent();
    }
    /// <summary>메타 구역 이름표 노드와 Form을 실제 UI보다 먼저 반납하는 장기 소유자다.</summary>
    private ClientMetaSceneLabelDevices? _nativeMetaSceneLabels;

    /// <summary>현재 UI의 이름표 소유자를 한 번 만들고 같은 장면 수명에서 재사용한다.</summary>
    private ClientMetaSceneLabelDevices NativeMetaSceneLabels() => _nativeMetaSceneLabels ??= new(_surfaceGlobals,
        () => (_mainMenu ?? throw new InvalidOperationException("메타 장면의 현재 Gump 장치 미설치")).Tree,
        () => _htmlText ?? throw new InvalidOperationException("메타 장면의 현재 문자 장치 미설치"),
        () => _htmlMenus ?? throw new InvalidOperationException("메타 장면의 현재 Form 장치 미설치"), TranslateNativeChatText);

    /// <summary>이름표가 소유한 노드와 Form을 현재 UI·월드가 살아 있을 때 반납한다.</summary>
    private void ReleaseNativeMetaSceneLabels()
    {
        _nativeMetaSceneLabels?.Close();
        _nativeMetaSceneLabels = null;
    }

    /// <summary>같은 현재 메타 Session의 카메라를 원본 고향으로 즉시 이동하고 변경된 표면을 갱신한다.</summary>
    public void ResetNativeMetaCamera()
    {
        var session = _gameplay.RequireSession();
        if (!ReferenceEquals(session, _missionSession)) throw new InvalidOperationException("메타 카메라의 실제 미션 Session 불일치");
        int beforeX = _gameplay.Camera.RendererView.Pixels[0], beforeY = _gameplay.Camera.RendererView.Pixels[1];
        ConfigureMissionCameraViewport(session);
        ClientMetaCameraReset.Reset(_surfaceGlobals, _challenge, _driver.Screen.Width, _driver.Screen.Height, session.CommitCameraNow);
        if (beforeX != _gameplay.Camera.RendererView.Pixels[0] || beforeY != _gameplay.Camera.RendererView.Pixels[1])
        {
            PublishNativeCameraWorldView(session);
            _menuDirty = true;
        }
    }

    /// <summary>현재 메타 장면의 실제 표시·이름표·카메라를 State 전체 갱신에 연결한다.</summary>
    public void BuildNativeMetaScene()
    {
        var startup = _startup ?? throw new InvalidOperationException("메타 장면의 실제 시작 장치 미설치");
        var devices = new ClientMetaSceneDevices(_surfaceGlobals, _challenge, _localState, _nsInfoGlobals, startup.Cloud,
            _nativeRandom, NativeMetaSceneLabels(),
            () => (_mainMenu ?? throw new InvalidOperationException("메타 장면의 현재 Gump 장치 미설치")).Tree,
            () => _htmlText ?? throw new InvalidOperationException("메타 장면의 현재 문자 장치 미설치"),
            () => _driver.Screen,
            () => new MetaProjectionView(_gameplay.Camera.RendererView, NativeMapView(), _driver.Screen.Width, _driver.Screen.Height),
            () => NativeRenderer, TranslateNativeChatText,
            ResetNativeMetaCamera);
        devices.BuildCurrent();
    }

}
