using System.Buffers.Binary;
using Netstorm.Client.Player;
using Netstorm.Assets;
using Netstorm.Client.Automation;
using Netstorm.Client.Input;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host;

// 참가자 가입의 실제 외부 효과 경계다. 2026-11-12 R4 실제 호스트·월드 조립(0.403)에서 추가됐다.
public sealed class PlayerJoinHooks
{
    /// <summary>로컬이 아닌 소유자의 접속 주소를 읽는다. 2026-11-12 R4 실제 호스트·월드 조립(0.403)에서 추가됐다.</summary>
    public Func<uint, string>? PeerAddress { get; set; }

    /// <summary>가입·재전송 대상에게 Player 기록을 보낸다. 2026-11-12 R4 실제 호스트·월드 조립(0.403)에서 추가됐다.</summary>
    public Action<uint, uint>? SendPlayer { get; set; }
}

// 준비 마스크 packet의 실제 외부 효과 경계다. 2026-11-12 R4 실제 호스트·월드 조립(0.405)에서 추가됐다.
public sealed class PlayerReadyHooks
{
    /// <summary>방장 여부다. 거짓이면 원본처럼 boss 진단을 낸다. 2026-11-12 R4 실제 호스트·월드 조립(0.405)에서 추가됐다.</summary>
    public bool IsBoss { get; set; }

    /// <summary>방장 아님 진단을 받는다. 원본의 assertion(boss)과 같다. 2026-11-12 R4 실제 호스트·월드 조립(0.405)에서 추가됐다.</summary>
    public Action<string>? Assertion { get; set; }

    /// <summary>대상 0일 때 전체에 packet을 뿌린다. 2026-11-12 R4 실제 호스트·월드 조립(0.405)에서 추가됐다.</summary>
    public Action<byte[]>? Broadcast { get; set; }

    /// <summary>대상이 있을 때 그 대상에 packet을 보낸다. 2026-11-12 R4 실제 호스트·월드 조립(0.405)에서 추가됐다.</summary>
    public Action<uint, byte[]>? Send { get; set; }
}

// 미션 세션의 호스트 소유자다. Kernel·난수는 빌리고 저장소는 소유한다.
public sealed partial class HostSession
{
    /// <summary>미션 풀 슬롯 수다. L2 thewarbegins 기준선 덤프의 pool 행과 같은 값이다.</summary>
    /// <remarks>2026-11-12 0.392에서 world 1 덤프의 첫 관문으로 고정했다. 미션별 가변은 월드 조립에서 잇는다.</remarks>
    public const int MissionPoolCapacity = 32768;

    /// <summary>Player 기록 바이트 수다(9기록×180바이트, cpppj kPlayerBytes).</summary>
    public const int PlayerRecordBytes = 9 * 180;

    /// <summary>동맹 표 DWORD 수다(9×9).</summary>
    public const int AllianceDwords = 9 * 9;

    /// <summary>덤프와 세션이 함께 읽는 현재 Kernel이다. 호출자가 소유한다.</summary>
    public Kernel Kernel { get; }

    /// <summary>덤프와 세션이 함께 읽는 게임 난수다. 호출자가 소유한다.</summary>
    public GameRandom Game { get; }

    /// <summary>덤프와 세션이 함께 읽는 CRT 난수다. 호출자가 소유한다.</summary>
    public CrtRandom Crt { get; }

    /// <summary>세션이 쓰는 오브젝트 풀이다. 빌린 풀이 없으면 세션 전용으로 만든다. 싱글 플레이는 로컬이 서버다. 0.594에서 외부 풀 빌림을 추가했다.</summary>
    public RawSidPool Pool { get; }

    /// <summary>실제장기Player9기록을고정뷰수명동안빌린다. 독립조합만자체배열을소유한다.</summary>
    public byte[] PlayerRecords => !_playerRecordsReleased ? _playerRecords : throw new ObjectDisposedException(nameof(HostSession), "Player고정뷰반납후조회");

    /// <summary>같은Client의옵션+3e에있는현재Chat숨김9바이트다. 참여/로그인과복사없이공유한다.</summary>
    public Memory<byte> HiddenPlayers => Gameplay.HiddenPlayers;

    /// <summary>같은실제장기동맹81DWORD를빌린다. 독립조합만자체표를소유한다.</summary>
    public uint[] Alliances => !_playerRecordsReleased ? _alliances : throw new ObjectDisposedException(nameof(HostSession), "Player동맹고정뷰반납후조회");

    /// <summary>SP 초기화의 재시드 공급이다. 없으면 시작 SP 지정이 거부된다.</summary>
    /// <remarks>2026-11-12 0.395에서 StartPlayerSp 연결로 추가했다. 실제 공급(RawGameRandomSeed 사슬)은 미션 시작 흐름에서 잇는다.</remarks>
    private Func<uint>? _spReseed;

    /// <summary>세션이 소유한 분산 SP 저장소다. 초기화 전에는 덤프에 대시를 쓴다. 원본처럼 게임 공유 난수를 쓴다.</summary>
    /// <remarks>2026-11-12 0.457에서 단일 공유 스트림으로 바꿨다(근거 cpppj RawCampaignSession.cpp 498행, 995행).
    /// 2026-11-12 0.464에서 호스트 시작 1회 초기화를 잇려고 공유 저장소 빌림을 추가했다(원본 004391ed, cpppj ClientMain 349행).</remarks>
    public RawSpStore Sp { get; }

    /// <summary>같은 장기 Graph 표를 빌린다. 독립 조합만 새 표를 만들고 ResetTable로 초기화한다.</summary>
    /// <remarks>2026-11-12 0.476에서 생성자 초기화를 잇었다(근거 cpppj RawSurfaceStorage.Acquire의 Graph ResetTable). 적재 경로의 Rebuild는 무효 번호 수집만 하며 번호 부여는 Pop 그래프 연결(R6)에서 잇는다.</remarks>
    public RawGraphStorage Graph { get; }

    /// <summary>같은 장기 TotalMade 세 표를 빌린다. 독립 조합만 새 표를 만든다.</summary>
    public RawTotalMadeStorage TotalMade { get; }

    /// <summary>공통 PostPop과 덤프가 공유하는 총 비용이다.</summary>
    public int TotalCost { get => TerrainBookkeeping.CurrentTotalCost; set => TerrainBookkeeping.CurrentTotalCost = value; }

    /// <summary>공통 PostPop과 덤프가 공유하는 중첩 깊이다.</summary>
    public uint PostPopDepth { get => TerrainBookkeeping.Depth; set => TerrainBookkeeping.Depth = value; }

    /// <summary>공통 PostPop과 덤프가 공유하는 생산 재계산 알림이다.</summary>
    public uint ProductionDirty { get => TerrainBookkeeping.ProductionDirty; set => TerrainBookkeeping.ProductionDirty = value; }

    /// <summary>세션이 소유한 인공지능 600바이트 설정이다. 키는 소유자 번호다. 난이도 배율은 생성 때 적용하므로 원본 그대로 둔다.</summary>
    public Dictionary<int, byte[]> AiSettings { get; } = [];

    /// <summary>세션이 만든 인공지능 brain 토큰이다. 키는 소유자 번호다. 실제 생성 전에는 비어 있다.</summary>
    /// <remarks>2026-11-12 0.399에서 AI 생성 본체 연결로 추가했다. 실제 brain 생성자·초기 갱신은 호출자가
    /// 주입한 효과로 받으며(월드 본체 연결 전까지 기록용 스텁), 같은 Player 기록에 부착한다.
    /// 라이브 호스트 시작 흐름 연결은 월드 효과와 함께 다음 단위다.</remarks>
    public Dictionary<uint, uint> AiBrains { get; } = [];

    /// <summary>세션이 소유한 실제 AI 본체 메모리다. 생성자·직접 명령·전략 본체가 같은 토큰을 공유한다.</summary>
    /// <remarks>2026-11-19 0.638에서 R4-5 AI 직접 명령 세션 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 1001행의 aiMemory(첫 토큰 0x20000000)다. 원문은 할당 입력을 호스트 효과에서 받지만 DN 세션은 0으로 채운다. 본체는 풀 슬롯이 아니라 L2 세션 덤프에 직접 나가지 않는다.</remarks>
    public RawAiBrainMemory AiBrainMemory { get; } = new(0x20000000u, static bytes => bytes.Clear());

    /// <summary>같은 Kernel·난수를 빌리고 저장소를 새로 만든다. 공유 SP·CRT 상자를 넘기면 미션 시작 때 재초기화하지 않고 그대로 쓴다.</summary>
    /// <param name="kernel">현재 Kernel.</param>
    /// <param name="game">게임 난수.</param>
    /// <param name="crt">CRT 난수.</param>
    /// <param name="poolCapacity">풀 슬롯 수. 0 이하면 미션 기본값이다.</param>
    /// <param name="sharedSp">호스트가 시작 때 초기화한 공유 SP 저장소. null이면 세션 전용으로 만들고 첫 Set 때 초기화한다.</param>
    /// <param name="sharedCrtBox">호스트가 시작 때 reseed한 공유 CRT 상자. null이면 세션 전용 상자를 쓴다.</param>
    /// <param name="pool">빌릴 외부 오브젝트 풀. null이면 세션 전용으로 만든다. NativeStorage 전환 전까지 개발 호스트의 별도 풀을 유지하며, 넘긴 풀의 수명은 호출자가 세션보다 길게 둔다.</param>
    /// <remarks>2026-11-12 0.464에서 cpppj 공유 SP 경로와 같은 시작 1회 초기화를 잇려고 공유 빌림을 추가했다. 미션별 reseed는 원본에 없다.
    /// 2026-11-12 0.476에서 세션 설치 의미로 Graph 저장소를 ResetTable 초기 상태에 둔다(근거 cpppj RawSurfaceStorage.Acquire의 Graph ResetTable, o/RawGraphStorage.cpp). 0번 예약이 없으면 Rebuild의 임시 번호 0이 기존 graph-0과 충돌해 큰 맵에서 번호가 소진된다.
    /// 0.594에서 NativeStorage 풀 전환의 첫 단계로 외부 풀 빌림을 추가했다. 별도 풀 제거·세션 수명 일원화는 다음 단위다.</remarks>
    /// <param name="sharedLocal">같은 Client의 실제 상태/시계 전역이다. 독립 호출만 자체 초기값을 구성한다.</param>
    /// <param name="sharedConnections">같은 LocalState를 빌리는 실제 장기 연결표다.</param>
    /// <param name="sharedPlayerRecords">명시제공시같은Core/Player단일고정뷰를빌린다.</param>
    /// <param name="adoptInitializedPlayers">앞선실제Native부모가완료한같은Player를재초기화없이인계받는다.</param>
    /// <param name="sharedPlayerProcesses">같은Client의Kernel/Frame에결합된장기Host저장소다. 독립조합만세션전용Host를만든다.</param>
    /// <param name="sharedTemplates">같은Client의실제manager9개와헤더를빌린다. 독립호출만Session수명의소유자를만든다.</param>
    /// <param name="sharedSurface">장기 Client의 실제 저장소다. 준비 상태와 장부·Graph·모드·깊이를 초기화 없이 빌리며 같은 Template/Kernel/Pool/목록/Host만 허용한다.</param>
    /// <param name="sharedWorldFrames">첫 메뉴 전에 준비한 동일 물리 프레임 배열이다. 빌린 표는 세션에서 다시 채우지 않는다.</param>
    /// <param name="sharedConstruction">실제 Game이 명시한 같은 장기 Native 건설 소유자다. 독립/부분 조립 입력은 미설치 장치를 조회하지 않고 기존 지역 배치 상태를 유지한다.</param>
    /// <param name="missionFortServices">미션 Fort 파일 선택·읽기 묶음이다. null이면 첫 읽기를 거부한다. 2026-12-08 1.917에서 R6 SL-9 (a)용으로 추가했다.</param>
    public HostSession(Kernel kernel, GameRandom game, CrtRandom crt, int poolCapacity = 0, RawSpStore? sharedSp = null, UIntBox? sharedCrtBox = null, ClientGameplayGlobals? sharedGameplay = null, RawStateSidLists? sharedLists = null, RawSidPool? pool = null, ClientLocalStateGlobals? sharedLocal = null, ClientConnectionGlobals? sharedConnections = null, ClientPlayerRecords? sharedPlayerRecords = null, bool adoptInitializedPlayers = false, DoubleBox? sharedProcessTime = null, RawProcessHostStorage? sharedPlayerProcesses = null, CampaignTemplateStorage? sharedTemplates = null, RiftTypeFrames[]? sharedWorldFrames = null, ClientSurfaceGlobals? sharedSurface = null, ClientConstructionGlobals? sharedConstruction = null, HostSessionMissionFortServices? missionFortServices = null)
    {
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(crt);
        if (sharedWorldFrames is not null && (sharedWorldFrames.Length != WorldFrameCount || sharedWorldFrames.Any(frame => frame is null)))
            throw new ArgumentException("동일188슬롯의실제프레임표필요", nameof(sharedWorldFrames));
        ValidateSharedSurface(sharedSurface, kernel, sharedGameplay, sharedLists, pool, sharedPlayerProcesses, sharedTemplates, sharedProcessTime, sharedLocal, sharedConnections);
        _surfaceStorage = sharedSurface?.Storage;
        if (sharedConstruction is not null && (sharedSurface is null || !sharedSurface.Storage.UsesNativeTransmissionDevices() || !ReferenceEquals(sharedConstruction, sharedSurface.Construction)))
            throw new ArgumentException("공유 배치의 같은 실제 Native 건설 소유자 필요", nameof(sharedConstruction));
        _placementOwner = sharedConstruction;
        // 현재 Builder/섬/표면 조회는 장기 Storage와 같은 물리를 빌리며 준비된 내용을 초기화하지 않는다.
        World = _surfaceStorage?.Chunks ?? new ChunkMap();
        IslandRecords = _surfaceStorage?.Islands.Records ?? new byte[RawIslandStorage.Bytes];
        IslandHash = _surfaceStorage?.Hash ?? new RawSquidHash();
        IslandModes = sharedSurface?.IslandModes ?? new FortFinishOwnerState();
        _islandChanged = sharedSurface?.WorldRedraw ?? new UIntBox();
        sharedPlayerProcesses ??= sharedSurface?.Processes;
        // 같은 Surface의 장기 장치는 같은 Player base를 읽으므로 생략된 기록도 실제 owner를 빌린다.
        sharedPlayerRecords ??= sharedSurface?.Gameplay.PlayerRecords;
        if (sharedSurface is not null && !ReferenceEquals(sharedPlayerRecords, sharedSurface.Gameplay.PlayerRecords))
            throw new ArgumentException("공유 Surface와 Host의 실제 Player 기록 owner 불일치", nameof(sharedPlayerRecords));
        _borrowedWorldFrames = sharedWorldFrames is not null;
        WorldFrames = sharedWorldFrames ?? WorldFrameTables.Create([]);
        Templates = sharedTemplates ?? new CampaignTemplateStorage();
        if (sharedPlayerProcesses is not null && (!sharedPlayerProcesses.HasDevices() || !sharedPlayerProcesses.UsesKernel(kernel)))
            throw new ArgumentException("실제Client의같은Kernel/Frame장치가필요한장기프로세스Host", nameof(sharedPlayerProcesses));
        _sharedPlayerProcesses = sharedPlayerProcesses;
        Kernel = kernel;
        Game = game;
        Crt = crt;
        _missionFortServices = missionFortServices;
        ProcessTime = sharedProcessTime ?? sharedSurface?.Clock.GameTime ?? new DoubleBox();
        Gameplay = sharedGameplay ?? sharedLocal?.Gameplay ?? sharedConnections?.LocalState.Gameplay ?? sharedSurface?.Gameplay ?? new ClientGameplayGlobals();
        if (sharedSurface is not null && !ReferenceEquals(sharedSurface.Gameplay, Gameplay)) throw new ArgumentException("실제 Surface와 세션 Gameplay 소유자 불일치", nameof(sharedSurface));
        // Native 배치의 실제 backing 참조만 결합한다. Player/TYPE/게임값은 조회하지 않는다.
        _placementOwner?.BindPlayerBounds(Gameplay);
        HandleBuffer = Gameplay.Subscribers?.Handle ?? new byte[64];
        // 비소유 진단 뷰는 짧은 Session 전체 대신 같은 장기 진단 소유자만 보유한다.
        ClientAiDebugGlobals checkingOwner = Gameplay.AiDebug;
        AiChecking.Bind(() => checkingOwner.Checking.Value);
        LocalState = sharedLocal ?? sharedConnections?.LocalState ?? sharedSurface?.Clock.LocalState ?? new ClientLocalStateGlobals(Gameplay, new AmbientSoundState());
        if (!ReferenceEquals(LocalState.Gameplay, Gameplay)) throw new ArgumentException("미션의 실제 Gameplay/LocalState 소유자 불일치", nameof(sharedLocal));
        Connections = sharedConnections ?? new ClientConnectionGlobals(LocalState);
        if (!ReferenceEquals(Connections.LocalState, LocalState)) throw new ArgumentException("미션의 실제 LocalState/Registry 소유자 불일치", nameof(sharedConnections));
        // 기존 독립 조합 호출만 새전역에미션기본옵션을준비한다. 빌린제품전역은명시미션부모가Reset한다.
        if (sharedGameplay is null && sharedLocal is null && sharedConnections is null && sharedSurface is null)
            RawMissionBattleOptions.Reset(OriginalEdition.Patch1078, BattleOptions);
        Pool = pool ?? _surfaceStorage?.Pool ?? new RawSidPool(poolCapacity <= 0 ? MissionPoolCapacity : poolCapacity, true, () => Gameplay.Authority.Server);
        if (pool is not null)
        {
            // 빌린 풀은 미션 덤프와 같은 크기·판본이어야 한다. poolCapacity는 빌린 풀이 있을 때 쓰지 않는다.
            if (pool.Edition != OriginalEdition.Patch1078)
            {
                throw new ArgumentException("개발 호스트가 빌리는 외부 풀의 판본 오류", nameof(pool));
            }

            if (pool.Capacity != MissionPoolCapacity)
            {
                throw new ArgumentException("개발 호스트가 빌리는 외부 풀의 크기 오류", nameof(pool));
            }
        }
        Graph = _surfaceStorage?.Graph ?? new RawGraphStorage();
        TotalMade = _surfaceStorage?.TotalMade ?? new RawTotalMadeStorage();
        OwnerMode = _surfaceStorage?.OwnerMode ?? new SquidOwnerMode { Battle = true };
        BridgeState = _surfaceStorage?.Links ?? new BridgeConnectState { BridgeType = 82, IslandType = 94, StalagType = 95, ConnectorType = 155, NoIslandType = 157, Battle = true, Mission = true };
        AcquirePlayerRecordViews(sharedPlayerRecords, adoptInitializedPlayers);
        try
        {
            _aiParticipation = new PlayerParticipation(
                PlayerRecords, Alliances, HiddenPlayers,
                new Netstorm.Core.Simulation.PlayerParticipationState(),
                new Netstorm.Core.Simulation.PlayerParticipationHooks
                {
                    // 20차: 사라지는 본체의 개선 계획이 다음 AI에 남지 않게 한다. (2026-12-24 CP-AI20)
                    DestructBrain = brain => { _aiImproved?.Forget(brain); AiConstructorFor(brain).Destruct(brain); },
                    FreeBrain = brain =>
                    {
                        AiConstructorFor(brain).FreeBody(brain);
                        _aiConstructors.Remove(brain);
                    },
                });
            Sp = sharedSp ?? new RawSpStore(Game, () => _spReseed is not null ? _spReseed() : throw new InvalidOperationException("SP 재시드 미연결"));
            TerrainCrt = sharedCrtBox ?? new();
            TerrainBookkeeping = _surfaceStorage?.PostPopState ?? new RawPostPopState(TotalMade);
            BindPlayerFactoryViews();
            SidLists = sharedLists ?? _surfaceStorage?.SidLists ?? new RawStateSidLists();
            IslandResidences = _surfaceStorage?.SidLists.Residences ?? new RawPostPopList();
            // 원문 Client의 고정 용량 목록을 공통 후처리와 생산 재계산이 복제 없이 공유한다.
            if (_surfaceStorage is null)
            {
                TerrainBookkeeping.SharedFactories = SidLists.Factories;
                TerrainBookkeeping.SharedProviders = SidLists.Providers;
            }
            PriestState = new(GameAux.PriestTypeBox, GameAux);
            PriestState.Priests.SharedPriests = SidLists.Priests;
            // Native의 장기9DWORD를 등록/삭제/참여가 같이 빌리며 생성 시 기존 값은 초기화하지 않는다.
            if (_surfaceStorage is { } priestStorage && priestStorage.UsesNativeTransmissionDevices()) PriestState.Priests.SharedOwnerState = priestStorage.PriestOwnerState;
            PriestState.Regen.SharedPriestType = GameAux.PriestTypeBox;
            PriestState.Regen.Patch.SharedSample = Gameplay.PatchSample;
            PriestState.Regen.Patch.SharedChangedSample = Gameplay.PatchDiagnostic;
            if (_surfaceStorage is null) RawGraphStorage.ResetTable(Graph);
        }
        catch
        {
            _playerRecordsUse?.Dispose(); _playerRecordsUse = null;
            throw;
        }
    }

    /// <summary>SP 초기화의 재시드 공급을 연결한다. 미션 시작 흐름에서 실제 사슬로 잇는다.</summary>
    /// <param name="reseed">재시드 값을 주는 콜백.</param>
    public void BindSpReseed(Func<uint> reseed) => _spReseed = reseed ?? throw new ArgumentNullException(nameof(reseed));

    /// <summary>시작 SP를 원본 순서로 지정한다. 로그인 SP 패킷처럼 1~8번을 모두 쓰고, 이어 MissionStart처럼 로컬 값을 한 번 더 쓴다.</summary>
    /// <param name="players">미션 플레이어 목록.</param>
    /// <remarks>2026-11-12 0.395에서 미션 값 채우기로 추가했다. 읽기는 로컬 활성·1번 owner·비편집 고정이며(세션 전역 연결은 다음 단위),
    /// 표시는 바꾸지 않는다. 전에는 활성 참가자만 월드 적재 전에 써서 그 뒤 게임 난수가 cpppj와 어긋났다(2026-12-25 2.468).
    /// 로그인 패킷이 싣는 값은 그때 저장소에 있던 0이다. AI의 시작 자금은 AI가 첫 행동을 마칠 때 지갑에서 옮기므로(<see cref="RawAiEconomy.Reconcile"/>)
    /// 여기서 미리 쓰면 시작 지역을 기다리느라 아직 행동하지 않은 AI가 cpppj에 없는 값을 갖는다(2026-12-26 2.476).
    /// 근거: cpppj RawMissionClientPackets.cpp Sp, RawMissionLogin.cpp SendSp와 RawMissionStart.cpp Start다.</remarks>
    public void StartPlayerSp(MissionPlayers players)
    {
        ArgumentNullException.ThrowIfNull(players);
        var reads = new PlayerSpSetReads { ClientActive = () => 1, LocalOwner = () => 1, Editor = () => 0 };
        // 원본 로그인 SP 패킷의 1~8번 순서다. 값은 모두 0이고 쓰기 난수만 원본만큼 소비한다.
        for (int owner = 1; owner <= MissionPlayers.PlayerCount; owner++)
            RawFortMoneyLoad.SetPlayerSpAmount(owner, 0, Sp, reads, () => { });
        // MissionStart가 로컬 시작 자금을 한 번 더 지정한다.
        RawFortMoneyLoad.SetPlayerSpAmount(1, players.Players[1].Active ? unchecked((int)players.Players[1].StormPower) : 0, Sp, reads, () => { });
    }

    /// <summary>인공지능 소유자의 600바이트 설정을 미션 대본 값으로 채운다. 원본 미션 Start의 설정 준비와 같다.</summary>
    /// <param name="players">미션 플레이어 목록.</param>
    /// <param name="get">미션 설정 조회. 없으면 null이다.</param>
    /// <remarks>2026-11-12 0.396에서 미션 값 채우기로 추가했다. 인공지능(활성·전산) 소유자만 만들며,
    /// 11차 난이도 배율은 생성 때(RawAiCreate) 적용하므로 여기서는 원본 그대로 둔다. AI 생성 본체 연결은 다음 단위다.</remarks>
    public void PrepareAiSettings(MissionPlayers players, Func<string, string?> get)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(get);
        var state = new MissionAiSettingsState();
        var hooks = new MissionAiSettingsHooks
        {
            Get = key => get(key) ?? "",
            ParseFloat = ParseAtopFloat,
            // 원본 대본에는 BULD_DIAS·BUILD_DIAS·CONCRETE_FIRE처럼 알 수 없는 이름이 있다. 원문은 진단만 남기고 계속하므로
            // cpppj처럼 기록만 한다. 종전에는 예외를 던져 MM3~5와 freedom 진입이 막혔다. 2026-12-19 2.320에서 고쳤다.
            UnknownAbilityAssertion = name => Console.Error.WriteLine("미션 AI의 원본 능력 이름 진단: " + name),
            UnknownAbilityLog = name => Console.Error.WriteLine("미등록 미션 AI 능력: " + name),
        };
        var settings = new RawMissionAiSettings(OriginalEdition.Patch1078, state, hooks);
        // 실제 MissionStart는 aiName/Active 플래그가 아니라 살아 있는 사제로 AI 생성을 결정한다.
        // 미리 설정을 준비할 때도 Computer 소유자를 Active 여부와 무관하게 채워 두어야 한다. (2026-12-18 2.272)
        // 데모에서는 원문 RawMissionStart.cpp 46행이 로컬 소유자에게도 AI를 만들므로 로컬 소유자 설정도 준비한다. (2026-12-18 2.275)
        bool demo = _aiDemo() != 0;
        for (int owner = 1; owner <= MissionPlayers.PlayerCount; owner++)
        {
            bool localDemoAi = demo && owner == checked((int)MissionPlayer.BattleOwner);
            if (!players.Players[owner].Computer && !localDemoAi) continue;
            var raw = new byte[RawMissionAiSettings.Size];
            settings.Prepare(raw, owner);
            AiSettings[owner] = raw;
        }
    }

    /// <summary>원본 atof처럼 앞의 숫자를 실수로 읽는다. RawMissionPlayers의 같은 규칙이다.</summary>
    private static double ParseAtopFloat(string? value)
    {
        if (value is null) return 0;
        int position = 0;
        // 앞의 공백류를 건너뛴다.
        while (position < value.Length && char.IsWhiteSpace(value[position])) position++;
        int start = position;
        // 부호와 숫자·소수점·지수 형태를 앞에서부터 읽는다.
        if (position < value.Length && value[position] is '-' or '+') position++;
        bool dot = false;
        while (position < value.Length && (char.IsAsciiDigit(value[position]) || (!dot && value[position] == '.')))
        {
            if (value[position] == '.') dot = true;
            position++;
        }
        if (position < value.Length && value[position] is 'e' or 'E')
        {
            int tail = position + 1;
            if (tail < value.Length && value[tail] is '-' or '+') tail++;
            int digits = tail;
            while (digits < value.Length && char.IsAsciiDigit(value[digits])) digits++;
            if (digits > tail) position = digits;
        }
        if (position == start) return 0;
        if (double.TryParse(value[start..position], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double number)) return number;
        return 0;
    }

    /// <summary>인공지능 소유자의 brain을 실제 생성기에 만들어 같은 Player 기록에 부착한다. 원본 미션 Start의 AI 생성 순서와 같다.</summary>
    /// <param name="players">미션 플레이어 목록. 활성 인공지능 소유자만 만든다.</param>
    /// <param name="hooks">실제 색·월드·생성자·초기 갱신 효과. 월드 본체 연결 전까지 호출자가 스텁으로 준다.</param>
    /// <remarks>2026-11-12 0.399에서 미션 값 채우기로 추가했다. 설정이 없는 인공지능 소유자는 명시 거부한다.
    /// 같은 세션 버퍼를 공유하는 참여 모듈에 부착하므로 Player 덤프 행에 brain·flags가 반영된다.
    /// 라이브 시작 흐름 연결은 월드 효과와 함께 다음 단위다.</remarks>
    public void CreateAiBrains(MissionPlayers players, AiCreateHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(hooks);
        var create = new RawAiCreate(OriginalEdition.Patch1078, _aiParticipation, hooks);
        // 인공지능(활성·전산) 소유자만 번호 순서대로 만든다.
        for (int owner = 1; owner <= MissionPlayers.PlayerCount; owner++)
        {
            if (!players.Players[owner].Active || !players.Players[owner].Computer) continue;
            if (!AiSettings.TryGetValue(owner, out byte[]? settings))
                throw new InvalidOperationException("인공지능 설정 없이 생성할 수 없다: " + owner);
            settings = ApplyEnemyDifficultyBonuses((uint)owner, settings, hooks.Difficulty);
            AiBrains[(uint)owner] = create.Create((uint)owner, settings);
        }
    }

    /// <summary>같은 현재 Player 기록과 세션 소유 본체로 직접 AI 지갑을 고정 30000으로 쓴다.</summary>
    /// <remarks>2026-11-19 0.638에서 R4-5 AI 직접 명령 세션 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 4866행의 CrankAiMoney다. 기존 Credit·데모 하한·분산 SP를 쓰지 않는다.</remarks>
    public void CrankAiMoney()
    {
        RawAiCommandState.CrankAiMoney(new AiCommandStateHooks { Players = () => PlayerRecords, Body = AiBrainMemory.Bytes });
    }

    /// <summary>같은 현재 Player 포인터와 세션 소유 본체를 각 원문 재조회 위치에 연결해 직접 AI 파라미터를 쓴다.</summary>
    /// <param name="packed">소유자·선택기·값을 packed한 원문 인자다. 소유자 0은 아무것도 읽지 않고 반환한다.</param>
    /// <remarks>2026-11-19 0.638에서 R4-5 AI 직접 명령 세션 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 4871행의 SetAiParameter다. 생성자·초기 전략 live 연결은 다음 단위다.</remarks>
    public void SetAiParameter(uint packed)
    {
        if ((packed & 7u) == 0)
        {
            return;
        }

        RawAiCommandState.SetAiParameter(packed, new AiCommandStateHooks { Players = () => PlayerRecords, Body = AiBrainMemory.Bytes });
    }

    /// <summary>원문 세 일반 명령을 실제 AI 직접 상태 writer와 세계 간헐천 생성에 전달한다. crankMoney·parameter는 세션 AI 메모리에 닿는다.</summary>
    /// <param name="event">받은 입력 사건이다.</param>
    /// <returns>소비했으면 참이다.</returns>
    /// <remarks>cpppj src/client/UberGump.cpp의 aiCommands 조립과 AiUtilityCommandInput.h의 Dispatch다. 초기 간헐천은 같은 실제 World 전체 생성 부모를 사용하며 준비 전/반납 뒤에는 해당 실제 관문에서 거부한다.</remarks>
    public bool DispatchAiUtilityCommand(InputEvent @event) => AiUtilityCommandInput.DispatchAiUtilityCommandInput(@event, new AiUtilityCommandHooks
    {
        InitialGeysers = GenerateWorldGeysers,
        CrankMoney = () => CrankAiMoney(),
        Parameter = packed => SetAiParameter(packed),
    });

    /// <summary>Player 기록의 이름 오프셋이다. RawPlayerParticipation과 같은 0xc다.</summary>
    private const int PlayerNameOffset = 0xc;

    /// <summary>Player 기록의 이름 폭이다. RawPlayerParticipation과 같은 32다.</summary>
    private const int PlayerNameWidth = 32;

    /// <summary>Player 기록 한 개의 바이트 수다. RawPlayerParticipation과 같은 0xb4다.</summary>
    private const int PlayerRecordStride = 180;

    /// <summary>Player 기록의 동맹 마스크 오프셋이다. RawPlayerParticipation과 같은 0x54다.</summary>
    private const int PlayerAlliesOffset = 0x54;

    /// <summary>Player 기록의 구독자 DWORD 오프셋이다. RawPlayerParticipation과 같은 0x2c다.</summary>
    private const int PlayerSubscriberOffset = 0x2c;

    /// <summary>Player 기록의 참여 flags DWORD 오프셋이다. RawPlayerParticipation과 같은 0x50이다.</summary>
    private const int PlayerFlagsOffset = 0x50;

    /// <summary>Player 기록의 접속 주소 오프셋이다. RawPlayerParticipation과 같은 0x30이다.</summary>
    private const int PlayerConnectionOffset = 0x30;

    /// <summary>로그인 때 지우는 해제 비트다. RawPlayerParticipation과 같은 0x100이다.</summary>
    private const uint PlayerReleasedFlag = 0x100u;

    /// <summary>준비 표시 비트다. RawMissionLogin과 같은 0x40이다.</summary>
    private const uint PlayerReadyFlag = 0x40u;

    /// <summary>Player 기록의 요새 순서 DWORD 오프셋이다. RawMissionLogin과 같은 0x5c다.</summary>
    private const int PlayerFortOrderOffset = 0x5c;

    /// <summary>Player 기록의 예측 수 DWORD 오프셋이다. RawMissionLogin과 같은 0x60이다. 풀 예측 커서를 둔다.</summary>
    private const int PlayerPredictableOffset = 0x60;

    /// <summary>Player 기록의 요새 수신 표시 DWORD 오프셋이다. RawMissionLogin과 같은 0x64다.</summary>
    private const int PlayerFortReceivedOffset = 0x64;

    /// <summary>Player 기록의 첫 지역 DWORD 오프셋이다. RawPlayerInitialization·RawFortFinishOwner와 같은 0x78이다.</summary>
    /// <remarks>2026-11-12 0.473에서 로그인 초기화 잔여(비참가자 127) 재현용으로 추가했다. 근거: cpppj o/RawPlayerInitialization.cpp 46행·o/RawFortFinishOwner.h 9행(기본 127). 참가자 지역은 전투섬 배정 갈고리·AI 설정 사슬에서 덮어쓰므로(R6·R4 후속) 여기서는 9기록 모두 127로 둔다.</remarks>
    private const int PlayerFirstRegionOffset = 0x78;

    /// <summary>참가자 이름·동맹을 미션 목록 값으로 채운다. 원본 로그인의 기록 쓰기와 같다.</summary>
    /// <param name="players">미션 플레이어 목록.</param>
    /// <param name="localHandle">로컬 1번의 핸들. 대본 이름("Player")이 아니라 실제 핸들을 쓴다.</param>
    /// <remarks>2026-11-12 0.397에서 미션 값 채우기로 추가했다. 동맹 81칸은 원본과 바이트 동일하게 맞는다.
    /// 이름은 Latin1+NUL을 0xc에 쓴다. 1번 바이트 15의 NUL(기준선 "You\0pson")은 로그인 쓰기 순서가 밝혀져야 재현되므로 남긴다.
    /// 핸들 출처(메뉴·설정)는 Start 흐름 단위에서 잇는다.</remarks>
    public void StartPlayers(MissionPlayers players, string localHandle)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentException.ThrowIfNullOrEmpty(localHandle);
        // 동맹 81칸을 채운다. 대각선(자기 자신)은 기준선과 대조로 항상 1이며, 나머지는 목록의 대칭 판정이다.
        // 대각선 작성 주체는 Start 순서 단위에서 잇는다.
        for (int index = 0; index < 9; index++) Alliances[index * 9 + index] = 1u;
        for (int first = 1; first <= MissionPlayers.PlayerCount; first++)
        {
            for (int second = 1; second <= MissionPlayers.PlayerCount; second++)
            {
                if (!players.Allied(first, second)) continue;
                Alliances[first * 9 + second] = 1u;
                Alliances[second * 9 + first] = 1u;
            }
        }
        // 이름은 비어 있지 않을 때만 쓴다. 1번은 대본 이름이 아니라 실제 핸들이다.
        for (int owner = 0; owner <= MissionPlayers.PlayerCount; owner++)
        {
            string name = owner == 1 ? localHandle : players.Players[owner].Name;
            if (name.Length == 0) continue;
            byte[] bytes = System.Text.Encoding.Latin1.GetBytes(name);
            if (bytes.Length + 1 > PlayerNameWidth)
                throw new ArgumentException("참가자 이름이 기록 폭을 넘는다: " + name, nameof(localHandle));
            int offset = owner * PlayerRecordStride;
            Array.Clear(PlayerRecords, offset + PlayerNameOffset, PlayerNameWidth);
            Array.Copy(bytes, 0, PlayerRecords, offset + PlayerNameOffset, bytes.Length);
        }
        // 첫 지역(+0x78)은 원문 초기화와 같이 9기록 모두 127로 둔다. 참가자는 전투섬 배정 갈고리에서 덮어쓴다.
        for (int owner = 0; owner <= MissionPlayers.PlayerCount; owner++)
        {
            int offset = owner * PlayerRecordStride + PlayerFirstRegionOffset;
            PlayerRecords[offset] = 127;
            PlayerRecords[offset + 1] = 0;
            PlayerRecords[offset + 2] = 0;
            PlayerRecords[offset + 3] = 0;
        }
    }

    /// <summary>참가자 기록의 동맹 마스크 DWORD를 미션 목록 값으로 채운다. 원본 로그인의 마스크 쓰기와 같다.</summary>
    /// <param name="players">미션 플레이어 목록. 자기 비트와 대칭 판정 비트를 합친다.</param>
    /// <remarks>2026-11-12 0.400에서 미션 값 채우기로 추가했다. 0번 중립은 목록 판정 밖이라 자기 비트만 둔다.
    /// Chat 표시는 바꾸지 않는다. 구독자·flags·brain은 로그인·생성 흐름 단위에서 잇는다.</remarks>
    public void StartPlayerMasks(MissionPlayers players)
    {
        ArgumentNullException.ThrowIfNull(players);
        // 0번 중립을 포함한 9기록을 번호 순서대로 쓴다.
        for (int owner = 0; owner <= MissionPlayers.PlayerCount; owner++)
        {
            uint mask = 1u << owner;
            // 목록의 대칭 판정 비트를 합친다. 0번은 판정 밖이라 자기 비트만 둔다.
            for (int target = 1; target <= MissionPlayers.PlayerCount; target++)
            {
                if (players.Allied(owner, target)) mask |= 1u << target;
            }

            int offset = owner * PlayerRecordStride + PlayerAlliesOffset;
            PlayerRecords[offset] = (byte)mask;
            PlayerRecords[offset + 1] = (byte)(mask >> 8);
            PlayerRecords[offset + 2] = (byte)(mask >> 16);
            PlayerRecords[offset + 3] = (byte)(mask >> 24);
        }
    }

    /// <summary>참가자 가입의 구독자·flags를 미션 로그인 순서와 같이 쓴다. 원본 로그인의 가입 쓰기와 같다.</summary>
    /// <param name="owner">가입하는 Player 번호다. 0~8이다.</param>
    /// <param name="subscriber">쓸 구독자 번호다.</param>
    /// <param name="localOwner">로컬 소유자 번호다. 같으면 접속 주소를 건너뛴다.</param>
    /// <param name="hooks">도달한 실제 외부 효과다. null이면 도달 효과가 없을 때만 통한다.</param>
    /// <remarks>2026-11-12 0.403에서 미션 값 채우기로 추가했다. 구독자를 먼저 쓰고 접속 주소(로컬 제외)를 둔 뒤 flags를 갱신하며,
    /// 접속·참여 표시가 있는 대상에만 전송 효과를 부른다. Ready 0x40·라이브 연결은 다음 단위다.</remarks>
    public void JoinPlayer(uint owner, uint subscriber, uint localOwner, PlayerJoinHooks? hooks)
    {
        if (owner > (uint)MissionPlayers.PlayerCount)
            throw new ArgumentOutOfRangeException(nameof(owner), "참가자 가입의 실제 Player 번호 범위 오류");
        int record = (int)owner * PlayerRecordStride;
        // 구독자 DWORD를 먼저 쓴다.
        PlayerRecords[record + PlayerSubscriberOffset] = (byte)subscriber;
        PlayerRecords[record + PlayerSubscriberOffset + 1] = (byte)(subscriber >> 8);
        PlayerRecords[record + PlayerSubscriberOffset + 2] = (byte)(subscriber >> 16);
        PlayerRecords[record + PlayerSubscriberOffset + 3] = (byte)(subscriber >> 24);
        if (owner != localOwner)
        {
            // 로컬이 아니면 접속 주소를 기록에 둔다.
            string address = hooks?.PeerAddress is null
                ? throw new InvalidOperationException("참가자 가입의 실제 접속 주소 미연결")
                : hooks.PeerAddress(owner);
            byte[] bytes = System.Text.Encoding.Latin1.GetBytes(address);
            if (bytes.Length + 1 > PlayerRecordStride - PlayerConnectionOffset)
                throw new ArgumentOutOfRangeException(nameof(hooks), "참가자 가입의 실제 접속 주소 범위 오류");
            Array.Copy(bytes, 0, PlayerRecords, record + PlayerConnectionOffset, bytes.Length);
            PlayerRecords[record + PlayerConnectionOffset + bytes.Length] = 0;
        }

        // 해제 비트를 지우고 연결·사람 비트를 켠다.
        uint flags = (uint)(PlayerRecords[record + PlayerFlagsOffset]
            | ((uint)PlayerRecords[record + PlayerFlagsOffset + 1] << 8)
            | ((uint)PlayerRecords[record + PlayerFlagsOffset + 2] << 16)
            | ((uint)PlayerRecords[record + PlayerFlagsOffset + 3] << 24));
        flags = (flags & ~PlayerReleasedFlag) | 3u;
        PlayerRecords[record + PlayerFlagsOffset] = (byte)flags;
        PlayerRecords[record + PlayerFlagsOffset + 1] = (byte)(flags >> 8);
        PlayerRecords[record + PlayerFlagsOffset + 2] = (byte)(flags >> 16);
        PlayerRecords[record + PlayerFlagsOffset + 3] = (byte)(flags >> 24);
        // 접속 표시가 있는 대상에게 가입 기록을 보낸다.
        for (uint target = 1; target <= (uint)MissionPlayers.PlayerCount; target++)
        {
            if ((PlayerRecords[(int)target * PlayerRecordStride + PlayerFlagsOffset] & 1) == 0) continue;
            (hooks?.SendPlayer ?? throw new InvalidOperationException("참가자 가입의 실제 전송 미연결"))(owner, target);
        }

        // 사람 표시가 있는 기록을 새 대상에게 다시 보낸다.
        for (uint player = 1; player <= (uint)MissionPlayers.PlayerCount; player++)
        {
            if ((PlayerRecords[(int)player * PlayerRecordStride + PlayerFlagsOffset] & 2) == 0) continue;
            (hooks?.SendPlayer ?? throw new InvalidOperationException("참가자 가입의 실제 전송 미연결"))(player, owner);
        }
    }

    /// <summary>전투 소유자의 준비 비트를 켠다. 원본 로그인의 Ready 쓰기와 같다.</summary>
    /// <param name="owner">준비된 Player 번호다. 0~8이다.</param>
    /// <remarks>2026-11-12 0.404에서 미션 값 채우기로 추가했다. 0x6e 마스크 packet 송신·방장 관문은 실제 전송과 함께 다음 단위다.</remarks>
    public void MarkReady(uint owner)
    {
        if (owner > (uint)MissionPlayers.PlayerCount)
            throw new ArgumentOutOfRangeException(nameof(owner), "준비 표시의 실제 Player 번호 범위 오류");
        int record = (int)owner * PlayerRecordStride;
        // 준비 비트만 켜고 다른 비트는 보존한다.
        uint flags = (uint)(PlayerRecords[record + PlayerFlagsOffset]
            | ((uint)PlayerRecords[record + PlayerFlagsOffset + 1] << 8)
            | ((uint)PlayerRecords[record + PlayerFlagsOffset + 2] << 16)
            | ((uint)PlayerRecords[record + PlayerFlagsOffset + 3] << 24));
        flags |= PlayerReadyFlag;
        PlayerRecords[record + PlayerFlagsOffset] = (byte)flags;
        PlayerRecords[record + PlayerFlagsOffset + 1] = (byte)(flags >> 8);
        PlayerRecords[record + PlayerFlagsOffset + 2] = (byte)(flags >> 16);
        PlayerRecords[record + PlayerFlagsOffset + 3] = (byte)(flags >> 24);
    }

    /// <summary>준비 비트가 켜진 소유자들의 마스크를 계산한다. 원본 Ready 마스크와 같다.</summary>
    /// <returns>1~8번 중 flags 바이트에 0x40이 있는 소유자 비트 집합이다.</returns>
    /// <remarks>2026-11-12 0.404에서 미션 값 채우기로 추가했다. 실제 0x6e packet 송신은 다음 단위다.</remarks>
    public uint ReadyMask()
    {
        uint mask = 0u;
        // 1~8번의 flags 바이트만 읽는다.
        for (uint owner = 1; owner <= (uint)MissionPlayers.PlayerCount; owner++)
        {
            if ((PlayerRecords[(int)owner * PlayerRecordStride + PlayerFlagsOffset] & 0x40) != 0) mask |= 1u << (int)owner;
        }

        return mask;
    }

    /// <summary>준비 마스크 0x6e packet을 만든다. 원본 로그인의 SendReady 순서와 같다.</summary>
    /// <param name="target">받을 대상이다. 0이면 전체에 뿌린다.</param>
    /// <param name="hooks">도달한 실제 외부 효과다. 방장 관문·전송 효과를 받는다.</param>
    /// <remarks>2026-11-12 0.405에서 미션 값 채우기로 추가했다. packet은 8바이트(01 6e 08 00+마스크 LE)이며,
    /// 방장이 아니면 boss 진단을 낸다. 라이브 시작 흐름 연결은 다음 단위다.</remarks>
    public void SendReady(uint target, PlayerReadyHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        // 방장이 아니면 원본처럼 boss 진단을 낸다.
        if (!hooks.IsBoss)
            (hooks.Assertion ?? throw new InvalidOperationException("준비 packet의 실제 진단 미연결"))("boss");
        // packet 8바이트를 만든다.
        var packet = new byte[8];
        packet[0] = 1;
        packet[1] = 0x6e;
        packet[2] = 8;
        packet[3] = 0;
        uint mask = ReadyMask();
        // 마스크 DWORD를 little endian으로 쓴다.
        for (int index = 0; index < 4; ++index)
            packet[4 + index] = unchecked((byte)(mask >> (8 * index)));
        if (target == 0)
            (hooks.Broadcast ?? throw new InvalidOperationException("준비 packet의 실제 뿌리기 미연결"))(packet);
        else
            (hooks.Send ?? throw new InvalidOperationException("준비 packet의 실제 전송 미연결"))(target, packet);
    }

    /// <summary>첫 로그인의 요새 순서를 기록한다. 원본 로그인의 첫 로그인 분기와 같다.</summary>
    /// <param name="owner">새 요새를 받은 Player 번호다. 0~8이다.</param>
    /// <remarks>2026-11-12 0.420에서 미션 값 채우기로 추가했다. 0x5c에 현재 순서 수·0x60에 풀 예측 커서를 쓰고
    /// 순서 수를 올린 뒤 마지막 소유자를 둔다. 요새 이미지·전송 흐름 연결은 다음 단위다.</remarks>
    public void WriteFortOrder(uint owner)
    {
        if (owner > (uint)MissionPlayers.PlayerCount)
            throw new ArgumentOutOfRangeException(nameof(owner), "요새 순서의 실제 Player 번호 범위 오류");
        int record = (int)owner * PlayerRecordStride;
        // 순서 수 DWORD를 little endian으로 쓴다.
        for (int index = 0; index < 4; ++index)
            PlayerRecords[record + PlayerFortOrderOffset + index] = unchecked((byte)(FortCount >> (8 * index)));
        // 예측 수 DWORD는 풀 예측 커서를 little endian으로 쓴다.
        uint predictable = Pool.PredictableCursor;
        for (int index = 0; index < 4; ++index)
            PlayerRecords[record + PlayerPredictableOffset + index] = unchecked((byte)(predictable >> (8 * index)));
        FortCount++;
        LastLoginPlayer = owner;
    }

    /// <summary>요새 수신 표시를 켠다. 원본 로그인의 수신 표식 쓰기와 같다.</summary>
    /// <param name="owner">요새를 받은 Player 번호다. 0~8이다.</param>
    /// <remarks>2026-11-12 0.420에서 미션 값 채우기로 추가했다. 실제 이미지·시각 packet 흐름은 다음 단위다.</remarks>
    public void WriteFortReceived(uint owner)
    {
        if (owner > (uint)MissionPlayers.PlayerCount)
            throw new ArgumentOutOfRangeException(nameof(owner), "요새 수신의 실제 Player 번호 범위 오류");
        int record = (int)owner * PlayerRecordStride;
        // 수신 표시 DWORD를 little endian으로 쓴다.
        for (int index = 0; index < 4; ++index)
            PlayerRecords[record + PlayerFortReceivedOffset + index] = unchecked((byte)(1u >> (8 * index)));
    }

    /// <summary>전투섬 배정 갈고리의 실제 기록 몸체다. 참가자 기록의 첫 지역(+0x78)에 배정된 섬 번호를 쓴다.</summary>
    /// <param name="owner">섬을 배정받은 Player 번호다. 0~8이다.</param>
    /// <param name="island">배정된 섬 번호다.</param>
    /// <remarks>2026-11-12 0.474에서 MP 전투섬 배정 region 갈고리 live 연결용으로 추가했다. 근거: cpppj `RawCampaignSession.cpp` 3243행 `hooks.region`(범위 밖 9 이상은 `out_of_range`). 단일 미션 시작 흐름에서는 호출하지 않는다 — 단일 미션은 missionWorld=true라 loadWorld 경로를 타서 makeBattleIsland가 돌지 않으며, 첫 지역은 소용돌이→섬 소유자→첫 지역 사슬이 기록한다(R6, 0.477 정정).</remarks>
    public void WriteBattleIslandRegion(uint owner, uint island)
    {
        if (owner > (uint)MissionPlayers.PlayerCount)
            throw new ArgumentOutOfRangeException(nameof(owner), owner, "전투섬 배정의 실제 Player 번호 범위 오류");
        int offset = (int)owner * PlayerRecordStride + PlayerFirstRegionOffset;
        // 섬 번호 DWORD를 little endian으로 쓴다.
        for (int index = 0; index < 4; ++index)
            PlayerRecords[offset + index] = unchecked((byte)(island >> (8 * index)));
    }

    /// <summary>전투섬 배정 갈고리의 실제 Region 대리자를 만든다. 세션 Player 기록에 직접 쓴다.</summary>
    /// <returns>참가자·섬 번호를 받는 Region 갈고리다. 같은 세션 인스턴스를 공유한다.</returns>
    /// <remarks>2026-11-12 0.474에서 추가했다. MP 전투의 `BattleIslandHooks.Region` 자리에 그대로 꽂을 수 있으며 미연결 `RawBattleIsland` 호출자는 이 대리자를 그대로 쓴다.</remarks>
    public Action<uint, uint> BuildBattleIslandRegionHook() => WriteBattleIslandRegion;

    /// <summary>전투 Territory 120바이트에서 전투 소유자의 시작 섬 번호를 푼다. 배치 순서대로 셈한다.</summary>
    /// <param name="territory">20개 Territory(120바이트)다. 미션 요새의 전투 소유자 슬롯 값이다.</param>
    /// <param name="island">배정된 섬 번호다. 고른 영역이 배치 불가면 0이다.</param>
    /// <returns>고른 영역이 배치 가능하면 true, 아니면 false다.</returns>
    /// <remarks>2026-11-12 0.474에서 MP 전투섬 배정용으로 추가했다. 고른 영역은 `RawBattleIsland.SelectBattleTerritory`와 같은 규칙(0x04 첫 영역·없으면 0번)이며 섬 번호는 `RawIslandBuilder.PlaceAll`과 같은 배치 순서(앞선 배치 가능 레코드 수, flags bit0 켜짐·bit1 꺼짐)다. 배치 불가면 127 초기값을 그대로 두려고 false를 돌려준다. 단일 미션 시작 흐름에서는 호출하지 않는다(0.477 정정).</remarks>
    public static bool TryResolveBattleIslandRegion(byte[] territory, out uint island)
    {
        island = 0u;
        if (territory is null || territory.Length < 20 * 6)
        {
            return false;
        }

        int selected = RawBattleIsland.SelectBattleTerritory(territory);
        // 고른 영역의 배치 가능 여부를 PlaceAll과 같은 조건으로 확인하는 검사다.
        byte flags = territory[selected * 6 + 1];
        if ((flags & 1) == 0 || (flags & 2) != 0)
        {
            return false;
        }

        uint placed = 0u;
        // 고른 영역보다 앞선 배치 가능 레코드 수를 세어 섬 번호로 삼는 반복문이다.
        for (int index = 0; index < selected; ++index)
        {
            byte before = territory[index * 6 + 1];
            if ((before & 1) != 0 && (before & 2) == 0)
            {
                placed++;
            }
        }

        island = placed;
        return true;
    }

    /// <summary>전투 소유자 기록에 공유 버퍼의 현재 이름을 덮어쓴다. 원본 월드 적재의 이름 확정 쓰기와 같다.</summary>
    /// <remarks>2026-11-12 0.428에서 미션 값 채우기로 추가했고 0.430에서 공유 버퍼 읽기로 바꿨다. NUL 뒤 stale 꼬리는 보존하므로 영어 "You"는 "You\0pson"이 된다.</remarks>
    public void WriteBattleName()
    {
        int nul = Array.IndexOf(HandleBuffer, (byte)0);
        if (nul < 0)
            throw new ArgumentOutOfRangeException(nameof(HandleBuffer), "전투 이름의 NUL 종료 바이트 누락");
        uint owner = MissionPlayer.BattleOwner;
        if (owner > (uint)MissionPlayers.PlayerCount)
            throw new ArgumentOutOfRangeException(nameof(HandleBuffer), "전투 이름의 실제 Player 번호 범위 오류");
        int record = (int)owner * PlayerRecordStride;
        if (nul + 1 > PlayerNameWidth)
            throw new ArgumentOutOfRangeException(nameof(HandleBuffer), "전투 이름이 기록 폭을 넘는다");
        // 첫 NUL까지만 복사하고 stale 꼬리는 둔다.
        Array.Copy(HandleBuffer, 0, PlayerRecords, record + PlayerNameOffset, nul + 1);
    }

    /// <summary>세션이 센 로그인 요새 순서 수다. 원본 로그인의 fortCount와 같으며 첫 로그인에 0을 둔다.</summary>
    public uint FortCount { get => FortCountBox.Value; private set => FortCountBox.Value = value; }

    /// <summary>세션이 마지막에 새 요새를 받은 Player 번호다. 원본 로그인의 lastLoginPlayer와 같다.</summary>
    public uint LastLoginPlayer { get => LastLoginPlayerBox.Value; private set => LastLoginPlayerBox.Value = value; }

    /// <summary>세션이 공유하는 현재 Player 상태다. Zone 설치가 소유자를 정하고 이름 확정이 전투 소유자를 읽는다.</summary>
    public PlayerWorldState MissionPlayer => Gameplay.Player;

    /// <summary>실제 Client Subscriber의 같은 Handle64BYTE를 빌린다. 독립 조합만 Session별 fallback을 만들며 첫NUL 뒤 꼬리를 보존한다.</summary>
    public byte[] HandleBuffer { get; }

    /// <summary>월드 적재가 읽는 같은 TYPE 프레임 표 개수다. PATCH 188이며 CD 171은 후속 단위에서 잇는다.</summary>
    /// <remarks>2026-11-12 0.436에서 월드 적재 공유 저장소로 추가했다. 실제 타입 적재 단위에서 표를 채운다.</remarks>
    public const int WorldFrameCount = 188;

    /// <summary>월드 적재가 직접 쓰는 현재 Template header 바이트 수다(9×20, RawCampaignWorldLoad와 같은 값).</summary>
    /// <remarks>2026-11-12 0.436에서 월드 적재 공유 저장소로 추가했다.</remarks>
    public const int WorldTemplateBytes = 180;

    /// <summary>빌더·지역 소유·저장이 공유하는 원본 ChunkMap이다. 실제 Client는 장기 Storage의 같은 mode/지도를 빌린다.</summary>
    /// <remarks>독립 조합만 자체 지도를 소유하며 빌린 준비 자료는 생성자에서 초기화하지 않는다.</remarks>
    public ChunkMap World { get; }

    /// <summary>섬 런타임의 같은3204BYTE count/100기록이다. 실제 Client는 정리/저장도 사용하는 장기 물리를 빌린다.</summary>
    /// <remarks>독립 조합만 자체 배열을 소유하며 Session 교체에서 빌린 주소/내용을 유지한다.</remarks>
    public byte[] IslandRecords { get; }

    /// <summary>섬과 FortFinishOwner가 빌리는 같은 장기 모드/거주 구역 타입이다. 독립 조합만 자체 상태를 소유한다.</summary>
    public FortFinishOwnerState IslandModes { get; }

    /// <summary>섬 owner 전파가 읽는 실제 거주 구역 목록이다. 장기 Client의 AssetPostPop/삭제/등록 초기화와 같은 헤더를 빌린다.</summary>
    /// <remarks>독립 조합만 기존 자체 목록을 유지하며 장기 목록의 개수·용량·항목을 복사하지 않는다.</remarks>
    public RawPostPopList IslandResidences { get; }

    /// <summary>섬의 표면 owner 조회가 읽는 현재 Hash0이다. 실제 Client는 Pop/Unpop/정리와 같은 전체 해시를 빌린다.</summary>
    /// <remarks>독립 조합의 기존 입력 지도는 별도로 유지하며 장기 해시를 사본으로 바꾸지 않는다.</remarks>
    public RawSquidHash IslandHash { get; }

    /// <summary>실제 장기 화면과 같은 다시 그리기 주소다. Session 생성/반납에서 값을 초기화하지 않는다.</summary>
    private readonly UIntBox _islandChanged;

    /// <summary>섬 owner 변경이 증가시키는 현재 지도 다시 그리기 값이다. 제품에서는 Kencloud와 직접 공유한다.</summary>
    public uint IslandChanged { get => _islandChanged.Value; set => _islandChanged.Value = value; }

    /// <summary>세션이 소유한 지도 리비전 공유 값이다. 패치판 owner 변경이 1로 둔다.</summary>
    /// <remarks>2026-11-12 0.436에서 월드 적재 공유 저장소로 추가했다. 런타임 갈고리 읽기로 쓴다.</remarks>
    public uint IslandRevision { get => Gameplay.MapRevision.Value; set => Gameplay.MapRevision.Value = value; }

    /// <summary>세션이 소유한 같은 TYPE 프레임 표다. 실제 타입 적재 단위에서 채우기 전까지 빈 표다.</summary>
    /// <remarks>2026-11-12 0.436에서 월드 적재 공유 저장소로 추가했다. 적재 본체 연결은 다음 단위다.</remarks>
    public RiftTypeFrames[] WorldFrames { get; }

    /// <summary>장기 표를 빌린 세션은 최초 자산을 다시 설치하지 않는다.</summary>
    private readonly bool _borrowedWorldFrames;

    /// <summary>현재실제Template manager9개와같은180BYTE다. 월드적재의+8쓰기와State정리가동일물리를사용한다.</summary>
    public byte[] WorldTemplates => Templates.HeaderStorage;

    /// <summary>세션이 소유한 월드 적재 전역이다. 구독자·편집·임무후 상태를 둔다.</summary>
    /// <remarks>2026-11-12 0.436에서 월드 적재 공유 저장소로 추가했다. 적재 본체 연결은 다음 단위다.</remarks>
    public CampaignWorldGlobals WorldGlobals => Gameplay.World;

    /// <summary>세션이 소유한 지형 문자 mapping 전역이다. 초기 지면·경계 타입과 지역 없음 값을 둔다.</summary>
    /// <remarks>2026-11-12 0.444에서 지형 상태 저장소로 추가했다. 바인딩·생성 연결은 다음 단위다.</remarks>
    public TerrainContextGlobals TerrainGlobals { get; } = new();

    /// <summary>실제 Game이 명시한 같은 건설 전역의 현재 배치 상태를 빌리고 독립/부분 조립 입력에서는 지역 상태를 사용한다.</summary>
    /// <remarks>2026-11-12 0.444에서 지형 상태 저장소로 추가했다. 바인딩·생성 연결은 다음 단위다.</remarks>
    public FortRandomPlacementState PlacementState => _placementOwner?.RandomPlacementState() ?? _independentPlacementState;
    /// <summary>Native 단일 배치/지형/Farm이 공유하는 실제 장기 Client owner다.</summary>
    private readonly ClientConstructionGlobals? _placementOwner;
    /// <summary>기존 독립/부분 조립 입력만 사용하는 지역 배치 상태다.</summary>
    private readonly FortRandomPlacementState _independentPlacementState = new();

    /// <summary>세션이 소유한 수명 긴 초기 캐시 상태다. 기본 섬·경계·장식 타입과 지역 없음 값을 둔다.</summary>
    /// <remarks>2026-11-12 0.444에서 지형 상태 저장소로 추가했다. 바인딩·생성 연결은 다음 단위다.</remarks>
    public TerrainStampState StampState { get; } = new();

    /// <summary>세션이 소유한 지형 진단 묶음이다. 연결 전까지 비어 있어 생성 진입을 거부한다.</summary>
    /// <remarks>2026-11-12 0.444에서 지형 상태 저장소로 추가했다. 진단 연결은 생성 단위에서 잇는다.</remarks>
    public NormalTerrainDiagnostics TerrainDiagnostics { get; } = new();

    /// <summary>세션이 소유한 현재 조각 타입 공유 상자다. 바인딩·생성이 매 요청 읽는다.</summary>
    /// <remarks>2026-11-12 0.444에서 지형 상태 저장소로 추가했다. 실제 값 경로는 생성 단위에서 잇는다.</remarks>
    public UIntBox PuzzlePieceBox { get; } = new();

    /// <summary>세션이 소유한 지형 생성 입력 묶음이다. 바인딩 때 군집과 상자를 공유한다.</summary>
    /// <remarks>2026-11-12 0.444에서 지형 상태 저장소로 추가했다. 입력 값 연결과 바인딩은 생성 단위에서 잇는다.</remarks>
    public TerrainGenerationInputs GenerationInputs { get; } = new();

    /// <summary>세션이 소유한 지형 생성 전용 CRT 상태 상자다. 시드 사슬과 지형 소비자가 공유한다.</summary>
    /// <remarks>2026-11-12 0.447에서 난수 상태 저장소로 추가했다. StartMission의 지역 상자를 여기로 승격한다.</remarks>
    /// <summary>세션이 공유하는 CRT 상태 상자다. 지형 소비자와 덤프가 같은 상자를 읽고 쓴다.</summary>
    /// <remarks>2026-11-12 0.464에서 호스트 공유 상자를 잇려고 생성자에서 정하도록 바꿨다. 미션별 상자 교체는 원본에 없다.</remarks>
    public UIntBox TerrainCrt { get; }

    /// <summary>세션이 소유한 게임 보조 장기 전역이다. 생성·밀도·간헐천 여백의 현재 DWORD를 둔다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1830행 terrainAux.</remarks>
    public RawGameAuxState GameAux => Gameplay.GameAux;

    /// <summary>호스트보다 짧은 세션이 빌리는 같은 장기 게임 전역이다.</summary>
    public ClientGameplayGlobals Gameplay { get; }

    /// <summary>State/로그인/Clock/플레어가 공유하는 같은 장기Client 저장소다.</summary>
    public ClientLocalStateGlobals LocalState { get; }

    /// <summary>같은 Client 동기화/실제 Registry와 약한 Source 장부다.</summary>
    public ClientConnectionGlobals Connections { get; }

    /// <summary>사제 조회·후처리·회복이 공유하는 같은 미션 상태다.</summary>
    public Netstorm.Client.Mission.RawPriestWorldState PriestState { get; }

    /// <summary>호스트가 한 번 만든 정적 SID 목록을 미션이 직접 빌린다.</summary>
    public RawStateSidLists SidLists { get; }

    /// <summary>장기 Surface의 현재 모드다. 독립 조합만 미션 전투 기본값을 만든다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 336행 CampaignLinks(battle=true).</remarks>
    public SquidOwnerMode OwnerMode { get; }

    /// <summary>장기 Surface의 현재 다리·섬 전역이다. 독립 조합만 캠페인 기본값을 만든다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 336행 CampaignLinks.</remarks>
    public BridgeConnectState BridgeState { get; }

    /// <summary>같은Client가장기소유하는현재87바이트전투옵션이다. 세션교체는값을초기화하지않는다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj RawMissionBattleOptions(ResetMissionBattleOptions).</remarks>
    public byte[] BattleOptions => Gameplay.BattleOptions;

    /// <summary>실제 Gameplay의 현재 AI checking DWORD를 빌리는 뷰다. 독립 검사만 명시 Set/Bind로 자체 입력을 선택한다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj ClientGameplayGlobals AiDebug().Checking().</remarks>
    public RawCheckingFlag AiChecking { get; } = new();

    /// <summary>세션 장기 전역에서 지형 생성 입력을 묶는다. 원문 terrainGeneration 15종의 세션 소유 결선이다.</summary>
    /// <returns>세션 상자·기록을 공유하는 입력 묶음이다. 같은 인스턴스(GenerationInputs)를 돌려준다.</returns>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1831~1853행.
    /// 건설 PlayerBounds·로그·성장 assertion은 실제 Native 부모가 선택 시 연결한다. 수치 상자는 같은 장기 전역을 직접 빌린다.</remarks>
    public TerrainGenerationInputs BuildTerrainGenerationInputs()
    {
        TerrainGenerationInputs inputs = GenerationInputs;
        inputs.Enabled = new RawCheckingFlag(() => GameAux.TerrainEnabled);
        inputs.Battle = new RawCheckingFlag(() => OwnerMode.Battle);
        inputs.Mission = new RawCheckingFlag(() => BridgeState.Mission);
        inputs.Layout = () => BattleOptions[5];
        inputs.Spacing = () => RawWorldGeyserSpacing.Spacing(BattleOptions[6]);
        inputs.Span = GameAux.WorldGeyserMarginBox;
        inputs.Minimum = GameAux.ArchipelagoMinimumBox;
        inputs.Maximum = GameAux.ArchipelagoMaximumBox;
        inputs.Percent = GameAux.ArchipelagoPercentBox;
        inputs.Archipelago = GameAux.ArchipelagoBox;
        inputs.Subscriber = ReadPlayerSubscriber;
        inputs.Growth.Checking.Bind(() => AiChecking.Read());
        return inputs;
    }

    /// <summary>현재 Player 기록에서 해당 소유자의 구독자 DWORD를 읽는다. 원문처럼 매 반복 다시 선택한다.</summary>
    /// <param name="player">조회할 Player 번호다. 1~8이다.</param>
    /// <returns>해당 기록의 +0x2c 구독자 DWORD다.</returns>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1836~1840행.</remarks>
    private uint ReadPlayerSubscriber(int player)
    {
        if (player < 1 || player > 8 || PlayerRecords.Length < 9 * PlayerRecordStride)
        {
            throw new ArgumentOutOfRangeException(nameof(player), "지형 root의 현재 Player 9 물리 범위 오류");
        }

        int offset = player * PlayerRecordStride + PlayerSubscriberOffset;
        return (uint)(PlayerRecords[offset]
            | ((uint)PlayerRecords[offset + 1] << 8)
            | ((uint)PlayerRecords[offset + 2] << 16)
            | ((uint)PlayerRecords[offset + 3] << 24));
    }

    /// <summary>세션이 소유한 군집 상태다. 입력 바인딩이 같은 군도·확장 상자를 공유한다.</summary>
    /// <remarks>2026-11-12 0.454에서 지형 바인딩 드라이런 조립용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1829행 normal 바인딩의 farm.</remarks>
    public FarmClusterState TerrainFarm { get; } = new();

    /// <summary>세션이 소유한 공통 장부다. SetOwner·Player PostPop·덤프가 같은 통계표를 공유한다.</summary>
    /// <remarks>2026-11-12 0.455에서 Generate 라이브 연결용으로 추가했다. Pop 장부·그래프·집계(totals·totalmade) 연결은 다음 단위다.</remarks>
    public RawPostPopState TerrainBookkeeping { get; }

    /// <summary>지형 Pop 공간 등록의 세션 소유 공장이다. BuildTerrainPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.466에서 지형 Pop 공간 등록 라이브 연결용으로 추가했다. 근거: cpppj MakeTerrainStampWorldHooks의 core.factory와 같은 공장 생성(vtable 포함)이다.</remarks>
    private RawSquidFactory? _terrainFactory;

    /// <summary>지형 Pop 공간 등록에 쓰는 세션 소유 공간 해시다. BuildTerrainPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>실제 Client에서는 IslandHash도 같은 Storage.Hash를 빌린다. 독립 조합의 기존 표면 입력 지도와는 구별한다.</remarks>
    private RawSquidHash? _terrainHash;

    /// <summary>지형 Pop 공간 등록에 쓰는 세션 소유 칸별 점유 바이트 65,536개다. BuildTerrainPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.466에서 추가했다. cpppj core.spots와 같은 배열이며 Unpop 쪽과 공유한다.</remarks>
    private byte[]? _terrainSpots;

    /// <summary>지형 Pop의 SHP 크기 조회용 세션 소유 표시다. BuildTerrainPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.466에서 추가했다. CellWidth/CellHeight를 해시 단계 계산에만 쓰며 실제 출력은 하지 않는다(R5 표시 연결과 별개).</remarks>
    private SquidDisplay? _terrainDisplay;

    /// <summary>지형 Pop 공간 등록의 세션 소유 몸체다. BuildTerrainPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.466에서 추가했다. 표시·파생 효과는 연결하지 않으며 좌표·화면 좌표·spot·체인·레벨·void 해제를 수행한다.</remarks>
    private RawPop? _terrainPop;

    /// <summary>지형 Pop이 읽는 세션 TYPE 표다. BuildTerrainPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.466에서 추가했다. BuildTerrainStampHooks에 준 표와 같은 인스턴스를 둔다.</remarks>
    private IReadOnlyList<OriginalTypeRecord>? _terrainPopTypes;

    /// <summary>지형 Pop이 읽는 세션 표시 셰이프 목록이다. 농지 파이프라인 자료가 같은 인스턴스를 빌린다.</summary>
    /// <remarks>2026-11-18 0.614에서 R4-2 농지 실결선용으로 추가했다. BuildTerrainPopDevices가 보관하며 파이프라인 수명보다 길게 둔다.</remarks>
    private IReadOnlyList<SquidDisplayShape>? _terrainPopShapes;

    /// <summary>세션 Pop 표시의 빈 싱크다. SHP 크기 조회 경로에서는 호출되지 않는다.</summary>
    /// <remarks>2026-11-12 0.466에서 추가했다. 실제 표시는 R5에서 잇는다.</remarks>
    private sealed class NullTerrainDisplaySink : SquidDisplaySink
    {
        /// <summary>억제 여부를 묻는다. 항상 거짓이다.</summary>
        /// <returns>거짓이다.</returns>
        public override bool Suppressed() => false;

        /// <summary>표시 갱신 요청을 버린다. SHP 크기 조회 경로에서는 호출되지 않는다.</summary>
        /// <param name="rect">변경 영역이다.</param>
        /// <param name="flags">전달 플래그다.</param>
        public override void Invalidate(DisplayRect rect, uint flags)
        {
        }
    }

    /// <summary>지형 도장 Pop의 공장·공간·표시 장치를 세션에 연결한다. 연결 전에는 도장 효과가 중립(기록만)으로 동작한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 패치판 188개·CD판 171개여야 한다.</param>
    /// <param name="shapes">같은 순서의 표시 셰이프 목록이다. 타입 개수와 같아야 한다.</param>
    /// <param name="factory">빌릴 외부 공장. null이면 세션 전용으로 만든다. 넘기면 같은 풀 소속이어야 하며 소유자의 바인딩 그대로 쓴다.</param>
    /// <param name="hash">빌릴 외부 공간 해시. null이면 세션 전용으로 만든다. 넘기면 요새 장치와 같은 인스턴스를 공유한다.</param>
    /// <param name="spots">빌릴 외부 점유 지도. null이면 세션 전용으로 만든다. 해시와 함께 넘겨야 하며 WorldCells² 크기여야 한다.</param>
    /// <remarks>2026-11-12 0.466에서 지형 Pop 공간 등록 라이브 연결용으로 추가했다. 근거: cpppj MakeTerrainStampWorldHooks(core.factory·core.hash·core.shapes→FrameSize)의 세션 결선이다.
    /// 0.597에서 저장소 공장 전환용으로 외부 공장 빌림을 추가했다.
    /// 0.598에서 저장소 공간 공유용으로 외부 해시·점유지 빌림을 추가했다.</remarks>
    public void BuildTerrainPopDevices(IReadOnlyList<OriginalTypeRecord> types, List<SquidDisplayShape> shapes, RawSquidFactory? factory = null, RawSquidHash? hash = null, byte[]? spots = null)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(shapes);
        SelectSharedTerrainDevices(types, shapes, ref factory, ref hash, ref spots);
        if (types.Count != OriginalConstructors.TypeCount || shapes.Count != types.Count)
        {
            throw new ArgumentException("지형 Pop 타입·셰이프 목록 크기 오류", nameof(types));
        }
        if (factory is not null && !ReferenceEquals(factory.Pool, Pool))
        {
            throw new ArgumentException("지형 Pop 외부 공장의 풀 불일치", nameof(factory));
        }
        if ((hash is null) != (spots is null))
        {
            throw new ArgumentException("지형 Pop 외부 해시·점유지는 함께 빌린다", nameof(hash));
        }
        if (spots is not null && spots.Length != RawSquidHash.WorldCells * RawSquidHash.WorldCells)
        {
            throw new ArgumentException("지형 Pop 외부 점유지 크기 오류", nameof(spots));
        }
        _terrainFactory = TrackFactoryRuntime(factory ?? new RawSquidFactory(Pool, types));
        if (factory is null)
        {
            BindFactoryHitPoints(_terrainFactory, types);
        }
        _terrainHash = hash ?? new RawSquidHash();
        _terrainSpots = spots ?? new byte[RawSquidHash.WorldCells * RawSquidHash.WorldCells];
        _terrainDisplay = new SquidDisplay(
            Pool.Edition,
            types,
            shapes,
            new NullTerrainDisplaySink(),
            new SquidDisplayView { CameraX = 0, CameraY = 0, Zoom = 65536, Viewport = new DisplayRect(0, 0, 640, 480) });
        _terrainDisplay.ValidateFrameBinding(Pool.Edition, types);
        _terrainPop = new RawPop(Pool, _terrainHash, _terrainSpots);
        _terrainPopTypes = types;
        _terrainPopShapes = shapes;
    }

    /// <summary>지형 Pop 공간 해시를 검사·대조용으로 빌려준다. 장치를 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.466에서 HostTerrainPopTests의 체인·단계 대조용으로 추가했다. 실제 게임 흐름에서는 Pop 내부에서만 쓴다.</remarks>
    public RawSquidHash? TerrainPopHash => _terrainHash;

    /// <summary>지형 Pop 점유 지도를 검사·대조용으로 빌려준다. 장치를 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.466에서 HostTerrainPopTests의 spot 대조용으로 추가했다. Unpop 쪽과 같은 배열을 공유한다.</remarks>
    public byte[]? TerrainPopSpots => _terrainSpots;

    /// <summary>요새 내용물 Form 부착 진단을 검사·대조용으로 빌려준다. 부착 경로 실행 여부를 확인한다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. 원문 진단 복귀 뒤에도 계속 진행하므로 기록만 남긴다.</remarks>
    public IReadOnlyList<string> FortAttachDiagnostics => _fortAttachDiagnostics;

    /// <summary>세션 저장소를 묶은 지형 바인딩이다. 만들기 전까지 null이다.</summary>
    /// <remarks>2026-11-12 0.454에서 지형 바인딩 드라이런 조립용으로 추가했다. Generate 호출 연결은 다음 단위다.</remarks>
    public RawNormalTerrainWorldBinding? TerrainBinding { get; private set; }

    /// <summary>세션 저장소로 지형 바인딩을 조립하고 생성 입력을 묶는다. 원문 normal 바인딩 조립의 세션 소유 결선이다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 패치판 188개·CD판 171개여야 한다.</param>
    /// <param name="diagnostics">원본 진단 묶음이다. 복사해서 가진다.</param>
    /// <param name="islandHooks">섬 런타임의 거주 구역·진단 효과다.</param>
    /// <returns>군집·입력을 묶은 세션 바인딩이다. 같은 인스턴스를 TerrainBinding에 둔다.</returns>
    /// <remarks>2026-11-12 0.454에서 지형 바인딩 드라이런 조립용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1829~1853행.
    /// 바인딩 드라이런까지만 하며 Load.Generate 갈고리·도장 실제 효과 연결은 다음 단위다.</remarks>
    public RawNormalTerrainWorldBinding BuildTerrainBinding(
        IReadOnlyList<OriginalTypeRecord> types,
        NormalTerrainDiagnostics diagnostics,
        IslandRuntimeHooks islandHooks)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(diagnostics);
        ArgumentNullException.ThrowIfNull(islandHooks);
        var binding = new RawNormalTerrainWorldBinding(
            World, BuildIslands(islandHooks), TerrainGlobals, PlacementState, StampState,
            types, Pool, PuzzlePieceBox, WorldFrames, diagnostics);
        PuzzlePieceBox.Value = GameAux.PuzzlePieceType;
        binding.BindGenerationInputs(TerrainFarm, BuildTerrainGenerationInputs());
        TerrainBinding = binding;
        return binding;
    }

    /// <summary>세션 풀·소유자·지역으로 도장 실제 효과를 묶는다. Pop 공간 등록 장치를 연결했으면 실제 Pop을 수행하고, 아니면 기록만 한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. SetOwner·SetRegion이 읽는다.</param>
    /// <returns>세션 저장소를 공유하는 도장 효과다.</returns>
    /// <remarks>2026-11-12 0.455에서 Generate 라이브 연결용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1829행 normal 바인딩의 world 효과.
    /// 0.466에서 BuildTerrainPopDevices 연결 때 실제 Pop(factory 생성·공간 등록)을 수행하도록 바꿨다. 미연결 때는 neutral(기록만)이라 기존 드라이런 검사가 그대로 통과한다.
    /// 군집 배치(place) 효과는 Load 갈고리에서 잇는다.</remarks>
    public TerrainStampHooks BuildTerrainStampHooks(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        var owner = new SquidOwner(Pool, types, TerrainBookkeeping, OwnerMode);
        // 도장도 같은 현재 TYPE를 읽으며 진단이 선택되면 실제 호스트 오류로 전달한다.
        owner.BindDiagnostics(new SquidOwnerDiagnostics
        {
            Types = types,
            Assertion = (expression, file, line) => throw new InvalidOperationException($"도장 Owner 원본 진단: {expression} {file}:{line}"),
        });
        return new TerrainStampHooks
        {
            Create = (type, predictable) =>
            {
                // Pop 장치가 연결됐으면 원문 공장처럼 생성자·가상 표까지 갖춘 슬롯을 만든다. 지형은 예측 영역(1) 할당이다.
                if (_terrainFactory is not null)
                {
                    return _terrainFactory.Create(type, predictable != 0 ? SidAllocation.Predictable : SidAllocation.Client);
                }
                // 원문 공장처럼 두 번째 인자를 풀 할당 flags로 쓴다. 지형은 1(예측 영역 23002~)이다.
                int sid = Pool.Allocate(predictable != 0 ? SidAllocation.Predictable : SidAllocation.Client);
                Span<byte> raw = Pool.AllocatedBytes(sid);
                raw.Clear();
                raw[RawSidPool.StateOffset] = RawSidPool.VoidBit;
                raw[RawSidPool.TypeOffset] = unchecked((byte)type);
                return sid;
            },
            SetOwner = owner.Set,
            Pop = (sid, x, y, flags) => TerrainPopObject(sid, x, y, flags),
            SetRegion = (sid, region) => RawSquidRegion.SetSquidRegion(Pool, types, sid, unchecked((uint)region), unchecked((uint)TerrainGlobals.NoRegion), TerrainDiagnostics.Region),
            ChunkRegion = (x, y) => unchecked((sbyte)World.At(x, y).Island),
            Assertion = TerrainDiagnostics.Stamp,
        };
    }

    /// <summary>지형 Pop 공간 등록의 실제 효과를 수행한다. 도장 후처리와 섬 후처리가 같은 몸체를 공유한다.</summary>
    /// <param name="sid">등록할 오브젝트 번호다.</param>
    /// <param name="x">등록할 월드 x 좌표.</param>
    /// <param name="y">등록할 월드 y 좌표.</param>
    /// <param name="flags">Pop 호출 플래그.</param>
    /// <remarks>2026-11-12 0.466의 도장 Pop 몸체를 0.601에서 섬 후처리와 공유하도록 꺼냈다. 동작은 같다.
    /// 0.602에서 호출 기록을 남긴다. 기록은 풀 바이트·덤프에 영향을 주지 않으며 R4-2 스탬프 실측 발화의 측정 바탕이다.
    /// 0.603에서 분배 Pop으로 교체해 공간 등록 뒤 섬·표면 접두와 장부 집계를 같은 호출에서 실행한다.</remarks>
    private void TerrainPopObject(int sid, float x, float y, uint flags)
    {
        // Pop 장치가 없으면 기록만 한다(드라이런 중립).
        if (_terrainPop is null || _terrainDisplay is null || _terrainPopTypes is null)
        {
            // 호출 자체를 기록하는 반복문이다. 중립 호출도 순서대로 남긴다.
            _terrainPopCalls.Add(FormatTerrainPopCall(sid, x, y, flags, -1, "neutral"));
            return;
        }
        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        byte number = raw[RawSidPool.TypeOffset];
        if (number >= _terrainPopTypes.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "Pop 타입 번호 범위 오류");
        }
        // 원본 SHP 크기로 해시 단계를 정한다. 패치판은 +36 DWORD, CD판은 +34 BYTE 프레임을 읽는다.
        int frame = Pool.Edition == OriginalEdition.Patch1078
            ? unchecked((int)(raw[36] | ((uint)raw[37] << 8) | ((uint)raw[38] << 16) | ((uint)raw[39] << 24)))
            : raw[34];
        float[] size = _terrainDisplay.FrameSize(Pool.Edition, raw, frame);
        RawPopResult result = _terrainPop.Pop(sid, _terrainPopTypes[number], size[0], size[1], x, y, flags);
        // 실제 등록 결과를 기록하는 반복문이다. 풀 바이트에는 영향을 주지 않는다.
        _terrainPopCalls.Add(FormatTerrainPopCall(sid, x, y, flags, number, result.ToString()));
    }

    /// <summary>지형 Pop 호출 기록이다. 순서대로 호출 원문을 둔다. 0.602에서 추가됐다.</summary>
    private readonly List<string> _terrainPopCalls = [];
    /// <summary>단독 임무에서 네트워크 또래 없이 송신한 지형 Pop 기록이다. 덤프에는 영향을 주지 않는다. 0.607에서 추가됐다.</summary>
    private readonly List<(int Sid, uint Flags)> _terrainPopTransmissions = [];

    /// <summary>지형 Pop 호출 기록이다. R4-2 스탬프 실측 발화의 측정 바탕이며 풀 바이트·덤프에 영향을 주지 않는다. 0.602에서 추가됐다.</summary>
    public IReadOnlyList<string> TerrainPopCalls => _terrainPopCalls;

    /// <summary>단독 임무에서 네트워크 또래 없이 송신한 지형 Pop 기록이다. 덤프에는 영향을 주지 않는다. 0.607에서 추가됐다.</summary>
    public IReadOnlyList<(int Sid, uint Flags)> TerrainPopTransmissions => _terrainPopTransmissions;

    /// <summary>지형 Pop 호출 한 줄을 같은 형식으로 만든다. 비트 단위 좌표와 섬 후처리 연결 여부를 둔다.</summary>
    /// <param name="sid">등록한 오브젝트 번호다.</param>
    /// <param name="x">등록한 월드 가로 좌표다.</param>
    /// <param name="y">등록한 월드 세로 좌표다.</param>
    /// <param name="flags">Pop 호출 플래그다.</param>
    /// <param name="type">Pop 타입 번호다. 중립 호출은 -1이다.</param>
    /// <param name="outcome">호출 결과다. 중립은 neutral, 실제 등록은 RawPopResult 이름이다.</param>
    /// <returns>기록 한 줄이다.</returns>
    private string FormatTerrainPopCall(int sid, float x, float y, uint flags, int type, string outcome)
    {
        uint xbits = BitConverter.SingleToUInt32Bits(x);
        uint ybits = BitConverter.SingleToUInt32Bits(y);
        string island = _islandPostPop is null ? "island:missing" : "island:ready";
        return $"pop sid={sid} x={xbits:X8} y={ybits:X8} flags={flags:X8} type={type} {outcome} {island}";
    }

    /// <summary>세션 공간 해시의 0단계 머리를 섬 후처리 지도에 빌리는 보기다. 월드·저장소보다 오래 살 수 없다.</summary>
    /// <remarks>0.601에서 추가했다. `RawSurfaceWorld`의 같은 보기와 같은 읽기 계약이다.</remarks>
    private sealed class SessionHashLevelView(RawSquidHash hash) : IReadOnlyList<ushort>
    {
        /// <summary>지도 한 변의 칸 수(256×256)다.</summary>
        public int Count => hash.Entries(0).Length;

        /// <summary>해당 칸의 머리 번호를 읽는다.</summary>
        /// <param name="index">읽을 칸 번호다.</param>
        public ushort this[int index] => hash.Entries(0)[index];

        /// <summary>머리를 순서대로 열거한다.</summary>
        public IEnumerator<ushort> GetEnumerator()
        {
            for (int index = 0; index < Count; index++)
            {
                yield return this[index];
            }
        }

        /// <summary>머리를 순서대로 열거한다.</summary>
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>세션 소유의 섬 후처리 몸체다. BuildIslandPostPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>0.601에서 R4-2 적재 중 postPop용으로 추가했다. 지면·받침 소유자 스탬프의 실제 몸체다.</remarks>
    private RawIslandPostPop? _islandPostPop;

    /// <summary>세션 섬 후처리 상태다. BuildIslandPostPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>0.604에서 R4-2 적재 깊이 흐름용으로 추가했다. 적재 깊이에 따라 Prefix 프레임 선택이 발화한다.</remarks>
    private IslandPostPopState? _islandPostPopState;
    /// <summary>세션 적재 깊이를 섬 후처리와 공유하는 상자다. SetWorldLoadingDepth가 값을 둔다.</summary>
    /// <remarks>0.604에서 R4-2 적재 깊이 흐름용으로 추가했다. 원본 Storage/Template 깊이 DWORD와 같은 구실이다.</remarks>
    private UIntBox _islandLoadingDepth => _surfaceStorage?.LoadingDepthBox ?? _localWorldLoadingDepth;

    /// <summary>세션 섬 후처리와 연결 순회가 공유하는 소유자 지정 몸체다. BuildIslandPostPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>0.603에서 R4-2 Prefix 실측 발화용으로 추가했다. 섬 후처리와 다리 연결이 같은 Owner를 공유한다.</remarks>
    private SquidOwner? _islandOwner;

    /// <summary>세션 섬 연결 순회가 읽는 이웃 탐색기다. BuildIslandPostPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>0.603에서 R4-2 Prefix 실측 발화용으로 추가했다. 같은 풀·해시·점유지·타입·프레임을 공유한다.</remarks>
    private RawSquidNeighbors? _islandNeighbors;

    /// <summary>세션 섬 후처리 Prefix와 Connect가 공유하는 다리 연결 몸체다. BuildIslandPostPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>0.603에서 R4-2 Prefix 실측 발화용으로 추가했다. `RawSurfaceStorage.ConnectionsExecutor`와 같은 구실이다.</remarks>
    private RawBridgeConnect? _islandConnections;

    /// <summary>세션 지형 Pop의 공통 후처리 분배기다. BuildIslandPostPopDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>0.603에서 R4-2 Prefix 실측 발화용으로 추가했다. 공간 등록 뒤 섬·표면 접두와 장부 집계를 같은 호출에서 실행한다.</remarks>
    private RawPostPop? _terrainPostPop;

    /// <summary>세션 지형의 공간 해제 몸체다. BuildIslandPostPopDevices로 연결하기 전에는 null이다.</summary>
    private RawUnpop? _terrainUnpop;

    /// <summary>세션 지형의 프레임 지정 몸체다. BuildIslandPostPopDevices로 연결하기 전에는 null이다.</summary>
    private SquidFrame? _terrainFrames;

    /// <summary>세션 섬 후처리 진단의 기록이다. 미연결·누락 효과를 검사에서 확인한다.</summary>
    /// <remarks>0.601에서 추가했다. 원본 진단 복귀 뒤에도 계속 진행하므로 기록만 남긴다.</remarks>
    private readonly List<string> _islandPostPopDiagnostics = [];

    /// <summary>세션 섬 후처리의 진단 기록이다. 0.601에서 추가됐다.</summary>
    public IReadOnlyList<string> IslandPostPopDiagnostics => _islandPostPopDiagnostics;

    /// <summary>세션 소유의 섬 후처리 몸체다. 0.601에서 추가됐다.</summary>
    public RawIslandPostPop IslandPostPop => _islandPostPop ?? throw new InvalidOperationException("세션 섬 후처리 미연결");

    /// <summary>세션 섬 연결 순회 몸체다. 0.603에서 추가됐다.</summary>
    public RawBridgeConnect IslandConnections => _islandConnections ?? throw new InvalidOperationException("세션 섬 연결 미연결");

    /// <summary>세션 지형 Pop의 공통 후처리 분배기다. 0.603에서 추가됐다.</summary>
    public RawPostPop TerrainPostPop => _terrainPostPop ?? throw new InvalidOperationException("세션 지형 공통 후처리 미연결");

    /// <summary>세션 섬 후처리 장치를 연결한다. 지형 Pop 장치 뒤에 연결해야 한다(같은 풀·해시·표시를 공유한다).</summary>
    /// <param name="types">같은 실제 TYPE 표다. 패치판 188개여야 한다.</param>
    /// <param name="frames">같은 실제 프레임 표다. 타입 개수와 같아야 한다.</param>
    /// <remarks>0.601에서 R4-2 적재 중 postPop용으로 추가했다. 섬 연결 순회는 R6에서 잇는다.
    /// 0.603에서 연결 순회·지형 공통 후처리 분배를 함께 연결했다. 지형 Pop 호출은 같은 호출에서 접두·장부까지 실행한다.
    /// 0.604에서 적재 깊이 흐름을 함께 연결했다. SetWorldLoadingDepth가 바뀌면 섬 후처리의 프레임 선택 관문이 같은 값을 읽는다.</remarks>
    public void BuildIslandPostPopDevices(IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(frames);
        if (types.Count != OriginalConstructors.TypeCount || frames.Count != types.Count)
        {
            throw new ArgumentException("섬 후처리 타입·프레임 목록 크기 오류", nameof(types));
        }
        if (_terrainFactory is null || _terrainHash is null || _terrainSpots is null || _terrainDisplay is null || _terrainPop is null)
        {
            throw new InvalidOperationException("섬 후처리 장치는 지형 Pop 장치 뒤에 연결해야 한다");
        }
        if (_islandPostPop is not null)
        {
            throw new InvalidOperationException("세션 섬 후처리 중복 연결");
        }
        var owner = new SquidOwner(Pool, types, TerrainBookkeeping, OwnerMode);
        owner.BindDiagnostics(new SquidOwnerDiagnostics
        {
            Types = types,
            Assertion = (expression, file, line) => throw new InvalidOperationException($"섬 후처리 Owner 원본 진단: {expression} {file}:{line}"),
        });
        _islandOwner = owner;
        // 세션 소유의 이웃 탐색기와 다리 연결 스택을 같은 풀·해시·표로 묶는다. 섬 후처리 Prefix와 Connect가 같은 저장소를 공유한다.
        _islandNeighbors = new RawSquidNeighbors(Pool, _terrainHash, _terrainSpots, types, new RiftFrameCodeTables(frames));
        if (Pool.Edition == OriginalEdition.Patch1078)
        {
            _islandNeighbors.BindCurrentTypes(types);
        }
        _islandConnections = new RawBridgeConnect(Pool, _islandNeighbors, BridgeState, new BridgeConnectHooks
        {
            Create = (type, flags) => _terrainFactory!.Create(type, (SidAllocation)flags),
            // 섬 받침·종유석은 가상 소유자 지정이 중립 프레임(8)까지 쓴다. 공통 지정만 부르면 유닛 받침이 1번 색(0)으로 남았다. 2026-12-25 2.468
            SetOwner = RawBridgeConnect.MakeOwnerDispatch(Pool, BridgeState, _islandOwner.Set),
            Pop = (sid, x, y, flags) => TerrainPopObject(sid, x, y, flags),
            SetFrame = (sid, frame, flags) => (_terrainFrames ?? throw new InvalidOperationException("세션 연결 프레임 미연결")).Set(sid, frame, flags),
            NotifySurface = sid => (_fortBuilding ?? throw new InvalidOperationException("세션 연결 표면 통지 미연결(R6)")).NotifySurface(sid),
        });
        // 세션 지형 Pop의 공통 후처리 분배기다. 섬·표면 접두를 같은 세션 장치에 잇고 그 밖의 파생은 R6에서 잇는다.
        _terrainPostPop = TrackPostPopRuntime(new RawPostPop(Pool, types, TerrainBookkeeping, null, sid => _islandConnections.Connect(sid)));
        if (Pool.Edition == OriginalEdition.Patch1078)
        {
            _terrainPostPop.BindCurrentTypes(types);
        }
        _terrainPostPop.SetIslandPrefix((sid, flags) => _islandConnections.IslandPostPopPrefix(sid, flags));
        _terrainPostPop.SetSurfacePrefix((sid, flags) => _islandPostPop!.Prefix(sid, flags));
        // 같은 해시·점유지·표시를 공유하는 분배 Pop으로 교체한다. 공간 등록 뒤 접두·장부가 같은 호출에서 실행된다.
        _terrainPop = new RawPop(Pool, _terrainHash, _terrainSpots, _terrainDisplay, _terrainPostPop);
        _terrainPop.BindDiagnostics(new SquidPopDiagnostics
        {
            Types = types,
            Checking = new RawCheckingFlag(() => AiChecking.Read()),
            Trace = (level, text) => _islandPostPopDiagnostics.Add($"pop-trace:{level}:{text}"),
            Assertion = (expression, file, line) => _islandPostPopDiagnostics.Add($"pop-assert:{expression} {file}:{line}"),
        });
        _terrainPop.BindTransmission((sid, flags) => _terrainPopTransmissions.Add((sid, flags)));
        if (_fortBuilding is not null)
        {
            _terrainPop.SetBuildingSide(_fortBuilding);
        }
        _terrainUnpop = new RawUnpop(Pool, _terrainHash, _terrainSpots, _terrainDisplay);
        _terrainUnpop.BindDiagnostics(new SquidUnpopDiagnostics
        {
            Checking = new RawCheckingFlag(() => AiChecking.Read()),
            Types = types,
            Assertion = (expression, file, line) => _islandPostPopDiagnostics.Add($"unpop-assert:{expression} {file}:{line}"),
        });
        if (_fortBuilding is not null)
        {
            _terrainUnpop.SetBuildingSide(_fortBuilding);
        }
        _terrainFrames = new SquidFrame(Pool, types, SquidFrameBinding.MakeSquidFrameHooks(Pool, types, _terrainDisplay, _terrainUnpop, _terrainPop));
        if (Pool.Edition == OriginalEdition.Patch1078)
        {
            _terrainFrames.BindCurrentTypes(types);
        }
        // 섬 받침 소유자 전파 관문도 같은 Client 의 현재 저장 게임 값을 매번 읽는다(cpppj RawSurfaceWorld.cpp 156행 loadState.sharedSavedGame). (2026-12-23 2.403, DN-MP-08-03)
        _islandPostPopState = new IslandPostPopState { SharedLoadingDepth = _islandLoadingDepth, SavedGameSource = () => LocalState.SavedGame.Value };
        _islandPostPop = new RawIslandPostPop(
            Pool,
            new SessionHashLevelView(_terrainHash),
            types,
            frames,
            BridgeState,
            _islandPostPopState,
            new IslandPostPopHooks
            {
                Objects = new BridgeConnectHooks
                {
                    Create = (type, flags) => _terrainFactory!.Create(type, (SidAllocation)flags),
                    SetOwner = RawBridgeConnect.MakeOwnerDispatch(Pool, BridgeState, owner.Set), // 새 발판도 중립 프레임 8부터 시작한다. 2026-12-25 2.468
                    Pop = (sid, x, y, flags) => TerrainPopObject(sid, x, y, flags),
                },
                Connect = sid => _islandConnections!.Connect(sid),
                FindTypeAt = (x, y, type) => FindTerrainObjectAt(types, x, y, type),
                UpdateDisplay = sid => _terrainDisplay!.Update(Pool.Slot(sid)),
                IncompleteSupport = (missing, noIsland, noStalag) => _islandPostPopDiagnostics.Add($"incomplete:{missing}:{noIsland}:{noStalag}"),
                Assertion = (expression, file, line) => _islandPostPopDiagnostics.Add($"{expression} {file}:{line}"),
                Detail = text => _islandPostPopDiagnostics.Add(text),
            });
    }

    /// <summary>현재 좌표의 typed 점을 같은 일반 finder로 찾는다. 원문 4b1fa0과 같은 순서다.</summary>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="x">찾을 월드 x 좌표.</param>
    /// <param name="y">찾을 월드 y 좌표.</param>
    /// <param name="type">찾을 타입 번호다.</param>
    /// <remarks>0.601에서 추가했다. `RawDaisDeletion.FindTypeAt`과 같은 절삭·시작 단계·첫 일치 규칙이다.</remarks>
    private int FindTerrainObjectAt(IReadOnlyList<OriginalTypeRecord> types, float x, float y, uint type)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y))
        {
            throw new ArgumentOutOfRangeException(nameof(x), "섬 후처리의 typed 조회 비유한 좌표");
        }
        if (type >= (uint)types.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(type), "섬 후처리의 typed 조회 TYPE 범위 오류");
        }
        if (x < -2147483648.0 || x >= 2147483648.0 || y < -2147483648.0 || y >= 2147483648.0)
        {
            throw new ArgumentOutOfRangeException(nameof(x), "섬 후처리의 typed 조회 절삭 범위 오류");
        }
        int cellX = (int)x;
        int cellY = (int)y;
        var finder = new RawSquidFinder(Pool, _terrainHash!, types);
        for (int sid = finder.Begin(new SquidSearchArea(cellX, cellY, cellX, cellY), (types[(int)type].Flags2 & 6u) == 0 ? 1u : 0u);
            sid != 0;
            sid = finder.Next())
        {
            if (Pool.Slot(sid)[RawSidPool.TypeOffset] == type)
            {
                return sid;
            }
        }

        return 0;
    }

    /// <summary>요새 내용물 Form 부착의 세션 소유 몸체다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. 서버 전송은 MP 전송(R6)에서 잇기 전까지 기록만 한다(단독 미션 시작 흐름과 같은 관문).</remarks>
    private RawSquidForms? _fortForms;

    /// <summary>요새 내용물 Form 부착 진단의 세션 소유 기록이다. 부착 경로 실행을 검사에서 확인한다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. 원문 진단 복귀 뒤에도 계속 진행하므로 기록만 남긴다.</remarks>
    private readonly List<string> _fortAttachDiagnostics = [];

    /// <summary>요새 객체 적재의 공장 레벨 저장 몸체다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.630에서 R4-2 공장 초기 레벨용으로 추가했다. 요새 적재 SetState와 공장 업그레이드 SetState가 같은 장기 레벨 몸체를 공유한다. 근거: cpppj RawCampaignAssetBindings.cpp 52·190행의 level 조립과 RawCampaignWorldRuntime.cpp 44행의 setState 결선이다.</remarks>
    private RawSquidLevel? _fortLevel;

    /// <summary>요새 객체 적재의 세션 소유 공장이다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.467에서 요새 객체 live 적재용으로 추가했다. 지형 공장과 같은 풀을 쓰며 서버 할당(0)도 처리한다.</remarks>
    private RawSquidFactory? _fortFactory;

    /// <summary>요새 객체 HP 판정의 세션 소유 보상 몸체다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. 세션 공유 SP 저장소와 지형 장부를 빌린다.</remarks>
    private RawSquidReward? _fortHp;

    /// <summary>실제 요새·사제 회복이 같은 현재 HP 전역을 빌리는 보상 상태다.</summary>
    public SquidRewardState RewardState { get; } = new();

    /// <summary>요새 장치 구성 뒤 같은 실제 HP/보상 처리기를 빌린다.</summary>
    public RawSquidReward Reward => _fortHp ?? throw new InvalidOperationException("세션 실제 HP/보상 미연결");

    /// <summary>지형·요새 공장이 같은 현재 사제TYPE·다이스·약화와 복귀 진단을 읽게 한다.</summary>
    private void BindFactoryHitPoints(RawSquidFactory factory, IReadOnlyList<OriginalTypeRecord> types)
    {
        factory.BindWeakenedMana(GameAux.PriestQuarterHpBox);
        factory.BindHitPointTypes(GameAux.PriestTypeBox, GameAux.DaisTypeBox);
        factory.BindDiagnostics(new()
        {
            Types = types, Checking = new RawCheckingFlag(() => AiChecking.Read()),
            Assertion = (expression, file, line) => throw new InvalidOperationException($"공장 HP 원본 진단: {expression} {file}:{line}"),
        });
    }

    /// <summary>요새 내용물 생성의 세션 소유 몸체다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. 부착은 bound Form 분배로 live 연결하며 서버 전송은 MP 전송(R6)에서 잇는다.</remarks>
    private RawContainedCreate? _fortContained;

    /// <summary>요새 객체 Pop의 건물 옆면·표면 통지 몸체다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. 지형 Pop과 같은 해시·spots를 공유한다(cpppj core.building 대응).</remarks>
    private RawBuildingSpace? _fortBuilding;

    /// <summary>요새 객체 Pop의 세션 소유 몸체다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. 지형 Pop과 같은 해시·spots에 등록한다(cpppj core.pop 공유 대응). 표시·파생은 잇지 않는다.</remarks>
    private RawPop? _fortPop;

    /// <summary>요새 객체 적재의 세션 소유 작업 영역이다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. 미션 적재값(Mission=true·ChaffMode=true, Fort=false·Special=false·Version=0)을 둔다(cpppj RawCampaignSession.cpp 1093행 대응).</remarks>
    private FortObjectLoadState? _fortState;

    /// <summary>로드/저장 양쪽의 같은 현재 판본과 범위를 빌린다.</summary>
    /// <returns>같은 세션 fort 객체 로더가 공유하는 실제 작업 영역이다.</returns>
    /// <remarks>2026-12-10 1.959에서 R6 SL-9d3a 미션 로그인 객체 stream 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.h</c> 591행의 <c>FortObjectSettings</c>
    /// (<c>impl_-&gt;objectState</c> 반환)다. <c>LoadingDepth</c>는 미션 로그인 적재의 바깥 중첩(성공 0·실패 1)을 읽는다.
    /// 사용법: 요새 객체 장치가 연결된 실제 세션에서 로그인 적재 전후의 깊이를 조회한다. 미연결 세션에서는 거부한다.</remarks>
    public FortObjectLoadState FortObjectSettings => _fortState ?? throw new InvalidOperationException("요새 객체 장치 미연결");

    /// <summary>요새 객체 적재의 세션 소유 로더다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.467에서 추가했다. Load(fort, 칸) 한 호출이 전체 20개 Terr+Chaff를 적재한다.</remarks>
    private RawFortObjectLoad? _fortLoader;

    /// <summary>Player 월드(화신) 소유자 지정의 세션 소유 몸체다. BuildFortObjectDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.475에서 Player 월드 갈고리 live 연결용으로 추가했다. 요새 객체와 같은 몸체를 공유한다(근거 cpppj RawCampaignSession.cpp 1239행 core.owner). </remarks>
    private SquidOwner? _playerOwner;

    /// <summary>요새 객체 적재의 공장·공간·HP·내용물 장치를 세션에 연결한다. 지형 Pop 장치 뒤에 연결해야 한다(같은 해시·spots·표시를 공유한다).</summary>
    /// <param name="types">같은 실제 TYPE 표다. 패치판 188개여야 한다.</param>
    /// <param name="frames">같은 실제 프레임 표다. 타입 개수와 같아야 한다.</param>
    /// <param name="factory">빌릴 외부 공장. null이면 세션 전용으로 만든다. 넘기면 같은 풀 소속이어야 하며 소유자의 바인딩 그대로 쓴다.</param>
    /// <param name="building">빌릴 외부 건물 공간. null이면 세션 전용으로 만든다. 넘기면 같은 풀·해시 소속이어야 한다.</param>
    /// <param name="objectState">실제 설치 경로의 모드·직렬화 저장소다. 생략하면 종전 개발용 미션 적재값을 사용한다.</param>
    /// <remarks>2026-11-12 0.467에서 요새 객체 live 적재용으로 추가했다. 근거: cpppj RawCampaignWorldRuntime.cpp 43~53행(객체 갈고리+MakeFortObjectLoadHooks+RawFortObjectLoad)의 세션 결선이다.
    /// FinishOwner는 기록만 하며(R6 거주 배치에서 잇는다), Destroy·VirtualCount·내용물 부착은 미션 적재(Fort=false)에서 도달하지 않으므로 명시 경계로 둔다.
    /// 2026-11-19 0.630에서 SetState를 장기 레벨 몸체에 이었다. 근거: cpppj RawCampaignAssetBindings.cpp 190행이다.
    /// 2026-11-12 0.475에서 소유자 지정 몸체를 Player 월드 갈고리와 공유하려고 `_playerOwner` 필드에 보관한다.
    /// 0.597에서 저장소 공장 전환용으로 외부 공장 빌림을 추가했다.
    /// 0.599에서 저장소 건물 공간 전환용으로 외부 건물 공간 빌림을 추가했다.</remarks>
    public void BuildFortObjectDevices(IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, RawSquidFactory? factory = null, RawBuildingSpace? building = null, FortObjectLoadState? objectState = null)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(frames);
        SelectSharedFortDevices(types, ref factory, ref building);
        if (types.Count != OriginalConstructors.TypeCount || frames.Count != types.Count)
        {
            throw new ArgumentException("요새 객체 타입·프레임 목록 크기 오류", nameof(types));
        }
        if (_terrainHash is null || _terrainSpots is null || _terrainDisplay is null || _terrainPop is null)
        {
            throw new InvalidOperationException("요새 객체 장치는 지형 Pop 장치 뒤에 연결해야 한다");
        }
        if (factory is not null && !ReferenceEquals(factory.Pool, Pool))
        {
            throw new ArgumentException("요새 객체 외부 공장의 풀 불일치", nameof(factory));
        }
        if (building is not null && (!ReferenceEquals(building.Pool, Pool) || !ReferenceEquals(building.Hash, _terrainHash)))
        {
            throw new ArgumentException("요새 객체 외부 건물 공간의 풀·해시 불일치", nameof(building));
        }
        _fortFactory = TrackFactoryRuntime(factory ?? new RawSquidFactory(Pool, types));
        if (factory is null)
        {
            BindFactoryHitPoints(_fortFactory, types);
        }
        RewardState.SharedPriestType = GameAux.PriestTypeBox;
        RewardState.SharedDaisType = GameAux.DaisTypeBox;
        RewardState.SharedPriestQuarterHp = GameAux.PriestQuarterHpBox;
        RewardState.Checking.Bind(() => AiChecking.Read());
        _fortHp = new RawSquidReward(Pool, types, TerrainBookkeeping, RewardState, Sp);
        _fortHp.BindCurrentTypes(types);
        _fortHp.BindPatchWallet(CreditAiWallet);
        _fortHp.BindHitPointDiagnostics((expression, file, line) =>
            throw new InvalidOperationException($"보상 HP 원본 진단: {expression} {file}:{line}"));
        _fortForms = new RawSquidForms(Pool, null, (_, _) => { });
        _fortForms.BindAttach(new FormAttachHooks
        {
            Assertion = (expression, file, line) => _fortAttachDiagnostics.Add($"{expression} {file}:{line}"),
        });
        var containedHooks = new ContainedCreateHooks
        {
            NotifySurface = sid => _fortBuilding!.NotifySurface(sid),
            Attach = AttachWorldContainedForm,
        };
        RawContainedCreate.ConnectFactory(Pool, _fortFactory, containedHooks);
        _fortContained = new RawContainedCreate(Pool, new ContainedCreateState { SharedContainedType = () => Gameplay.ContentFormTypeBox.Value }, containedHooks);
        _fortBuilding = building ?? new RawBuildingSpace(Pool, _terrainHash, types,
            new BuildingSpaceState { IslandType = TerrainGlobals.IslandType, BridgeType = 82 });
        _fortPop = new RawPop(Pool, _terrainHash, _terrainSpots);
        _fortPop.SetBuildingSide(_fortBuilding);
        _fortState = objectState ?? new FortObjectLoadState { Mission = true, ChaffMode = true };
        _fortLevel = new RawSquidLevel(Pool, types, SquidLevelDiagnostics.MakeSquidLevelAssertion(Pool.Edition,
            (expression, file, line) => throw new InvalidOperationException($"요새 레벨 원본 진단: {expression} {file}:{line}")));
        _playerOwner = new SquidOwner(Pool, types, TerrainBookkeeping, OwnerMode);
        // 실제 World와 같은 TYPE를 빌리고 선택된 원문 진단을 현재 호스트 오류 기록으로 전달한다.
        _playerOwner.BindDiagnostics(new SquidOwnerDiagnostics
        {
            Types = types,
            Assertion = (expression, file, line) => throw new InvalidOperationException($"공통 Owner 원본 진단: {expression} {file}:{line}"),
        });
        RawIslandRuntime islands = BuildIslands(new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => { },
            Assertion = _ => { },
        });
        var hooks = new FortObjectLoadHooks
        {
            NotifySurface = sid => _fortBuilding.NotifySurface(sid),
            // 요새 파일의 공장 초기 레벨을 같은 장기 레벨 몸체에 저장하고 기본 표시를 갱신한다.
            // 2026-11-19 0.630에서 R4-2 공장 초기 레벨용으로 이었다. 근거: cpppj RawCampaignAssetBindings.cpp 190행의 SetState와 RawCampaignWorldRuntime.cpp 44행의 setState 결선이다.
            SetState = (sid, value) => SetFortObjectLevel(sid, value),
            // 요새 적재의 소유자 지정은 신전을 만나면 가상 Owner로 분배한다. 도장·사제 경로는 공통 경로를 쓴다.
            // 2026-11-19 0.621에서 R4-2 지역 소유자 확정용으로 바꿨다. 근거: cpppj RawCampaignSession.cpp 3257행의 setOwner 조립이다.
            SetOwner = SetFortObjectOwner,
            HasHitPoints = _fortHp.HasHitPoints,
            MaxHitPoints = _fortHp.MaxHitPoints,
            VirtualCount = _ => throw new InvalidOperationException("Fort 가상 개수 미연결(R6)"),
            Pop = (sid, x, y, flags) =>
            {
                // 실제 몸체가 있는 화신·사제·보호막은 공통 Pop으로 등록한다.
                if (_priests is not null && (_livePostPop!.HandlesPriest(sid) || _livePostPop.HandlesForcefield(sid)))
                {
                    PopWorldObject(sid, x, y, flags);
                    return;
                }
                if (_livePop is not null && _livePostPop is not null && _livePostPop.HandlesPlayer(sid))
                {
                    PopWorldObject(sid, x, y, flags);
                    return;
                }
                // 다리·섬·표면과 공통 지원 타입은 지형 분배 Pop으로 등록한다. 전용 파생이 필요한 종류는 기록만 남긴다.
                // 신전의 투표 목록 등록·섬 소유자·첫 지역은 이 Pop의 정식 후처리(RawAssetPostPop.Vortex)가 한 번 처리한다.
                // 전에는 앞뒤의 임시 등록·분배까지 세 번 실행해 섬을 11번 칠하고 투표 목록에 두 번 올렸다. 2026-12-25 2.468
                if (TryPopFortTerrain(sid, x, y, flags)) return;
                _fortPopSkipped.Add(FormatFortPopSkip(sid, flags, _terrainPostPop is null || _terrainPop is null ? "missing-devices" : "dedicated-r6"));
            },
            Destroy = (_, _) => throw new InvalidOperationException("Fort 파괴 미연결(R6)"),
            CreateContent = _fortContained.Create,
            ChunkRegion = (x, y) => unchecked((sbyte)World.At(x, y).Island),
            TerritoryAllowed = (region, territoryOwner, territory) => islands.Matches(region, unchecked((int)territoryOwner), territory),
            LoadingDepthChanged = SetWorldLoadingDepth,
            FinishOwner = _ => { },
        };
        RawFortObjectLoad.MakeFortObjectLoadHooks(Pool, _fortFactory, _fortHp, _fortContained, hooks);
        _fortLoader = new RawFortObjectLoad(Pool, _terrainHash, types, frames, Game, _fortState, hooks);
    }

    /// <summary>요새 파일의 공장 초기 레벨을 저장하고 기본 표시를 갱신한다.</summary>
    /// <param name="sid">레벨을 쓸 슬롯 번호다.</param>
    /// <param name="value">쓸 레벨 값이다. 0~7이어야 한다.</param>
    /// <remarks>2026-11-19 0.630에서 R4-2 공장 초기 레벨용으로 추가했다. 근거: cpppj RawCampaignAssetBindings.cpp 190행의 SetState(공장 가상84 저장 뒤 가상88 표시 갱신)다. 공장 업그레이드·정기 경로와 같은 몸체를 공유한다.</remarks>
    public void SetFortObjectLevel(int sid, uint value)
    {
        RawSquidLevel level = _fortLevel ?? throw new InvalidOperationException("요새 레벨 몸체 미연결");
        SquidDisplay display = _terrainDisplay ?? throw new InvalidOperationException("요새 레벨 표시 미연결");
        level.Set(sid, value);
        display.Update(Pool.Slot(sid));
    }

    /// <summary>요새 적재·공장 업그레이드가 공유하는 장기 레벨 몸체다.</summary>
    /// <returns>연결 뒤 장기 레벨 몸체다.</returns>
    /// <remarks>2026-11-19 0.630에서 추가했다. L1에서 적재 레벨 저장 경로를 대조할 때 쓴다.</remarks>
    public RawSquidLevel FortLevel => _fortLevel ?? throw new InvalidOperationException("요새 레벨 몸체 미연결");

    /// <summary>적재한 FortTemplate의 객체를 실제 로더로 풀에 만든다. 장치 연결 전에 호출하면 거부한다.</summary>
    /// <param name="fort">객체를 읽을 FortTemplate다.</param>
    /// <param name="slot">미션 Template 칸 번호다. 1~8이면 기본 소유자로 쓴다.</param>
    /// <remarks>2026-11-12 0.467에서 요새 객체 live 적재용으로 추가했다. Generate 뒤 Objects 순서에서 부른다.</remarks>
    /// <summary>지형 분배 Pop으로 잇지 않고 기록만 남긴 요새 Pop 호출이다. R6 파생 본체 대기 목록이다. 0.607에서 추가됐다.</summary>
    private readonly List<string> _fortPopSkipped = [];

    /// <summary>지형 분배 Pop으로 잇지 않고 기록만 남긴 요새 Pop 호출이다. R6 파생 본체 대기 목록이며 풀 바이트에 영향을 주지 않는다. 0.607에서 추가됐다.</summary>
    public IReadOnlyList<string> FortPopSkips => _fortPopSkipped;

    /// <summary>요새 객체가 소용돌이(신전) 종류인지 가린다. 지역 투표·가상 Owner 분배 대상만 고른다.</summary>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="sid">가릴 오브젝트 번호다.</param>
    /// <returns>지역 장치가 연결됐고 신전 종류이면 참이다.</returns>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. 적재 갈고리와 분배 관문이 같은 판정을 공유한다.</remarks>
    private bool IsRegionTempleType(IReadOnlyList<OriginalTypeRecord> types, int sid)
    {
        if (_regionOwnership is null || _regionTemples is null || _regionVortex is null)
        {
            return false;
        }

        uint number = Pool.Slot(sid)[RawSidPool.TypeOffset];
        return number < (uint)types.Count && (types[(int)number].Flags2 & TypeFlag2.Vortex) != 0;
    }

    /// <summary>요새 객체를 다리·섬·표면 분배 또는 공통 후처리로 등록한다. 전용 파생이 필요하면 거짓을 돌려준다.</summary>
    /// <param name="sid">등록할 오브젝트 번호다.</param>
    /// <param name="x">등록할 월드 가로 좌표다.</param>
    /// <param name="y">등록할 월드 세로 좌표다.</param>
    /// <param name="flags">Pop 호출 플래그다.</param>
    /// <returns>지형 분배 Pop으로 등록했으면 참이다. 전용 파생(R6)이나 장치 미연결이면 거짓이다.</returns>
    /// <remarks>0.607에서 R4-2 요새 일반 Pop 결선용으로 추가했다. 분배 본문의 분기 순서와 같은 판정이며 풀·공간을 바꾸기 전에 가린다.
    /// 2026-11-19 0.622에서 전용 자산 본체가 연결된 신전을 지형 분배로 이었다. 근거: cpppj RawCampaignAssetBindings.cpp 181행의 SetAssetPostPop 등록이다.</remarks>
    private bool TryPopFortTerrain(int sid, float x, float y, uint flags)
    {
        // 분배 장치나 그래프 관문이 없으면 기록 경로로 돌린다.
        if (_terrainPostPop is null || _terrainPop is null)
        {
            return false;
        }
        uint vtable = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid));
        // 전용 자산 본체가 연결된 신전은 지형 분배 Pop으로 등록한다. 다른 전용 파생은 R6 본체를 기다린다.
        if (_vortexAssetPostPop is not null && _terrainDisplay is not null && _terrainPopTypes is { Count: > 0 } popTypes && IsRegionTempleType(popTypes, sid))
        {
            TerrainPopObject(sid, x, y, flags);
            return true;
        }
        // 공장 본체가 연결된 Factory/wrapper는 지형 분배 Pop으로 등록한다. 공통 깊이는 공장 몸체가 한 번 줄인다.
        if (_factoryPostPop is not null && _factoryPostPop.Handles(sid))
        {
            TerrainPopObject(sid, x, y, flags);
            return true;
        }
        // 간헐천 전용 자산 본체가 연결된 Geyser는 지형 분배 Pop으로 등록한다. 전용 파생 검사를 피하려고 공장·신전 다음에 둔다.
        // 2026-11-19 0.634에서 R4-4 간헐천 Pop용으로 추가했다. 근거: cpppj RawSurfaceStorage.cpp 236행의 GeyserPostPop 분배다.
        if (_vortexAssetPostPop is not null && IsGeyserVtable(Pool.Slot(sid)))
        {
            TerrainPopObject(sid, x, y, flags);
            return true;
        }
        // 거주 구역 전용 자산 본체가 연결된 Residence는 지형 분배 Pop으로 등록한다. 다른 전용 파생은 R6 본체를 기다린다.
        // 2026-11-19 0.635에서 R4-4 거주 구역 Pop용으로 추가했다. 근거: cpppj RawSurfaceStorage.cpp의 자산 분배다.
        if (_vortexAssetPostPop is not null && IsResidenceVtable(Pool.Slot(sid)))
        {
            TerrainPopObject(sid, x, y, flags);
            return true;
        }
        // 썬 바리케이드 전용 펜스 본체가 연결된 Fence는 지형 분배 Pop으로 등록한다. 다른 전용 파생은 R6 본체를 기다린다.
        // 2026-11-19 0.636에서 R4-4 펜스 Pop용으로 추가했다. 근거: cpppj RawSurfaceStorage.cpp의 자산 분배와 DefaultResourcePostPop의 펜스 분기다.
        if (_fencePostPop is not null && IsFenceVtable(Pool.Slot(sid)))
        {
            TerrainPopObject(sid, x, y, flags);
            return true;
        }
        // Dude 전용 후처리 본체가 연결된 Dude는 지형 분배 Pop으로 등록한다. idle·등록·I 프레임은 전용 몸체가 처리한다.
        // 1.038에서 WP-4b Dude 전용 PostPop용으로 추가했다. 근거: cpppj RawSurfaceStorage.cpp 233행의 DudePostPop 분기다.
        if (_dudePostPop is not null && _dudePostPop.Handles(sid))
        {
            TerrainPopObject(sid, x, y, flags);
            return true;
        }
        // 현재 분배기에 실제 파생 몸체가 설치된 Asset·Carrier·buried 등은 같은 Pop으로 배치한다.
        // 좌표·공간 등록 뒤 선택된 전체 후처리가 공통 장부를 한 번 실행하며 미설치 몸체는 아래에서 거부한다.
        if (_terrainPostPop.HandlesDerived(sid) || _terrainPostPop.HandlesDefaultResource(sid))
        {
            TerrainPopObject(sid, x, y, flags);
            return true;
        }
        // 전용 파생 후처리가 필요한 종류는 R6 본체를 기다린다.
        if (RawPostPop.RequiresDedicatedPostPop(Pool, sid))
        {
            return false;
        }
        // 다리·섬·표면 분기와 공통 지원 표만 지형 분배로 등록한다. 그 밖은 지원표 거부로 기록한다.
        if (!_terrainPostPop.HandlesBridge(sid) && !_terrainPostPop.HandlesIsland(sid) && !_terrainPostPop.HandlesSurface(sid)
            && !OriginalPopDisplay.Supports(Pool.Edition, vtable, flags))
        {
            return false;
        }
        TerrainPopObject(sid, x, y, flags);
        return true;
    }

    /// <summary>요새 Pop 건너뜀 한 줄을 같은 형식으로 만든다.</summary>
    /// <param name="sid">건너뛴 오브젝트 번호다.</param>
    /// <param name="flags">Pop 호출 플래그다.</param>
    /// <param name="reason">건너뛴 이유다. 파생 본체 대기는 dedicated-r6, 장치 미연결은 missing-devices다.</param>
    /// <returns>기록 한 줄이다.</returns>
    private string FormatFortPopSkip(int sid, uint flags, string reason)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        return $"skip sid={sid} type={raw[RawSidPool.TypeOffset]} vtable={BinaryPrimitives.ReadUInt32LittleEndian(raw):X8} flags={flags:X8} {reason}";
    }

    public void LoadFortObjects(FortTemplate fort, uint slot)
    {
        ArgumentNullException.ThrowIfNull(fort);
        if (_fortLoader is null)
        {
            throw new InvalidOperationException("요새 객체 장치가 연결되지 않았다");
        }
        _fortLoader.Load(fort, unchecked((int)slot));
    }


    /// <summary>같은 실제 Player·Pop·정기 프로세스를 조립하고 월드 적재에 넘길 갈고리를 반환한다.</summary>
    /// <returns>세션 수명 동안 같은 Player 몸체와 함께 쓰는 갈고리다.</returns>
    public PlayerWorldHooks BuildPlayerWorldHooks() => BindLivePlayerWorld();

    /// <summary>월드 그래프 재구성의 세션 소유 엔진이다. BuildWorldGraphDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-12 0.470에서 그래프 live 재구성용으로 추가했다. 근거: cpppj RawCampaignWorldRuntime.cpp 65·83행(core.graph 공유 엔진)의 세션 결선이다.</remarks>
    private RawGraph? _worldGraph;

    /// <summary>월드 적재 그래프 재구성 장치를 세션에 연결한다. 연결 전에는 재구성 요청이 거부된다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 패치판 188개·CD판 171개여야 한다.</param>
    /// <remarks>2026-11-12 0.470에서 그래프 live 재구성용으로 추가했다. 지형 Pop 장치의 해시·점유 지도(core.hash·core.spots 구실)와 채운 WorldFrames를 그대로 쓰며, ResetTable은 cpppj 적재 경로에서도 호출되지 않아 연결하지 않는다.
    /// 2026-11-12 0.476에서 엔진 표를 세션 설치와 같은 ResetTable 초기 상태에 둔다(근거 cpppj 저장소 Graph가 Acquire 때 ResetTable한 표를 엔진이 빌리는 구조, RawSurfaceWorld.cpp 161행). 초기화 없이 Rebuild하면 빈 표의 임시 번호 0이 기존 graph-0과 충돌해 큰 맵에서 번호가 소진된다.</remarks>
    public void BuildWorldGraphDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (types.Count != OriginalConstructors.TypeCount)
        {
            throw new ArgumentException("월드 그래프 타입 목록 크기 오류", nameof(types));
        }
        if (_terrainHash is null || _terrainSpots is null)
        {
            throw new InvalidOperationException("월드 그래프 장치는 지형 Pop 장치 뒤에 연결해야 한다");
        }
        if (_surfaceStorage is not null)
        {
            if (!ReferenceEquals(types, _surfaceStorage.Types)) throw new ArgumentException("공유 Graph의 실제 TYPE 소유자 불일치", nameof(types));
            _worldGraph = _surfaceStorage.GraphExecutor();
            return;
        }
        // 월드 프레임(RiftFrameCode 바이트 4개)을 그래프 엔진(FrameCode 문자·정수·플래그)으로 옮기는 반복문이다. 플래그 비트는 양쪽이 같다(fringe 0x01·hard 0x40).
        var frames = new List<IReadOnlyList<FrameCode>>(WorldFrames.Length);
        for (int index = 0; index < WorldFrames.Length; ++index)
        {
            var codes = new List<FrameCode>(WorldFrames[index].Codes.Count);
            for (int code = 0; code < WorldFrames[index].Codes.Count; ++code)
            {
                RiftFrameCode source = WorldFrames[index].Codes[code];
                codes.Add(new FrameCode((char)source.Side, (char)source.Variant, source.Number, (FrameCodeFlags)source.Flags));
            }
            frames.Add(codes);
        }
        _worldGraph = new RawGraph(Pool, _terrainHash, _terrainSpots, types, null, null, frames);
        _worldGraph.ResetTable();
    }

    /// <summary>월드 그래프를 다시 구성하고 세션 표 저장소로 결과를 옮긴다. 장치 연결 전에 호출하면 거부한다.</summary>
    /// <param name="mode">참이면 전체 초기화 재구성, 거짓이면 무효 번호 수집이다.</param>
    /// <remarks>2026-11-12 0.470에서 그래프 live 재구성용으로 추가했다. 적재 흐름의 territory·campaign 갈고리가 mode 거짓으로 부른다. 난수를 소비하지 않으며 슬롯 그래프 바이트·표·스택만 바꾼다.</remarks>
    /// <summary>세션 지형 공용 후처리와 Pop에 월드 그래프 엔진을 연결한다. 섬 후처리·그래프 장치 뒤에 연결해야 한다.</summary>
    /// <param name="requireBuildingSide">참이면 건물 옆면이 없을 때 거부한다. 거짓이면 요새 장치 없이도 결선한다.</param>
    /// <remarks>0.605에서 R4-2 그래프 per-Pop 번호 부여용으로 추가했다. 같은 해시·점유지·표시·장부를 공유하는 분배 Pop을 그래프 엔진과 함께 다시 묶고 공용 후처리의 그래프 관문을 연다.
    /// 섬·표면 접두와 다리 연결은 같은 세션 장치를 그대로 잇는다. 건물 옆면은 요새 장치가 있을 때만 잇는다.</remarks>
    public void WireTerrainPostPopGraph(bool requireBuildingSide = false)
    {
        if (_terrainPostPop is null || _terrainPop is null || _terrainHash is null || _terrainSpots is null
            || _terrainDisplay is null || _terrainPopTypes is null || _worldGraph is null
            || _islandConnections is null || _islandPostPop is null)
        {
            throw new InvalidOperationException("지형 그래프 결선은 섬 후처리·그래프 장치 뒤에 연결해야 한다");
        }
        if (requireBuildingSide && _fortBuilding is null)
        {
            throw new InvalidOperationException("지형 그래프 결선에 건물 공간 장치가 없다");
        }
        // 교체 전 실제 쌍을 보관해 같은 세션의 미니맵 대여만 새 실행기로 옮긴다.
        RawPop previousTerrainPop = _terrainPop;
        RawUnpop? previousTerrainUnpop = _terrainUnpop;
        if (Pool.Edition == OriginalEdition.Patch1078)
        {
            _worldGraph.BindCurrentTypes(_terrainPopTypes);
        }
        if (_surfaceStorage is null) _worldGraph.BindDiagnostics(new GraphDiagnostics
        {
            Checking = new RawCheckingFlag(() => AiChecking.Read()),
            Assertion = (expression, file, line) => throw new InvalidOperationException($"세션 그래프 원본 진단: {expression} {file}:{line}"),
        });
        _terrainPostPop = TrackPostPopRuntime(new RawPostPop(Pool, _terrainPopTypes, TerrainBookkeeping, _worldGraph, sid => _islandConnections.Connect(sid)));
        if (Pool.Edition == OriginalEdition.Patch1078)
        {
            _terrainPostPop.BindCurrentTypes(_terrainPopTypes);
        }
        _terrainPostPop.SetIslandPrefix((sid, flags) => _islandConnections.IslandPostPopPrefix(sid, flags));
        _terrainPostPop.SetSurfacePrefix((sid, flags) => _islandPostPop.Prefix(sid, flags));
        BindTerrainCarrierPostPop();
        // 그래프 결선 전에 연결된 크랩 후처리도 새 지형 분배기에 그대로 잇는다.
        if (_worldCarrierStealPostPop is not null) _terrainPostPop.SetCarrierStealPostPop(_worldCarrierStealPostPop);
        _terrainPop = new RawPop(Pool, _terrainHash, _terrainSpots, _terrainDisplay, _terrainPostPop);
        _terrainPop.BindDiagnostics(new SquidPopDiagnostics
        {
            Types = _terrainPopTypes,
            Checking = new RawCheckingFlag(() => AiChecking.Read()),
            Trace = (level, text) => _islandPostPopDiagnostics.Add($"pop-trace:{level}:{text}"),
            Assertion = (expression, file, line) => _islandPostPopDiagnostics.Add($"pop-assert:{expression} {file}:{line}"),
        });
        _terrainPop.BindTransmission((sid, flags) => _terrainPopTransmissions.Add((sid, flags)));
        if (_fortBuilding is not null)
        {
            _terrainPop.SetBuildingSide(_fortBuilding);
        }
        _terrainUnpop = new RawUnpop(Pool, _terrainHash, _terrainSpots, _terrainDisplay);
        _terrainUnpop.BindDiagnostics(new SquidUnpopDiagnostics
        {
            Checking = new RawCheckingFlag(() => AiChecking.Read()),
            Types = _terrainPopTypes,
            Assertion = (expression, file, line) => _islandPostPopDiagnostics.Add($"unpop-assert:{expression} {file}:{line}"),
        });
        if (_fortBuilding is not null)
        {
            _terrainUnpop.SetBuildingSide(_fortBuilding);
        }
        _terrainFrames = new SquidFrame(Pool, _terrainPopTypes, SquidFrameBinding.MakeSquidFrameHooks(Pool, _terrainPopTypes, _terrainDisplay, _terrainUnpop, _terrainPop));
        if (Pool.Edition == OriginalEdition.Patch1078)
        {
            _terrainFrames.BindCurrentTypes(_terrainPopTypes);
        }
        TerrainBookkeeping.GraphsEnabled = true;
        if (previousTerrainUnpop is not null) RebindMinimapTerrain(previousTerrainPop, previousTerrainUnpop);
    }

    /// <summary>세션 지형 공용 후처리와 같은 풀을 쓰는 운반체·피해 몸체다. WireTerrainPostPopGraph에서 연결한다.</summary>
    /// <remarks>2026-11-18 0.608에서 R4-2 농지 배치 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1856행의 MakeNormalTerrainFarmWorldHooks와 RawNormalTerrainWorldBinding.cpp 40행의 SetCarrierPostPop 결선이다.
    /// 농지 지면 교체(타입 121, Damageable 가상표)의 Repop이 공통 경로 대신 전용 Damageable 몸체로 분배되게 한다.</remarks>
    private RawCarrierPostPop? _terrainCarrierPostPop;

    /// <summary>지형 분배 Pop의 운반체·피해 파생을 실제 몸체에 연결한다. 농지 Repop의 Damageable 분배가 미복원으로 멈추지 않게 한다.</summary>
    /// <remarks>2026-11-18 0.608에서 추가했다. 검증·공통 몸체는 같은 공용 후처리(@base)에 위임하며, +0xCC 확인·지면 갱신은 농지 스코프에서 도달할 수 없어 미연결로 둔다(도달하면 실패로 드러난다).</remarks>
    private void BindTerrainCarrierPostPop()
    {
        if (_terrainPostPop is null || _terrainPopTypes is null)
        {
            throw new InvalidOperationException("지형 운반체 몸체는 지형 공용 후처리 뒤에 연결해야 한다");
        }
        var hooks = RawCarrierPostPop.MakeCarrierPostPopHooks(
            Pool,
            _terrainPostPop,
            _ => throw new InvalidOperationException("지형 운반체 +0xCC 확인 미연결(Damageable 직접 호출 경로에서 도달 불가)"),
            (_, _, _) => throw new InvalidOperationException("지형 지면 소유자 갱신 미연결(농지 121에는 갱신 비트가 없다)"));
        _terrainCarrierPostPop = new RawCarrierPostPop(Pool, _terrainPopTypes, new CarrierPostPopState(), hooks);
        _terrainPostPop.SetCarrierPostPop(_terrainCarrierPostPop);
    }

    /// <summary>농지 단일 배치의 월드 효과 여섯 갈고리를 세션 장치에 연결한다. 배치·생성·HP 다섯 갈고리는 파이프라인·공장·보상 실결선기에 위임한다.</summary>
    /// <param name="islands">바인딩과 같은 섬 런타임이다. 지역 소유자를 같은 목록에서 읽는다.</param>
    /// <param name="placement">같은 월드의 실제 배치 파이프라인이다.</param>
    /// <param name="hp">같은 월드의 실제 HP 조회다.</param>
    /// <returns>월드 효과가 연결된 훅 묶음이다.</returns>
    /// <exception cref="InvalidOperationException">농지 배치의 지형 장치 미연결.</exception>
    /// <exception cref="ArgumentException">농지 월드훅 SID 풀 불일치.</exception>
    /// <remarks>2026-11-18 0.613에서 R4-2 농지 잔여의 MayPlace 실결선용으로 추가했다. 근거: cpppj/src/client/RawNormalTerrainWorldBinding.cpp 11행의 MakeNormalTerrainFarmWorldHooks다.</remarks>
    public FortRandomPlacementHooks MakeFarmWorldHooks(RawIslandRuntime islands, RawCanonPlacementPipeline placement, RawSquidReward hp)
    {
        ArgumentNullException.ThrowIfNull(islands);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentNullException.ThrowIfNull(hp);
        RawSquidFactory factory = _terrainFactory ?? throw new InvalidOperationException("농지 배치 지형 공장 미연결");
        RawUnpop unpop = _terrainUnpop ?? throw new InvalidOperationException("농지 배치 지형 공간 해제 미연결");
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("농지 배치 지형 TYPE 미연결");
        SquidOwner owner = _islandOwner ?? throw new InvalidOperationException("농지 배치 섬 소유자 미연결");
        if (!ReferenceEquals(Pool, islands.Pool()) || !ReferenceEquals(Pool, placement.Pool) || !ReferenceEquals(Pool, factory.Pool) || !ReferenceEquals(Pool, hp.Pool))
        {
            throw new ArgumentException("농지 월드훅 SID 풀 불일치");
        }

        FortRandomPlacementHooks hooks = RawFortRandomPlacement.MakeFortRandomPlacementHooks(Pool, placement, factory, hp, new FortRandomPlacementHooks());
        hooks.ChunkRegion = (x, y) => unchecked((sbyte)World.At(x, y).Island);
        hooks.RegionOwner = region => islands.Owner(region);
        hooks.SetOwner = RawBridgeConnect.MakeOwnerDispatch(Pool, BridgeState, owner.Set);
        hooks.Unpop = (sid, flags) => unpop.Unpop(sid, types[Pool.Slot(sid)[RawSidPool.TypeOffset]], flags);
        hooks.Repop = (sid, flags) =>
        {
            ReadOnlySpan<byte> raw = Pool.Slot(sid);
            float x = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[14..]));
            float y = BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[18..]));
            TerrainPopObject(sid, x, y, flags);
        };
        hooks.Pop = (sid, x, y, flags) => TerrainPopObject(sid, x, y, flags);
        return hooks;
    }

    /// <summary>농지 파이프라인이 읽는 세션 소유 상태다. BuildFarmPlacementDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.614에서 R4-2 농지 실결선용으로 추가했다. 같은 인스턴스를 파이프라인이 빌리며 수명은 세션이 진다.</remarks>
    private CanonPlacementPipelineState? _farmPipelineState;

    /// <summary>농지 파이프라인의 별도 추가 목록이다. BuildFarmPlacementDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. 적재 스코프에서는 비어 있으며 R6의 실제 앵커 추가 연결은 다음 단위에서 잇는다.</remarks>
    private RawPostPopList? _farmAdditional;

    /// <summary>농지 파이프라인의 내용물 찾기 상태다. BuildFarmPlacementDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. 적재 스코프에서는 기본값이며 실제 boss 결선은 R6에서 잇는다.</remarks>
    private ContainedFinderState? _farmContained;

    /// <summary>농지 파이프라인의 섬 지역 목록이다. BuildFarmPlacementDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. 농지 타입(121)은 소용돌이 제한을 읽지 않으므로 비어 있으며 R4-6의 실제 제한·존재 결선은 다음 단위에서 잇는다.</remarks>
    private List<CanonPlacementIslandRegion>? _farmRegions;

    /// <summary>농지 파이프라인이 읽는 타입별 프레임 자료다. BuildFarmPlacementDevices가 정의에서 만든다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. 자산 번호 70+적재 순서의 FrameTable과 기본 프레임을 둔다.</remarks>
    private PriestPlainCanonType[]? _farmFrames;

    /// <summary>농지 파이프라인이 읽는 타입별 핫스폿 자료다. BuildFarmPlacementDevices가 타입 표에서 만든다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. TYPE 정의 기준점과 같은 값을 둔다.</remarks>
    private PriestTypeHotspot[]? _farmHotspots;

    /// <summary>농지 파이프라인 입력 묶음이다. BuildFarmPlacementDevices가 세션 장치를 공유해 만든다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. 같은 인스턴스를 파이프라인이 빌린다.</remarks>
    private CanonPlacementPipelineData? _farmPipelineData;

    /// <summary>농지 단일 배치의 실제 판단 파이프라인이다. BuildFarmPlacementDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. 근거: cpppj RawCampaignSession.cpp 1827행의 적재 파이프라인 조립이다.</remarks>
    private RawCanonPlacementPipeline? _farmPipeline;

    /// <summary>농지 단일 배치 몸체다. BuildFarmPlacementDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. MakeFarmWorldHooks의 여섯 갈고리와 실결선 다섯 갈고리를 공유한다.</remarks>
    private RawFortRandomPlacement? _farmSingle;

    /// <summary>농지 군집 몸체다. BuildFarmPlacementDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.614에서 추가했다. 근거: cpppj RawNormalTerrainWorldBinding.cpp 38행의 farms_ 조립이다.</remarks>
    private RawFarmCluster? _farmCluster;

    /// <summary>농지 파이프라인·단일·군집을 세션 장치에 연결한다. Generate 현장의 빈 place를 실제 배치로 바꾼다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="definitions">로딩 순서와 같은 타입 정의 목록이다. 프레임·패턴 번호를 만든다.</param>
    /// <param name="shapes">같은 순서의 표시 셰이프 목록이다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">농지 배치의 지형·요새·바인딩 장치 미연결.</exception>
    /// <exception cref="ArgumentException">농지 파이프라인 자료·풀 불일치.</exception>
    /// <remarks>2026-11-18 0.614에서 R4-2 농지 잔여의 Generate 실결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1826~1858행과 RawNormalTerrainWorldBinding.cpp 36~40행이다. 동맹·충돌·추가·내용물의 실제 게임 값과 섬 제한·존재·첫 지역·정기 처리는 R4-6·R6에서 잇는다.</remarks>
    public void BuildFarmPlacementDevices(IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, IReadOnlyList<SquidDisplayShape> shapes)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(shapes);
        if (_farmPipeline is not null || _farmSingle is not null || _farmCluster is not null)
        {
            throw new InvalidOperationException("농지 배치 장치 중복 연결");
        }
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("농지 배치 공간 해시 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("농지 배치 점유지 미연결");
        IReadOnlyList<OriginalTypeRecord> popTypes = _terrainPopTypes ?? throw new InvalidOperationException("농지 배치 지형 TYPE 미연결");
        IReadOnlyList<SquidDisplayShape> popShapes = _terrainPopShapes ?? throw new InvalidOperationException("농지 배치 표시 셰이프 미연결");
        if (!ReferenceEquals(types, popTypes) || !ReferenceEquals(shapes, popShapes))
        {
            throw new ArgumentException("농지 배치 TYPE·셰이프는 지형 Pop 장치와 같은 인스턴스여야 한다");
        }
        RawNormalTerrainWorldBinding binding = TerrainBinding ?? throw new InvalidOperationException("농지 배치 지형 바인딩 미연결");
        RawSquidReward hp = _fortHp ?? throw new InvalidOperationException("농지 배치 HP·보상 미연결");
        uint expected = Pool.Edition == OriginalEdition.Patch1078 ? 188u : 171u;
        if ((uint)types.Count != expected || shapes.Count != types.Count)
        {
            throw new ArgumentException("농지 배치 타입·셰이프 크기 오류");
        }
        if (RiftTypeTable.FirstAssetTypeNumber + definitions.Count > WorldFrames.Length)
        {
            throw new ArgumentException("농지 배치 정의가 프레임 표 폭을 넘는다");
        }
        var frames = new PriestPlainCanonType[types.Count];
        // 모든 타입 번호마다 빈 프레임 표를 먼저 둔다.
        for (int index = 0; index < frames.Length; ++index)
        {
            frames[index] = new PriestPlainCanonType();
        }
        // 자산 순서대로 프레임 코드와 기본 프레임을 채운다.
        for (int asset = 0; asset < definitions.Count; ++asset)
        {
            int number = RiftTypeTable.FirstAssetTypeNumber + asset;
            frames[number].Frames = definitions[asset].FrameTable();
            frames[number].DefaultFrame = definitions[asset].SpecialFrames.DefaultFrame;
        }
        var hotspots = new PriestTypeHotspot[types.Count];
        // 모든 타입 번호마다 TYPE 정의 기준점을 넣는다.
        for (int index = 0; index < hotspots.Length; ++index)
        {
            hotspots[index] = new PriestTypeHotspot(types[index].HotspotX, types[index].HotspotY);
        }
        var state = new CanonPlacementPipelineState();
        // 원문 패턴 전역 8개를 로딩 순서에서 찾는다. 0.613 테스트의 고정 107·82·94·157·131·129·140·142와 같은 값이어야 한다.
        string[] patterns = ["puzzlePiece", "bridge", "island", "noIsland", "thunderCannon", "rainCannon", "windArcher", "windBlocker"];
        IReadOnlyList<string> order = RiftTypeLoadOrder.Get(Pool.Edition);
        // 패턴 이름마다 70+적재 순서를 구한다.
        for (int index = 0; index < patterns.Length; ++index)
        {
            int found = -1;
            // 로딩 순서에서 첫 일치를 찾는다.
            for (int slot = 0; slot < order.Count; ++slot)
            {
                if (RiftTypeDefinition.AsciiEqual(order[slot], patterns[index]))
                {
                    found = slot;
                    break;
                }
            }
            if (found < 0)
            {
                throw new InvalidOperationException("농지 배치 패턴 타입을 찾을 수 없다: " + patterns[index]);
            }
            state.Geometry.PatternTypes[index] = unchecked((uint)(RiftTypeTable.FirstAssetTypeNumber + found));
        }
        // 적재 스코프 농지(소유자 0)의 MayPlace가 그래프 미활성으로 거부되지 않게 한다. 동맹·충돌 실제 값은 R6에서 잇는다.
        state.Permission.GraphReady = 1;
        state.Permission.UseAlliances = 1;
        state.Anchor.GraphReady = 1;
        state.Anchor.FenceType = 90;
        state.Anchor.WindArcherType = 140;
        state.Placement.LocalPlayer = 1;
        var additional = new RawPostPopList();
        var contained = new ContainedFinderState();
        var regions = new List<CanonPlacementIslandRegion>();
        var data = new CanonPlacementPipelineData
        {
            Types = types,
            Frames = frames,
            Shapes = shapes,
            Hotspots = hotspots,
            Spots = spots,
            Islands = hash.BorrowEntries(0),
            Regions = regions,
        };
        var pipeline = new RawCanonPlacementPipeline(Pool, hash, data, TerrainBookkeeping, additional, contained, state);
        FortRandomPlacementHooks hooks = MakeFarmWorldHooks(binding.Islands, pipeline, hp);
        var single = new RawFortRandomPlacement(Pool, hash, spots, types, WorldFrames, Game, PlacementState, hooks);
        var clusterHooks = new FarmClusterHooks { Assertion = _ => { } };
        RawFarmCluster.MakeFarmClusterPlacementHook(Pool, single, clusterHooks);
        var cluster = new RawFarmCluster(Pool, World, binding.Islands, PlacementState, TerrainFarm, clusterHooks);
        _farmFrames = frames;
        _farmHotspots = hotspots;
        _farmPipelineState = state;
        _farmAdditional = additional;
        _farmContained = contained;
        _farmRegions = regions;
        _farmPipelineData = data;
        _farmPipeline = pipeline;
        _farmSingle = single;
        _farmCluster = cluster;
    }

    /// <summary>농지 배치 파이프라인을 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>같은 월드의 실제 배치 파이프라인이다.</returns>
    /// <remarks>2026-11-18 0.614에서 추가했다. MayPlace 동기화의 실제 게임 값(R4-6·R6) 연결 전에는 적재 스코프 기본값으로 동작한다.</remarks>
    public RawCanonPlacementPipeline FarmPipeline => _farmPipeline ?? throw new InvalidOperationException("농지 배치 파이프라인 미연결");

    /// <summary>군집 사각형·지역·수량을 실제 단일 배치로 실행한다. Generate 현장의 place 효과다.</summary>
    /// <param name="area">군집 사각형이다.</param>
    /// <param name="region">군집 지역이다.</param>
    /// <param name="quantity">성공 목표 수량이다.</param>
    /// <remarks>2026-11-18 0.614에서 추가했다. 근거: cpppj RawNormalTerrainWorldBinding.cpp 190행의 farms_-&gt;Place 호출이다.</remarks>
    public void PlaceFarm(FortRandomRectangle area, int region, uint quantity)
    {
        RawFarmCluster cluster = _farmCluster ?? throw new InvalidOperationException("농지 군집 미연결");
        cluster.Place(area, region, quantity);
    }

    /// <summary>지역 칠하기·소유권 투표의 세션 소유 상태다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 결선용으로 추가했다. 같은 인스턴스를 도장·투표가 빌리며 수명은 세션이 진다.</remarks>
    private RegionPaintState? _regionPaintState;

    /// <summary>지역 소유권 투표의 세션 소유 상태다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 투표용으로 추가했다. 같은 인스턴스를 도장·투표가 빌리며 수명은 세션이 진다.</remarks>
    private RegionOwnershipState? _regionOwnershipState;

    /// <summary>지역 투표가 읽는 세션 소유 별도(outpost) 목록이다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 투표용으로 추가했다. 2026-11-19 0.622에서 세션 공유 100칸 목록으로 바꿨다. 근거: cpppj o/RawAssetPostPop.h 59행의 Outposts()와 0055a708 헤더다.</remarks>
    private RawPostPopList? _regionAdditional;

    /// <summary>지역 투표가 읽는 세션 소유 신전 목록이다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 투표용으로 추가했다. 요새 적재 중 신전 배치를 만나면 등록한다. 2026-11-19 0.622에서 세션 공유 20칸 목록으로 바꿨다. 근거: cpppj o/RawAssetPostPop.h 55행의 Temples()와 005e1898 헤더다.</remarks>
    private RawPostPopList? _regionTemples;

    /// <summary>사원 전용 후처리가 쓰는 세션 소유 자산 상태다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. 신전·별도 목록은 세션 공유 목록을 빌리고 로딩 깊이는 SetWorldLoadingDepth가 동기화한다.</remarks>
    private AssetPostPopState? _vortexAssetState;

    /// <summary>사원 전용 후처리가 쓰는 세션 소유 운반체 몸체다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. 피해 후처리의 공통 장부와 지면 갱신을 잇는다.</remarks>
    private RawCarrierPostPop? _vortexAssetCarrier;

    /// <summary>사원 전용 후처리가 쓰는 세션 소유 자산 본체다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. 지형 분배 Pop의 자산 갈고리로 등록한다.</remarks>
    private RawAssetPostPop? _vortexAssetPostPop;

    /// <summary>공장 정기 트리거가 쓰는 세션 소유 공장 본체다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.625에서 R4-2 공장 정기 트리거용으로 추가했다. 지형 분배 Pop의 공장 갈고리로 등록하며 세션 공유 목록·운반체·프레임을 빌린다.</remarks>
    private RawFactoryPostPop? _factoryPostPop;

    /// <summary>공장 정기 분배 전에 사용하던 공통 정기 분배기다. 사제 월드 결선이 이 사슬을 감싸므로 해제 순서는 사제가 먼저다.</summary>
    /// <remarks>2026-11-19 0.629에서 R4-2 공장 정기 분배용으로 추가했다. 공장 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeFactoryRegular;

    /// <summary>간헐천 하나를 현재 살아 있는 모든 AI의 자원 목록에 넣거나 뺀다.</summary>
    /// <param name="sid">간헐천 SID다.</param><param name="operation">1이면 등록, 0이면 제거다.</param>
    /// <remarks>사용법: 간헐천의 첫 Pop에서 부른다. AI가 없으면 아무 일도 하지 않는다. 2026-12-25 2.471에서 기록만 남기던 것을 실제 등록으로 바꿨다.</remarks>
    private void RegisterGeyserWithAi(int sid, uint operation)
    {
        var registration = new RawGeyserAiRegistration(Pool.Edition, PlayerRecords);
        if (Pool.Edition == OriginalEdition.Patch1078) registration.BindPatch(NotifyGeyserAi);
        registration.Register(unchecked((uint)sid), operation);
    }

    /// <summary>공장 중복 삭제 직전의 원본 경고 기록이다. 세션 연결 뒤에만 쌓이며 덤프에는 나가지 않는다.</summary>
    /// <remarks>2026-11-19 0.625에서 R4-2 공장 정기 트리거용으로 추가했다. 원본 로그를 L1에서 대조할 때 쓴다.</remarks>
    private readonly List<string> _factoryWarnings = [];

    /// <summary>사원 전용 후처리가 요청한 충격음 횟수다. Generate 범위의 실제 재생은 R6 음향에서 잇는다.</summary>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. L2는 음소거이므로 덤프에 영향을 주지 않는다.</remarks>
    private uint _vortexAssetSoundRequests;

    /// <summary>지역 투표가 읽는 세션 소유 타입별 테마 표다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 투표용으로 추가했다. 같은 인스턴스를 투표가 빌린다.</remarks>
    private uint[]? _regionThemes;

    /// <summary>지역 getter용 세션 소유 지형 몸체다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 투표용으로 추가했다. 배치 순회에는 쓰지 않고 RegionAt 조회에만 쓴다.</remarks>
    private RawCanonPlacementTerrain? _regionTerrain;

    /// <summary>지역 getter용 세션 소유 지형 상태다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 투표용으로 추가했다. 같은 인스턴스를 지형 몸체가 빌린다.</remarks>
    private CanonPlacementTerrainState? _regionTerrainState;

    /// <summary>같은 월드의 실제 지역 도장 몸체다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 칠하기 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1266~1267행의 ownership 조립이다.</remarks>
    private RawRegionPaint? _regionPaint;

    /// <summary>같은 월드의 실제 지역 투표 몸체다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 투표용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1266~1267행의 ownership 조립이다.</remarks>
    private RawRegionOwnership? _regionOwnership;

    /// <summary>같은 월드의 실제 신전 가상 소유자 몸체다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.621에서 R4-2 지역 소유자 확정용으로 추가했다. 요새 적재의 소유자 지정이 신전을 만나면 섬·지역·Player 기록을 갱신한다. 근거: cpppj RawCampaignOwnership.cpp 54~60행의 소유권 조립이다.</remarks>
    private RawVortexOwner? _regionVortex;

    /// <summary>신전 가상 Owner가 패치 생산 갱신 뒤에 증가시키는 세션 소유 revision이다. 덤프에는 직접 나가지 않는다.</summary>
    /// <remarks>2026-11-19 0.621에서 R4-2 지역 소유자 확정용으로 추가했다. CD판에서는 쓰지 않는다.</remarks>
    private readonly UIntBox _regionVortexRevision = new();

    /// <summary>신전 가상 Owner가 요청한 생산 갱신 횟수다. Generate 범위의 UI 갱신은 R6에서 잇는다.</summary>
    /// <remarks>2026-11-19 0.621에서 R4-2 지역 소유자 확정용으로 추가했다. L1에서 호출 순서만 확인한다.</remarks>
    private uint _regionVortexRefreshes;

    /// <summary>신전 소유·등장·삭제·승천 뒤 현재 생산 덱을 갱신하는 화면 장치다. 화면이 없으면 null이다.</summary>
    /// <remarks>전에는 횟수만 세고 덱에 알리지 않았다. 근거: cpppj CampaignClientServices.cpp 259·261행이다. 2026-12-25 2.468</remarks>
    private Action? _regionProductionRefresh;

    /// <summary>현재 화면의 생산 덱 갱신 장치를 빌린다.</summary>
    /// <param name="refresh">원본 0x02000003 생산 사건을 현재 Gump 트리에 보내는 장치다.</param>
    public void BindRegionProductionRefresh(Action refresh)
    {
        ArgumentNullException.ThrowIfNull(refresh);
        _regionProductionRefresh = refresh;
    }

    /// <summary>신전 사건의 갱신 횟수를 세고 연결된 생산 덱에 한 번 알린다.</summary>
    private void NotifyRegionProduction() { _regionVortexRefreshes++; _regionProductionRefresh?.Invoke(); }

    /// <summary>신전 가상 Owner가 존재하지 않는 섬을 만나 보고한 진단이다. 보고 뒤에도 계속 진행한다.</summary>
    /// <remarks>2026-11-19 0.621에서 R4-2 지역 소유자 확정용으로 추가했다. 근거: cpppj RawVortexOwnerDiagnostic.cpp의 보고 뒤 계속이다.</remarks>
    private readonly List<string> _regionVortexDiagnostics = [];

    /// <summary>지역 칠하기·소유권 투표 장치를 세션에 연결한다. 요새 객체 적재의 신전 배치가 투표를 일으킨다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="themeMode">패치 theammode 읽기다. 없으면 1(켜짐)을 쓴다.</param>
    /// <exception cref="InvalidOperationException">지역 투표의 지형 장치·공통 Owner·지형 바인딩이 미연결이다.</exception>
    /// <exception cref="ArgumentException">지역 투표의 TYPE·풀 불일치다.</exception>
    /// <remarks>2026-11-18 0.619에서 R4-2 지역 소유권 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 1266~1267행의 ownership 조립과 RawCampaignOwnership.cpp 49~53행의 paint·ownership·terrain 결선이다. 공장 후처리·신전 경로의 실제 트리거는 R4-6·R6에서 잇는다.
    /// 2026-11-19 0.621에서 신전 가상 Owner 결선을 같은 장치에 이었다. 근거: cpppj RawCampaignOwnership.cpp 54~60행이다. 도장의 SetOwner 갈고리는 재귀를 피하려고 가상 Owner를 거치지 않는다.</remarks>
    public void BuildRegionOwnershipDevices(IReadOnlyList<OriginalTypeRecord> types, Func<uint>? themeMode = null)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_regionPaint is not null || _regionOwnership is not null)
        {
            throw new InvalidOperationException("지역 투표 장치 중복 연결");
        }

        // 거주 구역 신전 일치 판정이 같은 테마 모드 값을 읽는다. 2026-11-19 0.635에서 추가했다.
        _themeModeReader = themeMode;

        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("지역 투표 공간 해시 미연결");
        IReadOnlyList<OriginalTypeRecord> popTypes = _terrainPopTypes ?? throw new InvalidOperationException("지역 투표 지형 TYPE 미연결");
        if (!ReferenceEquals(types, popTypes))
        {
            throw new ArgumentException("지역 투표 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        if (WorldFrames.Length != types.Count)
        {
            throw new ArgumentException("지역 투표 프레임 표 크기 오류", nameof(types));
        }

        ushort[] surfaces = hash.BorrowEntries(0);
        var paintState = new RegionPaintState();
        var ownershipState = new RegionOwnershipState();
        // 섬 소유권 투표가 읽는 별도·신전 목록은 세션 공유 목록이다. 근거: cpppj RawCampaignAssetBindings.cpp 163행의 assets.Outposts()/Temples()다.
        var additional = SidLists.Outposts;
        var temples = SidLists.Temples;
        var regionThemes = new uint[types.Count];
        // 모든 타입 번호마다 현재 테마 값을 넣는 반복문이다. 투표의 kind→테마 판정이 읽는다.
        for (int i = 0; i < regionThemes.Length; ++i)
        {
            regionThemes[i] = unchecked((uint)types[i].Theme);
        }

        var terrainState = new CanonPlacementTerrainState();
        var plain = new PriestPlainCanonType[types.Count];
        // 모든 타입 번호마다 빈 프레임 표를 넣는 반복문이다. RegionAt 조회는 프레임을 읽지 않는다.
        for (int i = 0; i < plain.Length; ++i)
        {
            plain[i] = new PriestPlainCanonType();
        }

        var terrain = new RawCanonPlacementTerrain(Pool, types, plain, surfaces, terrainState, new CanonPlacementTerrainHooks
        {
            CandidatePermission = (_, _) => throw new InvalidOperationException("지역 소유권 getter의 배치 후보 호출"),
            ShapePermission = (_, _) => throw new InvalidOperationException("지역 소유권 getter의 배치 모양 호출"),
            FinishRelations = (_, _) => throw new InvalidOperationException("지역 소유권 getter의 배치 완료 호출"),
        });
        var paintHooks = new RegionPaintHooks
        {
            // 지역 경계의 에지 팜도 같은 실제 가상 소유자 분배를 거쳐 중립을 유지한다.
            SetOwner = RawAssetOwner.MakeAssetOwnerDispatch(Pool, BridgeState, TerrainBookkeeping.ProductionDirtyBox, SetWorldObjectOwner),
            BoundaryAt = (x, y, type) => FindTerrainObjectAt(types, x, y, type),
            RegionAt = (x, y) => terrain.RegionAt((int)x, (int)y),
        };
        var paint = new RawRegionPaint(Pool, WorldFrames, surfaces, TerrainGlobals.IslandType, PlacementState.EdgeFarmType, Game, paintState, ownershipState, paintHooks);
        var ownershipHooks = new RegionOwnershipHooks { ThemeMode = themeMode ?? (() => 1u) };
        ownershipHooks = RawRegionPaint.MakePaintOwnershipHooks(Pool, paint, ownershipHooks);
        ownershipHooks = RawRegionOwnership.MakeTerrainRegionOwnershipHooks(Pool, terrain, ownershipHooks);
        var ownership = new RawRegionOwnership(Pool, additional, temples, regionThemes, ownershipState, ownershipHooks);
        _regionPaintState = paintState;
        _regionOwnershipState = ownershipState;
        _regionAdditional = additional;
        _regionTemples = temples;
        _regionThemes = regionThemes;
        _regionTerrainState = terrainState;
        _regionTerrain = terrain;
        _regionPaint = paint;
        _regionOwnership = ownership;
        BuildRegionVortexDevices(types, terrain, ownership);
        BuildRegionVortexPostPopDevices(types);
    }

    /// <summary>지역 투표 몸체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>같은 월드의 실제 지역 투표 몸체다.</returns>
    /// <remarks>2026-11-18 0.619에서 추가했다. 적재 중 신전은 정식 후처리의 가상 Owner가 투표를 일으킨다.</remarks>
    public RawRegionOwnership RegionOwnership => _regionOwnership ?? throw new InvalidOperationException("지역 투표 미연결");

    /// <summary>지역 도장 몸체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>같은 월드의 실제 지역 칠하기 몸체다.</returns>
    /// <remarks>2026-11-18 0.619에서 추가했다. 소유자 투표의 도장 효과를 L2에서 대조할 때 쓴다.</remarks>
    public RawRegionPaint RegionPaint => _regionPaint ?? throw new InvalidOperationException("지역 도장 미연결");

    /// <summary>지역 신전 목록을 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>요새 적재 중 등록한 신전 목록이다. 세션 공유 20칸 목록이다.</returns>
    /// <remarks>2026-11-18 0.619에서 추가했다. 2026-11-19 0.622에서 세션 공유 목록으로 바꿨다.</remarks>
    public RawPostPopList RegionTemples => _regionTemples ?? throw new InvalidOperationException("지역 신전 목록 미연결");

    /// <summary>지역 투표가 읽는 별도(outpost) 목록을 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>섬 소유권 투표가 읽는 세션 공유 100칸 목록이다.</returns>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. 근거: cpppj o/RawAssetPostPop.h 59행의 Outposts()다.</remarks>
    public RawPostPopList RegionAdditional => _regionAdditional ?? throw new InvalidOperationException("지역 별도 목록 미연결");

    /// <summary>신전 가상 Owner 장치를 세션에 연결한다. 요새 적재의 소유자 지정이 신전을 만나면 섬·지역·Player 기록을 갱신한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="terrain">지역 번호를 조회하는 같은 getter 지형 몸체다.</param>
    /// <param name="ownership">같은 월드의 실제 지역 투표 몸체다.</param>
    /// <exception cref="InvalidOperationException">가상 Owner의 공통 Owner·지형 바인딩이 미연결이다.</exception>
    /// <remarks>2026-11-19 0.621에서 R4-2 지역 소유자 확정용으로 추가했다. 근거: cpppj RawCampaignOwnership.cpp 54~60행의 소용돌이→섬 소유자→첫 지역 사슬이다. 별도(outpost) 목록은 같은 투표의 추가 목록을 빌리며 실제 목록 생산자는 R11에서 잇는다.</remarks>
    private void BuildRegionVortexDevices(IReadOnlyList<OriginalTypeRecord> types, RawCanonPlacementTerrain terrain, RawRegionOwnership ownership)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(ownership);
        if (_regionVortex is not null)
        {
            throw new InvalidOperationException("지역 가상 Owner 장치 중복 연결");
        }

        SquidOwner baseOwner = _playerOwner ?? throw new InvalidOperationException("지역 가상 Owner 공통 Owner 미연결");
        RawNormalTerrainWorldBinding binding = TerrainBinding ?? throw new InvalidOperationException("지역 가상 Owner 지형 바인딩 미연결");
        RawPostPopList additional = _regionAdditional ?? throw new InvalidOperationException("지역 가상 Owner 별도 목록 미연결");
        var hooks = new VortexOwnerHooks
        {
            IslandNumber = (x, y) => RegionIslandAt(x, y),
            IslandExists = island => binding.Islands.Exists(island) != 0,
            SetIslandOwner = (island, owner) => binding.Islands.Owner(island, owner),
            RegionOwnership = (x, y) => ownership.Update(x, y),
            RefreshProduction = NotifyRegionProduction,
            MissingIsland = (sid, island, owner) => _regionVortexDiagnostics.Add($"vortex-missing island={island} owner={owner} sid={sid}"),
        };
        _regionVortex = new RawVortexOwner(Pool, baseOwner, PlayerRecords, additional, _regionVortexRevision, hooks);
    }

    /// <summary>사원 전용 후처리 자산 본체를 세션에 연결하고 지형 분배 Pop의 자산 갈고리로 등록한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">자산 후처리의 지형 분배·공통 Owner·프로세스·지형 바인딩이 미연결이다.</exception>
    /// <exception cref="ArgumentException">자산 후처리의 TYPE·풀 불일치다.</exception>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. 근거: cpppj RawCampaignAssetBindings.cpp 149~164행의 PostHooks 조립과 181행의 SetAssetPostPop 등록이다. 신전 종류만 분배가 열리며 사제·운반체·피해·Gun·거주 구역·간헐천·너겟·바리케이드는 전용 파생(R6)에서 잇는다.</remarks>
    private void BuildRegionVortexPostPopDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_vortexAssetPostPop is not null)
        {
            throw new InvalidOperationException("사원 자산 후처리 장치 중복 연결");
        }

        if (!ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("자산 후처리 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        RawPostPop terrainPostPop = _terrainPostPop ?? throw new InvalidOperationException("자산 후처리 지형 분배 미연결");
        RawNormalTerrainWorldBinding binding = TerrainBinding ?? throw new InvalidOperationException("자산 후처리 지형 바인딩 미연결");
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("자산 후처리 정기 프로세스 미연결");
        // 실제 캠페인 권한·전투 여부·로컬 소유자는 독립 사본이 아니라 현재 세션 장치에서 읽는다.
        // 근거: cpppj RawCampaignSession.cpp 1128~1130행의 assetState 초기화와 Prepare의 fortMode 갱신이다. (2026-12-18 2.271)
        var assetState = new AssetPostPopState
        {
            SharedAuthority = Gameplay.Authority,
            InBattle = !OwnerMode.Fort && !OwnerMode.Challenge,
            FortMode = Gameplay.Player.FortMode,
            LocalOwner = OwnerMode.Challenge || _generalBattleRequest is not null
                ? checked((byte)MissionPlayer.BattleOwner) : (byte)1,
            SharedTemples = SidLists.Temples,
            SharedOutposts = SidLists.Outposts,
            SharedResidences = IslandResidences,
            SharedGeysers = SidLists.Geysers,
            // 거주 구역 기준 프레임 정규화는 같은 Client 의 현재 저장 게임 값을 읽는다(cpppj RawCampaignSession.cpp 1132행). (2026-12-23 2.403, DN-MP-08-03)
            SavedGameSource = () => LocalState.SavedGame.Value,
        };
        assetState.CheckingForms.Bind(() => AiChecking.Read());
        assetState.LoadingDepth = _worldLoadingDepth;
        var carrierState = new CarrierPostPopState
        {
            SharedBoss = () => Gameplay.Authority.Boss,
            SharedLoadingDepth = () => _worldLoadingDepth,
            SharedGeyserType = () => GameAux.GeyserType,
        };
        var carrierHooks = RawCarrierPostPop.MakeCarrierPostPopHooks(
            Pool,
            terrainPostPop,
            // Native의 같은 Session 사제 +CC를 선택하며 기존 독립 부분 조합의 경계는 유지한다.
            sid => { if (_surfaceStorage?.UsesNativeTransmissionDevices() == true) PriestWorld.CheckCarrier(sid); },
            // 적재 중 지면 받침 소유자 갱신은 같은 월드의 실제 섬 후처리로 실행한다. 근거: cpppj RawCampaignSession.cpp 1198행의 claimGround 조립이다.
            // 2026-11-19 0.636에서 R4-4 펜스 Pop용으로 연결했다. Flags1 0x400 표식이 있는 적재가 대상이며 간헐천은 제외된다.
            (x, y, owner) => (_islandPostPop ?? throw new InvalidOperationException("지면 소유자 섬 후처리 미연결")).SetSupportOwner(x, y, owner));
        var carrier = new RawCarrierPostPop(Pool, types, carrierState, carrierHooks);
        if (Pool.Edition == OriginalEdition.Patch1078)
        {
            carrier.BindCurrentTypes(types);
        }

        var hooks = new AssetPostPopHooks
        {
            ReserveRegular = static () => true,
            AddRegular = (sid, ev, payload) => { processes.AddRegular(sid, ev, payload); },
            // 실제 Gun frame/Graph와 같은 Host의 생성자를 적재 시점에 지연 조회한다.
            GunFrame = frame => unchecked((int)RawGunAngle.PatchGunGraphFromFrame(frame, AiChecking,
                (expression, file, line) => (_surfaceStorage ?? throw new InvalidOperationException("Gun Graph의 실제 Native 진단 미연결")).AssertDisplay(expression, file, line))),
            SetGraph = (sid, number) => (_surfaceStorage ?? throw new InvalidOperationException("Gun Graph의 실제 Native 저장소 미연결")).GraphExecutor().SetNumber(sid, unchecked((byte)number)),
            CreateGunProcess = sid =>
            {
                PrepareGunFrame();
                if (RawGunProcess.CreateGunProcess(processes, GunBody, checked((ushort)sid), GameAux.GunProcessTypeBox.Value) is null)
                    throw new InvalidOperationException("자산의 실제 Gun 부모 부착 실패");
            },
            CheckForms = sid => RawCheckingDiagnostics.CheckRawObjectForms(Pool, sid),
            RemoveAnimation = sid => FixedPacketNeed(_squidPacketEffects?.Command)(_assetArcherNoticeCommand, unchecked((uint)sid), 0),
            TypeDword = TempleTypeDword,
            PlayImpactSound = sound => { _vortexAssetSoundRequests++; PlayTempleImpactSound?.Invoke(sound); },
            ClearPlacement = () => { },
            IslandNumber = (x, y) => RegionIslandAt(x, y),
            IslandExists = island => binding.Islands.Exists(island) != 0,
            IslandTemple = island => unchecked((int)binding.Islands.Temple(island)),
            RegisterTemple = (island, sid) => binding.Islands.Temple(island, unchecked((uint)sid)),
            RegionNumber = (x, y) => World.At((int)x / 16, (int)y / 16).Island,
            // 신전이 완공되어 다시 놓일 때 같은 섬의 다른 신전 삭제와 내용물(슬롯) 확인·생성을 같은 월드에서 실행한다.
            // 근거: cpppj RawCampaignSession.cpp 1602~1603행. 미연결 예외 때문에 신전 완공이 게임을 종료하던 것을 2026-12-19 2.300에서 고쳤다.
            Destroy = (sid, flags) => DestroyForState(sid, flags),
            HasContent = (sid, slot) => PriestWorld.Carrier.FindContained(sid, 0x10, slot, 0) != 0,
            CreateSlot = (sid, slot) => _ = WorldContentCreate.Create(sid, slot, 0, 0x10, 0x10, 0),
            RefreshProduction = NotifyRegionProduction,
            Assertion = (expression, file, line) => throw new InvalidOperationException($"사원 자산 후처리 원본 진단: {expression} {file}:{line}"),
            // 처음 나타난 간헐천을 현재 모든 AI의 자원 목록에 등록한다. 근거: cpppj RawCampaignAssetBindings.cpp의 PostHooks 조립이다.
            // 2026-12-25 2.471 전에는 요청만 기록하고 등록하지 않아, 전투 중 새로 생긴 간헐천을 AI가 쓰지 못했다.
            GeyserRegistration = RegisterGeyserWithAi,
            // 간헐천 이웃 찾기는 같은 월드의 실제 finder를 빌린다. 근거: cpppj RawAssetPostPop.cpp 257행의 visitAtPosition 분기다.
            VisitAtPosition = RawAssetPostPop.MakeAssetPostPopFinder(Pool, _terrainHash ?? throw new InvalidOperationException("간헐천 이웃 찾기 해시 미연결"), types),
            // 이웃 섬·종유 해제는 같은 월드의 실제 공간 해제를 쓴다. 근거: cpppj RawAssetPostPop.cpp 253행의 unpop 호출이다.
            Unpop = (sid, flags) => (_terrainUnpop ?? throw new InvalidOperationException("간헐천 이웃 해제 미연결")).Unpop(sid, types[Pool.Slot(sid)[RawSidPool.TypeOffset]], flags),
            // 이웃 재등록은 같은 월드 좌표의 실제 Pop을 다시 실행한다. 근거: cpppj RawSurfaceStorage.cpp 371행의 RepopAsset다.
            Repop = (sid, flags) =>
            {
                ReadOnlySpan<byte> raw = Pool.Slot(sid);
                TerrainPopObject(sid, BitConverter.ToSingle(raw.Slice(14, 4)), BitConverter.ToSingle(raw.Slice(18, 4)), flags);
            },
            // 거주 구역 지면 조회는 같은 월드의 실제 표면 찾기를 쓴다. 근거: cpppj RawAssetPostPop.cpp의 Surface 후크다.
            // 2026-11-19 0.635에서 R4-4 거주 구역 Pop용으로 추가했다.
            Surface = (x, y) => RawPathSurface.SurfaceAt(_terrainHash ?? throw new InvalidOperationException("거주 구역 지면 찾기 해시 미연결"), new RawPathPoint { X = x, Y = y }),
            // 주민 변화 뒤 실제 연결 재평가는 건물 옆면과 같은 통지를 쓴다. 근거: cpppj RawCampaignAssetBindings.cpp의 PostHooks 조립이다.
            // 2026-11-19 0.635에서 추가했다.
            NotifySurface = sid => (_fortBuilding ?? throw new InvalidOperationException("거주 구역 연결 통지 미연결")).NotifySurface(sid),
            // 썬 바리케이드 전용 후처리는 같은 세션의 펜스 본체로 위임한다. 근거: cpppj o/RawAssetPostPop.cpp의 SunFenceKind 분기와 client/RawSurfaceFence.cpp의 FencePostPop 조립이다.
            // 2026-11-19 0.636에서 R4-4 펜스 Pop용으로 추가했다. 펜스 본체는 뒤에 연결되므로 호출 시점에 조회한다.
            SunFencePostPop = (sid, flags) => (_fencePostPop ?? throw new InvalidOperationException("펜스 후처리 미연결(R6)")).PostPop(sid, flags),
            // Fort의 세 비행 생산 시설은 이미 준비된 같은 실제 프로세스 생성/부착 본체를 사용한다.
            // 새 바리케이드는 주변 총에 장애물을 알린다. 연결이 없어 AI가 바리케이드를 다 지으면 종료하던 것을 2026-12-19 2.312에서 고쳤다.
            // 근거: cpppj RawCampaignSession.cpp의 startBlocker(0046ae80)다.
            StartBlocker = sid => AiGunBlocker.Notify(new Sid(checked((ushort)sid))),
            SunAviaryPostPop = (sid, flags) => SunAviaryBody.PostPop(checked((ushort)sid), flags),
            RainAviaryPostPop = (sid, flags) => RainAviaryBody.PostPop(checked((ushort)sid), flags),
            WindAviaryPostPop = (sid, flags) => WindAviaryBody.PostPop(checked((ushort)sid), flags),
            GrowingIcePostPop = (sid, flags) => (_surfaceStorage ?? throw new InvalidOperationException("성장형 아이스 실제 Native 저장소 미연결")).IceTower().PostPop(sid, flags),
            // Native 세션의 전용 자산 분배도 같은 장기 너겟/Host·난수·Damageable 부모를 호출한다.
            NuggetPostPop = _surfaceStorage is { } nativeNuggetStorage && nativeNuggetStorage.UsesNativeTransmissionDevices()
                ? (sid, flags) => nativeNuggetStorage.ResourceNuggetPostPop().PostPop(sid, flags) : null,
            // cpppj PostHooks의 setOwner는 같은 소유자 지정 분배다. 도장 갈고리와 달리 가상 Owner를 거친다.
            SetOwner = SetFortObjectOwner,
        };
        var body = new RawAssetPostPop(Pool, types, terrainPostPop, carrier, assetState, hooks);
        body.BindPlayerRecords(PlayerRecords, () => unchecked((uint)MissionPlayer.BattleOwner));
        _vortexAssetState = assetState;
        _vortexAssetCarrier = carrier;
        _vortexAssetPostPop = body;
        terrainPostPop.SetAssetPostPop(body);
        _livePostPop?.SetAssetPostPop(body);
        // 저장소 Pop(성장형 바리케이드 등)도 cpppj처럼 같은 자산 몸체를 쓴다. 2026-12-23 2.391에서 추가했다.
        if (_surfaceStorage is { } assetStorage && assetStorage.UsesNativeTransmissionDevices()) assetStorage.BindSessionAssetPostPop(body);
        // Player 공통 Pop이 먼저 생긴 경우에도 같은 실제 Session 운반체를 공개한다.
        if (_surfaceStorage?.UsesNativeTransmissionDevices() == true) _livePostPop?.SetCarrierPostPop(carrier);
        // 간헐천 정기 분배를 공장 분배보다 먼저 둔다. 공장 사슬이 간헐천 사슬을 감싸므로 해제 순서는 공장이 먼저다.
        // 2026-11-19 0.634에서 R4-4 간헐천 정기용으로 추가했다.
        BuildGeyserRegularDevices(types);
        // 거주 구역 정기 분배를 간헐천 분배보다 나중에 둔다. 간헐천 사슬이 거주 구역 사슬을 감싸므로 해제 순서는 거주 구역이 먼저다.
        // 2026-11-19 0.635에서 R4-4 거주 구역 정기용으로 추가했다.
        BuildResidenceRegularDevices(types);
        BuildFactoryPostPopDevices(types);
        // 펜스 후처리·정기 본체를 공장 분배보다 나중에 둔다. 펜스 사슬이 공장 사슬을 감싸므로 해제 순서는 펜스가 먼저다.
        // 2026-11-19 0.636에서 R4-4 펜스 Pop·정기용으로 추가했다.
        BuildFenceDevices(types);
        // 장식 정기 분배를 펜스 분배보다 나중에 둔다. 장식 사슬이 펜스 사슬을 감싸므로 해제 순서는 장식이 먼저다.
        // 2026-11-19 0.642에서 R4-4 장식 정기용으로 추가했다.
        BuildDecorationRegularDevices(types);
        // Player 정기 분배를 장식 분배보다 나중에 둔다. Player 사슬이 장식 사슬을 감싸므로 해제 순서는 Player가 먼저다.
        // 2026-11-19 0.643에서 R4-4 Player 정기용으로 추가했다. 화신 장치는 BuildPlayerWorldHooks에서 먼저 연결된다.
        BuildPlayerRegularDevices(types);
        // AI 런타임 장치를 Player 정기 분배보다 나중에 둔다. 통지·등록 본체는 적재·틱에서 같은 세션 저장소를 공유한다.
        // 2026-11-19 0.650에서 R4-5 AI 런타임 결선용으로 추가했다.
        BuildAiRuntimeDevices(types);
        // 스프라이트 정기 분배를 AI 런타임 장치보다 나중에 둔다. 가상표가 겹치지 않으므로 순서는 결과에 닿지 않는다.
        // 2026-11-19 0.651에서 R4-4 스프라이트 정기용으로 추가했다.
        BuildSpriteRegularDevices(types);
        // 매몰 정기 분배를 스프라이트 정기 분배보다 나중에 둔다. 가상표가 겹치지 않으므로 순서는 결과에 닿지 않는다.
        // 2026-11-19 0.659에서 R4-4 매몰 정기용으로 추가했다. event0의 0 나머지는 같은 게임 난수를 소비한다.
        BuildBuriedRegularDevices(types);
        // Dude 정기 분배를 매몰 분배보다 나중에 둔다. 가상표가 겹치지 않으므로 순서는 결과에 닿지 않는다.
        // 2026-11-23 0.891에서 R4-4 Dude 정기용으로 추가했다.
        BuildDudeRegularDevices(types);
        // Disc 정기 분배를 Dude 분배보다 나중에 둔다. 가상표가 겹치지 않으므로 순서는 결과에 닿지 않는다.
        // 2026-11-23 0.893에서 R4-4 Disc 정기용으로 추가했다.
        BuildDiscRegularDevices(types);
        // Dais 정기 분배를 Disc 분배보다 나중에 둔다. 가상표가 겹치지 않으므로 순서는 결과에 닿지 않는다.
        // 2026-11-23 0.895에서 R4-4 Dais 정기용으로 추가했다.
        BuildDaisRegularDevices(types);
        // Dude 전용 후처리를 Dais 분배보다 나중에 둔다. 가상표가 겹치지 않으므로 순서는 결과에 닿지 않는다.
        // 1.038에서 WP-4b Dude 전용 PostPop용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 2632행의 SetDudePostPop 결선이다.
        BuildDudePostPopDevices(types);
        // 크랩·예약 운반체 후처리는 실제 피해 후처리가 준비된 뒤에 결선한다.
        // 2026-12-18 2.260에서 2.257의 크랩 후처리를 제품 분배에 연결하며 추가했다. 근거: cpppj RawCampaignSession.cpp 2447행의 SetCarrierStealPostPop이다.
        ConnectCarrierStealPostPopWorld();
    }

    /// <summary>공장 정기 트리거 본체를 세션에 연결하고 지형 분배 Pop의 공장 갈고리로 등록한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">공장 후처리의 지형 분배·운반체·프레임·프로세스·상태가 미연결이다.</exception>
    /// <exception cref="ArgumentException">공장 후처리의 TYPE·풀 불일치다.</exception>
    /// <remarks>2026-11-19 0.625에서 R4-2 공장 정기 트리거용으로 추가했다. 근거: cpppj RawCampaignAssetBindings.cpp 73·81~88행의 Factory 조립과 182행의 SetFactoryPostPop 등록이다. 정기 예약은 실제 프로세스에 부착하고 중복 경고만 기록한다.</remarks>
    private void BuildFactoryPostPopDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_factoryPostPop is not null)
        {
            throw new InvalidOperationException("공장 후처리 장치 중복 연결");
        }

        if (!ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("공장 후처리 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        RawPostPop terrainPostPop = _terrainPostPop ?? throw new InvalidOperationException("공장 후처리 지형 분배 미연결");
        RawCarrierPostPop carrier = _vortexAssetCarrier ?? throw new InvalidOperationException("공장 후처리 운반체 미연결");
        AssetPostPopState state = _vortexAssetState ?? throw new InvalidOperationException("공장 후처리 공유 상태 미연결");
        SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("공장 후처리 프레임 미연결");
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("공장 후처리 정기 프로세스 미연결");
        RawRegionOwnership ownership = _regionOwnership ?? throw new InvalidOperationException("공장 아웃포스트 소유권 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("공장 중복 검사 해시 미연결");
        // 모든 공장 갈고리를 실제 세션 장치에 연결하는 반복문이다. 도달하지 않은 가상80·상태 장치는 기본 getter를 쓴다.
        var hooks = new FactoryPostPopHooks
        {
            ReserveRegular = static () => true,
            AddRegular = (sid, ev, payload) =>
            {
                processes.AddRegular(sid, ev, payload);
            },
            WarnDuplicate = (sid, x, y) => _factoryWarnings.Add($"factory-warning sid={sid} x={x} y={y}"),
            // 같은 정수 좌표에 겹친 중복 공장 삭제다. cpp RawSurfaceFactoryRegular.cpp 47행 hooks.destroy(DestroyAsset)처럼 같은 월드 가상 삭제로 보낸다. (2026-12-24 DN 2.430 R6-05)
            Destroy = (sid, flags) => _ = DestroyForState(sid, flags),
            RegionOwnership = (x, y) => ownership.Update(x, y),
            UpdateState = sid => _terrainDisplay!.Update(Pool.Slot(sid)),
        };
        hooks = RawFactoryPostPop.MakeFactoryPostPopHooks(Pool, frames, hooks);
        var body = new RawFactoryPostPop(Pool, hash, types, WorldFrames, terrainPostPop, carrier, state, hooks,
            new() { CurrentFirstTimer = () => GameAux.FirstTimerFactoryTypeBox.Value, CurrentSecondTimer = () => GameAux.SecondTimerFactoryTypeBox.Value, CurrentFixedFrame = () => Gameplay.OutpostTypeBox.Value });
        _factoryPostPop = body;
        terrainPostPop.SetFactoryPostPop(body);
        _livePostPop?.SetFactoryPostPop(body);
        _beforeFactoryRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithFactory(_beforeFactoryRegular));
    }

    /// <summary>공장 가상표 부모를 공장 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">공장이 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-19 0.629에서 R4-2 공장 정기 분배용으로 추가했다. 사제 월드는 이 사슬을 이전 처리기로 감싸므로 두 순서를 합성한다.</remarks>
    private RegularHandler RegularHandlerWithFactory(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (_factoryPostPop is not null && _factoryPostPop.Handles(sid))
        {
            return RunFactoryRegularSession(sid, ev, count, payload, fallback);
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>거주 구역 가상표(패치 0x50f540)인지 판정한다. CD판은 거주 구역 전용 분배를 열지 않는다.</summary>
    /// <param name="raw">조회할 슬롯 바이트다.</param>
    /// <returns>거주 구역 가상표이면 참이다.</returns>
    /// <remarks>2026-11-19 0.635에서 R4-4 거주 구역 Pop·정기용으로 추가했다. 근거: cpppj RawAssetPostPop.cpp 38행의 kResidence 대응표다.</remarks>
    private bool IsResidenceVtable(ReadOnlySpan<byte> raw)
    {
        if (Pool.Edition != OriginalEdition.Patch1078)
        {
            return false;
        }

        return BinaryPrimitives.ReadUInt32LittleEndian(raw) == 0x0050f540u;
    }

    /// <summary>썬 바리케이드 가상표(패치 0x509470)인지 판정한다. CD판은 펜스 전용 분배를 열지 않는다.</summary>
    /// <param name="raw">조회할 슬롯 바이트다.</param>
    /// <returns>썬 바리케이드 가상표이면 참이다.</returns>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 Pop·정기용으로 추가했다. 근거: cpppj RawFencePostPop.h 51행의 FenceVtable이다.</remarks>
    private bool IsFenceVtable(ReadOnlySpan<byte> raw)
    {
        if (Pool.Edition != OriginalEdition.Patch1078)
        {
            return false;
        }

        return BinaryPrimitives.ReadUInt32LittleEndian(raw) == 0x00509470u;
    }

    /// <summary>장식 가상표 2종(패치 0x50a820·0x50a8e8)인지 판정한다. CD판은 장식 전용 분배를 열지 않는다.</summary>
    /// <param name="raw">조회할 슬롯 바이트다.</param>
    /// <returns>장식 가상표이면 참이다.</returns>
    /// <remarks>2026-11-19 0.642에서 R4-4 장식 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 1800~1806행의 장식 분기다.</remarks>
    private bool IsDecorationVtable(ReadOnlySpan<byte> raw)
    {
        if (Pool.Edition != OriginalEdition.Patch1078)
        {
            return false;
        }

        uint table = BinaryPrimitives.ReadUInt32LittleEndian(raw);
        return table == 0x0050a820u || table == 0x0050a8e8u;
    }

    /// <summary>간헐천 가상표인지 판정한다. 패치 0x50da88·CD 0x500760만 받는다.</summary>
    /// <param name="raw">조회할 슬롯 바이트다.</param>
    /// <returns>간헐천 가상표이면 참이다.</returns>
    /// <remarks>2026-11-19 0.634에서 R4-4 간헐천 Pop·정기용으로 추가했다. 근거: cpppj RawAssetPostPop.cpp 38행의 kGeyser 대응표다.</remarks>
    private bool IsGeyserVtable(ReadOnlySpan<byte> raw)
    {
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(raw);
        return Pool.Edition == OriginalEdition.Patch1078 ? table == 0x0050da88u : table == 0x00500760u;
    }

    /// <summary>간헐천 정기 분배 전에 사용하던 공통 정기 분배기다. 공장 분배가 이 사슬을 감싸므로 해제 순서는 공장이 먼저다.</summary>
    /// <remarks>2026-11-19 0.634에서 R4-4 간헐천 정기용으로 추가했다. 간헐천 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeGeyserRegular;

    /// <summary>간헐천 가상표 부모를 간헐천 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">간헐천이 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-19 0.634에서 R4-4 간헐천 정기용으로 추가했다. 근거: cpppj client/RawSurfaceStorage.cpp 297행의 분배다.</remarks>
    private RegularHandler RegularHandlerWithGeyser(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (IsGeyserVtable(Pool.Slot(sid)))
        {
            return RunGeyserRegularSession(sid, ev, count, payload, fallback);
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>간헐천 정기 본체를 세션에 연결하고 공장 분배보다 먼저 분배 사슬에 둔다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">간헐천 정기 분배의 지형 표시·정기 프로세스·프레임 표가 미연결이다.</exception>
    /// <remarks>2026-11-19 0.634에서 R4-4 간헐천 정기용으로 추가했다. 근거: cpppj client/RawSurfaceStorage.cpp 297행의 분배다. 간헐천 ev0은 난수를 소비하지 않는다.</remarks>
    private void BuildGeyserRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_beforeGeyserRegular is not null)
        {
            throw new InvalidOperationException("간헐천 정기 분배 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("간헐천 정기 분배 프로세스 미연결");
        if (_terrainDisplay is null)
        {
            throw new InvalidOperationException("간헐천 정기 분배 표시 미연결");
        }

        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("간헐천 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        _beforeGeyserRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithGeyser(_beforeGeyserRegular));
    }

    /// <summary>같은 장기 풀·타입·표시의 현재 조회로 간헐천 정기 사건을 실행한다.</summary>
    /// <param name="sid">처리할 간헐천 부모 번호다.</param>
    /// <param name="event">사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">전달 값이다.</param>
    /// <param name="fallback">선택된 조기 반환 이외의 이전 처리기다.</param>
    /// <returns>원문과 같은 반환 값이다.</returns>
    /// <remarks>2026-11-19 0.634에서 R4-4 간헐천 정기용으로 추가했다. 근거: cpppj o/RawAssetRegular.cpp 51~62행의 RunNativeGeyserRegular다. 표시 갱신은 실제 가상88이며 프레임 쓰기는 직접 DWORD 저장이다.</remarks>
    private float RunGeyserRegularSession(int sid, uint @event, uint count, float payload, RegularHandler? fallback)
    {
        var hooks = new GeyserRegularHooks
        {
            DisplayUpdate = (parent, flags) => (_terrainDisplay ?? throw new InvalidOperationException("간헐천 정기 분배 표시 미연결")).Update(Pool.Slot(parent), flags),
            Damageable = (parent, code, times, value) => fallback?.Invoke(parent, code, times, value) ?? value,
        };
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("간헐천 정기 TYPE 미연결");
        return RawGeyserRegular.Run(Pool, types, sid, @event, count, payload, hooks);
    }

    /// <summary>지역 투표가 읽는 테마 모드 조회다. BuildRegionOwnershipDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.635에서 R4-4 거주 구역 정기용으로 추가했다. 거주 구역 신전 일치 판정이 같은 값을 읽는다.</remarks>
    private Func<uint>? _themeModeReader;

    /// <summary>거주 구역 가상표 부모를 거주 구역 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">거주 구역이 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-19 0.635에서 R4-4 거주 구역 정기용으로 추가했다. 간헐천 분배보다 나중에 두어 공장 사슬 안쪽에 둔다.</remarks>
    private RegularHandler RegularHandlerWithResidence(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (IsResidenceVtable(Pool.Slot(sid)))
        {
            return RunResidenceRegularSession(sid, ev, count, payload, fallback);
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>거주 구역 정기 본체를 세션에 연결하고 간헐천 분배보다 나중에 분배 사슬에 둔다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">거주 구역 정기 분배의 지형 표시·정기 프로세스·해시·프레임 표가 미연결이다.</exception>
    /// <remarks>2026-11-19 0.635에서 R4-4 거주 구역 정기용으로 추가했다. 간헐천 사슬을 감싸므로 해제 순서는 간헐천이 먼저다.</remarks>
    private void BuildResidenceRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("거주 구역 정기 분배 프로세스 미연결");
        if (_terrainDisplay is null)
        {
            throw new InvalidOperationException("거주 구역 정기 분배 표시 미연결");
        }

        if (_terrainHash is null)
        {
            throw new InvalidOperationException("거주 구역 정기 분배 해시 미연결");
        }

        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("거주 구역 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        if (_beforeResidenceRegular is not null)
        {
            throw new InvalidOperationException("거주 구역 정기 분배 장치 중복 연결");
        }

        _beforeResidenceRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithResidence(_beforeResidenceRegular));
    }

    /// <summary>거주 구역 정기 분배 전에 사용하던 공통 정기 분배기다. 공장 분배가 이 사슬을 감싸므로 해제 순서는 공장이 먼저다.</summary>
    /// <remarks>2026-11-19 0.635에서 R4-4 거주 구역 정기용으로 추가했다. 거주 구역 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeResidenceRegular;

    /// <summary>거주 구역 정기 사건 2(원문 00450a90 주민 생성)를 같은 실제 Dude 생성·작업·입구 장치로 실행한다.</summary>
    /// <param name="parent">거주 구역 SID다.</param>
    /// <remarks>사용법은 Dais 자산 정기(ResidenceEvent2)와 거주 구역 정기(Dude) 두 경로가 함께 부른다(cpp RawCampaignSession 1553~1555행·RawSurfaceResidenceRegular의 hooks.dude).
    /// 2.414에서 Dais 자산 쪽에 넣은 본문을 2026-12-24 DN 2.430에서 메서드로 옮겨 거주 구역 정기에도 이었다.</remarks>
    private void SpawnResidenceDude(int parent) => RawResidenceDudeSpawn.Run(Pool, OwnerMode.Fort, SidLists.Dudes, SidLists.Providers, parent, new ResidenceDudeHooks
    {
        Entrance = source => RawDudeNotice.ResidencePointCurrent(Pool, _terrainPopTypes ?? throw new InvalidOperationException("거주 구역 입구의 실제 TYPE 미연결"), source),
        Spawn = (x, y, owner) => (_worldDudeSpawn ?? throw new InvalidOperationException("거주 구역의 실제 Dude 생성기 미설치")).Spawn(x, y, owner),
        Task = (born, ev, delay) => (_worldDudeTask ?? throw new InvalidOperationException("거주 구역의 실제 Dude 작업기 미설치")).Set(born, ev, delay),
        Assertion = () => (_surfaceStorage ?? throw new InvalidOperationException("거주 구역 Dude 생성 진단 미연결")).AssertDisplay("srcSid", @".\Dude.cpp", 0x1b5),
    });

    /// <summary>같은 장기 풀·해시·타입·프레임·난수의 현재 조회로 거주 구역 정기 사건을 실행한다.</summary>
    /// <param name="sid">처리할 거주 구역 부모 번호다.</param>
    /// <param name="event">사건 번호다. 2는 주민 생성(SpawnResidenceDude, 2.430)이다.</param>
    /// <param name="count">개수다. 그대로 돌려주지 않는다.</param>
    /// <param name="payload">전달 값이다. 사건별 다음 지연으로 바뀐다.</param>
    /// <param name="fallback">선택된 조기 반환 이외의 이전 처리기다. 거주 구역 본체가 쓰지 않는다.</param>
    /// <returns>원문과 같은 반환 값이다.</returns>
    /// <remarks>2026-11-19 0.635에서 R4-4 거주 구역 정기용으로 추가했다. 근거: cpppj o/RawResidenceRegular.cpp 16행의 RunResidenceRegular다. 주민 생성(ev2)은 R6에서 잇는다.</remarks>
    private float RunResidenceRegularSession(int sid, uint @event, uint count, float payload, RegularHandler? fallback)
    {
        _ = fallback;
        var hooks = new ResidenceRegularHooks
        {
            Random = () => Game,
            Notify = parent => (_fortBuilding ?? throw new InvalidOperationException("거주 구역 정기 연결 통지 미연결")).NotifySurface(parent),
            Frame = (parent, value, flags) => (_terrainFrames ?? throw new InvalidOperationException("거주 구역 정기 프레임 미연결")).Set(parent, value, flags),
            Surface = (x, y) => RawPathSurface.SurfaceAt(_terrainHash ?? throw new InvalidOperationException("거주 구역 정기 지면 찾기 미연결"), new RawPathPoint { X = x, Y = y }),
            SetOwner = SetFortObjectOwner,
            // cpp RawSurfaceResidenceRegular.cpp의 hooks.dude처럼 같은 실제 주민 생성 장치를 쓴다. (2026-12-24 DN 2.430 R6-05: 거주 구역 정기 사건 2가 미연결 예외였다.)
            Dude = SpawnResidenceDude,
            Element = temple => _terrainPopTypes![Pool.Slot(temple)[RawSidPool.TypeOffset]].Theme,
            ThemeMode = () => _themeModeReader?.Invoke() ?? 1u,
            DecorationType = () => _vortexAssetState?.DecorationType ?? 102u,
            RecordScan = scanned => { if (_vortexAssetState is not null && _vortexAssetState.MaxDecorationScan < scanned) _vortexAssetState.MaxDecorationScan = scanned; },
        };
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("거주 구역 정기 TYPE 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("거주 구역 정기 해시 미연결");
        return RawResidenceRegular.Run(Pool, hash, types, WorldFrames, SidLists.Temples, sid, @event, count, payload, hooks);
    }

    /// <summary>같은 장기 풀·해시·타입에서 이웃을 찾는 펜스 이웃 본체다. BuildFenceDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 Pop·정기용으로 추가했다. 근거: cpppj RawSurfaceFence.cpp의 이웃 결선이다.</remarks>
    private RawFenceNeighbors? _fenceNeighbors;

    /// <summary>같은 장기 풀의 펜스 후처리 본체다. BuildFenceDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 Pop용으로 추가했다. 근거: cpppj o/RawFencePostPop.h·cpp의 RawFencePostPop이다.</remarks>
    private RawFencePostPop? _fencePostPop;

    /// <summary>같은 장기 풀·프레임의 펜스 정기 본체다. BuildFenceDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 정기용으로 추가했다. 근거: cpppj o/RawFenceRegular.h·cpp의 RawFenceRegular다.</remarks>
    private RawFenceRegular? _fenceRegular;

    /// <summary>같은 장기 풀·이웃 중심의 펜스 표식 생성 본체다. BuildFenceDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.644에서 R4-4 펜스 재생성용으로 추가했다. 근거: cpppj o/RawFenceCreate.h·cpp의 RawFenceMarkerCreate다.</remarks>
    private RawFenceMarkerCreate? _fenceMarkerCreate;

    /// <summary>같은 장기 풀·프레임의 펜스 포스 필드 생성 본체다. BuildFenceDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.644에서 R4-4 펜스 재생성용으로 추가했다. 근거: cpppj o/RawFenceCreate.h·cpp의 RawFenceShieldCreate다.</remarks>
    private RawFenceShieldCreate? _fenceShieldCreate;

    /// <summary>표식 삭제가 읽는 fencemark 타입 번호 상자다. 같은 세션 수명을 공유한다.</summary>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스용으로 추가했다. 근거: cpppj DAT005411c0의 현재 fencemark 번호다.</remarks>
    private readonly UIntBox _fenceMarkerType = new();

    /// <summary>연결선 정리가 읽는 fenceShield 타입 번호 상자다. 같은 세션 수명을 공유한다.</summary>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스용으로 추가했다. 근거: cpppj DAT00541300의 현재 연결선 타입 번호다.</remarks>
    private readonly UIntBox _fenceLineType = new();

    /// <summary>타입 표에서 이름이 일치하는 첫 타입 번호를 찾는다.</summary>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="name">찾을 자산 이름이다.</param>
    /// <returns>일치하는 타입 번호다.</returns>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 표식·연결선 타입용으로 추가했다. 이름 목록은 RiftTypeLoadOrder와 같은 순서다.</remarks>
    private static int FindTypeByName(IReadOnlyList<OriginalTypeRecord> types, string name)
    {
        // 모든 타입 번호를 순서대로 비교하는 반복문이다. 없으면 데이터 오류로 거부한다.
        for (int i = 0; i < types.Count; i++)
        {
            if (types[i].Name == name)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"펜스 자산 이름 미등록: {name}");
    }

    /// <summary>같은 실제 전체 파괴로 가상+10 삭제를 잇는 효과를 만든다. 펜스 정리와 AI 전략 삭제가 공유한다.</summary>
    /// <param name="name">진단 문장에 쓸 장치 이름이다.</param>
    /// <param name="processes">같은 실제 삭제 몸체를 빌리는 프로세스 호스트다.</param>
    /// <returns>실제 파괴를 호출하는 삭제 효과다.</returns>
    /// <remarks>2026-11-19 0.650에서 펜스 결선에서 분리했다. 근거: cpppj o/RawFencePostPop.cpp·o/RawFenceCreate.cpp의 가상+10 삭제다. Pre/Post는 같은 몸체의 깊이로 닫고 종속은 같은 몸체로 재귀한다. 단일 미션의 송신은 기록만 하며 선택 해제는 화면이 없어 생략한다. 전송·통지 일치는 R4-6 전송 결선에서 대조한다.</remarks>
    private Action<int, uint> BuildSessionDestroy(string name, SquidProcessHost processes)
    {
        SquidDestroyHooks hooks = BuildSessionDestroyHooks(name, processes);
        return (sid, flags) =>
        {
            // 전체 월드 삭제 분배가 있으면 원본 가상+10처럼 그 경로를 쓴다. 아래 부분 삭제는 공통 전·후 처리(그래프 분리, 현재 수·비용,
            // 공급원·작업장 목록, 전송)를 하지 않아, 분배를 설치하지 않은 집중 검사 장면에만 남긴다. 2026-12-25 DN 2.468
            if (_stateDeletion is not null) DestroyWorldObject(sid, flags);
            else processes.Destroy().Destroy(sid, flags, hooks);
        };
    }

    /// <summary>공통 삭제의 같은 실제 효과를 감시 쌍에도 빌려 프로세스와 양방향Form 수명을 보존한다.</summary>
    private SquidDestroyHooks BuildSessionDestroyHooks(string name, SquidProcessHost processes)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(processes);
        RawSquidDestroy body = processes.Destroy();
        SquidDestroyHooks? hooks = null;
        hooks = new SquidDestroyHooks
        {
            Emit = e =>
            {
                // 감시 클래스의 실제 가상 통지를 공통깊이 완료로 축약하지 않는다.
                if (_worldDependencies is { } dependencies && dependencies.IsDependForm(e.Sid)
                    && e.Effect is SquidDestroyEffect.PreDestroy or SquidDestroyEffect.PostDestroy
                        or SquidDestroyEffect.ReleaseDependent or SquidDestroyEffect.DestroyDependent)
                {
                    dependencies.Hooks().Emit!(e); return;
                }
                // 실제ProcessForm 가상 통지는 같은Host가 Kernel/부모 수명을 정리해야 한다.
                if (processes.IsProcessForm(e.Sid) && e.Effect is SquidDestroyEffect.PreDestroy or SquidDestroyEffect.PostDestroy
                    or SquidDestroyEffect.ReleaseDependent or SquidDestroyEffect.DestroyDependent)
                {
                    processes.Hooks().Emit!(e); return;
                }
                // 내용물 Form은 자기 PreDestroy가 수정(너겟) 수입을 SP에 더한다. 공통 완료로 줄이면 채집해도 SP가 늘지 않는다.
                // 2026-12-19 2.307에서 고쳤다. 근거: cpppj ContentFormLifetime.cpp의 PreDestroy다.
                if (_surfaceStorage is { } contentStorage && contentStorage.UsesNativeTransmissionDevices()
                    && contentStorage.ContentLifetime() is { } content && content.IsContentForm(e.Sid))
                {
                    if (e.Effect == SquidDestroyEffect.PreDestroy) { content.PreDestroy(e.Sid); return; }
                    if (e.Effect == SquidDestroyEffect.PostDestroy) { body.CompletePostDestroy(); return; }
                    if (e.Effect == SquidDestroyEffect.ReleaseDependent) return;
                }
                switch (e.Effect)
                {
                    case SquidDestroyEffect.PreDestroy:
                        body.CompletePreDestroy();
                        break;
                    case SquidDestroyEffect.PostDestroy:
                        body.CompletePostDestroy();
                        break;
                    case SquidDestroyEffect.Transmit:
                        _terrainPopTransmissions.Add((e.Sid, e.Flags));
                        break;
                    case SquidDestroyEffect.ReleaseDependent:
                    case SquidDestroyEffect.DestroyDependent:
                        body.Destroy(e.Sid, e.Flags, hooks!);
                        break;
                    case SquidDestroyEffect.ClearSelection:
                        break;
                    default:
                        throw new InvalidOperationException($"{name} 삭제 효과 미연결: {e.Effect}");
                }
            },
            Selected = () => 0,
            UnpopForm = sid =>
            {
                if (TryUnpopProductionContent(sid)) return;
                if (_worldDependencies is { } dependencies && dependencies.IsDependForm(sid)) _fortFactory!.UnpopForm(sid);
                else processes.UnpopForm(sid);
            },
        };
        return hooks;
    }

    /// <summary>펜스 후처리·정기 본체와 이웃·표식·연결선·재생성 장치를 세션에 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">펜스 장치의 표시·정기 프로세스·해시·프레임 표가 미연결이다.</exception>
    /// <exception cref="ArgumentException">펜스 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 Pop·정기용으로 추가했다. 근거: cpppj client/RawSurfaceFence.cpp의 BindFenceLifetimeDevices·BindFenceRegularDevices 상당 결선이다. 표식 생성·삭제와 연결선 생성은 R6에서 잇는다.</remarks>
    private void BuildFenceDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_fencePostPop is not null || _fenceRegular is not null)
        {
            throw new InvalidOperationException("펜스 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("펜스 정기 분배 프로세스 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("펜스 이웃 찾기 해시 미연결");
        SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("펜스 정기 프레임 미연결");
        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("펜스 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        if (_terrainDisplay is null)
        {
            throw new InvalidOperationException("펜스 정기 분배 표시 미연결");
        }

        _fenceMarkerType.Value = unchecked((uint)FindTypeByName(types, "fencemark"));
        _fenceLineType.Value = unchecked((uint)FindTypeByName(types, "fenceShield"));
        var neighbors = new RawFenceNeighbors(Pool, hash, types, type => types[(int)type].Range, (row, col) => Alliances[row * 9 + col]);
        _fenceNeighbors = neighbors;
        SquidProcessHost fenceProcesses = PlayerProcesses ?? throw new InvalidOperationException("펜스 삭제 프로세스 미연결");
        Action<int, uint> fenceDestroy = BuildSessionDestroy("펜스", fenceProcesses);
        // 표식 정리 영역은 원문 RawSurfaceFence.cpp의 FenceMarkerClear처럼 펜스 중심(좌표 - 발자국/2)으로 만든다.
        // 원시 좌표를 넘기면 기둥 왼쪽 열의 표식이 검색 밖에 남는다. (2026-12-19 2.283)
        var markerClear = new RawFenceMarkerClear(Pool, hash, types, _fenceMarkerType,
            fenceDestroy,
            sid => neighbors.Center(sid));
        var line = new RawFenceLine(Pool, hash, types, WorldFrames, _fenceLineType, fenceDestroy);
        // 표식·포스 필드 생성은 같은 풀·공장·표면·소유자·Pop으로 잇는다. 근거: cpppj client/RawSurfaceFence.cpp 26~50행의 생성 결선이다.
        // 0.644에서 R4-4 펜스 재생성 경로로 연결했다. 표면 통지는 요새 공간 장치가 있어야 하며 지형·요새 장치 뒤에 연결되므로 실제 경로를 쓴다.
        RawSquidFactory createFactory = _fortFactory ?? throw new InvalidOperationException("펜스 생성 공장 미연결");
        var createHooks = new FenceCreateHooks
        {
            Create = (type, flags) => createFactory.Create(type, (Netstorm.Core.Simulation.SidAllocation)flags),
            NotifySurface = sid => (_fortBuilding ?? throw new InvalidOperationException("펜스 생성 표면 통지 미연결")).NotifySurface(sid),
            SetOwner = SetFortObjectOwner,
            Pop = (sid, x, y, flags) => TerrainPopObject(sid, x, y, flags),
        };
        _fenceMarkerCreate = new RawFenceMarkerCreate(Pool, _fenceMarkerType, createHooks, sid => neighbors.Center(sid));
        _fenceShieldCreate = new RawFenceShieldCreate(Pool, WorldFrames, _fenceLineType, createHooks);
        var rebuild = new RawFenceRebuild(Pool, new FenceRebuildHooks
        {
            // 원문 RawCampaignSession.cpp 1950행처럼 재생성 이웃은 동맹만 받는다. (2026-12-18 2.280)
            Neighbor = (parent, direction) => neighbors.Neighbor(parent, direction, true),
            WithinRange = (parent, endpoints) => neighbors.WithinRange(parent, endpoints),
            Markers = (parent, other) => FenceMarkerCreate.Create(parent, other),
            Shields = (points, first, second, firstId, secondId) => FenceShieldCreate.Create(points, first, second, firstId, secondId),
        });
        var postPop = new RawFencePostPop(Pool, new FencePostPopHooks
        {
            Theme = sid => unchecked((uint)types[Pool.Slot(sid)[RawSidPool.TypeOffset]].Theme),
            Neighbor = (sid, direction) => neighbors.Neighbor(sid, direction),
            ReserveRegular = static () => true,
            AddRegular = (sid, ev, payload) => { processes.AddRegular(sid, ev, payload); },
            ClearLine = points => line.Clear(points),
            Connections = sid => neighbors.Connections(sid),
            ValidateBase = (sid, flags, projected) => (_terrainPostPop ?? throw new InvalidOperationException("펜스 후처리 공통 검사 미연결")).ValidateBase(sid, flags, projected),
            Damageable = (sid, flags) => (_vortexAssetCarrier ?? throw new InvalidOperationException("펜스 후처리 피해 분배 미연결")).DamageablePostPop(sid, flags),
        });
        _fencePostPop = postPop;
        RawPostPop terrainPostPop = _terrainPostPop ?? throw new InvalidOperationException("펜스 후처리 지형 분배 미연결");
        terrainPostPop.SetFencePostPop(postPop);
        _livePostPop?.SetFencePostPop(postPop);
        var regular = new RawFenceRegular(Pool, WorldFrames, frames, new FenceRegularHooks
        {
            Neighbor = (sid, direction) => neighbors.Neighbor(sid, direction),
            ClearMarkers = (parent, other) => markerClear.Clear(parent, other),
            ClearLine = points => line.Clear(points),
            Connections = sid => neighbors.Connections(sid),
            ReserveRegular = static () => true,
            AddRegular = (sid, ev, payload) => { processes.AddRegular(sid, ev, payload); },
            // cpp RawCampaignSession.cpp 1968행 regular.refreshNeighbors(fenceLifetime->Refresh)와 같다. (2026-12-24 DN 2.430 R6-05: 미연결 예외였다.)
            RefreshNeighbors = sid => (_surfaceStorage ?? throw new InvalidOperationException("펜스 이웃 새로고침의 실제 표면 없음")).FenceLifetime().Refresh(sid),
            Rebuild = sid => rebuild.Rebuild(sid),
            Damageable = (parent, code, times, value) => _beforeFenceRegular?.Invoke(parent, code, times, value) ?? value,
        });
        _fenceRegular = regular;
        _beforeFenceRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithFence(_beforeFenceRegular));
    }

    /// <summary>펜스 정기 분배 전에 사용하던 공통 정기 분배기다. 펜스 사슬이 공장 사슬을 감싸므로 해제 순서는 펜스가 먼저다.</summary>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 정기용으로 추가했다. 펜스 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeFenceRegular;

    /// <summary>썬 바리케이드 가상표 부모를 펜스 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">펜스가 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 정기용으로 추가했다. 근거: cpppj client/RawSurfaceFence.cpp의 정기 분배다.</remarks>
    private RegularHandler RegularHandlerWithFence(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (_fenceRegular is not null && IsFenceVtable(Pool.Slot(sid)))
        {
            return _fenceRegular.Handle(sid, ev, count, payload);
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>펜스 후처리 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>지형 분배 Pop의 펜스 갈고리로 등록한 본체다.</returns>
    /// <remarks>2026-11-19 0.636에서 추가했다. L1에서 적재 경로를 대조할 때 쓴다.</remarks>
    public RawFencePostPop FencePostPop => _fencePostPop ?? throw new InvalidOperationException("펜스 후처리 미연결");

    /// <summary>펜스 표식 생성 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>재생성 갈고리가 쓰는 실제 생성 본체다.</returns>
    /// <remarks>2026-11-19 0.644에서 추가했다. L1에서 재생성 경로를 대조할 때 쓴다.</remarks>
    public RawFenceMarkerCreate FenceMarkerCreate => _fenceMarkerCreate ?? throw new InvalidOperationException("펜스 표식 생성 미연결");

    /// <summary>펜스 포스 필드 생성 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>재생성 갈고리가 쓰는 실제 생성 본체다.</returns>
    /// <remarks>2026-11-19 0.644에서 추가했다. L1에서 재생성 경로를 대조할 때 쓴다.</remarks>
    public RawFenceShieldCreate FenceShieldCreate => _fenceShieldCreate ?? throw new InvalidOperationException("펜스 포스 필드 생성 미연결");

    /// <summary>장식 정기 분배 전에 사용하던 공통 정기 분배기다. 장식 사슬이 펜스 사슬을 감싸므로 해제 순서는 장식이 먼저다.</summary>
    /// <remarks>2026-11-19 0.642에서 R4-4 장식 정기용으로 추가했다. 장식 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeDecorationRegular;

    /// <summary>장식 가상표 부모를 장식 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">장식이 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-19 0.642에서 R4-4 장식 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 1800~1806행의 장식 분기다.</remarks>
    private RegularHandler RegularHandlerWithDecoration(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (IsDecorationVtable(Pool.Slot(sid)))
        {
            return RunDecorationRegularSession(sid, ev, count, payload, fallback);
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>장식 정기 분배 장치를 세션에 연결한다. Pop 분배는 기존 지형 경로를 그대로 쓴다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">장식 정기 분배의 정기 프로세스·HP 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">장식 정기 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-19 0.642에서 R4-4 장식 정기용으로 추가했다. 근거: cpppj client/RawSurfaceDecoration.cpp 10~23행의 DecorationRegular 결선이다.</remarks>
    private void BuildDecorationRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_beforeDecorationRegular is not null)
        {
            throw new InvalidOperationException("장식 정기 분배 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("장식 정기 분배 프로세스 미연결");
        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("장식 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        _beforeDecorationRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithDecoration(_beforeDecorationRegular));
    }

    /// <summary>같은 장기 풀·HP·해제의 현재 조회로 장식 정기 사건을 실행한다.</summary>
    /// <param name="sid">처리할 장식 부모 번호다.</param>
    /// <param name="event">사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">전달 값이다.</param>
    /// <param name="fallback">선택된 조기 반환 이외의 이전 처리기다.</param>
    /// <returns>원문과 같은 반환 값이다.</returns>
    /// <remarks>2026-11-19 0.642에서 R4-4 장식 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 1802~1805행의 typed 경로 장식 갈고리다. 가상98 전체 몸체 대신 현재 HP 직접 차감으로 잇는다. 방어 보정·소유자 통지·연소 갱신은 R6 피해 결선에서 잇는다. 삭제는 world.Destroy 전체 효과 대신 지형 해제로 잇는다. 송신·통지는 R6에서 잇는다.</remarks>
    private float RunDecorationRegularSession(int sid, uint @event, uint count, float payload, RegularHandler? fallback)
    {
        RawSquidReward hp = _fortHp ?? throw new InvalidOperationException("장식 정기 HP 미연결");
        var hooks = new DecorationRegularHooks
        {
            MaxHitPoints = parent => hp.MaxHitPoints(parent),
            HitPoints = (parent, amount, _, _) =>
            {
                Span<byte> raw = Pool.AllocatedBytes(parent);
                int current = BinaryPrimitives.ReadInt32LittleEndian(raw.Slice(26, 4));
                BinaryPrimitives.WriteInt32LittleEndian(raw.Slice(26, 4), unchecked(current - amount));
            },
            Destroy = (parent, flags) =>
            {
                RawUnpop unpop = _terrainUnpop ?? throw new InvalidOperationException("장식 파괴 지형 해제 미연결");
                IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("장식 정기 TYPE 미연결");
                unpop.Unpop(parent, types[Pool.Slot(parent)[RawSidPool.TypeOffset]], flags);
            },
            Damageable = (parent, code, times, value) => fallback?.Invoke(parent, code, times, value) ?? value,
        };
        return RawDecorationRegular.Run(Pool, Gameplay.Authority.Boss, sid, @event, count, payload, hooks);
    }

    /// <summary>Player 정기 분배 전에 사용하던 공통 정기 분배기다. Player 사슬이 장식 사슬을 감싸므로 해제 순서는 Player가 먼저다.</summary>
    /// <remarks>2026-11-19 0.643에서 R4-4 Player 정기용으로 추가했다. Player 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforePlayerRegular;
    /// <summary>같은 장기 Player 정기가 약하게 빌리는 실제 현재 Template/전체 Runtime 후단이다.</summary>
    private RawSurfacePlayerBindings? _nativePlayerRegular;

    /// <summary>Player 정기에서 기록한 그룹 29 로그·진단 문장이다. 화면 로그 UI는 R6에서 잇는다.</summary>
    /// <remarks>2026-11-19 0.643에서 추가했다. L1에서 사건 1의 소어 루저 문장과 미지원 사건 진단을 대조할 때 쓴다.</remarks>
    private readonly List<string> _playerRegularLogs = [];

    /// <summary>Player 정기 둘째 사건이 표시한 Template 칸 번호 기록이다.</summary>
    /// <remarks>2026-11-19 0.643에서 추가했다. L1에서 State 갱신 통지 순서를 대조할 때 쓴다.</remarks>
    private readonly List<uint> _playerTemplateMarks = [];

    /// <summary>Player 정기 로그·진단 기록을 빌려준다. 연결 뒤에도 비어 있을 수 있다.</summary>
    /// <returns>기록 뒤 누적 기록이다. 실제 화면 로그가 아니라 순서만 센다.</returns>
    /// <remarks>2026-11-19 0.643에서 추가했다. 실제 화면 로그 UI는 R6에서 잇는다.</remarks>
    public IReadOnlyList<string> PlayerRegularLogs => _playerRegularLogs;

    /// <summary>Player 정기 Template 표시 기록을 빌려준다. 연결 뒤에도 비어 있을 수 있다.</summary>
    /// <returns>표시 뒤 누적 칸 번호다. 실제 DataManager 통지가 아니라 순서만 센다.</returns>
    /// <remarks>2026-11-19 0.643에서 추가했다. 실제 DataManager 스트림·UI 통지는 R6에서 잇는다.</remarks>
    public IReadOnlyList<uint> PlayerTemplateMarks => _playerTemplateMarks;

    /// <summary>Player 가상표 부모를 Player 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">Player가 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 화신의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-19 0.643에서 R4-4 Player 정기용으로 추가했다. 근거: cpppj o/RawPlayerRegular.cpp 18행의 Handles 판정이다. 화신 장치가 없으면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler RegularHandlerWithPlayer(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (_livePlayerWorld is not null && _livePlayerWorld.Handles(sid))
        {
            return RunPlayerRegularSession(sid, ev, count, payload, fallback);
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>Player 정기 분배 장치를 세션에 연결한다. Pop 분배는 기존 화신 경로를 그대로 쓴다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">Player 정기 분배의 화신·정기 프로세스 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">Player 정기 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-19 0.643에서 R4-4 Player 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 1799행의 Native 분기 0x50ee08이다.</remarks>
    private void BuildPlayerRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_beforePlayerRegular is not null)
        {
            throw new InvalidOperationException("Player 정기 분배 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("Player 정기 분배 프로세스 미연결");
        if (_livePlayerWorld is null)
        {
            throw new InvalidOperationException("Player 정기 화신 미연결");
        }

        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("Player 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        if (_surfaceStorage is { } storage && storage.UsesNativePlayerRegularState())
        {
            var bindings = new RawSurfacePlayerBindings { State = CurrentPlayerTemplateState, Changed = NotifyPlayerTemplateState, Pin = () => PinRuntime() };
            storage.BindPlayerRegularRuntime(bindings); _nativePlayerRegular = bindings;
        }
        _beforePlayerRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithPlayer(_beforePlayerRegular));
    }

    /// <summary>같은 장기 풀·전투 소유자·모드의 현재 조회로 Player 정기 사건을 실행한다.</summary>
    /// <param name="sid">처리할 Player 부모 번호다.</param>
    /// <param name="event">사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">전달 값이다.</param>
    /// <param name="fallback">선택된 조기 반환 이외의 이전 처리기다.</param>
    /// <returns>원문과 같은 반환 값이다.</returns>
    /// <remarks>2026-11-19 0.643에서 R4-4 Player 정기용으로 추가했다. 근거: cpppj o/RawPlayerRegular.cpp 24~43행의 RunPlayerRegular다. 새 정기 예약 실패(new 40)는 관리 코드에서 일어나지 않으므로 예약은 항상 성공으로 두고 실제 부착 실패는 null 반환으로 잇는다. 실제manager의State getter/Notify와같은헤더를사용하고제품Runtime전체수명을pin한다. Native UI의나머지통지는R6에서잇는다.</remarks>
    private float RunPlayerRegularSession(int sid, uint @event, uint count, float payload, RegularHandler? fallback)
    {
        if (_nativePlayerRegular is not null) return _surfaceStorage!.PlayerRegular(sid, @event, count, payload);
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("Player 정기 프로세스 미연결");
        var hooks = new PlayerRegularHooks
        {
            Assertion = kind => _playerRegularLogs.Add("assert:" + kind),
            Log = (group, text) => _playerRegularLogs.Add(group + ":" + text),
            ReserveRegular = static () => true,
            AddRegular = (parent, code, value) => { processes.AddRegular(parent, code, value); },
            TemplateState = CurrentPlayerTemplateState,
            TemplateChanged = NotifyPlayerTemplateState,
            TemplatePin = () => Gameplay.Borrowed() ? Gameplay.PinCurrentRuntime(this) : null,
        };
        return RawPlayerRegular.Run(Pool, MissionPlayer, OwnerMode, sid, @event, count, payload, hooks);
    }

    /// <summary>같은 장기 풀의 AI 통지 본체다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.650에서 R4-5 AI 런타임 결선용으로 추가했다. 근거: cpppj o/RawAiObjectNotice.h·cpp의 RawAiObjectNotice다.</remarks>
    private RawAiObjectNotice? _aiObjects;

    /// <summary>같은 장기 풀의 AI 월드 등록 본체다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.650에서 R4-5 AI 런타임 결선용으로 추가했다. 근거: cpppj o/RawAiWorldRegistration.h·cpp의 RawAiWorldRegistration이다.</remarks>
    private RawAiWorldRegistration? _aiWorld;

    /// <summary>같은 장기 풀의 AI 준비 본체다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.650에서 R4-5 AI 런타임 결선용으로 추가했다. 근거: cpppj o/RawAiPreparation.h·cpp의 RawAiPreparation이다.</remarks>
    private RawAiPreparation? _aiPreparation;

    /// <summary>같은 장기 풀의 AI 전략 설정 본체다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.650에서 R4-5 AI 런타임 결선용으로 추가했다. 근거: cpppj o/RawAiStrategySetup.h·cpp의 RawAiStrategySetup이다.</remarks>
    private RawAiStrategySetup? _aiStrategySetup;

    /// <summary>같은 장기 풀의 AI 전체 프레임 본체다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.650에서 R4-5 AI 런타임 결선용으로 추가했다. 근거: cpppj o/RawAiRuntime.h·cpp의 RawAiRuntime이다. 매 프레임 호출은 R6 틱 결선에서 잇는다.</remarks>
    private RawAiRuntime? _aiRuntime;

    /// <summary>AI 내용물 조회가 공유하는 현재 권한·내용물 TYPE다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.650에서 추가했다. 전략 설정과 통지의 finder가 같은 상태를 공유한다.</remarks>
    private ContainedFinderState? _aiFinderState;

    /// <summary>같은 실제 사제 Carrier에 전략 사전 파괴를 잇는 조회 본체다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-12-10 1.998에서 R6-live4c31 전략 파인더 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp의 전략 조립이 쓰는 priests Carrier 공유다. 검증·사전 파괴는 같은 실제 사제 Carrier에 잇고 종속 통지는 2026-12-13 2.005에서 같은 세션 통지 바인딩에 이었으며 실제 너겟 보충 본체는 후속에서 잇는다.</remarks>
    private RawCarrierPreDestroy? _aiStrategyFinder;

    /// <summary>조립한 전략 파인더 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawCarrierPreDestroy AiStrategyFinder => _aiStrategyFinder ?? throw new InvalidOperationException("AI 전략 파인더 미연결");

    /// <summary>같은 세션의 전략 종속 통지 장치다. 바인딩 전에는 null이며 실제 너겟 보충 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.005에서 R6-live4c38 전략 파인더 종속 통지 결선용으로 추가했다. 근거: 원본 00485e40의 인자 없는 전역 보충 부모다.</remarks>
    private Action? _aiStrategyDependentNotice;

    /// <summary>같은 세션의 전략 종속 통지 장치를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="notice">종속을 찾은 뒤에 실행하는 실제 전역 후처리 장치다.</param>
    /// <remarks>2026-12-13 2.005에서 R6-live4c38 전략 파인더 종속 통지 결선용으로 추가했다. 근거: 원본 00485e40의 인자 없는 전역 보충 부모다. 실제 너겟 보충 본체 연결은 후속에서 잇는다.</remarks>
    public void BindAiStrategyDependentNotice(Action notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        if (_aiStrategyDependentNotice is not null)
        {
            throw new InvalidOperationException("AI 전략 종속 통지 장치 중복 연결");
        }

        _aiStrategyDependentNotice = notice;
    }

    /// <summary>같은 세션의 전략 종속 통지를 실행한다. 바인딩 전에는 명시 오류다.</summary>
    /// <remarks>2026-12-13 2.005에서 R6-live4c38 전략 파인더 종속 통지 결선용으로 추가했다. 근거: 원본 00485e40의 인자 없는 전역 보충 부모다. 전략 파인더 갈고리와 검사가 같은 진입점을 공유하며 실제 너겟 보충 본체 연결은 후속에서 잇는다.</remarks>
    public void NotifyAiStrategyDependent()
    {
        (_aiStrategyDependentNotice ?? throw new InvalidOperationException("AI 전략 종속 통지 미연결(R6): 너겟 보충"))();
    }

    /// <summary>AI 준비·전략이 공유하는 섬 런타임 본체다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.653에서 추가했다. 지역 경계 조회가 같은 저장소를 공유한다.</remarks>
    private RawIslandRuntime? _aiIslands;

    /// <summary>AI 그래프 조회 본체다. BuildAiRuntimeDevices로 연결하기 전에는 null이다.</summary>
    /// <remarks>2026-11-19 0.657에서 추가했다. 준비·전략의 그래프 번호 조회가 같은 풀·표면을 공유한다.</remarks>
    private RawAiGraph? _aiGraph;

    /// <summary>AI 그래프 조회 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>같은 풀·표면의 그래프 조회 본체다.</returns>
    /// <remarks>2026-11-19 0.657에서 추가했다. L1에서 그래프 번호를 대조할 때 쓴다.</remarks>
    public RawAiGraph AiGraph => _aiGraph ?? throw new InvalidOperationException("AI 그래프 조회 미연결");

    /// <summary>AI 통지·실행시간 로그 기록이다. 화면 로그 UI는 R6에서 잇는다.</summary>
    /// <remarks>2026-11-19 0.650에서 추가했다. L1에서 통지·느린 틱 순서를 대조할 때 쓴다.</remarks>
    private readonly List<string> _aiRuntimeLogs = [];

    /// <summary>AI 준비·전략·등록 진단 기록이다.</summary>
    /// <remarks>2026-11-19 0.650에서 추가했다. L1에서 진단 순서를 대조할 때 쓴다.</remarks>
    private readonly List<string> _aiRuntimeDiagnostics = [];

    /// <summary>AI 통지 로그 기록을 빌려준다. 연결 뒤에도 비어 있을 수 있다.</summary>
    /// <returns>기록 뒤 누적 기록이다. 실제 화면 로그가 아니라 순서만 센다.</returns>
    /// <remarks>2026-11-19 0.650에서 추가했다. 실제 화면 로그 UI는 R6에서 잇는다.</remarks>
    public IReadOnlyList<string> AiRuntimeLogs => _aiRuntimeLogs;

    /// <summary>AI 진단 기록을 빌려준다. 연결 뒤에도 비어 있을 수 있다.</summary>
    /// <returns>기록 뒤 누적 기록이다.</returns>
    /// <remarks>2026-11-19 0.650에서 추가했다.</remarks>
    public IReadOnlyList<string> AiRuntimeDiagnostics => _aiRuntimeDiagnostics;

    /// <summary>AI 통지 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <remarks>2026-11-19 0.650에서 추가했다.</remarks>
    public RawAiObjectNotice AiObjects => _aiObjects ?? throw new InvalidOperationException("AI 통지 미연결");

    /// <summary>AI 월드 등록 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <remarks>2026-11-19 0.650에서 추가했다.</remarks>
    public RawAiWorldRegistration AiWorld => _aiWorld ?? throw new InvalidOperationException("AI 월드 등록 미연결");

    /// <summary>AI 준비 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <remarks>2026-11-19 0.650에서 추가했다.</remarks>
    public RawAiPreparation AiPreparation => _aiPreparation ?? throw new InvalidOperationException("AI 준비 미연결");

    /// <summary>AI 전략 설정 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <remarks>2026-11-19 0.650에서 추가했다. 0.658에서 신전 생산 TYPE을 실제 GameAux 상자로 이었다. 근거: cpppj src/client/RawCampaignSession.cpp 822행의 templeProduct다.</remarks>
    public RawAiStrategySetup AiStrategySetup => _aiStrategySetup ?? throw new InvalidOperationException("AI 전략 설정 미연결");

    /// <summary>AI 전체 프레임 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <remarks>2026-11-19 0.650에서 추가했다. 매 프레임 호출은 R6 틱 결선에서 잇는다.</remarks>
    public RawAiRuntime AiRuntime => _aiRuntime ?? throw new InvalidOperationException("AI 전체 프레임 미연결");

    /// <summary>AI 런타임이 공유하는 섬 런타임 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>준비·전략이 함께 쓰는 실제 섬 런타임이다.</returns>
    /// <remarks>2026-11-19 0.653에서 추가했다. L1에서 지역 경계를 둘 때 쓴다.</remarks>
    public RawIslandRuntime AiIslands => _aiIslands ?? throw new InvalidOperationException("AI 섬 런타임 미연결");

    /// <summary>같은 실제 중심·발자국으로 현재 SID 발 중심을 읽는다.</summary>
    /// <param name="sid">읽을 슬롯 번호다.</param>
    /// <returns>발 중심 좌표다.</returns>
    /// <remarks>2026-11-19 0.650에서 추가했다. 근거: cpppj RawFenceNeighbors.cpp의 Center 계산이다. 이웃 본체 없이 같은 풀·타입에서 읽는다.</remarks>
    private float[] AiFootCenter(int sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("AI 발 중심 TYPE 미연결");
        OriginalTypeRecord type = types[raw[RawSidPool.TypeOffset]];
        return [
            (float)(BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(14, 4))) - type.FootX * 0.5),
            (float)(BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(18, 4))) - type.FootY * 0.5)];
    }

    /// <summary>같은 섬 런타임의 현재 지역 경계를 float 사각형으로 읽는다.</summary>
    /// <param name="islands">같은 세션 저장소를 공유하는 섬 런타임이다.</param>
    /// <param name="region">조회할 지역 번호다.</param>
    /// <returns>좌·상·우·하 순서의 현재 경계다.</returns>
    /// <remarks>2026-11-19 0.653에서 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2866·2872행의 regionBounds 조립이다. 청크 int 경계의 16배 float 변환과 같다.</remarks>
    private static float[] AiRegionBounds(RawIslandRuntime islands, int region)
    {
        ArgumentNullException.ThrowIfNull(islands);
        FortRandomRectangle bounds = islands.Bounds(region);
        return [bounds.Left, bounds.Top, bounds.Right, bounds.Bottom];
    }

    /// <summary>AI 준비·전략·통지·등록·전체 프레임 본체와 세션 결선을 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">AI 런타임의 화신·공장·프로세스·해시 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">AI 런타임 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-19 0.650에서 R4-5 AI 런타임 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2831~2870행의 통지·등록 조립과 2937~2943행의 전체 프레임 조립이다. 수집자·시설·부족스캔·사제·배치·다리·운반은 후속에서 잇는다. 분산 SP·자금·지도상한은 0.654, 신전 생산은 0.658, 경제 세션 연결은 0.662에서 이었다. 지역 경계는 0.653에서 같은 섬 런타임으로, 그래프 조회는 0.657에서 같은 풀·표면으로 이었다. 매 프레임 호출도 후속 틱 결선에서 잇는다.</remarks>
    private void BuildAiRuntimeDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_aiPreparation is not null || _aiStrategySetup is not null || _aiObjects is not null || _aiWorld is not null || _aiRuntime is not null || _aiGraph is not null || _aiCarriers is not null || _aiPriests is not null)
        {
            throw new InvalidOperationException("AI 런타임 장치 중복 연결");
        }

        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("AI 런타임 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        RawPlayerWorld player = _livePlayerWorld ?? throw new InvalidOperationException("AI 런타임 화신 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("AI 런타임 해시 미연결");
        RawSquidReward hp = _fortHp ?? throw new InvalidOperationException("AI 런타임 HP 미연결");
        _aiFinderState = SessionContainedFinder;
        var finder = new RawCarrierPreDestroy(Pool, _aiFinderState, new CarrierPreDestroyHooks
        {
            ValidateDamageable = (sid, flags) => PriestWorld.Carrier.Validate(sid, flags),
            DamageablePre = (sid, flags) => PriestWorld.Carrier.PreDestroy(sid, flags),
            DependentFound = () => NotifyAiStrategyDependent(),
        });
        _aiStrategyFinder = finder;
        RawContainedCreate create = _fortContained ?? throw new InvalidOperationException("AI 런타임 내용물 생성 미연결");

        // 섬 조회가 같은 세션 기록·모드·목록·해시를 읽는 부모다. 거주 구역 owner는 실제 지정으로 잇는다.
        RawIslandRuntime islands = BuildIslands(new IslandRuntimeHooks
        {
            SetResidenceOwner = (sid, owner) => SetFortObjectOwner(sid, owner),
            Assertion = text => _aiRuntimeDiagnostics.Add("island:" + text),
        });
        _aiIslands = islands;
        var graph = new RawAiGraph(Pool, types, hash.BorrowEntries(0), new AiGraphHooks
        {
            GraphReady = () => _worldGraph is not null,
            FenceType = () => _fenceMarkerType.Value,
            WindArcherType = () => unchecked((uint)FindTypeByName(types, "windArcher")),
            GraphAssertion = (a, b, c) => _aiRuntimeDiagnostics.Add("graph:" + a + ":" + b + ":" + c),
            Contained = _aiFinderState,
        });
        _aiGraph = graph;
        var preparation = new RawAiPreparation(AiBrainMemory, Pool, PlayerRecords, Alliances,
            new AiPreparationGlobals
            {
                LocalOwner = () => MissionPlayer.BattleOwner,
                PlayerKnown = () => MissionPlayer.PlayerKnown,
                NoRegion = () => TerrainGlobals.NoRegion,
                InvalidGraph = () => TerrainBookkeeping.InvalidGraph,
                Now = () => ProcessTime.Value,
            },
            new AiPreparationHooks
            {
                MissingEnemyAssertion = () => _aiRuntimeDiagnostics.Add("assert:enemyPlayerId != INVALID_PLAYER_ID"),
                Priest = owner => new RawPriestLookup(Pool, PriestState.Priests).Find(owner),
                Temple = region => islands.Temple(region),
                MaxHitPoints = sid => hp.MaxHitPoints(sid),
                PointDistance = (source, target) =>
                {
                    double dx = source[0] - target[0], dy = source[1] - target[1];
                    return Math.Sqrt(dx * dx + dy * dy);
                },
                Graph = sid => (_aiGraph ?? throw new InvalidOperationException("AI 그래프 조회 미연결")).GraphFor(sid),
                RegionBounds = region => AiRegionBounds(islands, region),
                StoredSp = owner => BitConverter.UInt32BitsToSingle(Sp.Get(owner)),
                AddLocalSp = SyncLocalAiSp,
                Demo = () => _aiDemo(),
                KnowledgeOpen = () => Gameplay.Cursor.LockDepth == 0,
                BlockingGumpOpen = () => _aiBlockingGump(),
                InitialScan = token => (_aiWorld ?? throw new InvalidOperationException("AI 초기 전체 등록 미연결")).FullScan(token),
            });
        var objects = new RawAiObjectNotice(AiBrainMemory, Pool, types, PlayerRecords,
            () => ProcessTime.Value,
            () => unchecked((uint)FindTypeByName(types, "outpost")),
            () => OwnerMode.Challenge,
            new AiObjectNoticeHooks
            {
                CarrierTargets = sid => AiCarrierTargets(sid),
                DistanceSquared = (first, second) =>
                {
                    float[] source = AiFootCenter(first), target = AiFootCenter(unchecked((int)second));
                    double dx = source[0] - target[0], dy = source[1] - target[1];
                    return dx * dx + dy * dy;
                },
                Log = (brain, entry) => _aiRuntimeLogs.Add(brain + ":" + entry.Kind + ":" + entry.Object),
            });
        var world = new RawAiWorldRegistration(AiBrainMemory, Pool, types, PlayerRecords, Alliances, hash.BorrowEntries(0), objects,
            new AiWorldRegistrationHooks
            {
                Center = sid => AiFootCenter(unchecked((int)sid)),
                FartherGeyser = (brain, sid) => _aiRuntimeLogs.Add(brain + ":farther:" + sid),
                MissingSurface = sid => _aiRuntimeDiagnostics.Add("surface:" + sid),
            });
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("AI 런타임 프로세스 미연결");
        Action<int, uint> destroy = BuildSessionDestroy("AI 전략", processes);
        var strategy = new RawAiStrategySetup(AiBrainMemory, player, preparation, finder, create, _aiFinderState, types, Game, Alliances,
            new AiStrategySetupGlobals
            {
                LocalOwner = () => MissionPlayer.BattleOwner,
                NoRegion = () => TerrainGlobals.NoRegion,
                TempleProduct = () => GameAux.TempleProductTypeBox.Value,
                BridgeType = () => BridgeState.BridgeType,
                // 지도 상한은 독립 입력 기본값 256을 쓴다. 공유 Client 주소 연결은 R6에서 잇는다.
                // 2026-11-19 0.654에서 추가했다. 근거: cpppj RawCarrierDropPoint.h 10행의 독립 기본값이다.
                MapLimit = () => 256,
                Now = () => ProcessTime.Value,
            },
            new AiStrategySetupHooks
            {
                RegionBounds = region => AiRegionBounds(islands, region),
                Temple = region => islands.Temple(region),
                Destroy = (sid, flags) => destroy(sid, flags),
                Assertion = text => _aiRuntimeDiagnostics.Add("strategy:" + text),
                Demo = () => _aiDemo() != 0,
            });
        BuildAiEconomyDevice();
        BuildAiFactoryDevice(types, player, strategy);
        BuildAiCollectorsDevice(types, strategy);
        BuildAiDrySpotsDevice();
        BuildAiBuildSearchDevice(types);
        BuildAiDropEvaluationDevice(types);
        BuildAiFakeDrySpotsDevice();
        BuildAiResourceChoiceDevice(types);
        BuildAiMovementDevice(types, destroy);
        BuildAiCarriersDevice(types, destroy);
        BuildAiBuildChoiceDevice(types);
        BuildAiPriestDevice(processes);
        BuildAiDropsDevice(types, strategy, destroy);
        var runtime = new RawAiRuntime(AiBrainMemory, PlayerRecords,
            new AiRuntimeGlobals
            {
                Battle = () => OwnerMode.Battle,
                Timing = () => 0u,
                DryLog = () => Gameplay.AiDebug.Word(0x52f3dc),
            },
            new AiRuntimeHooks
            {
                Initialize = brain => strategy.Initialize(brain),
                // 20차: 기존 준비 단계 뒤에 개선 전략을 평가한다. 기존 전략 AI에는 아무 일도 하지 않는다. (2026-12-24 CP-AI20)
                Prepare = brain => { preparation.Update(brain); AiImproved.Update(brain); },
                SelectGoal = brain => strategy.SelectGoal(brain),
                Collectors = brain => AiCollectors.Ensure(brain),
                Factories = brain => AiFactories.Manage(brain),
                DryScan = brain => AiDrySpots.Scan(brain),
                DryNotice = (brain, kind, fake) =>
                {
                    if (BinaryPrimitives.ReadUInt32LittleEndian(AiBrainMemory.Bytes(brain).AsSpan(0xb00, 4)) == 0)
                    {
                        return;
                    }

                    LogAiDrySpotNote(brain, kind, fake);
                },
                Priest = (brain, number) =>
                {
                    if (number > 65535 || number >= (uint)Pool.Capacity)
                    {
                        throw new ArgumentOutOfRangeException(nameof(number), "AI 사제 SID 범위");
                    }

                    if (!PriestGuard.Watch(brain, number)) AiPriests.Act(brain, new Sid(unchecked((ushort)number))); // 20차 개선 AI의 사제 안전 확인이 먼저다. 2026-12-29 DN 2.503
                },
                // 20차: 배치 뒤 예정 화력을 기록하고, 거점이 있으면 기존 다리 전략 대신 거점용 다리 진행을 쓴다. (2026-12-24 CP-AI20)
                Drops = token => { AiDrops.Run(token); AiImprovedAfterDrops(token); },
                Bridges = token => { if (!AiImproved.Bridges(token)) AiBridgeStrategies.Update(token); },
                Carriers = brain => AiCarriers.Act(brain),
                Economy = brain => AiEconomy.Reconcile(brain),
                Money = owner => BitConverter.UInt32BitsToSingle(Sp.Get(owner)),
                Wall = () => ProcessTime.Value,
                Took = (brain, elapsed) => _aiRuntimeLogs.Add(brain + ":took:" + elapsed),
                Assertion = (text, line) => _aiRuntimeDiagnostics.Add("runtime:" + line + ":" + text),
                Destruct = brain => { AiImproved.Forget(brain); AiConstructorFor(brain).Destruct(brain); },
                Free = brain => AiConstructorFor(brain).FreeBody(brain),
            });
        _aiPreparation = preparation;
        _aiObjects = objects;
        _aiWorld = world;
        _aiStrategySetup = strategy;
        BuildAiBridgesDevice(types, strategy, sid => (_aiGraph ?? throw new InvalidOperationException("AI 다리 그래프 미연결")).GraphFor(sid.Value));
        _aiRuntime = runtime;
        RawPostPop terrainPostPop = _terrainPostPop ?? throw new InvalidOperationException("AI 통지 지형 분배 미연결");
        terrainPostPop.BindPatchAiNotice((owner, sid, added) => objects.Notice(owner, sid, added));
    }

    /// <summary>같은 brain에 00416eb0 준비 전체를 명시 호출한다. 없으면 거짓이다.</summary>
    /// <param name="owner">준비할 AI 소유자다.</param>
    /// <returns>brain이 있어 준비를 실행하면 참이다.</returns>
    /// <remarks>2026-11-19 0.650에서 R4-5 AI 초기화용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 461행의 PrepareAi다. 매 프레임 호출은 R6 틱 결선에서 잇는다.</remarks>
    public bool PrepareAi(uint owner)
    {
        if (!AiBrains.TryGetValue(owner, out uint brain))
        {
            return false;
        }

        (_aiPreparation ?? throw new InvalidOperationException("AI 준비 미연결")).Update(brain);
        AiImproved.Update(brain); // 자동 프레임의 준비 단계와 같다. 2026-12-29 DN 2.503(cpppj CP1592)
        return true;
    }

    /// <summary>같은 brain의 00414af0 초기 전략을 명시 재시도한다. 258 완료 여부를 반환한다.</summary>
    /// <param name="owner">초기화할 AI 소유자다.</param>
    /// <returns>258이 서 있으면 참이다.</returns>
    /// <remarks>2026-11-19 0.650에서 R4-5 AI 초기화용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 462행의 InitializeAi다. 매 프레임 호출은 R6 틱 결선에서 잇는다.</remarks>
    public bool InitializeAi(uint owner)
    {
        if (!AiBrains.TryGetValue(owner, out uint brain))
        {
            return false;
        }

        (_aiStrategySetup ?? throw new InvalidOperationException("AI 전략 설정 미연결")).Initialize(brain);
        return BinaryPrimitives.ReadUInt32LittleEndian(AiBrainMemory.Bytes(brain).AsSpan(0x258, 4)) != 0;
    }

    /// <summary>스프라이트 가상표 부모를 스프라이트 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">스프라이트가 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-19 0.651에서 R4-4 스프라이트 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 1772행의 스프라이트 분기다.</remarks>
    private RegularHandler RegularHandlerWithSprite(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (RawSpriteRegular.Handles(Pool, sid))
        {
            SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("스프라이트 정기 프레임 미연결");
            return RawSpriteRegular.Run(Pool, WorldFrames, frames, sid, payload);
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>스프라이트 정기 분배 장치를 세션에 연결한다. Pop 분배는 기존 지형 경로를 그대로 쓴다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">스프라이트 정기 분배의 프레임 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">스프라이트 정기 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-19 0.651에서 R4-4 스프라이트 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 1772행이다. 사건·개수와 무관하며 난수를 소비하지 않는다.</remarks>
    private void BuildSpriteRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_beforeSpriteRegular is not null)
        {
            throw new InvalidOperationException("스프라이트 정기 분배 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("스프라이트 정기 분배 프로세스 미연결");
        if (_terrainFrames is null)
        {
            throw new InvalidOperationException("스프라이트 정기 프레임 미연결");
        }

        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("스프라이트 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        _beforeSpriteRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithSprite(_beforeSpriteRegular));
    }

    /// <summary>스프라이트 정기 분배 전에 사용하던 공통 정기 분배기다. 해제 순서는 스프라이트가 먼저다.</summary>
    /// <remarks>2026-11-19 0.651에서 R4-4 스프라이트 정기용으로 추가했다. 스프라이트 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeSpriteRegular;

    /// <summary>오벨리스크 가상표 부모를 매몰 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">매몰이 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-19 0.659에서 R4-4 매몰 정기용으로 추가했다. 근거: cpppj client/RawSurfaceStorage.cpp 300행의 Native 분기 0x50a748이다.</remarks>
    private RegularHandler RegularHandlerWithBuried(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (RawBuriedRegular.Handles(Pool, sid))
        {
            // Native는 세션마다 본체를 만들지 않고 첫 Client의 실제 장기 난수/프레임을 빌린다.
            if (_surfaceStorage?.UsesNativeTransmissionDevices() == true) return _surfaceStorage.BuriedRegular().Handle(sid, ev, count, payload);
            SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("매몰 정기 프레임 미연결");
            return new RawBuriedRegular(Pool, WorldFrames, frames, Game).Handle(sid, ev, count, payload);
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>매몰 정기 분배 장치를 세션에 연결한다. Pop 분배는 기존 지형 경로를 그대로 쓴다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">매몰 정기 분배의 프레임 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">매몰 정기 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-19 0.659에서 R4-4 매몰 정기용으로 추가했다. 근거: cpppj client/RawSurfaceStorage.cpp 193~195행의 BuriedRegular 조립과 300행의 분기다. event0의 0 나머지는 같은 게임 난수를 소비한다.</remarks>
    private void BuildBuriedRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_beforeBuriedRegular is not null)
        {
            throw new InvalidOperationException("매몰 정기 분배 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("매몰 정기 분배 프로세스 미연결");
        if (_terrainFrames is null)
        {
            throw new InvalidOperationException("매몰 정기 프레임 미연결");
        }

        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("매몰 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        _beforeBuriedRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithBuried(_beforeBuriedRegular));
    }

    /// <summary>매몰 정기 분배 전에 사용하던 공통 정기 분배기다. 해제 순서는 매몰이 먼저다.</summary>
    /// <remarks>2026-11-19 0.659에서 R4-4 매몰 정기용으로 추가했다. 오벨리스크 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeBuriedRegular;

    /// <summary>Dude 정기 분배 전에 사용하던 공통 정기 분배기다. 해제 순서는 Dude가 먼저다.</summary>
    /// <remarks>2026-11-23 0.891에서 R4-4 Dude 정기용으로 추가했다. Dude 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeDudeRegular;

    /// <summary>Disc 정기 분배 전에 사용하던 공통 정기 분배기다. 해제 순서는 Disc가 먼저다.</summary>
    /// <remarks>2026-11-23 0.893에서 R4-4 Disc 정기용으로 추가했다. Disc 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeDiscRegular;

    /// <summary>Disc 가상표(0x50b570/CD 0x501440) 부모를 Disc 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">Disc가 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-23 0.893에서 R4-4 Disc 정기용으로 추가했다. 근거: cpppj client/RawSurfaceFrameRegular.cpp의 DiscRegular 조립이다. 방향/클러스터 표는 RiftTypeTable이 타입 표에 채운 값을 그대로 쓴다.</remarks>
    private RegularHandler RegularHandlerWithDisc(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (_discRegular is not null && _discRegular.Handles(sid)) return _discRegular.Handle(sid, ev, count, payload);

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>Disc 정기 분배 장치를 세션에 연결한다. 방향/클러스터 표는 타입 표의 값을 그대로 쓴다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">Disc 정기 분배의 프로세스·프레임 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">Disc 정기 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-23 0.893에서 R4-4 Disc 정기용으로 추가했다. 근거: cpppj client/RawSurfaceFrameRegular.cpp 13~19행의 DiscRegular 조립이다. typed 산술을 쓰며 Native 분기는 장기 저장소가 갖는다.</remarks>
    public void BuildDiscRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_beforeDiscRegular is not null)
        {
            throw new InvalidOperationException("Disc 정기 분배 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("Disc 정기 분배 프로세스 미연결");
        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("Disc 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("Disc 정기 프레임 미연결");
        ArcherTypeData[] archer = types.Select(type => new ArcherTypeData(type.Directions, type.FrameCount)).ToArray();
        _discRegular = new RawDiscRegular(Pool, archer, frames);
        _beforeDiscRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithDisc(_beforeDiscRegular));
    }

    /// <summary>Disc 정기 본체다. 방향/클러스터 표와 실제 지정기를 세션 수명과 같이 유지한다.</summary>
    private RawDiscRegular? _discRegular;

    /// <summary>Dais 정기 분배 전에 사용하던 공통 정기 분배기다. 해제 순서는 Dais가 먼저다.</summary>
    /// <remarks>2026-11-23 0.895에서 R4-4 Dais 정기용으로 추가했다. Dais 가상표가 아니면 이전 처리기로 넘긴다.</remarks>
    private RegularHandler? _beforeDaisRegular;

    /// <summary>정기 처리(가상 +5c)가 공통 피해 부모 0044b900인 10.78 가상표 14개다. 이 표의 객체가 받은 예약 피해는 자산 정기 본체가 처리한다.</summary>
    /// <remarks>2026-12-25 2.469에서 추가했다. 근거: cpppj client/CampaignDamageableRegularTables.inc의 13개와 RawCampaignSession.cpp 1809행의 불워크(0x50ea08)다.</remarks>
    private static readonly HashSet<uint> CommonDamageableRegularTables =
    [
        0x501ea0u, 0x509930u, 0x5099e8u, 0x509aa0u, 0x50a1e8u, 0x50a388u, 0x50b6e8u,
        0x50b7c0u, 0x50b888u, 0x50b9b8u, 0x50bad0u, 0x50e940u, 0x50ea08u, 0x50ead0u,
    ];

    /// <summary>Dais 가상표(패치 0x507950/CD 0x504090) 부모를 Dais 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">Dais가 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-23 0.895에서 R4-4 Dais 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 1766행의 typed 경로 Dais 분기다. 의식 공통 후처리·예약은 실제 장치를 쓰고 나머지는 R6에서 잇는다.</remarks>
    private RegularHandler RegularHandlerWithDais(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        if (_daisRegular is not null && _daisRegular.Handles(sid)) return _daisRegular.Handle(sid, ev, count, payload);
        // 내용물 Form의 정기는 재충전이다. 첫 실행은 지연을 돌려주고 다음 실행에서 "사용 불가" 비트를 지워 다시 붙인다.
        // 2026-12-19 2.309: 이 분배가 없어 AI가 한 번 전개한 유닛·발전기·대포를 다시 만들지 못했다. 근거: cpppj ContentFormHost.cpp의 Damage다.
        if (_worldContentForms is { } contentForms && BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) == new RawSquidForms(Pool).Vtable(6))
            return contentForms.Damage(sid, unchecked((int)count), payload);
        // 사제가 짓는 건물(워크샾 0x4000·신전 0x200·제단 0x400000)의 피해(6699)와 건설 시작(6700)은 Damageable 부모인 자산 정기 본체가 처리한다.
        // 정기 처리가 공통 피해 부모인 14개 가상표(제네레이터·대포·불워크 등)의 예약 피해와 재건설도 같은 본체가 처리한다.
        // 이전 처리기 사슬에는 이 부모를 받는 곳이 없어 사제가 도착해도 완공되지 않던 것을 2026-12-19 2.300에서 고쳤다.
        // 2.300은 사제 건물만 받아, 옆 건물이 부서질 때의 연쇄 피해가 제네레이터와 대포에는 들어가지 않았다. 2026-12-25 2.469에서 cpppj와 같은 표로 넓혔다.
        if (ev is 6699 or 6700 && _daisAssetRegular is { } asset && _terrainPopTypes is { } popTypes
            && ((popTypes[Pool.Slot(sid)[10]].Flags2 & 0x404200u) != 0
                || CommonDamageableRegularTables.Contains(BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)))))
            return asset.DamageableHandle(sid, ev, count, payload);

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>Dais 정기 분배 장치를 세션에 연결한다. 의식 공통 후처리는 실제 장치를 쓰고 나머지는 R6에서 잇는다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">Dais 정기 분배의 프로세스·프레임·해시·장소·공통 후처리 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">Dais 정기 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-23 0.895에서 R4-4 Dais 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 2654행의 typed 경로 Dais 조립이다. 사제/룬 조회는 실제 본체를 쓰고 의식·건설 예약은 실제 Host에 부착한다. 2026-11-25 0.996에서 로컬 SP 가산과 0x307 공유 부착을 실제 장치로 연결했다. 근거: cpppj o/RawDaisRegular.cpp 243~245행의 MakeDaisRegularHooks(Frame/Host/로컬 SP)와 신전 0x307 AddSharedRegular. 2026-12-13 2.025에서 Damageable을 세션 자산 정기 본체에 이었다. 근거: cpppj src/client/RawCampaignRitual.inc 116행의 dais damageable 조립이다. 2026-12-13 2.034에서 DamageGround를 지면 충돌 본체에 이었다. 근거: cpppj src/client/RawCampaignSession.cpp 1557행의 MakeAssetGunImpactHooks 조립이다. 2026-12-13 2.037에서 HitPoints를 실제 피해 분배에 이었다. 근거: cpppj src/client/RawCampaignSession.cpp 1558~31행의 asset regular hitPoints 조립이다. 2026-12-13 2.038에서 FindAttached를 내용물 조회에, StartConstruction을 건설 진행 시작에 이었다. 근거: cpppj src/client/RawCampaignAssetBindings.cpp 169행의 findAttached 조립과 RawCampaignSession.cpp 33~35행의 startConstruction 조립이다. 2026-12-13 2.039에서 룬 StartConstruction을 건설 진행 시작에 이었다. 근거: cpppj src/client/RawCampaignRitual.inc 93행의 rune startConstruction 조립이다. 2026-12-13 2.041에서 Dais 사제 후반의 낙하·보호막 확보·해제를 같은 사제 월드에 이었다. 근거: cpppj src/client/RawPriestWorldBindings.cpp 131~132행의 tail 조립이다.</remarks>
    public void BuildDaisRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_beforeDaisRegular is not null)
        {
            throw new InvalidOperationException("Dais 정기 분배 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("Dais 정기 분배 프로세스 미연결");
        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("Dais 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("Dais 정기 프레임 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("Dais 정기 해시 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("Dais 정기 장소 미연결");
        RawPostPop terrainPostPop = _terrainPostPop ?? throw new InvalidOperationException("Dais 정기 지형 후처리 미연결");
        IReadOnlyList<SquidDisplayShape> shapes = _terrainPopShapes ?? throw new InvalidOperationException("Dais 정기 표시 미연결");
        if (shapes.Count != types.Count)
        {
            throw new InvalidOperationException("Dais 정기 표시·TYPE 물리 불일치");
        }

        RegularHandler? fallback = processes.Regular();
        var footprint = new RawSquidNeighbors(Pool, hash, spots, types, new RiftFrameCodeTables(WorldFrames));
        var reward = new RawSquidReward(Pool, types, TerrainBookkeeping, new SquidRewardState(), Sp);
        reward.BindPatchWallet(CreditAiWallet);
        // 의식 후속 단계는 생성 시 사본이 아니라 같은 Client의 현재 권한과 사제 TYPE을 읽는다.
        var templeState = new TempleRitualState { SharedAuthority = Gameplay.Authority, SharedPriestType = GameAux.PriestTypeBox, SharedRuneType = GameAux.RuneTypeBox };
        RawTempleRitual? ritual = null;
        var templeHooks = new TempleRitualHooks
        {
            Create = (type, flags) => (_terrainFactory ?? throw new InvalidOperationException("Dais 의식 Rune 생성 공장 미연결(R6)")).Create(type, (SidAllocation)flags),
            SetHitPoints = (sid, value) => RawSquidHitPoints.Set(Pool, sid, value),
            SetOwner = (sid, owner) => (_islandOwner ?? throw new InvalidOperationException("Dais 의식 Rune 소유자 미연결(R6)")).Set(sid, owner),
            Pop = (sid, x, y, flags) => TerrainPopObject(sid, x, y, flags),
            PlayAt = (x, y, name, loop) => PlayDaisSoundAt(x, y, name, loop),
            ReserveShared = () => ReserveDaisRitual(),
            AddShared = (sid, @event, payload) => AddDaisRitual(sid, @event, payload),
            Count = sid => _daisVirtualCount?.Invoke(sid) ?? ritual!.Count(sid),
        };
        var actions = new RawPriestRitualActions(Pool, WorldFrames, new()
        {
            SetFrame = (sid, frame, flags) => frames.Set(sid, frame, flags),
            ReserveShared = () => ReserveDaisRitual(),
            AddShared = (sid, @event, payload) => AddDaisRitual(sid, @event, payload),
        });
        ritual = new RawTempleRitual(Pool, hash, types, WorldFrames, shapes, spots, footprint, reward, actions, templeState, templeHooks);
        _templeRitual = ritual;
        var runeState = new RunePostPopState
        {
            SharedDaisType = GameAux.DaisTypeBox, SharedAltarType = GameAux.AltarTypeBox,
            SharedRuneType = GameAux.RuneTypeBox, SharedSuppressedDurationRead = () => WorldGlobals.MissionPost,
        };
        var rune = new RawRunePostPop(Pool, hash, types, runeState, terrainPostPop, new()
        {
            ReserveRegular = () => ReserveRuneRegular(),
            AddRegular = (sid, @event, payload) => AddRuneRegular(sid, @event, payload),
            StartConstruction = (sid, seconds) => WorldConstructionProgress.Start(sid, seconds),
            PlayerFlags = Pool.Edition == OriginalEdition.Patch1078
                ? owner => owner <= 8 ? PlayerRecords[owner * 0xb4 + 0x50] : throw new ArgumentOutOfRangeException(nameof(owner), "룬 현재 Player 범위")
                : null,
        });
        terrainPostPop.SetRunePostPop(rune);
        _livePostPop?.SetRunePostPop(rune);
        if (Pool.Edition == OriginalEdition.Patch1078)
        {
            var priestPrefix = new RawPriestPostPop(Pool, reward, new PriestPostPopState(),
                RawPriestPostPop.MakePriestPostPopProcessHooks(processes),
                () => GameAux.PriestTypeBox.Value);
            var priestCarrier = new RawCarrierPostPop(Pool, types, new CarrierPostPopState(),
                RawCarrierPostPop.MakeCarrierPostPopHooks(Pool, terrainPostPop,
                    _ => throw new InvalidOperationException("Dais 사제 운반체 확인 미연결(R6)"),
                    (_, _, _) => throw new InvalidOperationException("Dais 사제 지면 받침 미연결(R6)")));
            var priestBody = new RawPriestPostPopTail(Pool, priestPrefix, priestCarrier,
                new RawPriestState(Pool, reward, types, spots), WorldFrames, spots, new PriestPostPopTailHooks
                {
                    Fall = sid => PriestWorld.BeginPriestFall(sid),
                    EnsureShield = sid => PriestWorld.EnsurePriestShield(sid),
                    ClearShield = sid => { int found = PriestWorld.Forcefield.Find(sid); if (found > 0 && found < Pool.Capacity) DestroyWorldObject(found, 0); },
                });
            terrainPostPop.SetPriestPostPop(priestBody);
        }
        var carrier = new RawCarrierPreDestroy(Pool, new ContainedFinderState(), new()
        {
            ValidateDamageable = (_, _) => throw new InvalidOperationException("Dais 선택조회는 Carrier 삭제검사를 실행하지 않는다"),
            DamageablePre = (_, _) => throw new InvalidOperationException("Dais 선택조회는 Carrier 삭제를 실행하지 않는다"),
            DependentFound = () => throw new InvalidOperationException("Dais 선택조회는 Carrier 후처리를 실행하지 않는다"),
        });
        var lookup = new RawContainedLookup(Pool, DestroyWorldObject);
        var path = new RawPathStart(Pool, hash, types, processes, lookup, frames, new RawPathStartState(new SquidProcessState()), new()
        {
            ProcessType = _ => throw new InvalidOperationException("Dais Path 조회 미연결(R6)"),
            Create = _ => throw new InvalidOperationException("Dais Path 생성 미연결(R6)"),
            Metadata = _ => throw new InvalidOperationException("Dais Path 메타 미연결(R6)"),
            ClearBlocked = (point, type, owner) => ClearDaisBlocked(point, type, owner),
        });
        var state = new DaisRegularState(templeState, runeState, new SquidProcessState(), new SquidRewardState(), unchecked((uint)MissionPlayer.BattleOwner));
        if (Pool.Edition == OriginalEdition.Patch1078) state.BindPlayerRecords(Pool.Edition, PlayerRecords);
        state.SharedLocalOwner = () => unchecked((uint)MissionPlayer.BattleOwner);
        state.SharedNuggetType = GameAux.NuggetTypeBox;
        _daisState = state;
        int[] elements = new int[types.Count];
        // 모든 타입 번호의 원소를 같은 실제 TYPE 표에서 읽는 반복문이다.
        for (int index = 0; index < elements.Length; index++)
        {
            elements[index] = types[index].Theme;
        }

        // 자산 정기 분배도 현재 세션 권한·FortMode·AI checking을 소비 위치에서 읽는다.
        // 근거: cpppj RawCampaignSession.cpp 1112·1128행과 Prepare의 regularState.fortMode 갱신이다. (2026-12-18 2.271)
        var assetState = new AssetRegularState
        {
            SharedAuthority = Gameplay.Authority,
            SharedFortMode = OwnerMode.FortBox,
        };
        assetState.CheckingForms.Bind(() => AiChecking.Read());
        _daisAssetState = assetState;
        AssetPostPopState assets = _vortexAssetState ?? new AssetPostPopState();
        var assetHooks = new AssetRegularHooks
        {
            ThemeMode = () => _themeModeReader?.Invoke() ?? 1u,
            NotifySurface = sid => (_fortBuilding ?? throw new InvalidOperationException("Dais 자산 표면 통지 미연결(R6)")).NotifySurface(sid),
            Surface = (x, y) => RawPathSurface.SurfaceAt(_terrainHash ?? throw new InvalidOperationException("Dais 자산 지면 찾기 미연결(R6)"), new RawPathPoint { X = x, Y = y }),
            SetOwner = SetFortObjectOwner,
            // 거주 구역 정기 사건 2(주민 Dude 생성, 00450a90)를 cpppj RawCampaignSession.cpp 1553~1555행처럼 같은 실제 Dude 생성·작업·입구 장치에 잇는다.
            // 그전에는 "Dais 자산 주민 생성 미연결(R6)" 예외였다. (2026-12-24 DN 2.414, R6-04)
            ResidenceEvent2 = SpawnResidenceDude,
            DisplayUpdate = (parent, flags) => (_terrainDisplay ?? throw new InvalidOperationException("Dais 자산 표시 갱신 미연결(R6)")).Update(Pool.Slot(parent), flags),
            // 신전 상승의 정기 사건 0·3·4다. 그전에는 미연결이라 상승이 종료로 이어졌다. (2026-12-23 DN 2.400)
            AscendTick = (sid, count) => EnsureVortexWorld().Tick(new Sid(unchecked((ushort)sid)), count),
            PlayerLeavingNotice = NoticeVortexLeaving,
            CountForeignOwnedIslands = owner => EnsureVortexWorld().CountForeignOwnedIslands(owner),
            IslandNumber = (x, y) => unchecked((uint)RegionIslandAt(x, y)),
            RequestLeave = RequestVortexDeparture,
            SuppressLeaveRequest = () => BridgeState.Mission,
            Descend = QueueVortexDescend,
            RegionNumber = (_, _) => throw new InvalidOperationException("Dais 자산 지역 조회 미연결(R6)"),
            RemoveAnimation = (_, _) => throw new InvalidOperationException("Dais 자산 애니메이션 제거 미연결(R6)"),
            DamageGround = EmitGroundGunImpact,
            HitPoints = (sid, amount, owner, attacker) => checked((int)WorldDamageBindings.AssetHitResult(sid, checked((int)amount), unchecked((uint)owner), checked((int)attacker))),
            FindAttached = (sid, type) => new RawContainedLookup(Pool, DestroyWorldObject).Find(sid, type),
            StartConstruction = (sid, duration) => WorldConstructionProgress.Start(sid, duration),
            BeginFactoryUpgrade = (_, _) => throw new InvalidOperationException("Dais 자산 공장 착공 미연결(R6)"),
            FinishFactoryUpgrade = _ => throw new InvalidOperationException("Dais 자산 공장 완료 미연결(R6)"),
            FactoryFlare = (_, _, _) => throw new InvalidOperationException("Dais 자산 공장 플레어 미연결(R6)"),
            State = (sid, value) => BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(sid)[12..], value),
            VirtualCount = sid => unchecked((int)ritual!.Count(sid)),
        };
        _daisAssetRegular = new RawAssetRegular(Pool, hash, types, WorldFrames, elements, frames, new RawFrameAdvance(Pool, WorldFrames, frames), Game, assets, assetState, assetHooks);
        _daisRegular = new RawDaisRegular(Pool, hash, types, WorldFrames, ritual, rune, carrier, processes, lookup, path, state, DaisRegularHooks(reward, unchecked((uint)MissionPlayer.BattleOwner)));
        // 의식 중 사제 걸음은 사용자·AI 이동과 같은 실제 경로를 쓴다. 미연결이라 희생 시작에서 종료하던 것을 2026-12-19 2.310에서 고쳤다.
        _daisRegular.PathOverride = StartMotionPath;
        _beforeDaisRegular = fallback;
        processes.SetRegularHandler(RegularHandlerWithDais(_beforeDaisRegular));
    }

    /// <summary>Dais 정기 본체다. 의식 공통 후처리·예약 장치를 세션 수명과 같이 유지한다.</summary>
    private RawDaisRegular? _daisRegular;

    /// <summary>같은 세션의 Dais 자산 정기 본체다. Dais Damageable 갈고리와 같은 수명을 공유한다.</summary>
    /// <remarks>2026-12-13 2.025에서 R4-4 잔여 연결 Dais Damageable 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 116행의 dais damageable 조립이다.</remarks>
    private RawAssetRegular? _daisAssetRegular;
    /// <summary>Dais 자산 정기 분배가 같은 세션 권한·FortMode를 빌리는 상태다. 2026-12-18 2.271에서 검사·공유 장치 확인용으로 보관한다.</summary>
    private AssetRegularState? _daisAssetState;

    /// <summary>같은 세션의 실제 신전 의식 본체다. Dais 정기 장치와 같은 수명을 공유한다.</summary>
    private RawTempleRitual? _templeRitual;

    /// <summary>실제 세션 신전 의식 본체를 빌려준다. Dais 정기 장치 연결 전에는 명시 오류다.</summary>
    /// <returns>같은 풀·해시·TYPE·프레임의 실제 의식 본체다.</returns>
    /// <remarks>2026-11-25 1.034에서 WP-1 Cleanup 상위 설치용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 3819행의 effects.cleanup.ritual이 쓰는 같은 templeRitual이다. 2026-12-13 2.022에서 Rune 생성·HP·소유자·배치·위치 음향을 실제 장치에 이었다.</remarks>
    public RawTempleRitual TempleRitual => _templeRitual ?? throw new InvalidOperationException("실제 세션 신전 의식 미연결");

    /// <summary>같은 세션 Dais 사운드 서비스의 위치 음향 장치다. 바인딩 전에는 null이며 실제 장면 소리 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.010에서 R4-4남음2 Dais 위치 음향 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 3772행의 hooks playAt 조립이다.</remarks>
    private Action<float, float, string, uint>? _daisSoundAt;

    /// <summary>같은 세션 Dais 사운드 서비스의 위치 음향기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="sound">같은 위치에 같은 이름으로 재생하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.010에서 R4-4남음2 Dais 위치 음향 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 3772행의 hooks playAt 조립이다. 실제 장면 소리 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisSoundAt(Action<float, float, string, uint> sound)
    {
        ArgumentNullException.ThrowIfNull(sound);
        if (_daisSoundAt is not null)
        {
            throw new InvalidOperationException("Dais 위치 음향 장치 중복 연결");
        }

        _daisSoundAt = sound;
    }

    /// <summary>같은 세션 Dais 사운드 서비스로 위치 음향을 재생한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="x">재생할 X 좌표다.</param>
    /// <param name="y">재생할 Y 좌표다.</param>
    /// <param name="name">재생할 소리 이름이다.</param>
    /// <param name="loop">반복 값이다.</param>
    /// <remarks>2026-12-13 2.010에서 R4-4남음2 Dais 위치 음향 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 3772행의 hooks playAt 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 장면 소리 본체 연결은 후속에서 잇는다.</remarks>
    public void PlayDaisSoundAt(float x, float y, string name, uint loop)
    {
        ArgumentNullException.ThrowIfNull(name);
        (_daisSoundAt ?? throw new InvalidOperationException("Dais 위치 음향 미연결(R6)"))(x, y, name, loop);
    }

    /// <summary>같은 세션 Dais 희생 종료 음성 장치다. 바인딩 전에는 null이며 실제 입력 명령 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.011에서 R4-4남음2 Dais 희생 종료 음성 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 126행의 dais stopVoice 조립이다.</remarks>
    private Action<uint, uint, uint>? _daisStopVoice;

    /// <summary>같은 세션 Dais 희생 안내 장치다. 바인딩 전에는 null이며 실제 Tell 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.013에서 R4-4남음2 Dais 희생 안내 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 130행의 dais chat 조립이다.</remarks>
    private Action<DaisChat>? _daisChatNotice;

    /// <summary>Dais noIsland 획득의 로컬 랭크 상승(원문 0044fa00) 진입이다. Game이 현재 UI·저장 장치로 묶는다(2026-12-24 DN 2.444 DN-CP1564-1).</summary>
    private Action<uint>? _daisLocalSpecial;

    /// <summary>Dais noIsland 획득의 로컬 랭크 상승 진입을 빌린다. 사용: Game이 RawDaisMultiplayer.AdvanceLocalRank를 현재 장치로 묶어 넘긴다.</summary>
    /// <param name="advance">원문 인수를 받는 진입이다.</param>
    /// <remarks>근거: cpppj RawCampaignRitual.inc dais.localSpecial(CP1564). 2026-12-24 DN 2.444에서 추가했다.</remarks>
    public void BindDaisLocalSpecial(Action<uint> advance) => _daisLocalSpecial = advance ?? throw new ArgumentNullException(nameof(advance));

    /// <summary>현재 기술 부모의 flags 4/10 내용물을 원문 finder 순서로 지운다(랭크 상승 인수 0, cpppj AdvanceLocalRank clearTechnology, 2026-12-24 DN 2.444).</summary>
    public void ClearLocalTechnologyContents()
    {
        uint parent = PlayerWorld.CurrentTechnology();
        if (parent > 65535 || parent >= (uint)Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(parent), "랭크 상승의 현재 기술 부모 SID 범위");
        var finder = new RawContainedFinder(Pool, SessionContainedFinder);
        // finder가 삭제 전에 저장한 next를 쓰므로 현재 내용물을 지워도 다음을 잃지 않는다.
        for (int current = finder.Begin((int)parent); current != 0; current = finder.Next())
            if ((Pool.Slot(current)[20] & 0x14) != 0) _ = DestroyForState(current, 0);
    }

    /// <summary>현재 기술 부모에 같은 종류 WORD가 없을 때만 기존 contained 생성자로 기술을 만든다(원문 004923a0, 2026-12-24 DN 2.444).</summary>
    /// <param name="type">보장할 TYPE이다.</param>
    public void EnsureLocalTechnology(uint type)
    {
        uint parent = PlayerWorld.CurrentTechnology();
        if (parent > 65535 || parent >= (uint)Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(parent), "랭크 상승의 현재 기술 부모 SID 범위");
        int found = PriestWorld.Carrier.FindContained((int)parent, 4, type, 0);
        uint kind = found == 0 ? 0u : BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(found)[18..]);
        if (kind == 0) _ = WorldContentCreate.Create((int)parent, type, 0, 4, 0x10, 0);
    }

    /// <summary>랭크 상승 기본 TYPE(0 templeProduct·1 Archer·2 기본)과 테마 TYPE(75/76/77)이다. Fort 사제 준비와 같은 전역이다(2026-12-24 DN 2.444).</summary>
    public uint LocalRankBaseType(uint index) => index == 0 ? GameAux.TempleProductTypeBox.Value : index == 1 ? GameAux.SunArcherTypeBox.Value : GameAux.SunCannonTypeBox.Value;

    /// <summary>subscriber%3 테마 기술 TYPE이다(2026-12-24 DN 2.444).</summary>
    public uint LocalRankThemeType(uint theme) => GameAux.FortThemeTypeBoxes[checked((int)theme)].Value;

    /// <summary>같은 세션 Dais 로컬 기술 획득 장치다. 바인딩 전에는 null이며 실제 게임 진입 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 134행의 dais localType 조립이다.</remarks>
    private Action<uint>? _daisLocalType;

    /// <summary>같은 세션 Dais 의식 뒤 갱신 장치다. 바인딩 전에는 null이며 실제 게임 진입 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 135행의 dais refreshLocal 조립이다.</remarks>
    private Action? _daisRefreshLocal;

    /// <summary>같은 세션 Dais 비로컬 SP 변환 장치다. 바인딩 전에는 null이며 실제 저장소 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 136행의 dais normalizeForeignSp 조립이다.</remarks>
    private Action<uint>? _daisNormalizeForeignSp;

    /// <summary>같은 세션 Dais 비로컬 타입 획득 장치다. 바인딩 전에는 null이며 실제 장부 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 141행의 dais grantForeignType 조립이다.</remarks>
    private Action<uint, uint>? _daisGrantForeignType;

    /// <summary>같은 세션 Dais 경로 종류 조회 장치다. 바인딩 전에는 null이며 실제 이동 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 114행의 dais processType 조립이다.</remarks>
    private Func<uint, uint>? _daisProcessType;

    /// <summary>같은 세션 Dais 경로 메타 조회 장치다. 바인딩 전에는 null이며 실제 이동 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 115행의 dais pathMetadata 조립이다.</remarks>
    private Func<int, RawPathStartType>? _daisPathMetadata;

    /// <summary>같은 세션 Dais 경로 막힘 정리 장치다. 바인딩 전에는 null이며 실제 겹침 정리 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.019에서 R4-4남음2 Dais 경로 막힘 정리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 3824~3825행의 startBlocked·arrivalBlocked 겹침 정리(Displace) 조립이다. 실제 겹침 정리 본체 연결은 후속에서 잇는다.</remarks>
    private Action<RawPathPoint, uint, uint>? _daisClearBlocked;

    /// <summary>같은 세션 Dais 희생 안내기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="notice">같은 Tell 래퍼에 실제 안내를 보내는 장치다.</param>
    /// <remarks>2026-12-13 2.013에서 R4-4남음2 Dais 희생 안내 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 130행의 dais chat 조립이다. 실제 Tell 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisChatNotice(Action<DaisChat> notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        if (_daisChatNotice is not null)
        {
            throw new InvalidOperationException("Dais 희생 안내 장치 중복 연결");
        }

        _daisChatNotice = notice;
    }

    /// <summary>같은 세션 Dais 희생 안내를 실행한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="notice">실행할 희생 안내다.</param>
    /// <remarks>2026-12-13 2.013에서 R4-4남음2 Dais 희생 안내 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 130행의 dais chat 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 Tell 본체 연결은 후속에서 잇는다.</remarks>
    public void NotifyDaisChat(DaisChat notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        (_daisChatNotice ?? throw new InvalidOperationException("Dais 희생 채팅 미연결(R6)"))(notice);
    }

    /// <summary>같은 세션 Dais 원문 진단을 AI 진단 기록에 남긴다.</summary>
    /// <param name="expression">보고할 원문 진단 식이다.</param>
    /// <param name="file">원문 파일 이름이다. 기록에는 쓰지 않으며 호출 계약상 받는다.</param>
    /// <param name="line">원문 줄 번호다.</param>
    /// <remarks>2026-12-13 2.017에서 R4-4남음2 Dais 진단 분배 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 102행의 dais assertion 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public void RecordDaisAssertion(string expression, string file, uint line)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(file);
        _aiRuntimeDiagnostics.Add("dais:" + line + ":" + expression);
    }

    /// <summary>같은 세션 Dais 로컬 기술 획득기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="learn">로컬 기술을 획득하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 134행의 dais localType 조립이다. 실제 게임 진입 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisLocalType(Action<uint> learn)
    {
        ArgumentNullException.ThrowIfNull(learn);
        if (_daisLocalType is not null)
        {
            throw new InvalidOperationException("Dais 로컬 기술 획득 장치 중복 연결");
        }

        _daisLocalType = learn;
    }

    /// <summary>같은 세션 Dais 로컬 기술을 획득한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="type">획득할 기술 번호다.</param>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 134행의 dais localType 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 게임 진입 본체 연결은 후속에서 잇는다.</remarks>
    public void LearnDaisLocalType(uint type)
    {
        (_daisLocalType ?? throw new InvalidOperationException("Dais 로컬 기술 획득 미연결(R6)"))(type);
    }

    /// <summary>같은 세션 Dais 의식 뒤 갱신기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="refresh">의식 뒤 전체 snapshot을 다시 만드는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 135행의 dais refreshLocal 조립이다. 실제 게임 진입 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisRefreshLocal(Action refresh)
    {
        ArgumentNullException.ThrowIfNull(refresh);
        if (_daisRefreshLocal is not null)
        {
            throw new InvalidOperationException("Dais 의식 뒤 갱신 장치 중복 연결");
        }

        _daisRefreshLocal = refresh;
    }

    /// <summary>같은 세션 Dais 의식 뒤 갱신을 실행한다. 바인딩 전에는 명시 오류다.</summary>
    /// <remarks>2026-12-13 2.014에서 R4-4남음2 Dais 로컬 후처리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 135행의 dais refreshLocal 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 게임 진입 본체 연결은 후속에서 잇는다.</remarks>
    public void RefreshDaisLocal()
    {
        (_daisRefreshLocal ?? throw new InvalidOperationException("Dais 의식 뒤 갱신 미연결(R6)"))();
    }

    /// <summary>같은 세션 Dais 비로컬 SP 변환기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="normalize">현재 SP를 절삭해 실제 정책 setter로 넘기는 장치다.</param>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 136행의 dais normalizeForeignSp 조립이다. 실제 저장소 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisNormalizeForeignSp(Action<uint> normalize)
    {
        ArgumentNullException.ThrowIfNull(normalize);
        if (_daisNormalizeForeignSp is not null)
        {
            throw new InvalidOperationException("Dais 비로컬 SP 변환 장치 중복 연결");
        }

        _daisNormalizeForeignSp = normalize;
    }

    /// <summary>같은 세션 Dais 비로컬 SP를 변환한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="owner">변환할 소유자 번호다.</param>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 136행의 dais normalizeForeignSp 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 저장소 본체 연결은 후속에서 잇는다.</remarks>
    public void NormalizeDaisForeignSp(uint owner)
    {
        (_daisNormalizeForeignSp ?? throw new InvalidOperationException("Dais 다른 SP 변환 미연결(R6)"))(owner);
    }

    /// <summary>같은 세션 Dais 비로컬 타입 획득기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="grant">장부에 실제 기술 비트를 켜는 장치다.</param>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 141행의 dais grantForeignType 조립이다. 실제 장부 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisGrantForeignType(Action<uint, uint> grant)
    {
        ArgumentNullException.ThrowIfNull(grant);
        if (_daisGrantForeignType is not null)
        {
            throw new InvalidOperationException("Dais 비로컬 타입 획득 장치 중복 연결");
        }

        _daisGrantForeignType = grant;
    }

    /// <summary>같은 세션 Dais 비로컬 타입을 획득한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="owner">획득할 소유자 번호다.</param>
    /// <param name="type">획득할 타입 번호다.</param>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 비로컬 획득 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 141행의 dais grantForeignType 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 장부 본체 연결은 후속에서 잇는다.</remarks>
    public void GrantDaisForeignType(uint owner, uint type)
    {
        (_daisGrantForeignType ?? throw new InvalidOperationException("Dais 다른 타입 획득 미연결(R6)"))(owner, type);
    }

    /// <summary>같은 세션 Dais 경로 종류 조회기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="lookup">TYPE별 이동 종류를 조회하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 114행의 dais processType 조립이다. 실제 이동 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisProcessType(Func<uint, uint> lookup)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        if (_daisProcessType is not null)
        {
            throw new InvalidOperationException("Dais 경로 종류 조회 장치 중복 연결");
        }

        _daisProcessType = lookup;
    }

    /// <summary>같은 세션 Dais 경로 종류를 조회한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="type">조회할 TYPE 번호다.</param>
    /// <returns>조회한 이동 종류 값이다.</returns>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 114행의 dais processType 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 이동 본체 연결은 후속에서 잇는다.</remarks>
    public uint FindDaisProcessType(uint type)
    {
        return (_daisProcessType ?? throw new InvalidOperationException("Dais Path 조회 미연결(R6)"))(type);
    }

    /// <summary>같은 세션 Dais 경로 메타 조회기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="lookup">SID별 경로 속도를 조회하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 115행의 dais pathMetadata 조립이다. 실제 이동 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisPathMetadata(Func<int, RawPathStartType> lookup)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        if (_daisPathMetadata is not null)
        {
            throw new InvalidOperationException("Dais 경로 메타 조회 장치 중복 연결");
        }

        _daisPathMetadata = lookup;
    }

    /// <summary>같은 세션 Dais 경로 메타를 조회한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="sid">조회할 부모 번호다.</param>
    /// <returns>조회한 경로 시작 메타다.</returns>
    /// <remarks>2026-12-13 2.016에서 R4-4남음2 Dais 경로 조회 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 115행의 dais pathMetadata 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 이동 본체 연결은 후속에서 잇는다.</remarks>
    public RawPathStartType FindDaisPathMetadata(int sid)
    {
        return (_daisPathMetadata ?? throw new InvalidOperationException("Dais Path 메타 미연결(R6)"))(sid);
    }

    /// <summary>같은 세션 Dais 경로 막힘 정리기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="clear">부모 위치·타입·소유자의 겹침을 정리하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.019에서 R4-4남음2 Dais 경로 막힘 정리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 3824~3825행의 startBlocked·arrivalBlocked 겹침 정리(Displace) 조립이다. 실제 겹침 정리 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisClearBlocked(Action<RawPathPoint, uint, uint> clear)
    {
        ArgumentNullException.ThrowIfNull(clear);
        if (_daisClearBlocked is not null)
        {
            throw new InvalidOperationException("Dais 경로 막힘 정리 장치 중복 연결");
        }

        _daisClearBlocked = clear;
    }

    /// <summary>같은 세션 Dais 경로 막힘을 정리한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="point">정리할 부모 위치다.</param>
    /// <param name="type">정리할 부모 타입 번호다.</param>
    /// <param name="owner">정리할 부모 소유자 번호다.</param>
    /// <remarks>2026-12-13 2.019에서 R4-4남음2 Dais 경로 막힘 정리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 3824~3825행의 startBlocked·arrivalBlocked 겹침 정리(Displace) 조립이다. Dais 경로 갈고리와 검사가 같은 진입점을 공유하며 실제 겹침 정리 본체 연결은 후속에서 잇는다.</remarks>
    public void ClearDaisBlocked(RawPathPoint point, uint type, uint owner)
    {
        (_daisClearBlocked ?? throw new InvalidOperationException("Dais 경로 막힘 정리 미연결(R6)"))(point, type, owner);
    }

    /// <summary>같은 세션 Dais 희생 종료 음성기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="voice">같은 입력 명령으로 cue를 정지하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.011에서 R4-4남음2 Dais 희생 종료 음성 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 126행의 dais stopVoice 조립이다. 실제 입력 명령 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisStopVoice(Action<uint, uint, uint> voice)
    {
        ArgumentNullException.ThrowIfNull(voice);
        if (_daisStopVoice is not null)
        {
            throw new InvalidOperationException("Dais 희생 종료 음성 장치 중복 연결");
        }

        _daisStopVoice = voice;
    }

    /// <summary>같은 세션 Dais 희생 종료 음성을 정지한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="cue">정지할 cue 값이다.</param>
    /// <param name="first">함께 보낼 첫 값이다.</param>
    /// <param name="second">함께 보낼 둘째 값이다.</param>
    /// <remarks>2026-12-13 2.011에서 R4-4남음2 Dais 희생 종료 음성 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 126행의 dais stopVoice 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유하며 실제 입력 명령 본체 연결은 후속에서 잇는다.</remarks>
    public void StopDaisVoice(uint cue, uint first, uint second)
    {
        (_daisStopVoice ?? throw new InvalidOperationException("Dais 희생 종료 미연결(R6)"))(cue, first, second);
    }

    /// <summary>같은 세션 Dais 의식 예약 장치다. 바인딩 전에는 null이며 실제 의식 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다.</remarks>
    private Func<bool>? _daisRitualReserve;

    /// <summary>같은 세션 Dais 의식 부착 장치다. 바인딩 전에는 null이며 실제 의식 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다.</remarks>
    private Action<int, uint, float>? _daisRitualAdd;

    /// <summary>같은 세션 Dais 의식 예약을 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="reserve">의식 Regular 확보 여부를 돌려주는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. 실제 의식 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisRitualReserve(Func<bool> reserve)
    {
        ArgumentNullException.ThrowIfNull(reserve);
        if (_daisRitualReserve is not null)
        {
            throw new InvalidOperationException("Dais 의식 예약 장치 중복 연결");
        }

        _daisRitualReserve = reserve;
    }

    /// <summary>같은 세션 Dais 의식 예약을 확인한다. 바인딩 전에는 명시 오류다.</summary>
    /// <returns>확보에 성공하면 참이다.</returns>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public bool ReserveDaisRitual()
    {
        return (_daisRitualReserve ?? throw new InvalidOperationException("Dais 사제 604 예약 미연결(R6)"))();
    }

    /// <summary>같은 세션 Dais 의식 부착기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="attach">의식 Regular를 부착하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. 실제 의식 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisRitualAdd(Action<int, uint, float> attach)
    {
        ArgumentNullException.ThrowIfNull(attach);
        if (_daisRitualAdd is not null)
        {
            throw new InvalidOperationException("Dais 의식 부착 장치 중복 연결");
        }

        _daisRitualAdd = attach;
    }

    /// <summary>같은 세션 Dais 의식을 부착한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="sid">부착할 부모 번호다.</param>
    /// <param name="event">부착할 사건 값이다.</param>
    /// <param name="payload">함께 보낼 전달 값이다.</param>
    /// <remarks>2026-12-13 2.015에서 R4-4남음2 Dais 의식 Runtime 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public void AddDaisRitual(int sid, uint @event, float payload)
    {
        (_daisRitualAdd ?? throw new InvalidOperationException("Dais 사제 604 부착 미연결(R6)"))(sid, @event, payload);
    }

    /// <summary>같은 세션 의식 pending 슬롯이다. 원본 new0x28 한 번의 확보를 실제 Regular 한 번의 확보로 보존한다.</summary>
    /// <remarks>2026-12-13 2.021에서 R4-4남음2 Dais 의식 Runtime 본체 연결용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 7~12행의 ReserveRitualRegular·AddRitualRegular 조립이다. 신전·사제 의식·Dais·룬·기도 소비자가 같은 슬롯을 공유한다. 2026-12-13 2.030에서 룬 type 46 경로를, 2.031에서 기도 합류를 같은 슬롯에 이었다.</remarks>
    private RegularProcess? _pendingRitualRegular;

    /// <summary>같은 세션 의식 pending 슬롯을 확보한다. 중첩 예약은 원본과 같이 오류다.</summary>
    /// <returns>확보에 성공하면 참이다.</returns>
    /// <remarks>2026-12-13 2.021에서 R4-4남음2 Dais 의식 Runtime 본체 연결용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 7~10행의 ReserveRitualRegular 조립이다. C# 할당 실패 분기는 가비지 수집기가 맡으므로 두지 않는다. 2026-12-13 2.031에서 기도 합류용으로 공용 이름을 달았다.</remarks>
    private bool ReserveRitualRegularBody()
    {
        if (_pendingRitualRegular is not null)
        {
            throw new InvalidOperationException("의식 Regular 중첩 예약(R6)");
        }

        _pendingRitualRegular = new RegularProcess(0, 0f);
        return true;
    }

    /// <summary>같은 세션 의식 pending 슬롯을 실제 사건·전달값으로 채워 같은 Host에 공유 부착한다.</summary>
    /// <param name="sid">부착할 부모 번호다.</param>
    /// <param name="event">부착할 사건 값이다.</param>
    /// <param name="payload">함께 보낼 전달 값이다.</param>
    /// <remarks>2026-12-13 2.021에서 R4-4남음2 Dais 의식 Runtime 본체 연결용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 12~20행의 AddRitualRegular 조립이다. 확보한 객체를 다시 할당하지 않고 같은 주소를 유지하며 다음 실행 시각은 Host 부착이 현재 시각으로 둔다. 2026-12-13 2.031에서 기도 합류용으로 공용 이름을 달았다.</remarks>
    private void AddSharedRitualBody(int sid, uint @event, float payload)
    {
        RegularProcess pending = _pendingRitualRegular ?? throw new InvalidOperationException("의식 Regular 실제 예약 누락(R6)");
        _pendingRitualRegular = null;
        pending.InitializeReserved(@event, payload);
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("Dais 의식 부착 프로세스 미연결(R6)");
        processes.AttachRegular(pending, sid, true);
    }

    /// <summary>같은 세션 Dais 의식 pending 슬롯 본체를 진입점에 연결한다. 이미 바인딩된 검사 더블은 유지한다.</summary>
    /// <remarks>2026-12-13 2.021에서 R4-4남음2 Dais 의식 Runtime 본체 연결용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 2행의 ConnectRitual 조립이다. 실제 수명 호출자가 잇는다.</remarks>
    public void ConnectDaisRitualBodies()
    {
        _daisRitualReserve ??= ReserveRitualRegularBody;
        _daisRitualAdd ??= AddSharedRitualBody;
    }

    /// <summary>같은 세션 룬 의식 예약 장치다. 바인딩 전에는 null이며 실제 의식 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. Dais 진입점과 같은 공유 슬롯을 쓴다.</remarks>
    private Func<bool>? _runeRitualReserve;

    /// <summary>같은 세션 룬 의식 부착 장치다. 바인딩 전에는 null이며 실제 의식 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. Dais 진입점과 같은 공유 슬롯을 쓴다.</remarks>
    private Action<int, uint, float>? _runeRitualAdd;

    /// <summary>같은 세션 룬 의식 예약을 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="reserve">의식 Regular 확보 여부를 돌려주는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. 실제 의식 본체 연결은 후속에서 잇는다.</remarks>
    public void BindRuneRitualReserve(Func<bool> reserve)
    {
        ArgumentNullException.ThrowIfNull(reserve);
        if (_runeRitualReserve is not null)
        {
            throw new InvalidOperationException("Rune 의식 예약 장치 중복 연결");
        }

        _runeRitualReserve = reserve;
    }

    /// <summary>같은 세션 룬 의식 예약을 확인한다. 바인딩 전에는 명시 오류다.</summary>
    /// <returns>확보에 성공하면 참이다.</returns>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. 룬 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public bool ReserveRuneRegular()
    {
        return (_runeRitualReserve ?? throw new InvalidOperationException("Rune 의식 예약 미연결(R6)"))();
    }

    /// <summary>같은 세션 룬 의식 부착기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="attach">의식 Regular를 부착하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. 실제 의식 본체 연결은 후속에서 잇는다.</remarks>
    public void BindRuneRitualAdd(Action<int, uint, float> attach)
    {
        ArgumentNullException.ThrowIfNull(attach);
        if (_runeRitualAdd is not null)
        {
            throw new InvalidOperationException("Rune 의식 부착 장치 중복 연결");
        }

        _runeRitualAdd = attach;
    }

    /// <summary>같은 세션 룬 의식을 부착한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="sid">부착할 부모 번호다.</param>
    /// <param name="event">부착할 사건 값이다.</param>
    /// <param name="payload">함께 보낼 전달 값이다.</param>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 92행의 rune reserveRegular·addRegular 조립이다. 룬 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public void AddRuneRegular(int sid, uint @event, float payload)
    {
        (_runeRitualAdd ?? throw new InvalidOperationException("Rune 의식 부착 미연결(R6)"))(sid, @event, payload);
    }

    /// <summary>같은 세션 룬 의식 pending 슬롯을 실제 사건·전달값으로 채워 같은 Host에 일반 부착한다.</summary>
    /// <param name="sid">부착할 부모 번호다.</param>
    /// <param name="event">부착할 사건 값이다.</param>
    /// <param name="payload">함께 보낼 전달 값이다.</param>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 12~20행의 AddRitualRegular 조립이다. 확보한 객체를 다시 할당하지 않고 같은 주소를 유지하며 다음 실행 시각은 Host 부착이 현재 시각으로 둔다. 2026-12-13 2.031에서 기도 합류용으로 공용 이름을 달았다.</remarks>
    private void AddRegularRitualBody(int sid, uint @event, float payload)
    {
        RegularProcess pending = _pendingRitualRegular ?? throw new InvalidOperationException("의식 Regular 실제 예약 누락(R6)");
        _pendingRitualRegular = null;
        pending.InitializeReserved(@event, payload);
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("Rune 의식 부착 프로세스 미연결(R6)");
        processes.AttachRegular(pending, sid, false);
    }

    /// <summary>같은 세션 룬 의식 pending 슬롯 본체를 진입점에 연결한다. 이미 바인딩된 검사 더블은 유지한다.</summary>
    /// <remarks>2026-12-13 2.030에서 R4-4 잔여 연결 룬 type 46 경로용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 2행의 ConnectRitual 조립이다. 실제 수명 호출자가 잇는다.</remarks>
    public void ConnectRuneRegularBodies()
    {
        _runeRitualReserve ??= ReserveRitualRegularBody;
        _runeRitualAdd ??= AddRegularRitualBody;
    }

    /// <summary>같은 세션 Dais 지연 소리 사슬의 예약 장치다. 바인딩 전에는 null이며 실제 소리 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.</remarks>
    private Func<bool>? _daisReserveSound;

    /// <summary>같은 세션 Dais 지연 소리 사슬의 조회 장치다. 바인딩 전에는 null이며 실제 소리 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.</remarks>
    private Func<string, uint, uint, uint>? _daisLoadSound;

    /// <summary>같은 세션 Dais 지연 소리 사슬의 부착 장치다. 바인딩 전에는 null이며 실제 소리 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.</remarks>
    private Func<int, uint, uint, uint, ulong>? _daisAttachSound;

    /// <summary>같은 세션 Dais 지연 소리 사슬의 지연 시각 장치다. 바인딩 전에는 null이며 실제 소리 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.</remarks>
    private Action<ulong, double>? _daisSetSoundStart;

    /// <summary>같은 세션 Dais 벽시계 장치다. 바인딩 전에는 null이며 실제 소리 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다.</remarks>
    private Func<double>? _daisWallSeconds;

    /// <summary>같은 세션 Dais 지연 소리 사슬의 예약기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="reserve">지연 소리 프로세스를 확보하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. 실제 소리 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisReserveSound(Func<bool> reserve)
    {
        ArgumentNullException.ThrowIfNull(reserve);
        if (_daisReserveSound is not null)
        {
            throw new InvalidOperationException("Dais 지연 소리 예약 장치 중복 연결");
        }

        _daisReserveSound = reserve;
    }

    /// <summary>같은 세션 Dais 지연 소리 사슬의 예약 여부를 확인한다. 바인딩 전에는 명시 오류다.</summary>
    /// <returns>확보에 성공하면 참이다.</returns>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public bool ReserveDaisSound()
    {
        return (_daisReserveSound ?? throw new InvalidOperationException("Dais 지연 소리 확보 미연결(R6)"))();
    }

    /// <summary>같은 세션 Dais 지연 소리 사슬의 조회기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="load">이름으로 소리를 조회하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. 실제 소리 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisLoadSound(Func<string, uint, uint, uint> load)
    {
        ArgumentNullException.ThrowIfNull(load);
        if (_daisLoadSound is not null)
        {
            throw new InvalidOperationException("Dais 지연 소리 조회 장치 중복 연결");
        }

        _daisLoadSound = load;
    }

    /// <summary>같은 세션 Dais 지연 소리 사슬로 소리를 조회한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="name">조회할 소리 이름이다.</param>
    /// <param name="alternate">함께 보낼 대체 값이다.</param>
    /// <param name="flags">함께 보낼 플래그 값이다.</param>
    /// <returns>조회한 소리 번호다.</returns>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public uint LoadDaisSound(string name, uint alternate, uint flags)
    {
        ArgumentNullException.ThrowIfNull(name);
        return (_daisLoadSound ?? throw new InvalidOperationException("Dais 지연 소리 조회 미연결(R6)"))(name, alternate, flags);
    }

    /// <summary>같은 세션 Dais 지연 소리 사슬의 부착기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="attach">소리 프로세스를 부착하는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. 실제 소리 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisAttachSound(Func<int, uint, uint, uint, ulong> attach)
    {
        ArgumentNullException.ThrowIfNull(attach);
        if (_daisAttachSound is not null)
        {
            throw new InvalidOperationException("Dais 지연 소리 부착 장치 중복 연결");
        }

        _daisAttachSound = attach;
    }

    /// <summary>같은 세션 Dais 지연 소리 사슬로 소리 프로세스를 부착한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="dais">부착할 Dais 번호다.</param>
    /// <param name="sound">부착할 소리 번호다.</param>
    /// <param name="alternate">함께 보낼 대체 값이다.</param>
    /// <param name="flags">함께 보낼 플래그 값이다.</param>
    /// <returns>부착한 프로세스 번호이며 실패하면 0이다.</returns>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public ulong AttachDaisSound(int dais, uint sound, uint alternate, uint flags)
    {
        return (_daisAttachSound ?? throw new InvalidOperationException("Dais 지연 소리 부착 미연결(R6)"))(dais, sound, alternate, flags);
    }

    /// <summary>같은 세션 Dais 지연 소리 사슬의 지연 시각기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="setStart">부착한 소리의 지연 시각을 쓰는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. 실제 소리 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisSetSoundStart(Action<ulong, double> setStart)
    {
        ArgumentNullException.ThrowIfNull(setStart);
        if (_daisSetSoundStart is not null)
        {
            throw new InvalidOperationException("Dais 지연 시각 장치 중복 연결");
        }

        _daisSetSoundStart = setStart;
    }

    /// <summary>같은 세션 Dais 지연 소리 사슬로 지연 시각을 쓴다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="process">시각을 쓸 소리 프로세스 번호다.</param>
    /// <param name="time">쓸 지연 시각이다.</param>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public void SetDaisSoundStart(ulong process, double time)
    {
        (_daisSetSoundStart ?? throw new InvalidOperationException("Dais 지연 시각 미연결(R6)"))(process, time);
    }

    /// <summary>같은 세션 Dais 벽시계를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="clock">지연 소리에만 쓰는 실제 벽시계다.</param>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. 실제 소리 본체 연결은 후속에서 잇는다.</remarks>
    public void BindDaisWallSeconds(Func<double> clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        if (_daisWallSeconds is not null)
        {
            throw new InvalidOperationException("Dais 벽시계 장치 중복 연결");
        }

        _daisWallSeconds = clock;
    }

    /// <summary>같은 세션 Dais 벽시계를 읽는다. 바인딩 전에는 명시 오류다.</summary>
    /// <returns>읽은 벽시계 값이다.</returns>
    /// <remarks>2026-12-13 2.012에서 R4-4남음2 Dais 지연 소리 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 101행의 DaisRegularHooks dais 조립이다. Dais 정기 갈고리와 검사가 같은 진입점을 공유한다.</remarks>
    public double ReadDaisWallSeconds()
    {
        return (_daisWallSeconds ?? throw new InvalidOperationException("Dais 벽시계 미연결(R6)"))();
    }

    /// <summary>Dais 정기 본체가 쓰는 실제 하위 효과다. 프레임 지정·삭제·공통 예약·손상·로컬 SP·위치 음향·희생 종료 음성·지연 소리·희생 안내·로컬 후처리·비로컬 획득 바인딩·진단 분배·자산 Damageable·소유자 갱신·사제 조회는 실제 장치를 쓰고 나머지는 R6에서 잇는다.</summary>
    /// <param name="reward">같은 세션 SP 저장소를 쓰는 실제 보상 본체다. 로컬 SP 획득이 같은 owner에 가산한다.</param>
    /// <param name="localOwner">로컬 SP를 받는 현재 전투 소유자다.</param>
    /// <returns>프레임 지정·삭제·공통 예약·손상·로컬 SP·자산 Damageable은 실제 장치, 나머지는 명시 거부다.</returns>
    /// <remarks>2026-11-25 0.996에서 AddLocalSp를 실제 보상 가산으로 연결했다. 근거: cpppj o/RawDaisRegular.cpp 243~245행의 MakeDaisRegularHooks 패치 경로. 2026-12-13 2.025에서 Damageable을 세션 자산 정기 본체에 이었다. 근거: cpppj src/client/RawCampaignRitual.inc 116행의 dais damageable 조립이다. 2026-12-13 2.033에서 RefreshOwner를 사제 참여 갱신에, PriestExists를 사제 사망 판정에 이었다. 근거: cpppj src/client/RawCampaignRitual.inc 128~129행의 dais refreshOwner·priestExists 조립이다. PriestExists는 hook명과 달리 실제4922e0 사망 여부를 돌려주고 원본 호출부의 부정을 유지한다.</remarks>
    private DaisRegularHooks DaisRegularHooks(RawSquidReward reward, uint localOwner) => new()
    {
        Assertion = (expression, file, line) => _aiRuntimeDiagnostics.Add("dais:" + line + ":" + expression),
        SetFrame = (sid, frame, flags) => (_terrainFrames ?? throw new InvalidOperationException("Dais 정기 프레임 미연결")).Set(sid, frame, flags),
        Destroy = (sid, flags) => BuildSessionDestroy("Dais", PlayerProcesses)(sid, flags),
        ReserveShared = () => ReserveDaisRitual(),
        AddShared = (sid, @event, payload) => AddDaisRitual(sid, @event, payload),
        PlayAt = (x, y, name, loop) => PlayDaisSoundAt(x, y, name, loop),
        ReserveSound = () => ReserveDaisSound(),
        LoadSound = (name, alternate, flags) => LoadDaisSound(name, alternate, flags),
        AttachSound = (dais, sound, alternate, flags) => AttachDaisSound(dais, sound, alternate, flags),
        WallSeconds = () => ReadDaisWallSeconds(),
        SetSoundStart = (process, time) => SetDaisSoundStart(process, time),
        StopVoice = (cue, first, second) => StopDaisVoice(cue, first, second),
        ProcessType = type => FindDaisProcessType(type),
        PathMetadata = sid => FindDaisPathMetadata(sid),
        Damageable = (sid, ev, count, payload) => (_daisAssetRegular ?? throw new InvalidOperationException("Dais 자산 Damageable 본체 미연결(R6)")).DamageableHandle(sid, ev, count, payload),
        AddLocalSp = delta => reward.AddSp(localOwner, delta),
        NormalizeForeignSp = owner => NormalizeDaisForeignSp(owner),
        GrantForeignType = (owner, type) => GrantDaisForeignType(owner, type),
        // noIsland 획득의 원문 0044fa00 전체다. 미션·스커미시는 missionPost라 Dais가 부르지 않는다(cpppj CP1564, 2026-12-24 DN 2.444 DN-CP1564-1).
        LocalSpecial = argument => (_daisLocalSpecial ?? throw new InvalidOperationException("희생 뒤 랭크 상승의 현재 Session 진입 미연결"))(argument),
        LocalType = type => LearnDaisLocalType(type),
        RefreshOwner = owner => RefreshPriestParticipation(owner),
        RefreshLocal = () => RefreshDaisLocal(),
        PriestExists = owner => MissionPriestDead(owner),
        // 원문 00448fd0(TeamFinished)의 현재 Player·동맹·사제·서버 판정 0/1이다(cpppj CP1564, 2026-12-24 DN 2.444).
        MultiplayerStatus = () => CurrentBattleCompletion().TeamFinished() ? 1u : 0u,
        Chat = notice => NotifyDaisChat(notice),
    };

    /// <summary>Dude 가상표(0x508cc8) 부모를 Dude 정기 본체에 분배하고 나머지는 이전 처리기로 넘긴다.</summary>
    /// <param name="fallback">Dude가 맡지 않는 부모의 기존 처리기다. 없으면 payload를 돌려준다.</param>
    /// <returns>같은 풀의 현재 가상표로 분배하는 처리기다.</returns>
    /// <remarks>2026-11-23 0.891에서 R4-4 Dude 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 1809행의 typed 경로 Dude 분기다. 이동·작업·거주 장치(R6)는 명시 거부하며 프레임 지정·삭제는 실제 장치를 쓴다. DN Dude 본체가 패치 전용이므로 CD판은 분배하지 않는다.</remarks>
    private RegularHandler RegularHandlerWithDude(RegularHandler? fallback) => (sid, ev, count, payload) =>
    {
        DudeRegularState? state = _dudeRegularState;
        if (state is not null && Pool.Edition == OriginalEdition.Patch1078)
        {
            var body = new RawDudeRegular(Pool, WorldFrames, Game, state, DudeRegularHooks());
            if (body.Handles((ushort)sid))
            {
                return body.Handle((ushort)sid, ev, count, payload);
            }
        }

        return fallback?.Invoke(sid, ev, count, payload) ?? payload;
    };

    /// <summary>Dude 정기 분배 장치를 세션에 연결한다. 이동·작업·거주 내부는 R6에서 잇는다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">Dude 정기 분배의 프로세스 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">Dude 정기 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>2026-11-23 0.891에서 R4-4 Dude 정기용으로 추가했다. 근거: cpppj client/RawCampaignSession.cpp 2654행의 typed 경로 Dude 조립이다. provider 목록은 세션 SidLists를 공유하고 진단 검사는 끈 채로 둔다.</remarks>
    public void BuildDudeRegularDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_beforeDudeRegular is not null)
        {
            throw new InvalidOperationException("Dude 정기 분배 장치 중복 연결");
        }

        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("Dude 정기 분배 프로세스 미연결");
        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("Dude 정기 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }

        _dudeRegularState = new DudeRegularState(new RawCheckingFlag(), SidLists.Providers, 0);
        _beforeDudeRegular = processes.Regular();
        processes.SetRegularHandler(RegularHandlerWithDude(_beforeDudeRegular));
    }

    /// <summary>Dude 정기 분배의 공유 상태다. provider 목록·순환 인덱스를 세션 수명과 같이 유지한다.</summary>
    private DudeRegularState? _dudeRegularState;

    /// <summary>Dude 전용 후처리 본체다. 지형·실시간 분배에 같은 몸체를 등록한다.</summary>
    private RawDudePostPop? _dudePostPop;

    /// <summary>Dude 전용 후처리 장치를 세션에 연결한다. idle·등록·I 프레임 뒤 실제 공통 몸체를 쓴다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <exception cref="InvalidOperationException">Dude 후처리의 지형 분배·프레임·공통 후처리 장치가 미연결이다.</exception>
    /// <exception cref="ArgumentException">Dude 후처리 TYPE이 지형 Pop 장치와 다르다.</exception>
    /// <remarks>1.038에서 WP-4b Dude 전용 PostPop용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 2631~2632행의 MakeDudePostPopHooks·SetDudePostPop 결선이다. population 목록은 세션 SidLists.Dudes를 공유하고 Bridge DWORD는 현재 값을 읽는다.</remarks>
    public void BuildDudePostPopDevices(IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (_dudePostPop is not null)
        {
            throw new InvalidOperationException("Dude 전용 후처리 장치 중복 연결");
        }

        RawPostPop terrainPostPop = _terrainPostPop ?? throw new InvalidOperationException("Dude 전용 후처리 지형 분배 미연결");
        SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("Dude 전용 후처리 프레임 미연결");
        if (_terrainPopTypes is null || !ReferenceEquals(types, _terrainPopTypes))
        {
            throw new ArgumentException("Dude 전용 후처리 TYPE은 지형 Pop 장치와 같은 인스턴스여야 한다", nameof(types));
        }
        var state = new DudeSpawnState { Population = SidLists.Dudes };
        var hooks = new DudePostPopHooks
        {
            SetFrame = (sid, frame, flags) => frames.Set(sid, frame, flags),
            ValidateBase = (sid, flags) => terrainPostPop.ValidateBase(sid, flags),
            Base = (sid, flags) => terrainPostPop.PostPopBase(sid, flags),
            NotifySurface = sid => (_fortBuilding ?? throw new InvalidOperationException("Dude 전용 후처리 연결 통지 미연결")).NotifySurface(sid),
        };
        var body = new RawDudePostPop(Pool, WorldFrames, state, hooks, () => BridgeState.BridgeType);
        terrainPostPop.SetDudePostPop(body);
        _livePostPop?.SetDudePostPop(body);
        _dudePostPop = body;
    }

    /// <summary>Dude 정기 본체가 쓰는 실제 하위 효과다. 이동·작업·거주 내부는 R6에서 잇는다.</summary>
    /// <returns>프레임 지정·삭제는 실제 장치, 나머지는 명시 거부다.</returns>
    private DudeRegularHooks DudeRegularHooks() => new()
    {
        CheckSpace = _ => throw new InvalidOperationException("Dude 이동 공간 조회 미연결(R6)"),
        FindPath = (_, _) => throw new InvalidOperationException("Dude 경로 조회 미연결(R6)"),
        Task = (_, _, _) => throw new InvalidOperationException("Dude 작업 예약 미연결(R6)"),
        NearestResidence = _ => throw new InvalidOperationException("Dude 거주 조회 미연결(R6)"),
        Entrance = _ => throw new InvalidOperationException("Dude 진입점 조회 미연결(R6)"),
        Move = (_, _, _) => throw new InvalidOperationException("Dude 이동 미연결(R6)"),
        SetFrame = (sid, frame, flags) => (_terrainFrames ?? throw new InvalidOperationException("Dude 정기 프레임 미연결")).Set(sid, frame, flags),
        Unpop = (_, _) => throw new InvalidOperationException("Dude 배치 해제 미연결(R6)"),
        Destroy = (sid, flags) => BuildSessionDestroy("Dude", PlayerProcesses)(sid, flags),
        Pop = (_, _, _) => throw new InvalidOperationException("Dude 배치 미연결(R6)"),
        Assertion = _ => throw new InvalidOperationException("원본 Dude 정기 진단"),
        SetWord = (_, _) => throw new InvalidOperationException("Dude 단어 쓰기 미연결(R6)"),
    };

    /// <summary>같은 장기 풀·프레임·난수의 현재 조회로 공장 정기 사건을 실행한다.</summary>
    /// <param name="sid">처리할 공장 부모 번호다.</param>
    /// <param name="event">사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">전달 값이다.</param>
    /// <param name="fallback">선택된 조기 반환 이외의 이전 처리기다.</param>
    /// <returns>원문과 같은 반환 값이다.</returns>
    /// <remarks>2026-11-19 0.629에서 R4-2 공장 정기 분배용으로 추가했다. 근거: cpppj client/RawSurfaceFactoryRegular.cpp 27~36행의 FactoryRegular 조립이다. 레벨은 현재 가상80 상위 3비트, 큰 착공·완성·플레어 효과는 R6에서 잇는다.</remarks>
    private float RunFactoryRegularSession(int sid, uint @event, uint count, float payload, RegularHandler? fallback)
    {
        var hooks = new FactoryRegularHooks
        {
            Level = parent => Pool.Slot(parent)[RawSidPool.StateOffset] >> 5,
            FirstFrame = (parent, level) => FactoryCurrentRun(parent, level).First,
            FrameCount = (parent, level) => FactoryCurrentRun(parent, level).Count,
            Random = limit =>
            {
                if (limit == 0)
                {
                    Game.Next(1u);
                    throw new InvalidOperationException("공장 실제 같은 게임 난수 0범위");
                }

                return Game.Next(limit);
            },
            Frame = (parent, value, flags) => (_terrainFrames ?? throw new InvalidOperationException("세션 연결 프레임 미연결")).Set(parent, value, flags),
            Advance = (parent, delta, flags) => new RawFrameAdvance(Pool, WorldFrames, _terrainFrames ?? throw new InvalidOperationException("세션 연결 프레임 미연결")).Advance(parent, delta, flags),
            Begin = (parent, duration) => WorldFactoryUpgrade.Begin(parent, duration),
            Finish = parent => WorldFactoryUpgrade.Finish(parent),
            Flare = (parent, count, ev) => WorldFlare.Spawn(parent, count, ev),
            Damageable = (parent, code, times, value) => fallback?.Invoke(parent, code, times, value) ?? value,
        };
        return RawFactoryRegular.Run(Pool, sid, @event, count, payload, hooks);
    }

    /// <summary>레벨 조회 뒤에만 현재 TYPE·글자 구간을 읽고 물리 범위를 확인한다.</summary>
    /// <param name="sid">조회할 공장 부모 번호다.</param>
    /// <param name="level">현재 가상80 레벨이다.</param>
    /// <returns>현재 타입의 글자 구간이다.</returns>
    /// <remarks>2026-11-19 0.629에서 R4-2 공장 정기 분배용으로 추가했다. 근거: cpppj client/RawSurfaceFactoryRegular.cpp 20~22행의 CurrentFactoryRun이다.</remarks>
    private RiftTypeFrames.LetterRun FactoryCurrentRun(int sid, int level)
    {
        if (level < 0 || level >= 16)
        {
            throw new ArgumentOutOfRangeException(nameof(level), "공장 현재 상태 프레임 물리 범위 오류");
        }

        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        if (raw[RawSidPool.TypeOffset] >= WorldFrames.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "공장 현재 프레임 타입 물리 범위 오류");
        }

        return WorldFrames[raw[RawSidPool.TypeOffset]].Run(unchecked((byte)('A' + level)));
    }

    /// <summary>신전 슬롯의 타입 DWORD를 읽는다. 프레임 RUN은 실제 표에서, 충격음 토큰은 0으로 둔다.</summary>
    /// <param name="sid">조회할 슬롯 번호다.</param>
    /// <param name="offset">읽을 타입 DWORD 오프셋이다. 0x74·0x130·0x134만 쓴다.</param>
    /// <returns>해당 오프셋의 DWORD다.</returns>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. 근거: cpppj RawCampaignAssetBindings.cpp 162행의 typeDword 조립이다. 충격음 실제 재생은 R6 음향에서 잇는다.</remarks>
    private uint TempleTypeDword(int sid, uint offset)
    {
        uint number = Pool.Slot(sid)[RawSidPool.TypeOffset];
        if (number >= (uint)WorldFrames.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "신전 타입 프레임 표 범위 오류");
        }

        if (offset == 0x130)
        {
            return unchecked((uint)WorldFrames[(int)number].Run((byte)'A').First);
        }

        if (offset == 0x134)
        {
            return unchecked((uint)WorldFrames[(int)number].Run((byte)'B').First);
        }

        return offset == 0x74 ? TempleImpactSound?.Invoke(number) ?? 0u : 0u;
    }

    /// <summary>타입 번호의 impactSound를 소리 이름표에서 찾는 조회다. 음향 장치가 없으면 null이며 번호는 0이 된다.</summary>
    /// <remarks>사용법은 지역 소유권 장치를 만든 뒤 음향 장치가 넣는다. 근거: cpppj RawCampaignSession.cpp의 postPop.typeDword다.
    /// 천둥 신전의 완성 소리가 나지 않던 것을 고치려고 2026-12-27 2.485 DN-EXP-S-07에서 추가했다.</remarks>
    public Func<uint, uint>? TempleImpactSound { get; set; }

    /// <summary>신전이 놓일 때 그 타입의 소리를 위치 없이 한 번 재생하는 장치다.</summary>
    /// <remarks>근거: cpppj CampaignClientServices.cpp의 postPop.playImpactSound다. 2026-12-27 2.485 DN-EXP-S-07에서 추가했다.</remarks>
    public Action<uint>? PlayTempleImpactSound { get; set; }

    /// <summary>같은 월드의 실제 신전 가상 Owner 몸체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>요새 적재의 소유자 지정이 신전을 만나면 쓰는 가상 몸체다.</returns>
    /// <remarks>2026-11-19 0.621에서 추가했다. 도장의 SetOwner 갈고리는 이 몸체를 거치지 않는다.</remarks>
    public RawVortexOwner RegionVortex => _regionVortex ?? throw new InvalidOperationException("지역 가상 Owner 미연결");

    /// <summary>사원 전용 후처리 자산 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>지형 분배 Pop의 자산 갈고리로 등록한 본체다.</returns>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. 신전 종류만 분배가 열리며 다른 전용 파생은 R6에서 잇는다.</remarks>
    public RawAssetPostPop RegionVortexPostPop => _vortexAssetPostPop ?? throw new InvalidOperationException("사원 자산 후처리 미연결");

    /// <summary>공장 정기 트리거 본체를 빌려준다. 연결하기 전에는 예외다.</summary>
    /// <returns>지형 분배 Pop의 공장 갈고리로 등록한 본체다.</returns>
    /// <remarks>2026-11-19 0.625에서 R4-2 공장 정기 트리거용으로 추가했다. 일반 Factory와 아웃포스트 wrapper를 모두 처리한다.</remarks>
    public RawFactoryPostPop FactoryPostPop => _factoryPostPop ?? throw new InvalidOperationException("공장 후처리 미연결");

    /// <summary>공장 중복 경고 기록을 빌려준다. 연결 뒤에도 비어 있을 수 있다.</summary>
    /// <returns>중복 워크샾 삭제 직전의 원본 경고 기록이다.</returns>
    /// <remarks>2026-11-19 0.625에서 R4-2 공장 정기 트리거용으로 추가했다. L1에서 호출 순서와 좌표를 대조할 때 쓴다.</remarks>
    public IReadOnlyList<string> FactoryWarnings => _factoryWarnings;

    /// <summary>사원 전용 후처리가 요청한 충격음 횟수다.</summary>
    /// <returns>연결 뒤 누적 횟수다. 실제 재생이 아니라 요청만 센다.</returns>
    /// <remarks>2026-11-19 0.622에서 R4-2 사원 Pop 파생용으로 추가했다. Generate 범위의 실제 재생은 R6 음향에서 잇는다.</remarks>
    public uint RegionVortexSoundRequests => _vortexAssetSoundRequests;

    /// <summary>현재 좌표의 지면 지역 번호를 조회한다. 가상 Owner의 섬 번호와 같은 getter다.</summary>
    /// <param name="x">조회할 가로 좌표다.</param>
    /// <param name="y">조회할 세로 좌표다.</param>
    /// <returns>지면 지역 번호다.</returns>
    /// <remarks>2026-11-19 0.621에서 R4-2 지역 소유자 확정용으로 추가했다. 근거: cpppj RawCampaignOwnership.cpp 64행의 IslandNumber다. 원본 float 절삭을 사용하며 배치 순회에는 쓰지 않는다.</remarks>
    public int RegionIslandAt(float x, float y)
    {
        RawCanonPlacementTerrain terrain = _regionTerrain ?? throw new InvalidOperationException("지역 getter 지형 미연결");
        return unchecked((int)terrain.RegionAt((int)x, (int)y));
    }

    /// <summary>신전 가상 Owner가 패치 생산 갱신 뒤에 증가시킨 revision이다.</summary>
    /// <returns>현재 DWORD다. CD판에서는 바뀌지 않는다.</returns>
    /// <remarks>2026-11-19 0.621에서 추가했다. 덤프에는 직접 나가지 않는다.</remarks>
    public uint RegionVortexRevision => _regionVortexRevision.Value;

    /// <summary>신전 가상 Owner가 요청한 생산 갱신 횟수다.</summary>
    /// <returns>연결 뒤 누적 횟수다.</returns>
    /// <remarks>2026-11-19 0.621에서 추가했다. Generate 범위의 UI 갱신은 R6에서 잇는다.</remarks>
    public uint RegionVortexRefreshes => _regionVortexRefreshes;

    /// <summary>신전 가상 Owner가 존재하지 않는 섬을 만나 보고한 진단이다.</summary>
    /// <returns>보고 뒤에도 계속 진행한 기록이다.</returns>
    /// <remarks>2026-11-19 0.621에서 추가했다. 근거: cpppj RawVortexOwnerDiagnostic.cpp의 보고 뒤 계속이다.</remarks>
    public IReadOnlyList<string> RegionVortexDiagnostics => _regionVortexDiagnostics;

    /// <summary>요새 객체 적재의 소유자 지정을 실제 가상 Owner 또는 기존 공통 부모에 전달한다. 도장·사제 경로는 쓰지 않는다.</summary>
    /// <param name="sid">소유자를 정할 객체 번호다.</param>
    /// <param name="player">새 소유자 번호다.</param>
    /// <remarks>2026-11-19 0.621에서 R4-2 지역 소유자 확정용으로 추가했다. 근거: cpppj RawCampaignOwnership.cpp 78~80행의 SetOwner 분배다. 도장의 SetOwner 갈고리는 소유자 투표의 재귀를 피하려고 기존 공통 경로를 그대로 쓴다.</remarks>
    public void SetFortObjectOwner(int sid, uint player)
    {
        if (_regionVortex is not null && RawVortexOwner.HandlesRawVortexOwner(Pool, sid))
        {
            _regionVortex.Set(sid, player);
            return;
        }

        SetWorldObjectOwner(sid, player);
    }

    public void RebuildWorldGraph(bool mode)
    {
        if (_worldGraph is null)
        {
            throw new InvalidOperationException("월드 그래프 장치가 연결되지 않았다");
        }
        _worldGraph.Rebuild(mode);
        if (_surfaceStorage is not null) return;
        // 엔진이 복사해 가진 표·스택을 세션 저장소로 옮기는 반복문이다. 덤프 관측(DumpGraph)이 읽는 표다.
        for (int index = 0; index < Graph.Records.Length; ++index)
        {
            Graph.Records[index] = _worldGraph.Records[index];
        }
        for (int index = 0; index < Graph.Stack.Length; ++index)
        {
            Graph.Stack[index] = _worldGraph.FloodStack[index];
        }
    }

    /// <summary>타입 정의의 클러스터 코드를 세션 프레임 표에 채운다. 자산 번호 = 70 + 적재 순서다.</summary>
    /// <param name="definitions">로딩 순서와 같은 타입 정의 목록이다.</param>
    /// <remarks>2026-11-12 0.442에서 실제 타입 채우기로 추가했다. 자산 밖 번호(0~69·186~187)는 빈 표로 둔다.
    /// 실제 지형·객체 효과가 프레임을 읽기 전까지 덤프에 영향을 주지 않는다.</remarks>
    public void FillWorldFrames(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        if (_borrowedWorldFrames) throw new InvalidOperationException("장기프레임표를빌린Session의재설치");
        WorldFrameTables.Fill(WorldFrames, definitions);
        // 에너지 요구 문자열 결선과 같은 호출의 정의를 보관한다. 빌린 표는 재설치를 거부하므로 일치한다.
        // 2026-12-10 1.963에서 R6-live2 배치 본체 결선용으로 추가했다.
        _worldTypeDefinitions = definitions;
    }

    /// <summary>빌린 프레임 표를 쓰는 실제 Game 경로에서 에너지 요구 결선용 자산 정의만 빌린다.</summary>
    /// <param name="definitions">로딩 순서와 같은 타입 정의 목록이다.</param>
    /// <remarks>2026-12-10 1.966에서 R6-live4b 회귀 수정용으로 추가했다. 근거: 1.963에서 `BuildAiDropsDevice`가 `_worldTypeDefinitions`를 요구하게 됐으나 실제 Game 세 경로(`EditorSession`·`MetaWorld`·미션 월드)는 공유 프레임이라 `FillWorldFrames`를 부를 수 없어 46건이 실패했다. 프레임 표는 건드리지 않고 정의만 보관한다.</remarks>
    public void BindWorldTypeDefinitions(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        if (_worldTypeDefinitions is not null && !ReferenceEquals(_worldTypeDefinitions, definitions))
        {
            throw new InvalidOperationException("세션 자산 정의 중복 바인딩");
        }

        _worldTypeDefinitions = definitions;
    }

    /// <summary>월드 적재의 로딩 깊이 공유 값이다. Territory·Money·Meta가 함께 읽고 쓴다.</summary>
    /// <remarks>2026-11-12 0.437에서 월드 적재 드라이런용으로 추가했다. 실제 값 경로는 시작 흐름 단위에서 잇는다.</remarks>
    private uint _worldLoadingDepth { get => _islandLoadingDepth.Value; set => _islandLoadingDepth.Value = value; }

    /// <summary>세션 저장소를 공유하는 섬 런타임 부모를 만든다. 호출자가 효과 묶음을 준다.</summary>
    /// <param name="islandHooks">섬 런타임의 거주 구역·진단 효과다.</param>
    /// <returns>세션 풀·기록·모드·목록·해시를 공유하는 섬 런타임이다.</returns>
    /// <remarks>2026-11-12 0.452에서 섬 부모 조립용으로 추가했다. 지형 바인딩과 적재 본체가 같은 부모를 공유하는 방식은 다음 단위에서 잇는다.
    /// 2026-11-12 0.477에서 세션 Player 기록을 묶었다(근거 cpppj RawCampaignOwnership.cpp 61행 islands.BindPlayerRecords: 소용돌이→섬 소유자→첫 지역 사슬이 같은 Player 기록을 읽고 쓴다). 단일 미션 +0x78 기록의 전제이며 호출 자체는 소용돌이 체인(R6)에서 잇는다.</remarks>
    public RawIslandRuntime BuildIslands(IslandRuntimeHooks islandHooks)
    {
        ArgumentNullException.ThrowIfNull(islandHooks);
        var islands = new RawIslandRuntime(
            Pool, IslandHash, IslandRecords, IslandModes, IslandResidences,
            () => IslandChanged, value => IslandChanged = value,
            () => IslandRevision, value => IslandRevision = value, islandHooks);
        islands.BindPlayerRecords(PlayerRecords);
        return islands;
    }

    /// <summary>월드 적재 setConfig 전달을 실제 설정 경계에 연결한다. NUL 포함 핸들은 C 문자열처럼 앞에서 자른다.</summary>
    /// <param name="configuration">쓸 설정 인터페이스다.</param>
    /// <returns>이름·NUL 포함 바이트를 받는 전달 효과다.</returns>
    /// <remarks>2026-11-12 0.439에서 SetConfig 라이브 연결로 추가했다. fort. 접두 키는 fort 객체에만 쓰고
    /// 루트 변경 표시를 켜지 않아 options 저장을 촉발하지 않는다(0.438). 전체 바이트는 공유 HandleBuffer에 남는다.</remarks>
    public static Action<string, byte[]> BuildSetConfigHook(ConfigInterface configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return (name, handle) =>
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            ArgumentNullException.ThrowIfNull(handle);
            configuration.Set(name, System.Text.Encoding.Latin1.GetString(handle));
        };
    }

    /// <summary>세션 저장소를 공유하는 월드 적재 부모를 만든다. 호출자가 효과 묶음을 모두 준다.</summary>
    /// <param name="islandHooks">섬 런타임의 거주 구역·진단 효과다.</param>
    /// <param name="territoryHooks">Territory 적재의 child·진단 효과다.</param>
    /// <param name="types">장부 몸체가 읽는 실제 타입 표다.</param>
    /// <param name="playerHooks">Player 부모의 생성·공간 효과다.</param>
    /// <param name="loadHooks">적재 본체의 번역·설정·생성·카메라 효과다.</param>
    /// <returns>세션 풀·기록·핸들을 공유하는 적재 부모다.</returns>
    /// <remarks>2026-11-12 0.437에서 월드 적재 드라이런용으로 추가했다. 덤프·시작 흐름 연결 없이 호출 순서만 기록한다.
    /// 로컬 소유자는 세션 TemplateOwner를 읽으며, puzzlePiece·지역없음은 세션 장기 전역에서 잇는다(0.455).</remarks>
    public RawCampaignWorldLoad BuildWorldLoad(
        IslandRuntimeHooks islandHooks,
        FortWorldLoadHooks territoryHooks,
        IReadOnlyList<OriginalTypeRecord> types,
        PlayerWorldHooks playerHooks,
        CampaignWorldLoadHooks loadHooks)
    {
        ArgumentNullException.ThrowIfNull(islandHooks);
        ArgumentNullException.ThrowIfNull(territoryHooks);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(playerHooks);
        ArgumentNullException.ThrowIfNull(loadHooks);
        var islands = new RawIslandRuntime(
            Pool, IslandHash, IslandRecords, IslandModes, IslandResidences,
            () => IslandChanged, value => IslandChanged = value,
            () => IslandRevision, value => IslandRevision = value, islandHooks);
        var inner = TrackPostPopRuntime(new RawPostPop(Pool, types, new RawPostPopState { Suppressed = true }));
        var player = ReferenceEquals(playerHooks, _livePlayerHooks)
            ? PlayerWorld
            : new RawPlayerWorld(Pool, inner, PlayerRecords, MissionPlayer, playerHooks);
        var territory = new RawFortWorldLoad(
            Pool, World, islands, WorldFrames,
            () => GameAux.PuzzlePieceType, () => MissionPlayer.TemplateOwner, () => TerrainGlobals.NoRegion,
            () => _worldLoadingDepth, value => _worldLoadingDepth = value, territoryHooks);
        return new RawCampaignWorldLoad(
            World, islands, WorldFrames, () => GameAux.PuzzlePieceType, () => TerrainGlobals.NoRegion, territory, player,
            WorldGlobals, WorldTemplates, HandleBuffer, loadHooks);
    }

    /// <summary>공유 핸들 버퍼에 번역 이름을 채운다. 원본 월드 적재의 핸들 버퍼 쓰기와 같다.</summary>
    /// <param name="translated">NUL 포함 번역 바이트다. 첫 NUL까지만 쓴다.</param>
    /// <remarks>2026-11-12 0.430에서 미션 값 채우기로 추가했다. 설정 전달과 이름 확정이 같은 버퍼를 읽는다.</remarks>
    public void FillHandleName(byte[] translated)
    {
        ArgumentNullException.ThrowIfNull(translated);
        int nul = Array.IndexOf(translated, (byte)0);
        if (nul < 0)
            throw new ArgumentOutOfRangeException(nameof(translated), "핸들 이름의 NUL 종료 바이트 누락");
        if (nul + 1 > HandleBuffer.Length)
            throw new ArgumentOutOfRangeException(nameof(translated), "핸들 이름이 버퍼 폭을 넘는다");
        // 첫 NUL까지만 복사하고 stale 꼬리는 둔다.
        Array.Copy(translated, 0, HandleBuffer, 0, nul + 1);
    }

    /// <summary>덤프용 Player 관측을 만든다. Start 순서 전까지 0이다.</summary>
    public SessionDumpPlayers DumpPlayers() =>
        new((byte[])PlayerRecords.Clone(), HiddenPlayers.ToArray(), (uint[])Alliances.Clone());

    /// <summary>덤프용 SP 관측을 만든다. 초기화 전에는 대시 9칸으로 나간다.</summary>
    public SessionDumpSp DumpSp() =>
        new(Sp.Initialized, Sp.Offset, Sp.Pools.ToArray(), Sp.Permutation.ToArray());

    /// <summary>덤프용 Graph 표 관측을 만든다. 세션 설치의 ResetTable 초기 상태를 둔다.</summary>
    public IReadOnlyList<SessionDumpGraphRow> DumpGraph()
    {
        var rows = new SessionDumpGraphRow[Graph.Records.Length];
        // 표 전체를 순서대로 복사한다.
        for (int index = 0; index < rows.Length; index++)
            rows[index] = new(Graph.Records[index].Surfaces, Graph.Records[index].InUse, Graph.Records[index].Reserved);
        return rows;
    }

    /// <summary>공통 장부의 현재 비용·깊이·생산 알림을 덤프로 관측한다.</summary>
    public SessionDumpTotals DumpTotals() => new(TotalCost, PostPopDepth, ProductionDirty);

    /// <summary>덤프용 TotalMade 관측을 만든다. 집계 전까지 빈 표다.</summary>
    public SessionDumpTotalMade DumpTotalMade() =>
        new((uint[])TotalMade.LocalCounts.Clone(), (uint[])TotalMade.LocalSecondaryCounts.Clone(), (uint[])TotalMade.GlobalCounts.Clone());

    /// <summary>덤프용 풀 관측을 만든다. 예약 0~4번과 사용 중 슬롯만 담고 빈 칸은 제외한다.</summary>
    /// <returns>풀 행·슬롯 행에 쓰는 관측.</returns>
    /// <remarks>제외 규칙은 cpppj 덤프와 같다(id ≥ 5이면서 free 비트가 켜진 칸은 pool 해시로만 비교한다).</remarks>
    public SessionDumpPool DumpPool()
    {
        var slots = new List<SessionDumpSlot>();
        // 번호 순서대로 읽으며 빈 칸은 건너뛴다.
        for (int sid = 0; sid < Pool.Capacity; sid++)
        {
            ReadOnlySpan<byte> raw = Pool.Slot(sid);
            if (sid >= RawSidPool.FirstOrdinary && (raw[RawSidPool.StateOffset] & RawSidPool.FreeBit) != 0) continue;
            slots.Add(new SessionDumpSlot(unchecked((uint)sid), raw.ToArray()));
        }
        return new SessionDumpPool(
            Pool.Capacity,
            RawSidPool.Stride,
            Pool.FreeCount,
            unchecked((uint)Pool.FirstFree(false)),
            unchecked((uint)Pool.FirstFree(true)),
            Pool.PredictableCursor,
            Pool.Bytes.ToArray(),
            slots);
    }
}
