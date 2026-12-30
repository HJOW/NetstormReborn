// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawPostPopState, IRawPostPopGraph, RawPostPop 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>
/// 공통 PostPop 이 등록·조회하는 상태 묶음(원본 SquidPostPopState).
/// 전역 비용 집계·생산 재계산 알림·공통 깊이·타입별 세 통계표·공급원/작업장 목록을 담는다.
/// 이 인스턴스는 <see cref="RawPostPop"/> 과 같은 수명으로 공유하며 호출자가 State 행처럼 직접 채운다.
/// </summary>
public sealed partial class RawPostPopState
{
    /// <summary>독립 대조용 세 통계표를 소유한다. 실제 세션에서는 공유 저장소 생성자를 사용한다.</summary>
    public RawPostPopState() : this(new RawTotalMadeStorage()) { }

    /// <summary>세션의 같은 세 통계표를 빌려 PostPop·Owner·덤프가 같은 DWORD를 읽고 쓰게 한다.</summary>
    /// <param name="storage">상태보다 오래 유지할 실제 TotalMade 저장소다.</param>
    public RawPostPopState(RawTotalMadeStorage storage)
    {
        ArgumentNullException.ThrowIfNull(storage);
        LocalCounts = storage.LocalCounts;
        LocalSecondaryCounts = storage.LocalSecondaryCounts;
        GlobalCounts = storage.GlobalCounts;
    }
    /// <summary>소유자 수(0~8). 0 은 중립이며 배열은 9칸이다.</summary>
    public const int OwnerCount = 9;

    /// <summary>타입별 통계표의 칸 수(타입 번호로 접근한다).</summary>
    public const int TableSize = 256;

    /// <summary>표시·등록 후처리를 억제할지. 켜지면 통계·목록·비용을 건드리지 않고 깊이만 줄인다.</summary>
    public bool Suppressed { get; set; }

    /// <summary>표면 Graph 를 쓸지. 켜졌는데 영역·표면 등록이면 Graph 연결이 있어야 한다.</summary>
    public bool GraphsEnabled { get; set; }

    /// <summary>보류 배치가 있는지. 켜져 있으면 최초 등록의 비용 집계를 거부한다(미복원 선택 해제).</summary>
    public bool PendingPlacement { get; set; }

    /// <summary>로컬 소유자 번호. 소유자 통계를 로컬 표에 넣을 때 비교한다.</summary>
    public byte LocalOwner { get; set; }

    /// <summary>무효 Graph 번호. 표면 타입이 NoGraph 로 등록될 때 슬롯의 Graph 바이트에 쓴다(원본 254).</summary>
    public byte InvalidGraph { get; set; } = 254;

    /// <summary>소유자별 AI 부착 여부. 켜진 소유자의 최초 등록은 통지 미복원으로 거부한다.</summary>
    public bool[] AiAttached { get; } = new bool[OwnerCount];

    /// <summary>전역 비용 집계. 같은 타입을 다시 등록해도 최초 Pop 비트가 있으면 늘지 않는다.</summary>
    public int TotalCost { get; set; }

    /// <summary>현재 Client의 장기 비용 DWORD다. 독립 TotalCost 사본을 덮어쓰지 않는다.</summary>
    public IntBox? SharedTotalCost { get; set; }
    /// <summary>현재 Client의 metamap 억제 bool이다. 독립 Suppressed 사본과 구별한다.</summary>
    public BoolBox? SharedSuppressed { get; set; }
    /// <summary>현재 실제 비용을 읽고 쓰며 미연결이면 독립 비용으로 돌아간다.</summary>
    public int CurrentTotalCost { get => SharedTotalCost?.Value ?? TotalCost; set { if (SharedTotalCost is { } box) box.Value = value; else TotalCost = value; } }
    /// <summary>현재 실제 억제 관문 또는 독립 입력이다.</summary>
    public bool CurrentSuppressed => SharedSuppressed?.Value ?? Suppressed;

    /// <summary>공급·작업장 재계산 알림 수. 공급원·작업장 등록마다 1씩 늘어난다.</summary>
    public uint ProductionDirty { get => _productionDirty.Value; set => _productionDirty.Value = value; }

    /// <summary>공급원 등록이 같은 현재 생산 DWORD를 사본 없이 증감한다.</summary>
    private readonly UIntBox _productionDirty = new();

    /// <summary>원문 등록 부모에 빌려주는 같은 생산 카운터 주소다.</summary>
    public ref uint ProductionDirtyValue => ref _productionDirty.Storage;

    /// <summary>자산 소유자 분배도 같은 실제 생산 DWORD를 빌리는 장기 owner다.</summary>
    public UIntBox ProductionDirtyBox => _productionDirty;

    /// <summary>Activate와 공통 후처리가 같은 DWORD로 공유하는 실제 깊이 저장소다.</summary>
    private readonly UIntBox _depth = new();

    /// <summary>Activate/postPop 깊이. Activate 가 1 늘리고 공통 몸체가 1 줄인다.</summary>
    public uint Depth { get => _depth.Value; set => _depth.Value = value; }

    /// <summary>원문 Activate 부모가 사본 없이 같은 깊이를 증감하도록 참조를 빌린다.</summary>
    public ref uint ActivationDepth => ref _depth.Storage;

    /// <summary>장기 공장/Form 부모가 같은 깊이 DWORD를 계속 빌리는 소유자다.</summary>
    public UIntBox DepthBox => _depth;

    /// <summary>로컬 소유자의 타입별 현재 수(앞 256칸만 쓴다).</summary>
    public uint[] LocalCounts { get; }

    /// <summary>로컬 소유자의 타입별 두 번째 현재 수(같은 조건으로 함께 늘어난다).</summary>
    public uint[] LocalSecondaryCounts { get; }

    /// <summary>모든 소유자의 타입별 현재 수.</summary>
    public uint[] GlobalCounts { get; }

    /// <summary>공급원 목록(공급 비트 타입의 최초 등록).</summary>
    public RawPostPopList Providers => SharedProviders ?? _providers;
    /// <summary>독립 입력의 기존 공급원 물리다.</summary>
    private readonly RawPostPopList _providers = new();
    /// <summary>실제 NativeStorage의 같은 장기 공급원/count 대여다.</summary>
    public RawPostPopList? SharedProviders { get; set; }

    /// <summary>작업장 목록(작업장 비트 타입의 최초 등록).</summary>
    public RawPostPopList Factories => SharedFactories ?? _factories;
    /// <summary>독립 입력의 기존 워크샾 물리다.</summary>
    private readonly RawPostPopList _factories = new();
    /// <summary>실제 NativeStorage의 같은 장기 워크샾/count 대여다.</summary>
    public RawPostPopList? SharedFactories { get; set; }

    /// <summary>소유자별 작업장 목록. 중립 0번도 메모리를 보존하며 검사 대조에 쓴다.</summary>
    public RawPostPopList[] OwnerFactories { get; } = Enumerable.Range(0, OwnerCount).Select(_ => new RawPostPopList()).ToArray();
}

/// <summary>
/// 공통 PostPop 이 표면 Graph 에 요구하는 연결 지점(원본 RawGraph 의 PostPop 쪽).
/// Graph 모듈이 생기면 구현한다. 연결 전(null)이면 영역·표면 등록은 거부된다.
/// </summary>
public interface IRawPostPopGraph
{
    /// <summary>이 Graph 가 쓰는 슬롯 풀. PostPop 과 같은 풀이어야 한다.</summary>
    RawSidPool Pool { get; }

    /// <summary>공간 쓰기 전에 영역·표면 등록을 Graph 가 받을 수 있는지 검사한다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="region">영역 등록인지.</param>
    /// <param name="add">표면 생성 등록인지.</param>
    /// <param name="projection">등록 좌표·단계·타입.</param>
    void ValidatePostPop(int sid, bool region, bool add, in PopProjection projection);

    /// <summary>공통 몸체의 통계 쓰기와 함께 Graph 소속을 갱신한다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="region">영역 등록인지.</param>
    /// <param name="add">표면 생성 등록인지.</param>
    void PostPop(int sid, bool region, bool add);

    /// <summary>Pop 과 같은 해시·점유 지도를 보는지 공간 쓰기 전에 확인한다.</summary>
    /// <param name="hash">Pop 이 쓰는 공간 해시.</param>
    /// <param name="spots">Pop 이 쓰는 칸별 점유 바이트 65,536개.</param>
    void ValidateSpace(RawSquidHash hash, byte[] spots);
}

/// <summary>
/// Pop 이후 타입별 등록 목록과 표면 연결 상태를 갱신하는 원본 공통 후처리(<c>004b0d30</c>, 10.78).
/// 명시 Validate/독립 Activate와 현재 PATCH 실행을 구분한다. 실제 실행은 선택 접두/전체 파생 몸체 뒤에
/// 영역·Graph·비용·목록·AI·통계·선택·깊이 감소를 원문 순서로 실행하고 실패 전의 효과를 남긴다.
/// 사제·Player·Carrier·자산 전체 몸체와 보호막·다리·섬·표면·텔레포트 접두를 현재 가상표로 선택한다.
/// 아직 없는 파생 모듈은 명시 장기 장치 선택에서 실패한다. CD 전체 후처리는 기존 독립 harness 범위다.
/// 근거: cpppj/src/o/SquidPostPop.cpp (W02 PostPop 조각, 2026-10-20).
/// </summary>
public sealed partial class RawPostPop : IRawPopPostPop
{
    /// <summary>상태 바이트의 free 비트(빈 슬롯).</summary>
    private const byte FreeBit = 1;

    /// <summary>상태 바이트의 들어 있는 내용물(contained) 비트.</summary>
    private const byte ContainedBit = 8;

    /// <summary>추가 비트의 abstract(1)·매립(8) 마스크. 켜져 있으면 최초 Pop 플래그가 2·4 로 갈린다.</summary>
    private const byte AbstractBuriedMask = 9;

    /// <summary>추가 비트의 최초 Pop(firstPop) 비트.</summary>
    private const byte FirstPopBit = 128;

    /// <summary>플래그2에서 영역 등록으로 보는 마스크(원본 0x50444208).</summary>
    private const uint RegionMask = 0x50444208;

    /// <summary>플래그2에서 작업장으로 보는 마스크(원본 0x4200).</summary>
    private const uint FactoryMask = 0x4200;

    /// <summary>플래그1에서 공급원으로 보는 비트(원본 0x10000000).</summary>
    private const uint ProviderBit = 0x10000000;

    /// <summary>Graph 를 건너뛰는 호출 플래그 비트(원본 0x2000000).</summary>
    private const uint NoGraphBit = 0x2000000;

    /// <summary>Graph 변경으로 보는 호출 플래그 마스크(원본 0x203).</summary>
    private const uint GraphChangeMask = 0x203;

    /// <summary>Graph 파괴 assert 경로의 호출 플래그 비트(원본 0x800). 들어오면 원본처럼 멈춘다.</summary>
    private const uint DestroyGraphBit = 0x800;

    /// <summary>패치판 비용 표가 타입 번호마다 더해 저장하는 정수(원본 23).</summary>
    private const long CostBias = 23;

    /// <summary>슬롯 안 소유자 바이트의 판본별 위치(패치 34·CD 32)다. CD 10.72 원문 행을 따른다.</summary>
    /// <remarks>2026-11-25 R4-7c2 CD 표면 조립 연결에서 판본별로 읽도록 바꿨다.</remarks>
    private int OwnerOffset => _pool.Edition == OriginalEdition.Patch1078 ? 34 : 32;

    /// <summary>슬롯 안 추가 비트 바이트의 판본별 위치(패치 40·CD 35)다. CD 10.72 원문 행을 따른다.</summary>
    /// <remarks>2026-11-25 R4-7c2 CD 표면 조립 연결에서 판본별로 읽도록 바꿨다.</remarks>
    private int ExtraOffset => _pool.Edition == OriginalEdition.Patch1078 ? 40 : 35;

    /// <summary>슬롯 안 Graph 번호 바이트의 위치(10.78). NoGraph 표면 등록 때 무효 번호를 쓴다.</summary>
    private const int GraphOffset = 30;

    /// <summary>다리 postPop 접두가 flag 1 에서 켜는 추가 비트(원본 extra bit 2).</summary>
    private const byte BridgeTouchedBit = 2;

    /// <summary>다리 연결 효과를 요청하는 호출 플래그 비트(1 또는 abstract 아님 + 4).</summary>
    private const uint BridgeConnectFlag = 1;

    /// <summary>다리 연결 효과의 두 번째 조건 비트(abstract 비트가 꺼져 있을 때 4).</summary>
    private const uint BridgeAbstractFlag = 4;

    /// <summary>슬롯을 읽고 쓸 풀.</summary>
    private readonly RawSidPool _pool;

    /// <summary>타입 번호 → 타입 레코드. 비용·플래그를 읽는다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>처리 중 조회·갱신하는 상태. 호출자가 소유하며 이 클래스가 직접 바꾼다.</summary>
    private readonly RawPostPopState _state;

    /// <summary>표면 Graph. 연결 전이면 null 이며 영역·표면 등록은 거부된다.</summary>
    private readonly IRawPostPopGraph? _graph;

    /// <summary>같은 풀에 명시 등록한 실제 Player 최초 기록·예약 몸체다. 없으면 Player 가상표도 공통 경로로 간다. 2026-11-10 F3 실제 호스트·월드 조립(0.304)에서 추가됐다.</summary>
    private RawPlayerWorld? _playerPostPop;

    /// <summary>명시 연결한 같은 풀의 실제 사제 접두·Carrier·후반 조합이다.</summary>
    private RawPriestPostPopTail? _priestPostPop;

    /// <summary>같은 풀에 명시 등록한 실제 룬 후처리 몸체다. 없으면 룬 가상표도 공통 경로로 간다.</summary>
    /// <remarks>2026-12-13 2.026에서 R4-4 잔여 연결 룬 가상 후처리 몸체 복원용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 15행의 runePostPop 조립과 o/SquidPostPop.cpp의 SetRunePostPop 상당 분배다.</remarks>
    private RawRunePostPop? _runePostPop;

    /// <summary>같은 풀에 명시 등록한 다이스·제단 전체 후처리다.</summary>
    private RawDaisPostPop? _daisPostPop;

    /// <summary>현재 보호막 최초 예약 접두이며 공통 깊이는 이 부모가 이어서 한 번 처리한다.</summary>
    private RawForcefieldPostPop? _forcefieldPostPop;

    /// <summary>공통 후처리 모듈을 만든다.</summary>
    /// <param name="pool">슬롯 풀.</param>
    /// <param name="types">타입 번호 순서의 타입 레코드. 판본과 같아야 한다(패치 188·CD 171).</param>
    /// <param name="state">공유 상태. 이 모듈보다 오래 살아야 한다.</param>
    /// <param name="graph">표면 Graph. 같은 풀을 쓰는 몸체만 받는다. null 이면 영역·표면 등록을 거부한다.</param>
    /// <param name="bridgeConnector">같은 현재 풀/공간의 실제 다리 연결 접두다. 실행이 선택할 때만 요구한다.</param>
    public RawPostPop(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, RawPostPopState state, IRawPostPopGraph? graph = null, Action<int>? bridgeConnector = null)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(state);
        // CD 10.72(171개)도 장면 조립에 쓴다. 기존 검사가 쓰던 188개 표도 CD 풀에서 그대로 받는다.
        // 소유자·추가 비트 위치와 비용 누적은 같은 구현을 공유하며 차이는 원본 대조로 검증한다.
        // 근거: F3 보류 장면의 CD 재현(R4-7c2). 2026-11-25 R4-7c2 CD 표면 조립 연결에서 추가됐다.
        bool countOk = types.Count == OriginalConstructors.TypeCount
            || (pool.Edition == OriginalEdition.Cd1072 && types.Count == 171);
        if (!countOk)
        {
            throw new ArgumentException($"타입 레코드가 {types.Count}개입니다 (10.78 은 {OriginalConstructors.TypeCount}개)", nameof(types));
        }
        if (graph is not null && !ReferenceEquals(graph.Pool, pool))
        {
            throw new ArgumentException("postPop/Graph SID 풀 불일치", nameof(graph));
        }
        _pool = pool;
        _types = types.Select(type => type.Clone()).ToArray();
        _state = state;
        _graph = graph;
        _bridgeConnector = bridgeConnector;
        if (graph is RawGraph actualGraph) actualGraph.ValidateTypes(types);
    }

    /// <summary>이 모듈이 쓰는 슬롯 풀. Pop 이 같은 풀인지 확인하는 데 쓴다.</summary>
    public RawSidPool Pool => _pool;

    /// <summary>실제 Pop/Activate가 공통·파생 몸체와 같은 깊이를 사본 없이 공유한다.</summary>
    public ref uint ActivationDepth => ref _state.ActivationDepth;

    /// <summary>
    /// 다리 postPop(<c>00422150</c>)의 접두 부분. flag 1 은 추가 비트 2 를 켜고,
    /// flag 1 또는 (flag 4 이고 abstract 비트가 꺼져 있음)이면 연결 효과를 요청한다.
    /// PATCH는 최초 비트 저장 뒤 실제 장치를 선택한다. CD는 기존 무효과 사전 계약을 유지한다.
    /// </summary>
    /// <param name="pool">슬롯 풀.</param>
    /// <param name="sid">다리 슬롯 번호.</param>
    /// <param name="flags">Activate 가 넘긴 호출 플래그.</param>
    /// <param name="connector">연결 효과(원본 004213b0). 선택 위치에서 null이면 실패한다.</param>
    public static void BridgePrefix(RawSidPool pool, int sid, uint flags, Action<int>? connector)
    {
        ArgumentNullException.ThrowIfNull(pool);
        if (pool.Edition == OriginalEdition.Patch1078)
        {
            // 실제 PATCH는 raw 수명 검사 없이 첫 저장 뒤 선택한 연결 장치를 요구한다.
            if ((flags & 1) != 0) pool.RawSlot(sid)[40] |= 2;
            else if ((flags & 4) == 0 || (pool.Slot(sid)[40] & 1) != 0) return;
            Action<int> selected = connector ?? throw new InvalidOperationException("다리 postPop 선택 연결 효과 미연결");
            selected(sid); return;
        }
        ReadOnlySpan<byte> slot = pool.Slot(sid);
        byte extra = slot[35];
        bool connect = (flags & BridgeConnectFlag) != 0 || ((flags & BridgeAbstractFlag) != 0 && (extra & 1) == 0);
        // 연결이 필요할 때 효과가 없으면 쓰기 전에 거부한다
        if (connect && connector is null)
        {
            throw new ArgumentException("다리 postPop 연결 효과 누락", nameof(connector));
        }
        // flag 1 은 연결 함수를 부르기 전에 추가 비트를 먼저 기록한다
        if ((flags & BridgeConnectFlag) != 0)
        {
            pool.AllocatedBytes(sid)[35] |= BridgeTouchedBit;
        }
        if (connect)
        {
            connector!(sid);
        }
    }

    /// <summary>
    /// 이 모듈이 처리할 수 있는 파생 postPop 인지 돌려준다.
    /// 실제 등록된 전체 몸체와 원문 표면 접두를 조회하고 아직 없는 파생은 허용하지 않는다.
    /// </summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    public bool HandlesDerived(int sid) => HandlesBomb(sid) || HandlesBridge(sid) || HandlesIsland(sid) || HandlesSurface(sid)
        || HandlesPlayer(sid) || HandlesPriest(sid) || HandlesForcefield(sid)
        || HandlesCarrierSteal(sid) || HandlesCarrier(sid) || HandlesDamageable(sid) || HandlesAsset(sid) || HandlesFactory(sid) || HandlesFence(sid) || HandlesFlyer(sid) || HandlesDude(sid) || HandlesBuried(sid) || HandlesRune(sid) || HandlesDais(sid);

    /// <summary>
    /// 실제 Player 최초 기록·예약 몸체를 같은 풀에만 명시 등록한다. null이면 등록을 해제한다.
    /// 근거: cpppj `o/SquidPostPop.cpp`의 `SetPlayerPostPop`. 2026-11-10 F3 실제 호스트·월드 조립(0.304)에서 추가됐다.
    /// </summary>
    /// <param name="player">등록할 Player 몸체다. null이면 해제한다.</param>
    /// <exception cref="ArgumentException">Player Pop/후처리 풀 불일치다.</exception>
    public void SetPlayerPostPop(RawPlayerWorld? player)
    {
        if (player is not null && !ReferenceEquals(player.Pool(), _pool))
        {
            throw new ArgumentException("Player Pop/후처리 풀 불일치", nameof(player));
        }

        _playerPostPop = player;
    }

    /// <summary>
    /// 실제 생성자의 가상 표 판단은 등록된 Player 몸체를 재사용한다.
    /// 근거: cpppj `o/SquidPostPop.cpp`의 `HandlesPlayer`. 2026-11-10 F3 실제 호스트·월드 조립(0.304)에서 추가됐다.
    /// </summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <returns>묶은 Player 몸체가 처리하면 참이다.</returns>
    public bool HandlesPlayer(int sid) => _playerPostPop is not null && _playerPostPop.Handles(sid);

    /// <summary>같은 풀의 전체 사제 후처리를 연결한다. 접두만으로 파생 지원을 허용하지 않는다.</summary>
    public void SetPriestPostPop(RawPriestPostPopTail? priest)
    {
        if (priest is not null && !ReferenceEquals(priest.Pool(), _pool))
            throw new ArgumentException("사제 Pop·후처리 풀 불일치", nameof(priest));
        _priestPostPop = priest;
    }

    /// <summary>PATCH는 현재 TYPE를 추가 관문으로 쓰지 않고 실제 사제 가상표로 분배한다.</summary>
    public bool HandlesPriest(int sid) => _priestPostPop is not null
        && Read(_pool.Slot(sid), 0, 4) == 0x0050f210u;

    /// <summary>같은 실제 풀의 보호막 접두만 등록하고 null은 현재 대여를 해제한다.</summary>
    public void SetForcefieldPostPop(RawForcefieldPostPop? prefix)
    {
        if (prefix is not null && !ReferenceEquals(prefix.Pool, _pool)) throw new ArgumentException("보호막 Pop/접두 풀 불일치", nameof(prefix));
        _forcefieldPostPop = prefix;
    }

    /// <summary>PATCH는 현재 가상 표만 선택하고 CD는 기존 TYPE 일치도 요구한다.</summary>
    public bool HandlesForcefield(int sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        return _forcefieldPostPop is not null && (_pool.Edition == OriginalEdition.Patch1078 || raw[10] == ForcefieldLifecycle.Type)
            && Read(raw, 0, 4) == (_pool.Edition == OriginalEdition.Patch1078 ? ForcefieldLifecycle.PatchVtable : ForcefieldLifecycle.CdVtable);
    }

    /// <summary>같은 풀의 실제 룬 후처리 몸체를 등록한다. null이면 등록을 해제한다.</summary>
    /// <param name="rune">등록할 룬 후처리 몸체다. null이면 해제한다.</param>
    /// <exception cref="ArgumentException">룬 Pop/후처리 풀 불일치다.</exception>
    /// <remarks>2026-12-13 2.026에서 R4-4 잔여 연결 룬 가상 후처리 몸체 복원용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 15행의 runePostPop 조립과 o/SquidPostPop.cpp의 SetRunePostPop 상당 분배다.</remarks>
    public void SetRunePostPop(RawRunePostPop? rune)
    {
        if (rune is not null && !ReferenceEquals(rune.Pool, _pool))
            throw new ArgumentException("룬 Pop/후처리 풀 불일치", nameof(rune));
        _runePostPop = rune;
    }

    /// <summary>룬 몸체가 지원하는 실제 가상표인지 조회한다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <returns>룬 부류이면 참이다.</returns>
    /// <remarks>2026-12-13 2.026에서 R4-4 잔여 연결 룬 가상 후처리 몸체 복원용으로 추가했다.</remarks>
    public bool HandlesRune(int sid) => _runePostPop is not null && _runePostPop.Handles(unchecked((ushort)sid));

    /// <summary>같은 풀의 다이스·제단 전체 후처리를 연결하며 null이면 현재 대여를 반납한다.</summary>
    public void SetDaisPostPop(RawDaisPostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool))
            throw new ArgumentException("다이스 Pop·후처리 풀 불일치", nameof(body));
        _daisPostPop = body;
    }

    /// <summary>연결된 몸체가 현재 다이스 또는 제단 가상표를 처리하는지 확인한다.</summary>
    public bool HandlesDais(int sid) => _daisPostPop is not null && _daisPostPop.Handles(sid);

    /// <summary>Pop 과 같은 해시·점유 지도를 보는지 확인한다. Graph 가 없으면 검사할 것이 없어 그대로 둔다.</summary>
    /// <param name="hash">Pop 이 쓰는 공간 해시.</param>
    /// <param name="spots">Pop 이 쓰는 칸별 점유 바이트 65,536개.</param>
    public void ValidateSpace(RawSquidHash hash, byte[] spots)
    {
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(spots);
        _graph?.ValidateSpace(hash, spots);
    }

    /// <summary>
    /// 공간 쓰기 전에 공통·파생 후처리를 처리할 수 있는지 검사한다. 처리할 수 없으면 예외를 던지며 그때까지 풀·공간은 바뀌지 않았다.
    /// 파생 몸체가 없으므로 지원 표 밖의 가상 표는 여기서 거부된다.
    /// </summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="flags">정규화한 호출 플래그.</param>
    /// <param name="projection">등록 좌표·단계·타입.</param>
    public void Validate(int sid, uint flags, in PopProjection projection)
    {
        ReadOnlySpan<byte> slot = _pool.Slot(sid);
        // 번호·빈·내용물·자산 타입 밖이면 공통 후처리의 대상이 아니다
        if (sid < RawSidPool.FirstOrdinary || (slot[RawSidPool.StateOffset] & (FreeBit | ContainedBit)) != 0
            || slot[RawSidPool.TypeOffset] < OriginalConstructors.FirstAssetType || slot[RawSidPool.TypeOffset] >= CurrentTypes.Count)
        {
            throw new InvalidOperationException("postPop raw 자산 상태 오류");
        }
        uint vtable = Read(slot, 0, 4);
        if (_pool.Edition == OriginalEdition.Patch1078)
        {
            if (HandlesBridge(sid) && _bridgeConnector is null && ((flags & 1) != 0 || ((flags & 4) != 0 && (slot[40] & 1) == 0)))
                throw new InvalidOperationException("명시 다리 postPop 사전 검사의 연결 효과 미연결");
            if ((flags & 1) != 0 && ((HandlesIsland(sid) && _islandPrefix is null) || (HandlesSurface(sid) && _surfacePrefix is null)))
                throw new InvalidOperationException("명시 섬/표면 postPop 사전 검사의 접두 미연결");
        }
        // 공통 지원 표에 없고 파생 몸체도 없으면 미복원 효과다. Player 몸체는 등록된 실제 몸체를 재사용한다.
        // 판본별 지원 표를 쓴다. 원문 SquidPostPop::Validate의 SquidPop::Supports(판본) 호출과 같다.
        // 근거: F3 보류 장면의 CD 재현(R4-7c2). 2026-11-25 R4-7c2 CD 표면 조립 연결에서 추가됐다.
        if (!OriginalPopDisplay.Supports(_pool.Edition, vtable, flags) && !HandlesDerived(sid) && !HandlesPlayer(sid))
        {
            throw new InvalidOperationException("파생 postPop 미복원");
        }
        if (HandlesPriest(sid)) _priestPostPop!.Validate(sid);
        if (HandlesDais(sid)) _daisPostPop!.Validate(sid, flags);
        // Dude는 idle·등록·I 프레임 쓰기 뒤 실제 공통 몸체를 검증한다. 근거: cpppj o/SquidPostPop.cpp 262행이다.
        // 1.038에서 WP-4b Dude 전용 PostPop용으로 추가했다.
        if (HandlesDude(sid)) _dudePostPop!.Validate(sid, flags);
        if (HandlesBuried(sid)) _buriedPostPop!.Validate(sid, flags, projection);
        if (HandlesForcefield(sid)) _forcefieldPostPop!.Validate(sid);
        if (HandlesAsset(sid)) _assetPostPop!.Validate(sid, flags);
        if (HandlesFactory(sid)) _factoryPostPop!.Validate(sid, flags);
        // Player는 현재 9기록·SID와 조건부 예약을 가진 실제 몸체가 검사한다
        if (HandlesPlayer(sid))
        {
            _playerPostPop!.Validate(sid, flags);
        }
        ValidateBase(sid, flags, in projection);
    }

    /// <summary>
    /// 복원한 파생 몸체가 공통 함수를 직접 부르기 전에 검사한다. 가상 표의 전체 postPop 지원 여부만 제외한다.
    /// Pop/Activate 의 가상 분배는 계속 <see cref="Validate"/> 를 쓴다.
    /// </summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="flags">호출 플래그.</param>
    /// <param name="projection">등록 좌표·단계·타입(Graph 연결이 있을 때 넘긴다).</param>
    public void ValidateBase(int sid, uint flags, in PopProjection projection = default)
    {
        ValidateBaseCore(sid, flags, in projection, checkPending: true);
    }

    /// <summary>원본 사전 검사 본체다. 보류 배치 검사의 위치만 호출자가 고른다. 2026-11-10 F3 미뤄 둔 전수 재생(0.301)에서 추가됐다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="flags">호출 플래그.</param>
    /// <param name="projection">등록 좌표·단계·타입.</param>
    /// <param name="checkPending">보류 배치를 여기서 거부하면 참이다. PATCH 공통 몸체는 원본 부모 실행처럼 통계 뒤 끝에서 검사하므로 거짓으로 둔다.</param>
    private void ValidateBaseCore(int sid, uint flags, in PopProjection projection, bool checkPending)
    {
        // PATCH 공통 부모의 억제 관문은 현재 raw/TYPE 사전 조회보다 먼저 반환한다.
        if (_pool.Edition == OriginalEdition.Patch1078 && _state.Suppressed) return;
        ReadOnlySpan<byte> slot = _pool.Slot(sid);
        // 번호·빈·내용물·자산 타입 밖이면 공통 장부의 대상이 아니다
        if (sid < RawSidPool.FirstOrdinary || (slot[RawSidPool.StateOffset] & (FreeBit | ContainedBit)) != 0
            || slot[RawSidPool.TypeOffset] < OriginalConstructors.FirstAssetType || slot[RawSidPool.TypeOffset] >= CurrentTypes.Count)
        {
            throw new InvalidOperationException("postPop raw 자산 상태 오류");
        }
        // 표시·등록 후처리를 억제하면 타입 효과를 읽지 않는다
        if (_state.Suppressed)
        {
            return;
        }
        OriginalTypeRecord type = CurrentTypes[slot[RawSidPool.TypeOffset]];
        if (_state.GraphsEnabled)
        {
            (bool region, bool add) = GraphKinds(type, flags);
            // 파괴 경로의 호출 플래그는 원본 assert 로 멈춘다
            if ((flags & GraphChangeMask) != 0 && (flags & NoGraphBit) == 0)
            {
                if ((flags & DestroyGraphBit) != 0)
                {
                    throw new InvalidOperationException("postPop destroyGraph 원본 assert 경로");
                }
            }
            // 영역·표면 등록인데 Graph 가 없으면 거부한다
            if ((region || add) && _graph is null)
            {
                throw new InvalidOperationException("postPop 표면/영역 그래프가 연결되지 않았습니다");
            }
            _graph?.ValidatePostPop(sid, region, add, in projection);
        }
        // 최초 등록(flags 1)이 아니거나 abstract·매립이면 비용·통계를 건드리지 않는다
        if ((flags & 1) == 0 || (slot[ExtraOffset] & AbstractBuriedMask) != 0)
        {
            return;
        }
        byte owner = slot[OwnerOffset];
        // 소유자는 0~8 이어야 한다
        if (owner > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), owner, "postPop 소유자 범위 오류");
        }
        // AI 가 붙은 소유자의 최초 등록 통지는 아직 복원하지 않았다
        if (owner != 0 && _state.AiAttached[owner])
        {
            throw new InvalidOperationException("postPop AI 생성 통지 미복원");
        }
        // 보류 배치가 있으면 선택 해제의 미복원 효과다
        if (checkPending && _state.PendingPlacement)
        {
            throw new InvalidOperationException("postPop 배치 선택 해제 미복원");
        }
        // 비용 집계가 가능한지(유한·표 범위·누적 범위) 미리 확인한다
        _ = TotalCost(slot[RawSidPool.TypeOffset]);
        // 공급원·작업장 목록이 손상됐는지도 쓰기 전에 확인한다
        if ((type.Flags1 & ProviderBit) != 0)
        {
            _ = _state.Providers.Items().Length;
        }
        if ((type.Flags2 & FactoryMask) != 0)
        {
            _ = _state.Factories.Items().Length;
            if (owner != 0)
            {
                _ = _state.OwnerFactories[owner].Items().Length;
            }
        }
    }

    /// <summary>
    /// 비전투 Activate의 깊이 증가·감소를 보존하고 명시 연결한 전체 파생 몸체에 분배한다.
    /// Player는 가상 분배 진입으로 실제 몸체가 후처리한다(원본 Activate→DispatchPostPop 상당).
    /// 2026-11-10 F3 실제 호스트·월드 조립(0.305)에서 추가됐다.
    /// </summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="flags">Pop 이 정규화한 호출 플래그.</param>
    public void Activate(int sid, uint flags)
    {
        object? owner = _runtimePin?.Invoke();
        try
        {
            Validate(sid, flags, default);
            uint before = _state.Depth;
            _state.Depth = unchecked(before + 1);
            DispatchPostPop(sid, flags);
            // 연결한 파생도 공통 몸체를 통해 깊이를 정확히 한 번 줄였는지 확인한다.
            if (_state.Depth != before) throw new InvalidOperationException("postPop Activate 공통 깊이 불일치");
        }
        finally { RawRuntimePin.Release(owner); }
    }

    /// <summary>공통 몸체. 명시적인 직접 호출은 깊이를 한 단계 감소시킨다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="flags">호출 플래그.</param>
    public void PostPop(int sid, uint flags)
    {
        if (_pool.Edition != OriginalEdition.Patch1078) Validate(sid, flags, default);
        PostPopBase(sid, flags, default);
    }

    /// <summary>
    /// 가상 분배 진입이다. 현재 전체 파생 몸체·접두·장기 자원 장치를 원문 가상표로 선택한다.
    /// PATCH는 사전 검사를 삽입하지 않는다.
    /// 근거: cpppj `o/SquidPostPop.cpp`의 `PostPopVirtual`·`DispatchPostPop` 중 Player 분기.
    /// 2026-11-10 F3 실제 호스트·월드 조립(0.304)에서 추가됐다.
    /// </summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="flags">호출 플래그.</param>
    public void PostPopVirtual(int sid, uint flags)
    {
        if (_pool.Edition != OriginalEdition.Patch1078)
        {
            Validate(sid, flags, default);
        }

        DispatchPostPop(sid, flags);
    }

    /// <summary>
    /// 공통 후처리의 순서: Graph 생성 → 비용 → 공급·작업장 목록 → 소유자 조건 통계 → 깊이 감소다.
    /// 직접 base 호출도 공통 상태·효과의 검사와 깊이 감소를 그대로 수행한다.
    /// PATCH는 실제 선택 재검사를 통계 뒤에서 호출하며 실패하면 깊이를 줄이지 않는다.
    /// </summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <param name="flags">호출 플래그.</param>
    /// <param name="projection">등록 좌표·단계·타입(Graph 연결이 있을 때 넘긴다).</param>
    public void PostPopBase(int sid, uint flags, in PopProjection projection = default)
    {
        bool patch = _pool.Edition == OriginalEdition.Patch1078;
        if (patch) { PostPopPatch(sid, flags); return; }
        ValidateBaseCore(sid, flags, in projection, checkPending: true);
        // 억제 경로도 깊이는 1 줄인다
        if (_state.CurrentSuppressed)
        {
            _state.Depth = unchecked(_state.Depth - 1);
            return;
        }
        ReadOnlySpan<byte> slot = _pool.Slot(sid);
        int number = slot[RawSidPool.TypeOffset];
        OriginalTypeRecord type = CurrentTypes[number];
        if (_state.GraphsEnabled && _graph is not null)
        {
            (bool region, bool add) = GraphKinds(type, flags);
            _graph.PostPop(sid, region, add);
        }
        // 표면 타입이 NoGraph 로 등록되면 Graph 바이트에 무효 번호를 쓴다
        if (_state.GraphsEnabled && (type.Flags1 & OriginalTypeRecord.Surface) != 0 && (flags & 1) != 0 && (flags & NoGraphBit) != 0)
        {
            _pool.RawSlot(sid)[GraphOffset] = _state.InvalidGraph;
        }
        // 최초 등록이고 abstract·매립이 아니면 비용·목록·통계를 갱신한다
        if ((flags & 1) != 0 && (slot[ExtraOffset] & AbstractBuriedMask) == 0)
        {
            _state.CurrentTotalCost = TotalCost(number);
            // 공급원이면 목록에 없을 때만 덧붙이고 재계산 알림은 항상 1 늘린다
            if ((type.Flags1 & ProviderBit) != 0)
            {
                if (!_state.Providers.Contains(sid))
                {
                    _state.Providers.Append(sid);
                }
                _state.ProductionDirty = unchecked(_state.ProductionDirty + 1);
            }
            byte owner = slot[OwnerOffset];
            // 작업장이면 소유자 목록과 전체 목록에 덧붙이고 알림을 1 늘린다
            if ((type.Flags2 & FactoryMask) != 0)
            {
                if (owner != 0)
                {
                    _state.OwnerFactories[owner].Append(sid);
                }
                _state.Factories.Append(sid);
                _state.ProductionDirty = unchecked(_state.ProductionDirty + 1);
            }
            // 로컬 소유자의 등록이면 두 로컬 표를 함께 늘린다(0도 로컬 번호 0과 비교한다)
            if (owner == _state.LocalOwner)
            {
                _state.LocalCounts[number] = unchecked(_state.LocalCounts[number] + 1);
                _state.LocalSecondaryCounts[number] = unchecked(_state.LocalSecondaryCounts[number] + 1);
            }
            _state.GlobalCounts[number] = unchecked(_state.GlobalCounts[number] + 1);
            // 원본 부모 실행의 끝 선택 재검사다. 보류 배치가 있으면 통계를 남기고 깊이를 줄이지 않는다.
            if (patch && _state.PendingPlacement)
            {
                throw new InvalidOperationException("postPop 배치 선택 해제 미복원");
            }
        }
        _state.Depth = unchecked(_state.Depth - 1);
    }

    /// <summary>호출 플래그와 타입 플래그에서 영역·표면 등록 여부를 계산한다.</summary>
    /// <param name="type">타입 레코드.</param>
    /// <param name="flags">호출 플래그.</param>
    private static (bool Region, bool Add) GraphKinds(OriginalTypeRecord type, uint flags)
    {
        bool region = (type.Flags2 & RegionMask) != 0 && (flags & 3) != 0 && (flags & NoGraphBit) == 0;
        bool add = (type.Flags1 & OriginalTypeRecord.Surface) != 0 && (flags & GraphChangeMask) != 0 && (flags & NoGraphBit) == 0;
        return (region, add);
    }

    /// <summary>
    /// 패치판 비용 집계(원본 trunc 누적). 비용 표의 인코딩 편향(타입×23)을 걷어낸 정수에 전역 집계를 더한다.
    /// 정상 누적의 signed DWORD 경계 통과는 low DWORD 로 보존한다.
    /// </summary>
    /// <param name="typeIndex">타입 번호.</param>
    private int TotalCost(int typeIndex)
    {
        IReadOnlyList<OriginalTypeRecord> costs = _pool.Edition == OriginalEdition.Patch1078 ? (_loadedCosts ?? _types) : CurrentTypes;
        double cost = costs[typeIndex].Cost;
        // 유한하지 않은 비용은 통계·깊이·슬롯에 쓰기 전에 거부한다
        if (!double.IsFinite(cost))
        {
            throw new InvalidOperationException("postPop 유한 비용이 필요합니다");
        }
        long bias = (long)typeIndex * CostBias;
        double encoded = cost + bias;
        // 패치판 비용 표의 int32 범위를 벗어나면 거부한다
        if (encoded < int.MinValue || encoded > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(typeIndex), "postPop 패치 비용 표 범위 오류");
        }
        // 0 쪽 절삭 뒤 편향을 빼고 32비트 low DWORD 로 읽는다
        int unit = unchecked((int)(uint)((long)encoded - bias));
        double total = (double)unit + _state.CurrentTotalCost;
        // 누적 범위를 벗어나면 원본 ftol 의 범위를 벗어난 것이므로 거부한다
        if (total < -4294967296.0 || total > 4294967295.0)
        {
            throw new ArgumentOutOfRangeException(nameof(typeIndex), "postPop 비용 누적 범위 오류");
        }
        return unchecked((int)(uint)(long)total);
    }

    /// <summary>슬롯 안의 정렬되지 않은 리틀 엔디언 값을 필요한 폭만큼 읽는다(이웃 필드를 읽지 않는다).</summary>
    /// <param name="bytes">슬롯 바이트.</param>
    /// <param name="offset">읽기 시작 위치.</param>
    /// <param name="width">읽을 바이트 수(1~4).</param>
    private static uint Read(ReadOnlySpan<byte> bytes, int offset, int width)
    {
        uint value = 0;
        // 필요한 폭만 낮은 바이트부터 조합한다
        for (int i = 0; i < width; i++)
        {
            value |= (uint)bytes[offset + i] << (8 * i);
        }
        return value;
    }
}
