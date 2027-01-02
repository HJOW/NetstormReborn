// 실제 가상표의 접두/전체 몸체와 장기 기본 장치를 현재 위치에서 선택한다.
namespace Netstorm.Core.Original;

/// <summary>같은 Pool의 실제 PostPop 가상 분배와 외곽 호출 수명을 관리한다.</summary>
public sealed partial class RawPostPop
{
    /// <summary>같은 현재 World/Storage의 다리 연결 접두다.</summary>
    private readonly Action<int>? _bridgeConnector;
    /// <summary>같은 현재 섬 받침의 생성/연결 접두다.</summary>
    private Action<int, uint>? _islandPrefix;
    /// <summary>현재 noIsland의 3×3 받침 생성 접두다.</summary>
    private Action<int, uint>? _surfacePrefix;
    /// <summary>최초 Teleport가 실제12 생성자를 호출하는 접두다.</summary>
    private Action<int, uint>? _teleportPrefix;
    /// <summary>단기 파생 대여가 없을 때 실제 장기 자원 몸체를 선택한다.</summary>
    private Action<int, uint>? _defaultResourcePostPop;
    /// <summary>같은 풀의 크랩·예약 운반체 최초 예약과 공통 장부 후처리다.</summary>
    /// <remarks>2026-12-18 2.260에서 2.257의 크랩 후처리를 제품 가상 분배에 연결하며 추가했다. 근거: cpppj o/SquidPostPop.cpp의 SetCarrierStealPostPop·HandlesCarrierSteal·분배 순서다.</remarks>
    private RawCarrierStealPostPop? _carrierStealPostPop;
    /// <summary>같은 풀의 전체 Carrier/Damageable 후처리다.</summary>
    private RawCarrierPostPop? _carrierPostPop;
    /// <summary>같은 풀의 전용 자산 전체 후처리다.</summary>
    private RawAssetPostPop? _assetPostPop;
    /// <summary>같은 풀의 실제 공장 후처리다. 연결 전에는 공장 분배를 건너뛴다. 2026-11-19 0.624에서 R4-2 공장 정기 트리거용으로 추가했다.</summary>
    private RawFactoryPostPop? _factoryPostPop;
    /// <summary>같은 풀의 실제 Dude 후처리다. 연결 전에는 Dude 분배를 건너뛴다. 1.038에서 WP-4b Dude 전용 PostPop용으로 추가했다. 근거: cpppj o/SquidPostPop.cpp 142행의 SetDudePostPop이다.</summary>
    private RawDudePostPop? _dudePostPop;
    /// <summary>같은 풀의 실제 펜스 후처리다. 연결 전에는 펜스 분배를 건너뛴다. 2026-11-19 0.636에서 R4-4 펜스 Pop용으로 추가했다.</summary>
    private RawFencePostPop? _fencePostPop;
    /// <summary>같은 풀의 세 주문 효과 접두다. 공통 장부는 분배기가 한 번 실행한다.</summary>
    private RawBombPostPop? _bombPostPop;
    /// <summary>PATCH 직접 Carrier00427720을 호출하는 세 가상표다.</summary>
    private static readonly uint[] PatchCarrierTables = [0x503d80, 0x503e50, 0x50e568];
    /// <summary>CD 직접 Carrier004e6360을 호출하는 두 가상표다.</summary>
    private static readonly uint[] CdCarrierTables = [0x503ee8, 0x506ea0];
    /// <summary>PATCH 직접 Damageable0044bf80을 호출하는 두 가상표다.</summary>
    private static readonly uint[] PatchDamageableTables = [0x50a820, 0x50a8e8];
    /// <summary>CD 직접 Damageable004621c0을 호출하는 두 가상표다.</summary>
    private static readonly uint[] CdDamageableTables = [0x500a58, 0x500b10];
    /// <summary>공통 성공 대신 실제 장기 전용 몸체를 요구하는 기타 PATCH 가상표다.</summary>
    private static readonly uint[] PatchResourceTables = [0x508cc8, 0x502c38, 0x502cf0, 0x502db0, 0x507770, 0x509148, 0x509210, 0x5040c0, 0x504198, 0x50a748, 0x50e888, 0x509470];

    /// <summary>
    /// 가상표만으로 전용 파생 후처리가 필요한지 가린다. 묶인 파생 몸체와 무관하게 분기 선택을 미리 본다.
    /// 다리·섬·표면은 포함하지 않으며, 공통 후처리로 끝나지 않는 화신·사제·보호막·운반체·피해·전용 자산·순간이동만 가린다.
    /// </summary>
    /// <param name="pool">조회할 슬롯 풀이다.</param>
    /// <param name="sid">가릴 오브젝트 번호다.</param>
    /// <returns>전용 파생 몸체가 필요하면 참이다. 거짓이면 공통 후처리로 끝나거나 지원표에서 거부된다.</returns>
    /// <remarks>0.607에서 R4-2 요새 일반 Pop 결선용으로 추가했다. 분배 본문의 분기 순서와 같은 판정이다.</remarks>
    public static bool RequiresDedicatedPostPop(RawSidPool pool, int sid)
    {
        ArgumentNullException.ThrowIfNull(pool);
        uint vtable = Read(pool.Slot(sid), 0, 4);
        bool patch = pool.Edition == OriginalEdition.Patch1078;
        // 화신·사제·보호막은 전용 몸체가 맡는다.
        if (vtable == (patch ? 0x0050ee08u : 0x005002a8u)) return true;
        if (vtable == 0x0050f210u || vtable == 0x005003e0u) return true;
        if (patch ? vtable == ForcefieldLifecycle.PatchVtable
            : (pool.Slot(sid)[RawSidPool.TypeOffset] == ForcefieldLifecycle.Type && vtable == ForcefieldLifecycle.CdVtable)) return true;
        // 운반체·피해 몸체는 전용 Carrier 후처리가 맡는다.
        uint[] carriers = patch ? PatchCarrierTables : CdCarrierTables;
        uint[] damageables = patch ? PatchDamageableTables : CdDamageableTables;
        if (carriers.Contains(vtable) || damageables.Contains(vtable)) return true;
        // 전용 자산·순간이동은 전용 몸체가 맡는다.
        if (RawAssetPostPop.HasDedicatedVtable(pool.Edition, vtable)) return true;
        // 크랩·예약 운반체의 0042abb0 후처리도 실제 파생 몸체 없이 공통 성공으로 처리하지 않는다.
        if (patch && vtable is 0x00503f20u or 0x00503ff0u) return true;
        // 다이스·제단도 실제 파생 몸체 없이 공통 성공으로 처리하지 않는다.
        if (patch ? vtable is 0x00507950u or 0x005076b8u : vtable is 0x00504090u or 0x00504200u) return true;
        if (patch && vtable == 0x005070c0u) return true;
        return false;
    }

    /// <summary>실제 섬 접두를 연결하고 null이면 현재 연결만 반납한다.</summary>
    public void SetIslandPrefix(Action<int, uint>? prefix) => _islandPrefix = prefix;
    /// <summary>실제 표면 접두를 연결하고 null이면 현재 연결만 반납한다.</summary>
    public void SetSurfacePrefix(Action<int, uint>? prefix) => _surfacePrefix = prefix;
    /// <summary>실제12 생성 접두를 연결하고 null이면 현재 연결만 반납한다.</summary>
    public void SetTeleportPrefix(Action<int, uint>? prefix) => _teleportPrefix = prefix;
    /// <summary>PATCH는 TYPE/연결 유무와 무관하게 실제 다리 가상표를 선택한다.</summary>
    public bool HandlesBridge(int sid) => (_pool.Edition == OriginalEdition.Patch1078 || _bridgeConnector is not null)
        && Read(_pool.Slot(sid), 0, 4) == (_pool.Edition == OriginalEdition.Patch1078 ? 0x5034c8u : 0x501ab0u);
    /// <summary>PATCH는 현재 TYPE/접두 유무로 실제 섬 가상표를 가리지 않는다.</summary>
    public bool HandlesIsland(int sid) => (_pool.Edition == OriginalEdition.Patch1078 || _islandPrefix is not null)
        && Read(_pool.Slot(sid), 0, 4) == (_pool.Edition == OriginalEdition.Patch1078 ? 0x506d98u : 0x506960u);
    /// <summary>PATCH는 현재 TYPE/접두 유무로 실제 표면 가상표를 가리지 않는다.</summary>
    public bool HandlesSurface(int sid) => (_pool.Edition == OriginalEdition.Patch1078 || _surfacePrefix is not null)
        && Read(_pool.Slot(sid), 0, 4) == (_pool.Edition == OriginalEdition.Patch1078 ? 0x506f08u : 0x506ad0u);
    /// <summary>같은 풀의 크랩·예약 운반체 후처리를 등록하며 null이면 현재 대여를 반납한다.</summary>
    /// <param name="body">등록할 크랩 후처리다. null이면 해제한다.</param>
    /// <exception cref="ArgumentException">크랩 Pop/후처리 풀 불일치다.</exception>
    /// <remarks>2026-12-18 2.260에서 2.257의 크랩 후처리를 제품 가상 분배에 연결하며 추가했다. 근거: cpppj o/SquidPostPop.cpp 163행의 SetCarrierStealPostPop이다.</remarks>
    public void SetCarrierStealPostPop(RawCarrierStealPostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool)) throw new ArgumentException("크랩 PostPop/공통 풀 불일치", nameof(body));
        _carrierStealPostPop = body;
    }
    /// <summary>연결된 몸체가 현재 크랩 또는 예약 운반체 가상표를 처리하는지 확인한다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호다.</param>
    /// <returns>크랩 전용 후처리 대상이면 참이다.</returns>
    /// <remarks>2026-12-18 2.260에서 2.257의 크랩 후처리를 제품 가상 분배에 연결하며 추가했다. 근거: cpppj o/SquidPostPop.cpp 165행의 HandlesCarrierSteal이다.</remarks>
    public bool HandlesCarrierSteal(int sid) => _carrierStealPostPop is not null && _carrierStealPostPop.Handles(sid);
    /// <summary>서로 다른 Pool의 Carrier/Damageable 장부 조합을 거부한다.</summary>
    public void SetCarrierPostPop(RawCarrierPostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool)) throw new ArgumentException("Carrier Pop/후처리 풀 불일치", nameof(body));
        _carrierPostPop = body;
    }
    /// <summary>등록한 실제 직접 Carrier 가상표만 처리한다.</summary>
    public bool HandlesCarrier(int sid) => _carrierPostPop is not null
        && (_pool.Edition == OriginalEdition.Patch1078 ? PatchCarrierTables : CdCarrierTables).Contains(Read(_pool.Slot(sid), 0, 4));
    /// <summary>등록한 실제 직접 Damageable 가상표만 처리한다.</summary>
    public bool HandlesDamageable(int sid) => _carrierPostPop is not null
        && (_pool.Edition == OriginalEdition.Patch1078 ? PatchDamageableTables : CdDamageableTables).Contains(Read(_pool.Slot(sid), 0, 4));
    /// <summary>같은 실제 Pool의 전용 자산 전체 몸체만 등록한다.</summary>
    public void SetAssetPostPop(RawAssetPostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool)) throw new ArgumentException("자산 Pop/후처리 풀 불일치", nameof(body));
        _assetPostPop = body;
    }
    /// <summary>자산 몸체가 지원하는 실제 가상표만 조회한다.</summary>
    public bool HandlesAsset(int sid) => _assetPostPop is not null && _assetPostPop.Handles(sid);
    /// <summary>같은 실제 풀의 공장 후처리 몸체를 등록한다. null이면 등록을 해제한다.</summary>
    /// <param name="body">등록할 공장 몸체다. null이면 해제한다.</param>
    /// <exception cref="ArgumentException">공장 Pop/후처리 풀 불일치다.</exception>
    /// <remarks>2026-11-19 0.624에서 R4-2 공장 정기 트리거용으로 추가했다. 근거: cpppj o/SquidPostPop.cpp 121행의 SetFactoryPostPop이다.</remarks>
    public void SetFactoryPostPop(RawFactoryPostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool)) throw new ArgumentException("공장 Pop/후처리 풀 불일치", nameof(body));
        _factoryPostPop = body;
    }
    /// <summary>공장 몸체가 지원하는 실제 가상표만 조회한다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호다.</param>
    /// <returns>공장 부류이면 참이다.</returns>
    /// <remarks>2026-11-19 0.624에서 R4-2 공장 정기 트리거용으로 추가했다. 근거: cpppj o/SquidPostPop.cpp 126행의 HandlesFactory다.</remarks>
    public bool HandlesFactory(int sid) => _factoryPostPop is not null && _factoryPostPop.Handles(sid);
    /// <summary>같은 실제 풀의 펜스 후처리 몸체를 등록한다. null이면 등록을 해제한다.</summary>
    /// <param name="body">등록할 펜스 후처리 몸체다. null이면 해제한다.</param>
    /// <exception cref="ArgumentException">펜스 Pop/후처리 풀 불일치다.</exception>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 Pop용으로 추가했다. 근거: cpppj o/SquidPostPop.cpp의 SetFencePostPop 상당 분배다.</remarks>
    public void SetFencePostPop(RawFencePostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool)) throw new ArgumentException("펜스 Pop/후처리 풀 불일치", nameof(body));
        _fencePostPop = body;
    }

    /// <summary>펜스 몸체가 지원하는 실제 가상표만 조회한다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <returns>펜스 부류이면 참이다.</returns>
    /// <remarks>2026-11-19 0.636에서 R4-4 펜스 Pop용으로 추가했다.</remarks>
    public bool HandlesFence(int sid) => _fencePostPop is not null && _fencePostPop.Handles(sid);
    /// <summary>같은 실제 풀의 Dude 후처리 몸체를 등록한다. null이면 등록을 해제한다.</summary>
    /// <param name="body">등록할 Dude 후처리 몸체다. null이면 해제한다.</param>
    /// <exception cref="ArgumentException">Dude Pop/후처리 풀 불일치다.</exception>
    /// <remarks>1.038에서 WP-4b Dude 전용 PostPop용으로 추가했다. 근거: cpppj o/SquidPostPop.cpp 142행의 SetDudePostPop이다.</remarks>
    public void SetDudePostPop(RawDudePostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool)) throw new ArgumentException("Dude Pop/후처리 풀 불일치", nameof(body));
        _dudePostPop = body;
    }
    /// <summary>Dude 몸체가 지원하는 실제 가상표만 조회한다.</summary>
    /// <param name="sid">오브젝트 슬롯 번호.</param>
    /// <returns>Dude 부류이면 참이다.</returns>
    /// <remarks>1.038에서 WP-4b Dude 전용 PostPop용으로 추가했다. 근거: cpppj o/SquidPostPop.cpp 147행의 HandlesDude다.</remarks>
    public bool HandlesDude(int sid) => _dudePostPop is not null && _dudePostPop.Handles(sid);

    /// <summary>실제 PATCH 장기 자원 분배만 설치하며 게임 조회/후처리는 실행하지 않는다.</summary>
    public void BindDefaultResourcePostPop(Action<int, uint> body)
    {
        RequirePatch(); ArgumentNullException.ThrowIfNull(body); _defaultResourcePostPop = body;
    }
    /// <summary>장기 자원 분배가 설치됐고 실제 지원표의 자원 가상표일 때만 최초 적재를 허용한다.</summary>
    public bool HandlesDefaultResource(int sid) => _defaultResourcePostPop is not null
        && PatchResourceTables.Contains(Read(_pool.Slot(sid), 0, 4));
    /// <summary>같은 실제 풀의 주문 접두를 명시 등록하거나 null로 반납한다.</summary>
    public void SetBombPostPop(RawBombPostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool)) throw new ArgumentException("주문 효과 Pop/공통 풀 불일치", nameof(body)); _bombPostPop = body;
    }
    /// <summary>등록한 접두가 현재 실제 가상 표를 처리하는지 확인한다.</summary>
    public bool HandlesBomb(int sid) => _bombPostPop is not null && _bombPostPop.Handles(sid);
    /// <summary>저장소 분배가 처리하지 못하는 전용 몸체를 맡을 현재 세션의 분배다.</summary>
    private RawPostPop? _sessionPostPop;
    /// <summary>현재 세션의 분배를 저장소 분배의 대체 처리기로 등록하며 null이면 반납한다.</summary>
    /// <param name="session">같은 풀과 같은 장부를 쓰는 세션 분배다.</param>
    /// <exception cref="ArgumentException">풀이 다르거나 자기 자신을 넘겼을 때다.</exception>
    /// <remarks>
    /// 사용법은 세션이 월드 분배를 만든 직후 등록하고 월드를 반납할 때 null로 뗀다. cpppj는 두 분배가 같은 객체라 할 일이 없다.
    /// 2026-12-25 2.470에서 붙잡힌 사제를 태운 운반체의 예고 그림이 저장소 Pop으로 만들어질 때 종료되던 것을 고치며 추가했다.
    /// </remarks>
    public void SetSessionPostPop(RawPostPop? session)
    {
        if (session is not null && (ReferenceEquals(session, this) || !ReferenceEquals(session._pool, _pool)))
            throw new ArgumentException("세션 분배/저장소 분배 풀 불일치", nameof(session));
        _sessionPostPop = session;
    }
    /// <summary>짧은 Session/World 대여만 반납하고 장기 기본 장치·TYPE·목록·공통 깊이는 유지한다.</summary>
    public void ReleaseRuntimeBindings()
    {
        _runtimePin = null; _aiNotice = null; _selectionRecheck = null; _localOwner = null; _teleportPrefix = null;
        _priestPostPop = null; _forcefieldPostPop = null; _carrierStealPostPop = null; _carrierPostPop = null; _assetPostPop = null; _factoryPostPop = null; _fencePostPop = null; _dudePostPop = null; _playerPostPop = null; _flyerPostPop = null; _runePostPop = null; _daisPostPop = null;
        _bombPostPop = null; _buriedPostPop = null;
    }
    /// <summary>선택한 실제 가상 몸체 전체를 현재 Runtime pin 안에서 실행한다. 미구현 몸체는 도달 위치에서 실패한다.</summary>
    private void DispatchPostPop(int sid, uint flags)
    {
        object? owner = _runtimePin?.Invoke();
        try
        {
            uint table = Read(_pool.Slot(sid), 0, 4);
            // 실제 Native PATCH 저장소는 AI가 없는 Editor에서도 자원 전용 후처리를 써야 한다.
            // 2026-12-05 1.798에서 Editor Fort 월드 적재의 Balloon(TYPE111, 0x5040c0)이
            // AiNotice 부재로 전용 분기에 도달하지 못하던 것을 실제 장기 분배 설치 여부로 판정하도록 고쳤다.
            if (_defaultResourcePostPop is not null && !HandlesDerived(sid)
                && (PatchResourceTables.Contains(table) || RawAssetPostPop.HasDedicatedVtable(_pool.Edition, table)
                    || PatchCarrierTables.Contains(table) || PatchDamageableTables.Contains(table)))
            {
                Action<int, uint> selected = _defaultResourcePostPop ?? throw new InvalidOperationException("Native 전용 자산 후처리의 실제 장기 모듈 미설치");
                selected(sid, flags); return;
            }
            // 전체 파생 몸체는 내부 공통 부모가 깊이를 한 번 줄이므로 여기서 다시 호출하지 않는다.
            if (HandlesFlyer(sid)) { RawFlyerPostPop selected = _flyerPostPop!; selected.PostPop((ushort)sid, flags); return; }
            if (HandlesPlayer(sid)) { RawPlayerWorld selected = _playerPostPop!; selected.PostPop(sid, flags); return; }
            // buried의 QA/독립 두 예약 뒤 공통 장부는 실제 몸체에서 한 번 실행한다.
            if (HandlesBuried(sid)) { RawBuriedPostPop selected = _buriedPostPop!; selected.PostPop(sid, flags); return; }
            // Dude는 idle·population·I 프레임 뒤 자기 전체 몸체에서 공통 장부를 한 번 호출한다.
            // 1.038에서 WP-4b Dude 전용 PostPop용으로 추가했다. 근거: cpppj o/SquidPostPop.cpp 333~338행이다.
            if (HandlesDude(sid)) { RawDudePostPop selected = _dudePostPop!; selected.PostPop(sid, flags); return; }
            // 다이스·제단은 전체 Damageable과 공통 장부를 내부에서 한 번 실행한다.
            if (HandlesDais(sid)) { RawDaisPostPop selected = _daisPostPop!; selected.PostPop(sid, flags); return; }
            if (HandlesPriest(sid)) { RawPriestPostPopTail selected = _priestPostPop!; selected.PostPop(sid, flags); return; }
        if (HandlesRune(sid)) { RawRunePostPop selected = _runePostPop!; selected.PostPop(unchecked((ushort)sid), flags); return; }
            // 크랩·예약 운반체는 최초 정기 예약·운반체 검사 뒤 공통 Damageable 장부를 한 번 실행한다.
            // 2026-12-18 2.260에서 2.257의 후처리를 제품 가상 분배에 연결하며 추가했다. 근거: cpppj o/SquidPostPop.cpp 357~360행이다.
            if (HandlesCarrierSteal(sid)) { RawCarrierStealPostPop selected = _carrierStealPostPop!; selected.PostPop(sid, flags); return; }
            if (HandlesCarrier(sid) || HandlesDamageable(sid))
            {
                bool carrier = HandlesCarrier(sid); RawCarrierPostPop selected = _carrierPostPop!;
                if (carrier) selected.PostPop(sid, flags); else selected.DamageablePostPop(sid, flags); return;
            }
            if (HandlesAsset(sid)) { RawAssetPostPop selected = _assetPostPop!; selected.PostPop(sid, flags); return; }
            // Factory도 Damageable와 공통 장부를 내부에서 실행하므로 중복 호출하지 않는다.
            // 2026-11-19 0.624에서 R4-2 공장 정기 트리거용으로 추가했다. 근거: cpppj o/SquidPostPop.cpp 374~379행이다.
            if (HandlesFactory(sid)) { RawFactoryPostPop selected = _factoryPostPop!; selected.PostPop(sid, flags); return; }
            // 펜스도 전용 후처리에서 공통 장부를 내부에서 실행하므로 중복 호출하지 않는다.
            // 2026-11-19 0.636에서 R4-4 펜스 Pop용으로 추가했다.
            if (HandlesFence(sid)) { RawFencePostPop selected = _fencePostPop!; selected.PostPop(sid, flags); return; }
            if (HandlesBomb(sid)) { RawBombPostPop selected = _bombPostPop!; selected.Prefix(sid, flags); }
            else if (HandlesBridge(sid)) BridgePrefix(_pool, sid, flags, _bridgeConnector);
            else if (HandlesIsland(sid))
            {
                if (_pool.Edition != OriginalEdition.Patch1078 || (flags & 1) != 0)
                { Action<int, uint> selected = _islandPrefix ?? throw new InvalidOperationException("섬 선택 접두 미연결"); selected(sid, flags); }
            }
            else if (HandlesSurface(sid))
            {
                if (_pool.Edition != OriginalEdition.Patch1078 || (flags & 1) != 0)
                { Action<int, uint> selected = _surfacePrefix ?? throw new InvalidOperationException("표면 선택 접두 미연결"); selected(sid, flags); }
            }
            else if (HandlesForcefield(sid)) { RawForcefieldPostPop selected = _forcefieldPostPop!; selected.Prefix(sid, flags); }
            else if (_pool.Edition == OriginalEdition.Patch1078 && Read(_pool.Slot(sid), 0, 4) == 0x5070c0)
            {
                if ((flags & 1) != 0) { Action<int, uint> selected = _teleportPrefix ?? throw new InvalidOperationException("Teleport 선택 생성 접두 미연결"); selected(sid, flags); }
            }
            // 저장소 분배에 없는 사제·크랩 같은 전용 몸체는 같은 장부를 쓰는 현재 세션 분배가 전체를 처리한다. 2026-12-25 2.470에서 추가했다.
            else if (_sessionPostPop is { } session && session.HandlesDerived(sid)) { session.DispatchPostPop(sid, flags); return; }
            // 실제 선택된 슬롯·타입·가상표를 함께 남겨 미연결 파생의 원인을 추적한다.
            else if (!OriginalPopDisplay.Supports(_pool.Edition, Read(_pool.Slot(sid), 0, 4), flags))
                throw new InvalidOperationException($"현재 가상 후처리 몸체 미복원: SID {sid}, TYPE {_pool.Slot(sid)[10]}, 가상표 0x{Read(_pool.Slot(sid), 0, 4):x8}, 기본자원분배={_defaultResourcePostPop is not null}");
            PostPop(sid, flags);
        }
        finally { RawRuntimePin.Release(owner); }
    }
}
