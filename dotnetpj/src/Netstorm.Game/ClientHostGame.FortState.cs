using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;
using Netstorm.Net;

// 같은 실제 Root의 State1/3 공통 정리와 Fort 진입 장치를 원문 순서로 연결한다.
namespace Netstorm.Client.Host;

/// <summary>UberEditor.inc::PrepareNativeFortState의 실제 Game 소유자와 공통 준비다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>State 번호의 실제 부모 종류다. 원문 ParentState 분기와 같은 순서로 판정한다.</summary>
    public enum NativeFortParentKind
    {
        /// <summary>인트로 39~42.</summary>
        Intro,
        /// <summary>메인 메뉴 3.</summary>
        Menu,
        /// <summary>메타 Root·Challenge 접속 상태 20~27.</summary>
        MetaConnection,
        /// <summary>Challenge 로그인 결과 상태 28.</summary>
        MetaLogin,
        /// <summary>메타 연결 완료·대기 상태 29~32.</summary>
        MetaConnected,
        /// <summary>메타 전투방 연결 감시 상태 33.</summary>
        MetaPeer,
        /// <summary>로컬 서버 검색 상태 34·35.</summary>
        MetaSearch,
        /// <summary>메타 월드 진입 상태 19.</summary>
        MetaEnter,
        /// <summary>로컬 서버 발견 상태 36.</summary>
        MetaFound,
        /// <summary>로컬 서버 실행 상태 37.</summary>
        MetaLaunch,
        /// <summary>로컬 주소로 연결하는 상태 38.</summary>
        MetaLocalAddress,
        /// <summary>기존 Editor 1·2.</summary>
        Editor,
        /// <summary>일반 복귀 6.</summary>
        BattleReturn,
        /// <summary>연결되지 않은 그 밖 상태.</summary>
        Unconnected,
    }

    /// <summary>State 번호를 실제 부모 종류로 가른다. 메타 진입과 접속 상태를 실제 부모로 가른다.</summary>
    /// <param name="selected">요청된 State 번호다.</param>
    /// <remarks>원문 UberGump::ParentState 분기와 같은 순서를 고정한다. Editor·BattleReturn 본체 연결은 후속 단위에서 잇는다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    public static NativeFortParentKind ClassifyNativeFortParent(uint selected) => selected switch
    {
        >= 39 and <= 42 => NativeFortParentKind.Intro,
        3 => NativeFortParentKind.Menu,
        >= 20 and <= 27 => NativeFortParentKind.MetaConnection,
        28 => NativeFortParentKind.MetaLogin,
        >= 29 and <= 32 => NativeFortParentKind.MetaConnected,
        33 => NativeFortParentKind.MetaPeer,
        34 or 35 => NativeFortParentKind.MetaSearch,
        19 => NativeFortParentKind.MetaEnter,
        36 => NativeFortParentKind.MetaFound,
        37 => NativeFortParentKind.MetaLaunch,
        38 => NativeFortParentKind.MetaLocalAddress,
        1 or 2 => NativeFortParentKind.Editor,
        6 => NativeFortParentKind.BattleReturn,
        _ => NativeFortParentKind.Unconnected,
    };

    /// <summary>State가 생성한 로그인 없는 실제 Editor 복합 전송 장치다. 짧은 Session보다 오래 보관한다.</summary>
    private CompositeMissionTransport? _nativeEditorTransport;

    /// <summary>현재 실제 Editor 복합 전송 장치만 관측한다. 조회로 생성/접속/수락을 실행하지 않는다.</summary>
    public CompositeMissionTransport? NativeEditorTransport => _nativeEditorTransport;

    /// <summary>실제 State3가 빌릴 BYTE 배경/두 Fort 이름/음악 결과/현재 모드 뷰다. 생성은 파일·정리·음악·상태를 실행하지 않는다.</summary>
    public NativeMainMenuStateGlobals BindNativeMainMenuStateGlobals()
    {
        _stateResources.RequireMusicOwner(NativeStateAudio.Scene);
        var names = _stateResources.FortNames;
        if (!ReferenceEquals(names, (_editor ?? throw new InvalidOperationException("State3의 실제 Edit 이름 owner 없음")).FortNames))
            throw new InvalidOperationException("State3와 Edit의 실제 이름 owner 불일치");
        return new(_localState.State, _localState.SourceType, _stateResources.Music.ResultStateBox, _localState.FirstMenuPending,
            (_htmlWindows?.Parser ?? throw new InvalidOperationException("State3의 실제 HTML 배경 없음")).Globals.Background,
            names.CurrentMemory, names.PendingMemory, () => _surfaceGlobals.Storage.OwnerMode.Battle, () => _gameplay.World.Editor)
        { TellTips = () => _localState.TellTips.Value };
    }

    /// <summary>실제 현재 Chat 부모에 원문 숨김 사건만 보낸다. 없는 부모는 새로 만들지 않는다.</summary>
    private void HideNativeCommandWindow()
    {
        uint current = NativeChatWindows.CurrentRoot;
        if (current != 0) (_mainMenu ?? throw new InvalidOperationException("명령창 숨김의 실제 트리 없음")).Tree.Events.Bubble(current, 0x02000088, 0, 0);
    }

    /// <summary>이전 Battle14의 현재 실제 Session에서 로컬9 이탈 packet을 예약한다. flush/수신을 앞당기지 않는다.</summary>
    private void SendNativeBattleLeaveForState()
    {
        if (_missionSession is null) throw new InvalidOperationException("Fort 진입 이전 Battle14의 실제 Session 없음");
        _connections.Registry.SendMutableNative(9, RawBattleLeave.MakePacket(), _gameplay.PlayerRecords.Records, _surfaceGlobals.Storage.AssertDisplay);
    }

    /// <summary>기존 Editor의 실제 내부 전송 시계/종료를 연결한다. OS socket이 없는 양끝의 반납은 backend/Registry가 수행한다.</summary>
    private PacketDispatchHooks NativeEditorPacketHooks() => new()
    {
        Now = () => unchecked((uint)_surfaceGlobals.WallSeconds()),
        // CPP EditorRuntime::Hooks의 선택적 기록 장치는 빈 호출이며 송신 기록자는 설치하지 않는다.
        Record = static (_, _, _) => { },
        Terminate = node => _connections.Registry.Disconnect(unchecked((int)node.Sender)),
        // CPP EditorRuntime::Hooks의 실제 빈 외부 OS close/free다. 내부 큐/존재/별칭은 각 Track wrapper가 반납한다.
        Close = static _ => { }, Release = static _ => { },
        Players = () => _gameplay.PlayerRecords.Records,
    };

    /// <summary>State1/3의 공통 prefix를 같은 실제 UI/Player/전송/Renderer/Chunk/옵션에 실행한다. State 요청/확정과 HUD 모드는 호출자가 수행한다.</summary>
    public void PrepareNativeFortState(bool editing)
    {
        _ = _editor ?? throw new InvalidOperationException("실제 State1/3 공통 장기 장치 누락");
        if (_nativeEditorTransport is { } current && current.Dispatch.Registrations.ConnectionCallbackActive())
            throw new InvalidOperationException("실제 Editor 패킷 callback 실행 중 Fort 진입 금지");
        if (editing)
            NativeMainMenuState.PrepareNativeEditorEntryBytes(_localState.State, _localState.SourceType,
                (_htmlWindows?.Parser ?? throw new InvalidOperationException("Editor 진입의 실제 HTML 배경 없음")).Globals.Background.AsSpan(),
                _surfaceGlobals.Storage.OwnerMode.Battle, SendNativeBattleLeaveForState);
        CleanupNativeWorld(0);
        HideNativeCommandWindow();
        _nativeEditorTransport?.EditorTransport.CloseListener();
        CompositeMissionTransport? previous = _nativeEditorTransport;
        _nativeEditorTransport = new(CompositeTransportRole.Editor, _gameplay.PlayerRecords.Records, () => _gameplay.Authority.Server, NativeEditorPacketHooks(), _connections.Registry, this);
        previous?.Dispose();
        _connections.PacketSources.Publish(_nativeEditorTransport);
        InstallClientPacketDefaults(_nativeEditorTransport.Dispatch);
        _nativeEditorTransport.Serve(_gameplay.GameServerPort.Value);
        var storage = _surfaceGlobals.Storage;
        storage.OwnerMode.Fort = true; _gameplay.Player.FortMode = true;
        if (editing)
        {
            _gameplay.World.Editor = 1; _gameplay.World.MissionPost = true;
            _gameplay.FortKeepGenus.Value = uint.MaxValue; _gameplay.FullDeckBox.Value = 1;
        }
        _gameplay.Authority.Server = true; _gameplay.Authority.Boss = true;
        _gameplay.CoreData.Select(_gameplay.Player, 0, 1, 1);
        InitializeNativeRendererView(); storage.Chunks.Reset(); storage.Chunks.Mode = 1;
        RawMissionBattleOptions.Reset(OriginalEdition.Patch1078, _gameplay.BattleOptions); _gameplay.StateAuxFC4.Value = 0;
    }

    /// <summary>State1/2의 실제 Editor 외곽 진입점을 준비한다. 공통 prefix 뒤 실제 Session 조립으로 이어간다.</summary>
    /// <param name="selected">요청된 State 번호다. 1/2만 받는다.</param>
    /// <returns>계속 진행할 실제 미션 Session이다. 호출자가 checkpoint·후반 UI·최종 공개로 잇는다.</returns>
    /// <remarks>사용법은 State1/2 부모에서 호출한다. 원문 InstallExistingEditorState의 선택 계약·공통 prefix·Session 조립 순서와 같다. 파일·월드·꼬리·확정·수신·공개는 후속 단위에서 잇는다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    public HostSession InstallNativeExistingEditorState(uint selected)
    {
        if (selected != 1 && selected != 2) throw new InvalidOperationException("실제 Edit State1/2 외곽 계약");
        if (_editor is null) throw new InvalidOperationException("실제 Edit State1/2 장기 장치 없음");
        PrepareNativeFortState(true);
        return PrepareNativeExistingEditorSession();
    }

    /// <summary>State1/2/6의 실제 파일·월드·UI 꼬리 설치다. 공통 prefix·Session 조립 뒤 파일/checkpoint/tail로 이어간다.</summary>
    /// <param name="prefixHud">참이면 실제 HUD1을 먼저 분배한다. State3 제목 뒤 continuation은 거짓으로 호출한다.</param>
    /// <returns>정상 복귀하면 Commit이며 미션 조기 반환은 checkpoint가 정한다.</returns>
    /// <remarks>사용법은 State1/2 외곽·State6 복귀·State3 ChangedState에서 실제 Session 조립 뒤 호출한다. 미션 조기 반환(false)은 공통 확정 없이 반환한다. 정상 checkpoint 뒤 편집 모드의 English 기본 파일과 같은 Session의 여섯 준비·HUD·월드 표시·tail을 순서대로 실행한다. State 공통 확정과 최종 공개는 호출자가 수행한다.</remarks>
    public LocalMissionParentResult InstallNativePreparedFortState(bool prefixHud, Action? battleOver = null)
    {
        CheckNativePreparedFortContract(_editor is not null, _missionSession is not null,
            BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span));
        HostSession session = _missionSession ?? throw new InvalidOperationException("준비된 Fort 설치의 실제 호스트 월드 없음(H-1f2)");
        if (prefixHud)
            session.WithEditorPrefixUi(ApplyNativeHudModeForPreparedFortState);
        if (!InstallNativeExistingEditorCheckpoint(session))
            return LocalMissionParentResult.ReturnWithoutCommit;
        EnsureNativeEditorEnglish();
        // 같은 Session의 여섯 준비 뒤 실제 HUD와 월드 표시를 설치하고 현재 State의 tail을 실행한다.
        var startup = _startup ?? throw new InvalidOperationException("Editor UI의 실제 설정 없음");
        ExistingEditorAfterCheckpointEffects tailEffects = NativeAfterCheckpointTailEffects(startup);
        if (battleOver is not null)
        {
            tailEffects = new()
            {
                Hud = tailEffects.Hud,
                WallSeconds = tailEffects.WallSeconds,
                RequestMusic = tailEffects.RequestMusic,
                FortPalette = tailEffects.FortPalette,
                IslandCount = tailEffects.IslandCount,
                BattleOver = battleOver,
            };
        }
        InstallNativeEditorInstallUi(session, _localState, _driver.Input, tailEffects,
            new HostEditorUiPreparationHooks(), () =>
            {
                // 원문 prepareUi 순서다. 커서 효과→HUD→크기→월드 표시→팔레트.
                // 근거: cpppj UberEditor.inc 121~126행의 SetEffects·SetExternal·InstallHud·Resize·SetPalette 순서다.
                // DN의 월드 표시 조립은 크기를 전달받아 수집기를 만들므로 크기 확정 뒤에 둔다.
                PrepareNativeEditorCursorEffects(session);
                InstallNativeEditorHud(session);
                PrepareNativeEditorWorldSize(session);
                PrepareNativeEditorWorldDrawing(session);
                PrepareNativeEditorWorldPalette(session);
            });
        return LocalMissionParentResult.Commit;
    }

    /// <summary>편집 checkpoint 뒤 같은 작업본에 English 시나리오를 준비하고 실패는 실제 경고 UI에 알린다.</summary>
    /// <remarks>일반 Fort는 파일을 읽거나 쓰지 않는다. 기존 시나리오와 삭제 표식은 `EditorScenarioFiles`가 보존한다.</remarks>
    private void EnsureNativeEditorEnglish()
    {
        if (_gameplay.World.Editor == 0) return;
        var editor = _editor ?? throw new InvalidOperationException("Editor 시나리오의 실제 작업본 없음");
        var startup = _startup ?? throw new InvalidOperationException("Editor 시나리오의 실제 설정 없음");
        try
        {
            _ = new EditorScenarioFiles(editor.Workspace, startup.Configuration).EnsureEnglish(_stateResources.FortNames.Current());
        }
        catch (Exception error)
        {
            // 원문 경고 창과 같은 표시용 바이트로 오류를 전달하며 정상 설치 순서는 계속한다.
            NativeWarnings.Add(Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(error.Message)));
        }
    }

    /// <summary>준비 설치의 실제 계약을 장치·월드·현재 순서로 판정한다. prefix·HUD·파일을 실행하지 않는다.</summary>
    /// <param name="hasEditor">실제 장기 장치가 있으면 참이다.</param>
    /// <param name="hasSession">조립된 실제 호스트 월드가 있으면 참이다.</param>
    /// <param name="current">실제 현재 State 첫DWORD다.</param>
    /// <remarks>원문 `InstallPreparedFortState`의 `!editor || world || current!=1/2/6` 순서와 같다. DN은 Session 조립을 외곽·복귀 앞단에서 공유하므로 월드 존재가 아닌 조립 여부를 요구하는 점만 다르다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    public static void CheckNativePreparedFortContract(bool hasEditor, bool hasSession, uint current)
    {
        if (!hasEditor) throw new InvalidOperationException("준비된 Fort 설치의 실제 장기 장치 없음");
        if (!hasSession) throw new InvalidOperationException("준비된 Fort 설치의 실제 호스트 월드 없음(H-1f2)");
        if (current != 1 && current != 2 && current != 6) throw new InvalidOperationException("준비된 Fort 설치의 실제 State1/2/6 계약");
    }

    /// <summary>준비된 Fort 설치의 실제 HUD1 분배다. State3 제목 뒤 continuation은 호출하지 않는다.</summary>
    /// <remarks>원문 `InstallPreparedFortState`의 `WithExistingEditorPrefixUi` 안에서 실제 HUD1을 실행하는 순서와 같다. 메뉴 트리가 없으면 새로 만들지 않는다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    private void ApplyNativeHudModeForPreparedFortState() => ApplyNativeHudMode(1);

    /// <summary>준비 설치가 읽는 실제 pending·현재 이름과 Source 파일 키다. 파일을 조회하거나 파싱하지 않는다.</summary>
    /// <returns>대기 이름·현재 이름·선택된 파일 키다. 버퍼에 NUL이 없으면 거부된다.</returns>
    /// <remarks>사용법은 State1/2 외곽·State6 복귀·State3 ChangedState의 checkpoint 전에 실제 Fort 식별자를 확인할 때 호출한다. 원문 `InstallPreparedFortState`가 `Pending`·`Current`·`FileSpec` 키를 checkpoint에 넘기기 전에 읽는 순서와 같다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    public (string Pending, string Current, string FileKey) ReadNativePreparedFortIdentity()
    {
        var names = _stateResources.FortNames;
        if (_editor is not null && !ReferenceEquals(names, _editor.FortNames))
            throw new InvalidOperationException("준비된 Fort 이름의 실제 owner 불일치");
        return (names.Pending(), names.Current(), names.SelectedFileSpec());
    }

    /// <summary>준비 설치가 확정하는 실제 다섯 144BYTE 블록의 길이다. 블록을 복사하거나 확정하지 않는다.</summary>
    /// <returns>old·phase·immediate·current·next 순서의 실제 길이다.</returns>
    /// <remarks>사용법은 checkpoint·최종 확정 전에 실제 144BYTE 물리를 확인할 때 호출한다. 원문 다섯 0x90바이트 블록과 같은 순서다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    public (int Old, int Phase, int Immediate, int Current, int Next) ReadNativePreparedFortStateSizes()
    {
        var state = _localState.State;
        return (state.Old.Length, state.Phase.Length, state.Immediate.Length, state.Current.Length, state.Next.Length);
    }

    /// <summary>State6의 실제 일반 복귀 외곽을 준비한다. 보관 결과·출처와 일반 Fort 재설치를 같은 큰 부모에 연결한다.</summary>
    /// <param name="selected">요청된 State 번호다. 6만 받는다.</param>
    /// <returns>정상 복귀하면 Commit이며 미션 조기 반환은 checkpoint가 정한다.</returns>
    /// <remarks>사용법은 State6 부모에서 호출한다. 원문 `InstallBattleReturnNativeState`의 선택 계약·비편집 prefix·Session 조립·준비 설치 순서와 같다. 옵션 공장·보관 결과·출처·후반 tail 본체는 후속 단위에서 잇는다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    public LocalMissionParentResult InstallNativeBattleReturnState(uint selected)
    {
        if (selected != 6) throw new InvalidOperationException("일반 복귀 State6의 실제 외곽 계약");
        if (_editor is null) throw new InvalidOperationException("일반 복귀 State6의 실제 장기 장치 없음");
        var startup = _startup ?? throw new InvalidOperationException("일반 복귀 State6의 실제 시작 설정 없음");
        var background = (_htmlWindows?.Parser ?? throw new InvalidOperationException("일반 복귀 State6의 실제 HTML 배경 없음")).Globals.Background;
        CloseNativeLoadingAtGate();
        return NativeBattleReturnState.Install(
            new NativeBattleReturnGlobals(_localState.State, _localState.SourceType, _stateResources.Music.ResultStateBox,
                () => _surfaceGlobals.Storage.OwnerMode.Battle, background),
            new NativeBattleReturnHooks
            {
                DeleteSavedState = () => { _ = SavedStateFiles.DeleteSavedStateFile(startup.Files.BaseDirectory, _staticStrings.FileNames(), Path.Combine(UserDataRoot.Resolve().Saves(), "!state.dat")); },
                RequestMusic = NativeStateAudio.RequestSceneMusic,
                SourceBackground = type =>
                {
                    var types = AssetTables.TypeTable.Types;
                    if (type >= types.Count) throw new ArgumentOutOfRangeException(nameof(type), "State6의 현재 TYPE 이름 범위");
                    string name = types[(int)type].Name;
                    return startup.Files.TryReadAllBytes("d/" + name + ".gif") is null ? null : name;
                },
                LeaveBattle = SendNativeBattleLeaveForState,
                // 전투 종료 뒤 Fort 진입 전에 미션 대본을 반납한다. 원본 MainMenu의 ClearWorld→ReleaseCurrentGuideMission→Fort 설정 순서와 같다.
                // 반납하지 않으면 InstallFort의 Editor 진입 관문(Links.Mission 미해제)이 명시 실패한다. 미션이 없으면 아무 일도 하지 않는다.
                // 2026-12-15 R6-G5a1b에서 단일 미션 Leave 확인 중 발견해 연결했다.
                Prefix = () =>
                {
                    PrepareNativeFortState(false);
                    ReleaseNativeGuideMissionData();
                    _nativeGuideOwner?.Release();
                    _surfaceGlobals.Storage.Links.Mission = false;
                },
                InstallFort = saved =>
                {
                    _ = PrepareNativeExistingEditorSession();
                    return InstallNativePreparedFortState(true, () => NativeBattleReturnState.Complete(saved, _stateResources.Music.ResultStateBox, new NativeBattleReturnTailHooks
                    {
                        Tell = target => (_menuInput ?? throw new InvalidOperationException("일반 복귀의 실제 Tell 소비자 없음")).ShowTell(target),
                        MultiplayerOptions = () => throw new InvalidOperationException("일반 복귀의 Multiplayer Options 미연결(R11)"),
                    }));
                },
            });
    }
}
