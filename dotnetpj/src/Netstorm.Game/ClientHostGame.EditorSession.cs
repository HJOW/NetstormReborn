using Netstorm.Core.Original;

// 실제 Fort prefix가 준비한 Player/Core와 장기 장치를 같은 Editor Session/Runtime에 인계한다.
namespace Netstorm.Client.Host;

/// <summary>파일/checkpoint가 사용할 실제 기존 Editor Session의 무초기화 조립과 Game 소유권 공개다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 prefix 뒤 단일 Session을 조립한다. 파일/World/후반 UI/최종 loaded는 실행하지 않는다. Game이 반환 Session과 Runtime의 수명을 소유한다.</summary>
    public HostSession PrepareNativeExistingEditorSession()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("현재 Editor 실제 표시/연소 장치는 Windows 전용이다");
        var storage = _surfaceGlobals.Storage;
        if (_missionSession is not null || _missionRuntime is not null || _gameplay.Borrowed() || storage.Borrowed())
            throw new InvalidOperationException("Editor Session의 이전 실제 Runtime 반납 필요");
        if (!storage.UsesNativeTransmissionDevices() || !storage.OwnerMode.Fort || storage.OwnerMode.Battle || storage.OwnerMode.Challenge
            || storage.Links.Battle || storage.Links.Mission || !_gameplay.Player.FortMode || _gameplay.Player.PlayerKnown == 0
            || _gameplay.Player.BattleOwner != 1 || _gameplay.Player.TemplateOwner != 1)
            throw new InvalidOperationException("Editor Session의 실제 공통 Fort prefix 필요");
        // CPP adoptPreparedWorld가 요구하는 실제 Player1의 Core10BYTE 별칭을 확인하며 선택/초기화를 다시 실행하지 않는다.
        var players = _gameplay.PlayerRecords.Records;
        if (players.Length != 9 * 180 || !_gameplay.CoreData.Players.Equals(players)
            || !_gameplay.CoreData.Current.Equals(players.Slice(180 + 0x6c, 10)))
            throw new InvalidOperationException("Editor Session의 같은 준비 Player/Core 별칭 필요");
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
                sharedWorldFrames: assets.Frames, sharedSurface: _surfaceGlobals);
            // 같은 준비 factory의 일반 Fort 허용 모드를 보관하며 뒤 Editor 값 변화로 다시 추정하지 않는다.
            session.BindExistingEditorUiEntry(_gameplay.World.Editor == 0);
            // 파일 재선택의 이름 변경/Notify가 첫 저장을 선택하기 전에 같은 실제 작업 namespace writer를 설치한다.
            var editor = _editor ?? throw new InvalidOperationException("Editor Session 실제 작업 장부 없음");
            session.BuildTemplateSaveDevices(storage.Types, editor.Workspace.Files.Writer(), () => _stateResources.ReadOnlyForts.Value);
            // 원문 ExistingEditor 생성 모드만 준비한다. prefix의 Player/World DWORD와 다섯 직렬화 전역은 덮지 않는다.
            _surfaceGlobals.IslandModes.ChaffMode = true; _surfaceGlobals.IslandModes.Special = true; _surfaceGlobals.IslandModes.Fort = true;
            session.PriestState.Regen.ModeBlocked = true;
            session.BuildTerrainPopDevices(storage.Types, assets.Shapes, storage.FactoryExecutor(), storage.Hash, storage.Spots);
            storage.BuildingSpaceState.IslandType = session.TerrainGlobals.IslandType;
            session.BuildFortObjectDevices(storage.Types, assets.Frames, storage.FactoryExecutor(), storage.BuildingExecutor());
            session.BuildIslandPostPopDevices(storage.Types, assets.Frames); session.BuildWorldGraphDevices(storage.Types);
            session.WireTerrainPostPopGraph(); session.BuildPriestWorldDevices(MakeNativePriestEffects(audio, session));
            burning = new(session, startup, _driver.Screen, storage.Types, assets.Definitions, assets.Shapes, assets.ShapeImage, audio, ColorSortInput.OwnerTables);
            var tree = menu.Tree;
            session.BuildProductionWorldDevices(new()
            {
                CarrierContent = audio.CarrierContentHooks(session),
                ConfigInt = key => startup.Configuration.GetInt(key),
                Gump = id => id < tree.Create.Entries.Length ? tree.Create.Entries[id] : throw new ArgumentOutOfRangeException(nameof(id), "Editor 생산 Gump 실제 등록ID 범위"),
                Handle = (token, code, first, second) => (tree.EventHooks.Handle ?? throw new InvalidOperationException("Editor 생산 실제 Gump 가상 처리 없음"))(token, code, first, second),
                Command = (code, first, second) => _driver.Input.PushCommand(code, unchecked((int)first), unchecked((int)second)),
                Log = (kind, text) => WriteNativeDiagnosticLog(unchecked((int)kind), text), CancelCursor = session.CancelCursor,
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
            BindNativeGeneralDamageWorld(session);
            // 같은 Native 상태/타이머가 실제 공간·플레어·펜스와 현재 진단을 빌린다.
            session.BuildBombStatusWorldDevices((expression, file, line) => WriteNativeDiagnosticLog(29, $"{expression} {file}:{line:x}"));
            // 같은 실제 힐/하드너와 버스트가 현재 HP/프레임·난수/Host를 빌린다.
            session.BuildBombHealingWorldDevices();
            // 네 직접 피해도 같은 현재 공장·가상 피해와 실제 빔/화면/음향을 빌린다.
            session.BuildBombStrikeWorldDevices((x, y) => audio.PlayEffectAt(x, y, "thunderCrack.wav", 0));
            // 트리즌도 현재 소유권·펜스·받침/이웃·플레어 본체를 같은 Session에 연결한다.
            session.BuildBombTreasonWorldDevices();
            // 장기 Wind/후속 비행도 같은 현재 실제 표적·방향/Player 자료를 사용한다.
            session.BuildGunTargetWorldDevices(assets.Definitions);
            // 비행 제어/검색·피격도 기존 공통 본체/Host·실제 장기 소리와 현재 정지를 빌린다.
            audio.BindFlyerWorld(session, () => _clientClock.Clock.IsPaused());
            // Wind/맨 오 워 자격의 실제 소환도 현재 장기 spawns·생성/Host와 같은 벽시계를 빌린다.
            audio.BindBombSummons(session);
            // World 정기 사슬에도 같은 장기 다리 사건·끝 칸 변환을 연결한다.
            session.BuildBridgeEventWorldDevices();
            // 주변 Dude의 대피는 실제 현재 속도·정지/도착·음향과 같은 로컬 경로를 사용한다.
            audio.BindDudeMotion(session, assets.Definitions);
            // 도착과 운반물 투하가 같은 현재 Motion/공간의 회피를 공유한다.
            session.BuildCarrierEscapeWorldDevices();
            // 공통16VT 대상 검색과 폭발도 현재 반경/가상 피해·실제 지면/다리 변환을 빌린다.
            session.BuildBombTargetWorldDevices();
            // Meltdown도 실제 연결표/Source와 같은 피해·시각/전역 음향을 빌린다.
            audio.BindMeltdownWorld(session);
            // 공통 주문 활성화도 같은 현재 SP/비용과 실제61번 정기 예약을 빌린다.
            session.BuildBombActivationWorldDevices();
            // 공통 효과 수신도 실제 대상 메모리/타이머·현재 자원/TYPE와 장기 음향을 빌린다.
            audio.BindBombEffectWorld(session, assets.Definitions);
            // 실제 World 정기에 같은 Native 장기 주문 시전 본체를 합성한다.
            session.BuildBombRegularWorldDevices();
            // 보상/오벨리스크도 첫 Client의 현재 제외 목록·장기 난수와 실제 후처리를 빌린다.
            session.BuildGemRewardWorldDevices(_surfaceGlobals.Construction);
            // 같은 Kernel/Host의 전체 초기 사슬 뒤 원문 최외곽 실패 문맥을 등록한다.
            session.BuildKernelWorldDevices(WriteNativeDiagnosticLog);
            // CarrierDrop이 위임할 공통 명령은 같은 현재 소유권/피해/삭제 본체를 빌린다.
            session.BuildObjectCommandWorldDevices();
            // 전체 게임 배치도 같은 Client의 현재 Player/Canon·장부와 별도 추가목록으로 준비한다.
            _ = _surfaceGlobals.Construction.PlacementPipeline();
            // Pickup도 같은 현재 Source와 실제 입력 큐/내용물 생성·장기 보충을 빌린다.
            session.BuildCarrierPickupWorldDevices(_surfaceGlobals.Construction, _driver.Input);
            // Drop 좌표도 현재 지도 한계·전체 배치와 같은 실제 총 중심을 빌린다.
            session.BuildCarrierDropPointWorldDevices(_surfaceGlobals.Construction);
            // 실제 에너지도 같은 장기 공급 상태·현재 지도/역할과 보호 TYPE 정의를 빌린다.
            session.BuildNativeEnergyWorldDevices(assets.Definitions);
            // 취소 수신도 같은 장기 Canon/지도와 실제 전체 가상 삭제를 사용한다.
            session.BuildConstructionFailureWorldDevices(_surfaceGlobals.Construction);
            session.BuildConstructionPlaceWorldDevices(_surfaceGlobals.Construction, NativeConstructionFinancial());
            // 실제 Builder도 같은 에너지·현재 기준점·경로와 생성/정기를 빌린다.
            session.BuildConstructionBuilderWorldDevices(_surfaceGlobals.Construction, assets.Definitions);
            // 통지의 현재 사제·이력·경로와 실제 화면 갱신을 같은 Session에 준비한다.
            session.BuildConstructionNoticeWorldDevices(_surfaceGlobals.Construction, () => NativeRenderer.InvalidateAll());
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
