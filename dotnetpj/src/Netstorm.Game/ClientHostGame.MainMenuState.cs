using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 같은 실제 Client 상태와 장치로 State3 부모를 실행한다.
namespace Netstorm.Client.Host;

/// <summary>UberEditor.inc의 State3 부모와 공통144BYTE 확정을 실제 Game에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은Client수명에서반복사용하는Native공통분배기다.조회나생성으로상태를바꾸지않는다.</summary>
    private RawLocalMissionState? _nativeStateDispatcher;

    /// <summary>실제 next 첫DWORD만3으로예약한다. current/phase/뒤140BYTE와인트로설정은바꾸지않는다.</summary>
    public void RequestNativeMainMenu() => BinaryPrimitives.WriteUInt32LittleEndian(_localState.State.Next.Span, 3);

    /// <summary>원문의실제GumpInput 현재HUD명령/모드/0/includeHidden1을같은루트트리로전달한다.</summary>
    private void ApplyNativeHudMode(uint mode) => (_mainMenu ?? throw new InvalidOperationException("Native HUD의 실제 트리 없음")).Tree.Input.Route(_localState.HudModeCommand.Value, mode, 0, true);

    /// <summary>State3 후반 꼬리가 쓰는 여섯 실제 장치를 묶는다. 섬 수는 실제 미션 Session의 지형에서 읽고 전투 종료 안내는 R6에서 잇는다.</summary>
    /// <param name="startup">fortPal 경로를 읽는 실제 설정이다.</param>
    public ExistingEditorAfterCheckpointEffects NativeAfterCheckpointTailEffects(HostStartupScene startup)
    {
        ArgumentNullException.ThrowIfNull(startup);
        return new()
        {
            Hud = command => (_mainMenu ?? throw new InvalidOperationException("State3 후반의 실제 트리 없음")).Tree.Input.Route(command, 1, 0, true),
            WallSeconds = _surfaceGlobals.WallSeconds, RequestMusic = name => NativeStateAudio.RequestSceneMusic(name),
            FortPalette = () => ChangeNativeFortPalette(Encoding.UTF8.GetBytes(startup.Configuration.PathSpec("fortPal") + '\0')),
            IslandCount = () =>
            {
                HostSession session = _missionSession ?? throw new InvalidOperationException("꼬리 섬 수의 실제 미션 Session 미연결");
                return (session.TerrainBinding ?? throw new InvalidOperationException("꼬리 섬 수의 실제 지형 바인딩 미연결")).Islands.Count();
            },
            BattleOver = () => throw new InvalidOperationException("전투 종료 결과 안내 미연결(R6)"),
        };
    }

    /// <summary>같은장기분배기의실제State3를실행한다.선택된미이식Fort/인트로를정상복귀로위장하지않는다.</summary>
    private LocalMissionParentResult InstallNativeMainMenuState()
    {
        var startup = _startup ?? throw new InvalidOperationException("Native State3의 실제 설정 없음");
        var dispatcher = _nativeStateDispatcher ?? throw new InvalidOperationException("Native State3의 같은 분배기 없음");
        CloseNativeLoadingAtGate();
        return NativeMainMenuState.InstallNativeMainMenuState(BindNativeMainMenuStateGlobals(), new()
        {
            ConfigInt = key => startup.Configuration.GetInt(key), Request = dispatcher.Request,
            DeleteSavedState = () => { _ = SavedStateFiles.DeleteSavedStateFile(startup.Files.BaseDirectory, _staticStrings.FileNames(), Path.Combine(UserDataRoot.Resolve().Saves(), "!state.dat")); },
            RequestMusic = NativeStateAudio.RequestSceneMusic,
            SourceBackground = type =>
            {
                var types = AssetTables.TypeTable.Types;
                if (type >= types.Count) throw new ArgumentOutOfRangeException(nameof(type), "State3의 현재 TYPE 이름 범위");
                string name = types[(int)type].Name; return startup.Files.TryReadAllBytes("d/" + name + ".gif") is null ? null : name;
            },
            LeaveBattle = SendNativeBattleLeaveForState, Prefix = () => PrepareNativeFortState(false), HudPrefix = () => ApplyNativeHudMode(1),
            Title = RefreshNativeWindowTitle,
            CloseGuide = () =>
            {
                if (_missionSession is not null) throw new InvalidOperationException("State3 정리 뒤 Guide 반납 앞의 실제 World 잔존");
                ReleaseNativeGuideMissionData();
                // 원문 closeGuide는 ReleaseCurrentGuideMission 전체다. Guide 미션까지 해제하지 않으면 반납한 튜토리얼 프레임을 다음 단계 반복이 불러
                // 승리 확인 뒤 메뉴 복귀가 종료됐다. (cpppj UberEditor.inc 235행, 2026-12-19 2.284)
                _nativeGuideOwner?.Release();
                _surfaceGlobals.Storage.Links.Mission = false;
            },
            Tell = target => (_menuInput ?? throw new InvalidOperationException("State3의 실제 Tell 소비자 없음")).ShowTell(target), Startup = CheckNativeStartupState,
            EditorPlayers = () =>
            {
                startup.Configuration.Set("lastEditFort", _stateResources.FortNames.Current());
                InstallNativeStateEditorPlayers();
            },
            ChangedState = () => InstallNativePreparedFortState(false),
            Tail = () => ExistingEditorAfterCheckpoint.Apply(_localState, _driver.Input, NativeAfterCheckpointTailEffects(startup)),
        });
    }

    /// <summary>State1/2의 실제 외곽·준비 설치를 같은 순서로 잇는다. Session 조립 뒤 HUD 분배로 이어간다.</summary>
    /// <param name="selected">요청된 State 번호다. 1/2만 받는다.</param>
    /// <returns>정상 복귀하면 Commit이다.</returns>
    /// <remarks>원문 `InstallExistingEditorState`의 `PrepareNativeFortState(true)` 뒤 `InstallPreparedFortState(true)` 순서와 같다. 파일·월드·꼬리 본체는 H-1f2e에서 잇는다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    private LocalMissionParentResult InstallNativeEditorParentState(uint selected)
    {
        _ = InstallNativeExistingEditorState(selected);
        return InstallNativePreparedFortState(true);
    }

    /// <summary>원문Poll과같은장기720BYTE/모드/배경에분배기를처음한번결합한다.</summary>
    private RawLocalMissionState EnsureNativeStateDispatcher()
    {
        return _nativeStateDispatcher ??= new(OriginalEdition.Patch1078, _localState.State,
            CampaignMissionStarting.BindGlobals(_surfaceGlobals, (_htmlWindows?.Parser ?? throw new InvalidOperationException("Native Poll의 실제 배경 없음")).Globals.Background), new()
            {
                LogState = value => ErrorLog.Note("Native State " + value),
                Assertion = () => throw new InvalidOperationException("Native 즉시 요청의 기존 첫DWORD 비영"),
                MetaFirst = PollNativeMetaDisplay,
                MetaSecond = BuildNativeMetaScene,
                MetaThird = RefreshNativeMetaNsInfo,
                ParentState = selected => ClassifyNativeFortParent(selected) switch
                {
                    NativeFortParentKind.Intro => InstallNativeIntroState(),
                    NativeFortParentKind.Menu => InstallNativeMainMenuState(),
                    NativeFortParentKind.MetaEnter => ClientNativeMetaState.Install(BindNativeMetaStateGlobals(), BindNativeMetaStateHooks()),
                    NativeFortParentKind.MetaConnection => RunNativeMetaConnectionParent(selected),
                    NativeFortParentKind.MetaLogin => RunNativeMetaLoginParent(),
                    NativeFortParentKind.MetaConnected => RunOwnedNativeMetaConnectedState(selected),
                    NativeFortParentKind.MetaPeer => RunOwnedNativeMetaPeerState(),
                    NativeFortParentKind.MetaSearch => RunOwnedNativeMetaSearchState(selected),
                    NativeFortParentKind.MetaFound => RunOwnedNativeMetaFoundState(),
                    NativeFortParentKind.MetaLaunch => RunOwnedNativeMetaLaunchState(),
                    NativeFortParentKind.MetaLocalAddress => RunOwnedNativeMetaLocalAddressState(),
                    NativeFortParentKind.Editor => InstallNativeEditorParentState(selected),
                    NativeFortParentKind.BattleReturn => InstallNativeBattleReturnState(selected),
                    _ => throw new InvalidOperationException("선택된 Native 상태 부모 미연결:" + selected),
                },
                InvalidState = selected => throw new InvalidOperationException("선택된 Native 상태 미연결:" + selected),
                // 상태17/18의 원문 재접속 결과 로그를 같은 진단 로그 장치로 남긴다.
                ReconnectResult = accepted => WriteNativeDiagnosticLog(29, accepted ? "Reconnection accepted\n" : "Reconnection denied\n"),
            });
    }

    /// <summary>메타 접속 상태 20~27 부모다. 실패 20에 도달하면 직접 접속의 메인 메뉴 실패 안내를 예약한다.</summary>
    /// <remarks>2026-12-24 DN 2.439 DN-MPIP-1에서 cpppj UberEditor.inc의 selected==20 분기를 옮겼다.</remarks>
    private LocalMissionParentResult RunNativeMetaConnectionParent(uint selected)
    {
        if (selected == 20) _directMeta.MarkFailed();
        return RunOwnedNativeMetaConnectionState(selected);
    }

    /// <summary>메타 로그인 응답 State28 부모다. 응답을 받았으므로 직접 접속 로그인 기한을 지운다.</summary>
    /// <remarks>2026-12-24 DN 2.439 DN-MPIP-1에서 cpppj MetaConnectionRuntime의 selected==28 분기를 옮겼다.</remarks>
    private LocalMissionParentResult RunNativeMetaLoginParent()
    {
        _directMeta.Answered();
        return ClientMetaLoginState.Run(BindNativeMetaLoginGlobals(), BindNativeMetaLoginHooks());
    }

    /// <summary>Fort 진입 next1/2/6이면 같은 분배기 Poll로 실제 부모를 부른다. 메뉴·인트로·메뉴4 관문은 건드리지 않는다.</summary>
    /// <param name="next">실제 다음 State 첫DWORD다.</param>
    /// <returns>Fort 진입이면 참이다.</returns>
    /// <remarks>원문 `PollEditorState`의 `fort=next==1||next==2||next==6` 순서와 같다. LAN(19·20~38)은 R11에서 별도로 잇는다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    public static bool ShouldPollNativeFortParent(uint next) => next is 1 or 2 or 6;

    /// <summary>메타 모드에서 원본 Poll이 선택하는 재배치 또는 전체 갱신 요청이다.</summary>
    public static bool ShouldPollNativeMeta(bool metamap, uint rebuild, uint refresh) => metamap && (rebuild != 0 || refresh != 0);

    /// <summary>현재 메뉴·Fort 예약과 메타 갱신 예약을 실제 Tick에서 소비한다. 일반 미션은 별도 부모를 유지한다.</summary>
    private void PollNativeMainMenuState()
    {
        PollNativeDirectMetaDeadline(); // 직접 서버 접속의 로그인 15초 기한(2026-12-24 DN 2.439 DN-MPIP-1)
        uint next = BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span);
        if (ShouldPollNativeFortParent(next))
        {
            if (_nativeEditorTransport?.Dispatch.Registrations.ConnectionCallbackActive() == true) throw new InvalidOperationException("현재 Editor 패킷 callback 안의 Native Poll 금지");
            EnsureNativeStateDispatcher().Poll();
            // Guide 요청은 다음 State가 소비하므로 현재 Fort를 공개하지 않는다.
            if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span) != 7)
                CompleteNativeEditorInstall();
            return;
        }
        if (next != 3 && next is not (>= 19 and <= 38) && next is not (>= 39 and <= 42) && !(next == 4 && _nativeStateDispatcher is not null)
            && !ShouldPollNativeMeta(_surfaceGlobals.Storage.OwnerMode.Challenge,_localState.MetaRebuild.Value,_localState.MetaRefresh.Value)) return;
        if (_nativeEditorTransport?.Dispatch.Registrations.ConnectionCallbackActive() == true) throw new InvalidOperationException("현재 Editor 패킷 callback 안의 Native Poll 금지");
        EnsureNativeStateDispatcher().Poll();
        // State3의 Fort continuation은 일반 메뉴 복원이 아닌 같은 Session 확정 경로다.
        // 최종 공개 뒤(NativeLoaded)의 next3은 Editor SaveGoMain 복귀이므로 일반 State3 정리로 보낸다.
        if (next == 3 && _missionSession is { EditorUiTailReady: true, NativeLoaded: false })
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span) != 7)
                CompleteNativeEditorInstall();
            return;
        }
        if (next != 4 && BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Phase.Span) == 3 && BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span) == 4)
            PublishNativeMainMenuState();
    }

    /// <summary>State3의정상공통확정뒤에만메뉴표시를복원하며실제Welcome/Tips모달은닫지않는다.</summary>
    private void PublishNativeMainMenuState()
    {
        var state = _localState.State;
        if (_missionSession is not null || BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span) != 3 || BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span) != 0
            || BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span) != 0 || BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span) != 4)
            throw new InvalidOperationException("실제 State3 공통 확정 뒤 메뉴 표시 계약");
        NativeRenderer.SetScene([]); NativeRenderer.SetBackground(null); NativeRenderer.SetOverlay(null);
        RefreshNativeWindowTitle(); (_mainMenu ?? throw new InvalidOperationException("메뉴 표시의 실제 트리 없음")).RestoreReleasedControls(); _menuDirty = true;
        ShowGraphicsNotice(); // 요청한 그래픽 API를 쓰지 못했으면 메뉴에서 한 번 알린다. 2026-12-22 DN-GFX-7
        ShowLanModFailure();
        ShowNativeDirectMetaFailure(); // 직접 서버 접속 실패 뒤 메인 메뉴에서 한 번 알린다. 2026-12-24 DN 2.439 DN-MPIP-1
    }
}
