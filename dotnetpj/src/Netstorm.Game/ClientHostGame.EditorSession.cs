using Netstorm.Core.Original;

// 실제 prefix가 준비한 Player/Core와 장기 장치를 같은 Native Session/Runtime에 인계한다.
namespace Netstorm.Client.Host;

/// <summary>기존 Editor와 일반 전투 Session의 무초기화 장치 조립과 Game 소유권 공개다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 prefix 뒤 단일 Session을 조립한다. 파일/World/후반 UI/최종 loaded는 실행하지 않는다. Game이 반환 Session과 Runtime의 수명을 소유한다.</summary>
    public HostSession PrepareNativeExistingEditorSession()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("현재 Editor 실제 표시/연소 장치는 Windows 전용이다");
        var storage = _surfaceGlobals.Storage;
        if (_missionSession is not null || _missionRuntime is not null || _gameplay.Borrowed() || storage.Borrowed())
            throw new InvalidOperationException("Editor Session의 이전 실제 Runtime 반납 필요");
        // 관문 실패 시 어느 전제가 깨졌는지 남긴다. 전투 이탈 복귀처럼 미션 대본이 살아 있으면 Links.Mission이 남는다.
        string unmet = !storage.UsesNativeTransmissionDevices() ? "전송장치"
            : !storage.OwnerMode.Fort ? "Fort모드"
            : storage.OwnerMode.Battle ? "전투모드잔존"
            : storage.OwnerMode.Challenge ? "메타맵모드잔존"
            : storage.Links.Battle ? "전투연결잔존"
            : storage.Links.Mission ? "미션연결잔존"
            : !_gameplay.Player.FortMode ? "Fort플레이어모드"
            : _gameplay.Player.PlayerKnown == 0 ? "플레이어식별"
            : _gameplay.Player.BattleOwner != 1 ? "전투소유자"
            : _gameplay.Player.TemplateOwner != 1 ? "템플릿소유자"
            : "";
        if (unmet.Length != 0)
            throw new InvalidOperationException("Editor Session의 실제 공통 Fort prefix 필요(" + unmet + ")");
        // CPP adoptPreparedWorld가 요구하는 실제 Player1의 Core10BYTE 별칭을 확인하며 선택/초기화를 다시 실행하지 않는다.
        var players = _gameplay.PlayerRecords.Records;
        if (players.Length != 9 * 180 || !_gameplay.CoreData.Players.Equals(players)
            || !_gameplay.CoreData.Current.Equals(players.Slice(180 + 0x6c, 10)))
            throw new InvalidOperationException("Editor Session의 같은 준비 Player/Core 별칭 필요");
        return CreateNativePreparedWorldSession(null);
    }

    /// <summary>현재 준비된 Player/Surface를 재초기화하지 않고 Editor 또는 일반 전투의 같은 장기 장치에 대여한다.</summary>
    /// <param name="battle">일반 전투의 실제 State7 요청이며 기존 Editor이면 null이다.</param>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private HostSession CreateNativePreparedWorldSession(ClientNativeBattleStartingRequest? battle)
    {
        var storage = _surfaceGlobals.Storage;
        var startup = _startup ?? throw new InvalidOperationException("Editor Session 실제 시작 자료 없음");
        var menu = _mainMenu ?? throw new InvalidOperationException("Editor Session 실제 UI 없음");
        var audio = _missionAudio ?? throw new InvalidOperationException("Editor Session 실제 장기 음향 없음");
        HostAssetTables assets = AssetTables;
        RawSurfaceStorage.Use? pendingSurface = storage.AcquirePrepared();
        HostSession? session = null; HostMissionRuntime? runtime = null; HostMissionBurning? burning = null;
        try
        {
            session = new HostSession(_kernel, _gameRandom, _crtRandom, sharedSp: _spGlobals.Store, sharedCrtBox: _spCrtBox,
                sharedGameplay: _gameplay, sharedLists: _sidLists, pool: storage.Pool, sharedLocal: _localState, sharedConnections: _connections,
                sharedPlayerRecords: _gameplay.PlayerRecords, adoptInitializedPlayers: true, sharedProcessTime: _clientClock.GameTime,
                sharedPlayerProcesses: _surfaceGlobals.Processes, sharedTemplates: _stateResources.Templates,
                sharedWorldFrames: assets.Frames, sharedSurface: _surfaceGlobals, sharedConstruction: _surfaceGlobals.Construction);
            // 같은 준비 factory의 일반 Fort 허용 모드를 보관하며 뒤 Editor 값 변화로 다시 추정하지 않는다.
            if (battle is null) session.BindExistingEditorUiEntry(_gameplay.World.Editor == 0);
            else session.BindGeneralBattleEntry(battle);
            // 파일 재선택의 이름 변경/Notify가 첫 저장을 선택하기 전에 같은 실제 작업 namespace writer를 설치한다.
            var editor = _editor ?? throw new InvalidOperationException("Editor Session 실제 작업 장부 없음");
            session.BuildTemplateSaveDevices(storage.Types, editor.Workspace.Files.Writer(), () => _stateResources.ReadOnlyForts.Value);
            // 원문 Editor는 세 Fort 모드를 켜고 일반 전투는 끈다. prefix의 Player/World DWORD와 다섯 직렬화 전역은 덮지 않는다.
            _surfaceGlobals.IslandModes.ChaffMode = battle is null; _surfaceGlobals.IslandModes.Special = battle is null; _surfaceGlobals.IslandModes.Fort = battle is null;
            session.PriestState.Regen.ModeBlocked = battle is null;
            if (battle is not null) CopyNativeBattleHandle(battle);
            session.BuildTerrainPopDevices(storage.Types, assets.Shapes, storage.FactoryExecutor(), storage.Hash, storage.Spots);
            storage.BuildingSpaceState.IslandType = session.TerrainGlobals.IslandType;
            // 공유 프레임을 쓰는 실제 Game 경로는 FillWorldFrames를 부를 수 없으므로 정의만 먼저 빌린다.
            // 2026-12-10 1.966에서 R6-live4b 회귀 수정용으로 추가했다.
            session.BindWorldTypeDefinitions(assets.Definitions);
            session.BuildFortObjectDevices(storage.Types, assets.Frames, storage.FactoryExecutor(), storage.BuildingExecutor(),
                battle is null ? null : new FortObjectLoadState(_stateResources.Templates.SerializationGlobals)
                {
                    Mission = false, Fort = false, Special = false, ChaffMode = false,
                    SharedFullDeck = () => _gameplay.FullDeckBox.Value,
                    SharedFortKeepGenus = () => _gameplay.FortKeepGenus.Value,
                });
            session.BuildIslandPostPopDevices(storage.Types, assets.Frames); session.BuildWorldGraphDevices(storage.Types);
            session.WireTerrainPostPopGraph(); session.BuildPriestWorldDevices(MakeNativePriestEffects(audio, session));
            burning = new(session, startup, _driver.Screen, storage.Types, assets.Definitions, assets.Shapes, assets.ShapeImage, audio, ColorSortInput.OwnerTables, deferConstruction: battle is not null);
            var tree = menu.Tree;
            session.BuildProductionWorldDevices(new()
            {
                CarrierContent = audio.CarrierContentHooks(session),
                ConfigInt = key => startup.Configuration.GetInt(key),
                Gump = id => id < tree.Create.Entries.Length ? tree.Create.Entries[id] : throw new ArgumentOutOfRangeException(nameof(id), "Editor 생산 Gump 실제 등록ID 범위"),
                Handle = (token, code, first, second) => (tree.EventHooks.Handle ?? throw new InvalidOperationException("Editor 생산 실제 Gump 가상 처리 없음"))(token, code, first, second),
                Command = (code, first, second) => _driver.Input.PushCommand(code, unchecked((int)first), unchecked((int)second)),
                Log = (kind, text) => WriteNativeDiagnosticLog(unchecked((int)kind), text), CancelCursor = session.CancelCursor,
                PriestTaken = NativePriestTakenNoticeHooks(audio),
                // 연구 요청(채널9)은 미션 경로와 같은 요청 송신을 쓴다. 캠페인 수송이 없는 LAN 전투에서는 현재 연결 Registry로 보낸다(운반·회수·기도와 같은 경로).
                // 없으면 LAN 전투에서 워크샾 생산 행을 누를 때 '연구 실제 채널9 운반 미연결'로 종료했다. (2026-12-23 2.404, elecpj 교차 E2983에서 발견)
                Send = (target, packet) => _ = session.SendMissionRequest(unchecked((int)target), packet.ToArray()),
            });
            // 크랩 수신은 같은 실제 내용물 Form과 전역 우선순위1 음향을 빌린다.
            session.BuildCarrierStealReceiveWorldDevices(() => { _ = audio.PlayAmbient("crabSteal.wav", 0, 0, 0, 1, 0); });
            HostRootFactorySet factories = EnsureRootFactories(storage);
            session.TerrainDiagnostics.Context = reason => WriteNativeDiagnosticLog(0x1d, $"Editor 지형 context 진단:{reason}");
            session.TerrainDiagnostics.Stamp = reason => WriteNativeDiagnosticLog(0x1d, $"Editor 지형 stamp 진단:{reason}");
            session.BuildTerrainBinding(storage.Types, session.TerrainDiagnostics, new()
            {
                SetResidenceOwner = session.SetFortObjectOwner,
                Assertion = reason => WriteNativeDiagnosticLog(0x1d, $"Editor 섬 진단:{reason}"),
            });
            session.BuildFarmPlacementDevices(storage.Types, assets.Definitions, assets.Shapes);
            session.BuildRegionOwnershipDevices(storage.Types, () =>
            {
                int mode = 1; startup.Configuration.ReadInt("theammode", ref mode); return unchecked((uint)mode);
            });
            audio.BindTempleImpact(session, assets.Definitions); // 신전이 놓일 때의 소리. 2026-12-27 2.485 DN-EXP-S-07
            session.BindRegionProductionRefresh(RefreshNativeProduction); // 신전 사건 뒤 현재 덱을 원본 사건으로 갱신한다. 2026-12-25 2.468
            // 신규 일반 Fort의 population이 고르는 임시 객체 삭제를 World 적재 전에 같은 전체 가상 분배에 연결한다.
            session.BuildWorldDeletionRootDevices();
            // 이후 Damageable 드롭이 같은 실제 Dude 생성/Pop/Regular 장치를 사용하도록 적재 전에 조립한다.
            session.BuildDudeSpawnTaskDevices();
            // 지면 충돌의 주변 반응도 같은 현재 자산/Regular·연소/대피 장치를 빌린다.
            session.BuildDudeNoticeWorldDevices(assets.Definitions);
            // Damageable 폭발이 요구하는 실제 anim 생성/정기/삭제를 같은 적재 전 Session에 준비한다.
            session.BuildGunImpactDevices();
            // 사제 파생 전처리도 같은 실제 장기 Damageable 몸체를 사용한다.
            session.BindNativeDamageableWorld();
            // 사제/일반 피해의 같은 현재 전역과 Player AI 통지를 실제 Session에 준비한다.
            session.BuildDamageOwnerWorldDevices(WriteNativeDiagnosticLog);
            // 실제 사제 피격도 같은 현재 Frame/HP·감시·연소 owner를 빌린다.
            session.BuildPriestDamageWorldDevices();
            // 실제 일반/건설 신전 피격도 같은 방어·삭제·연소·경고 UI를 빌린다.
            if (battle is null) BindNativeGeneralDamageWorld(session);
            // 상태·힐과 트리즌은 checkpoint 뒤 Devastation 준비에서 같은 Session에 연결한다.
            // 장기 Wind/후속 비행도 같은 현재 실제 표적·방향/Player 자료를 사용한다.
            session.BuildGunTargetWorldDevices(assets.Definitions);
            // 비행 제어/검색·피격도 기존 공통 본체/Host·실제 장기 소리와 현재 정지를 빌린다.
            if (battle is null) audio.BindFlyerWorld(session, () => _clientClock.Clock.IsPaused());
            // World 정기 사슬에도 같은 장기 다리 사건·끝 칸 변환을 연결한다.
            session.BuildBridgeEventWorldDevices();
            // 주변 Dude의 대피는 실제 현재 속도·정지/도착·음향과 같은 로컬 경로를 사용한다.
            if (battle is null) audio.BindDudeMotion(session, assets.Definitions);
            // 도착과 운반물 투하가 같은 현재 Motion/공간의 회피를 공유한다.
            if (battle is null) session.BuildCarrierEscapeWorldDevices();
            // 주문 검색·활성화·효과와 정기는 checkpoint 뒤 Devastation 준비에서 연결한다.
            // 보상/오벨리스크도 첫 Client의 현재 제외 목록·장기 난수와 실제 후처리를 빌린다.
            session.BuildGemRewardWorldDevices(_surfaceGlobals.Construction);
            // 같은 Kernel/Host의 전체 초기 사슬 뒤 원문 최외곽 실패 문맥을 등록한다.
            session.BuildKernelWorldDevices(WriteNativeDiagnosticLog);
            // 일반 전투는 실제 객체·Gun/비행 생산 수신 장치를 같은 Session에 보유한다.
            // Editor/일반 전투 모두 월드 객체 스트림의 Rain/Wind/Dais/Gun/비행 수신 본체가 먼저 있어야 한다.
            BindPreparedNativeObjectPackets(session);
            // CarrierDrop이 위임할 공통 명령은 같은 현재 소유권/피해/삭제 본체를 빌린다.
            if (battle is null) { session.BuildObjectCommandWorldDevices(); BindNativeVortexWorld(session); }
            // 전체 게임 배치도 같은 Client의 현재 Player/Canon·장부와 별도 추가목록으로 준비한다.
            _ = _surfaceGlobals.Construction.PlacementPipeline();
            // Pickup도 같은 현재 Source와 실제 입력 큐/내용물 생성·장기 보충을 빌린다.
            session.BuildCarrierPickupWorldDevices(_surfaceGlobals.Construction, _driver.Input);
            // Drop 좌표도 현재 지도 한계·전체 배치와 같은 실제 총 중심을 빌린다.
            session.BuildCarrierDropPointWorldDevices(_surfaceGlobals.Construction);
            // 취소 수신도 같은 장기 Canon/지도와 실제 전체 가상 삭제를 사용한다.
            session.BuildConstructionFailureWorldDevices(_surfaceGlobals.Construction);
            session.BuildConstructionPlaceWorldDevices(_surfaceGlobals.Construction, NativeConstructionFinancial());
            // 에너지와 Builder 본체는 checkpoint 뒤 실제 UI 준비의 Builder 단계에서 설치한다.
            // 통지의 현재 사제·이력·경로와 실제 화면 갱신을 같은 Session에 준비한다.
            session.BuildConstructionNoticeWorldDevices(_surfaceGlobals.Construction, () => NativeRenderer.InvalidateAll());
            // R6-G1: AI 세션 진입점 6종을 실제 Game 장치에 잇는다. 본체가 아직 없는 갈래(건설 요청·장면 소리·너겟 보충)는 호출 시 명시 실패를 유지한다.
            // 근거: cpppj RawCampaignSession.cpp 2886~2965행 조립·RawCampaignRitual.inc 160행·원본 00485e40 전역 보충 부모.
            BindNativeAiSessionEntryPoints(session, audio);
            // R6-G2: Dais·룬 진입점을 실제 Game 장치에 잇고 의식 수명을 연결한다. 설치 사슬 안이 아니라 게임 플로우 위치에서 부른다.
            // 근거: cpppj RawCampaignSession.cpp 3939행 ConnectRitual() 위치(2.035 기각 판정).
            BindNativeDaisSessionEntryPoints(session, audio, _menuInput ?? throw new InvalidOperationException("Dais 진입점의 실제 메뉴 입력 미설치"), assets.Definitions);
            // 개인 Fort·Edit의 운반체 이동 요청·수신도 cpppj ConnectMotion처럼 같은 Session에 설치한다(일반 전투는 Motion 모듈이 설치한다).
            // 2026-12-24 DN 2.419: 그전에는 운반체가 있는 Fort에서 운반체를 골라 이동을 누르면 "이동 수신 장치 미연결"로 종료했다(비영 통계 Fort를 넣은 LAN 교차에서 발견).
            if (battle is null) session.BuildProductCarrierMoveWorldDevices(storage.Types);
            // 시설 업그레이드 요청(58h)과 회수(Salvage) 요청·수신도 cpppj 일반 Session 조립(RawCampaignSession.cpp 3181~3184행·ConnectMotion의 salvage)처럼
            // 개인 Fort·Edit에 설치한다(LAN 전투는 업그레이드 본체가 생기는 Building 모듈에서 설치한다). 송신은 미션 경로와 같은 요청 경로를 호출 시점에 쓴다.
            // 2026-12-24 DN 2.420: 그전에는 미션 경로에만 있어 LAN 전투·개인 Fort에서 워크샾 업그레이드·회수가 "미연결"로 종료할 수 있었다.
            if (battle is null) InstallNativeUpgradeSalvageCommands(session);
            // checkpoint의 중심 이동이 같은 실제 화면 Commit을 즉시 호출하도록 미리 준비한다.
            BindMissionCameraDevices(session);
            runtime = HostMissionRuntime.CreatePrepared(session, storage, pendingSurface, burning, audio, menu, tree, factories);
            pendingSurface = null;
            _missionRuntime = runtime; _missionSession = session; _missionBurning = burning;
            return session;
        }
        catch
        {
            // 이번 조립의 실제 Host 자식을 장치/외곽 대여보다 먼저 반납하며 prefix의 앞선 값은 되돌리지 않는다.
            session?.ReleasePlayerRecordViews(); burning?.Dispose(); runtime?.Dispose(); pendingSurface?.Dispose(); throw;
        }
    }
}
