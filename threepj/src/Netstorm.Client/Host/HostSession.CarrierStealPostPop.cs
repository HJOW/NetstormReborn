using Netstorm.Core.Original;

// 크랩 최초 후처리와 0x492 정기 예약을 같은 실제 세션 분배·프로세스에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>크랩·예약 운반체 가상표의 최초 예약과 공통 장부를 세션에 결선한다.</summary>
/// <remarks>2026-12-18 2.260에서 2.257의 크랩 후처리를 제품 분배와 0x492 예약 장치에 연결하며 추가했다. 근거: cpppj client/RawCampaignSession.cpp 2428~2447행의 ConnectCarrierSteal이다.</remarks>
public sealed partial class HostSession
{
    /// <summary>같은 풀의 크랩 후처리 본체다. 연결 전에는 null이다.</summary>
    private RawCarrierStealPostPop? _worldCarrierStealPostPop;

    /// <summary>같은 풀의 크랩 정지·포획·수신 전체 본체다. 연결 전에는 null이다.</summary>
    private RawCarrierSteal? _worldCarrierSteal;

    /// <summary>전체 크랩 본체가 호출 사이에 다시 읽는 현재 전역 상태다.</summary>
    private CarrierStealState? _worldCarrierStealState;

    /// <summary>원문 new28에 해당하는 아직 부착되지 않은 크랩 정기 객체다.</summary>
    private RegularProcess? _reservedCarrierStealRegular;

    /// <summary>같은 세션의 실제 크랩 정지·포획·수신 본체를 빌린다.</summary>
    /// <remarks>2026-12-18 2.261에서 Halt·Try·Receive 제품 결선용으로 추가했다. 설치 전/반납 뒤에는 명시 실패한다.</remarks>
    public RawCarrierSteal WorldCarrierSteal
    {
        get
        {
            RequireWorldEffectLifetime();
            return _worldCarrierSteal ?? throw new InvalidOperationException("실제 크랩 정지·포획 미설치");
        }
    }

    /// <summary>크랩 후처리 본체를 만들어 실제 지형·월드 공통 분배에 등록한다.</summary>
    /// <exception cref="InvalidOperationException">크랩 후처리의 지형 분배·피해 후처리가 미연결이거나 중복 연결이다.</exception>
    /// <remarks>2026-12-18 2.260에서 2.257의 크랩 후처리를 제품 분배와 실제 0x492 정기 예약에 결선하며 추가했다. 근거: cpppj client/RawCampaignSession.cpp의 ConnectCarrierSteal과 o/SquidPostPop.cpp의 SetCarrierStealPostPop이다.
    /// 2026-12-18 2.261에서 같은 ConnectCarrierSteal 조립의 Halt·Try·Receive 본체를 함께 만들고 정지·포획·수신 훅을 실제 세션 장치에 연결했다.
    /// 10.72는 다른 포획 본문을 추정하지 않으므로 이 본체를 등록하지 않는다.</remarks>
    public void ConnectCarrierStealPostPopWorld()
    {
        // 10.78 전용 독립 몸체다. CD 세션은 종전 분배 경계를 유지한다.
        if (Pool.Edition != OriginalEdition.Patch1078) return;
        if (_worldCarrierStealPostPop is not null || _worldCarrierSteal is not null) throw new InvalidOperationException("크랩 후처리 장치 중복 연결");
        RawPostPop terrain = _terrainPostPop ?? throw new InvalidOperationException("크랩 지형 후처리 미연결");
        RawCarrierPostPop carrier = _vortexAssetCarrier ?? throw new InvalidOperationException("크랩 피해 후처리 미연결");
        var body = new RawCarrierStealPostPop(Pool, () => Gameplay.Authority.Boss, new CarrierStealPostPopHooks
        {
            ReserveRegular = ReserveCarrierStealRegular,
            AddRegular = AttachCarrierStealRegular,
            CarrierCheck = sid => PriestWorld.CheckCarrier(sid),
            Damageable = (sid, flags) => carrier.DamageablePostPop(sid, flags),
        });
        _worldCarrierStealPostPop = body;
        terrain.SetCarrierStealPostPop(body);
        _livePostPop?.SetCarrierStealPostPop(body);
        // 2.261: 전체 크랩 본체의 전역 상태와 효과를 같은 Session 장치에 결선한다.
        var state = new CarrierStealState
        {
            SharedBoss = () => Gameplay.Authority.Boss,
            SharedEditor = () => WorldGlobals.Editor,
            SharedLocalOwner = () => MissionPlayer.BattleOwner,
            SharedCarrierType = () => GameAux.RainWalkerTypeBox.Value,
            SharedPriestType = () => GameAux.PriestTypeBox.Value,
            Alliances = Alliances,
            Header = new FormPacketHeader(0x60, 1, 10),
        };
        var steal = new RawCarrierSteal(Pool,
            _terrainHash ?? throw new InvalidOperationException("크랩 실제 공간 해시 미연결"),
            _terrainPopTypes ?? throw new InvalidOperationException("크랩 실제 TYPE 표 미연결"),
            state, BuildCarrierStealHooks(carrier));
        _worldCarrierStealState = state;
        _worldCarrierSteal = steal;
    }

    /// <summary>원본 ConnectCarrierSteal의 큰 하위 효과를 같은 현재 세션 장치로 조립한다.</summary>
    /// <remarks>2026-12-18 2.261에서 2.260의 후처리 결선을 전체 RawCarrierSteal 본체로 확장하며 추가했다.
    /// 근거: cpppj client/RawCampaignSession.cpp 2428~2446행의 CarrierStealHooks 조립이다.</remarks>
    private CarrierStealHooks BuildCarrierStealHooks(RawCarrierPostPop carrier) => new()
    {
        CommonHalt = sid => { RequireWorldEffectLifetime(); return PathPriestHalt.CommonHalt(sid); },
        AllocateRegular = ReserveCarrierStealRegular,
        Regular = AttachCarrierStealRegular,
        Check = sid => { RequireWorldEffectLifetime(); PriestWorld.CheckCarrier(sid); },
        DamageablePostPop = (sid, flags) => { RequireWorldEffectLifetime(); carrier.DamageablePostPop(sid, flags); },
        Find = (parent, mask, kind, index) => { RequireWorldEffectLifetime(); return PriestWorld.Carrier.FindContained(parent, mask, kind, index); },
        Detach = (form, flags) =>
        {
            RequireWorldEffectLifetime();
            if (flags != 0) throw new InvalidOperationException("크랩 획득 내용물 분리 flags 오류");
            RawContentFormHost forms = _worldContentForms ?? throw new InvalidOperationException("크랩 포획의 실제 내용물 부모 미연결");
            forms.Unpop(form);
        },
        Attach = (form, parent, flags) =>
        {
            RequireWorldEffectLifetime();
            RawContentFormHost forms = _worldContentForms ?? throw new InvalidOperationException("크랩 포획의 실제 내용물 부모 미연결");
            forms.Attach(form, parent, flags);
        },
        Preview = parent =>
        {
            RequireWorldEffectLifetime();
            RawSquidSelection.StartContentPreview(Pool, parent, _islandLoadingDepth.Value,
                (sid, ev, payload) => { _ = PlayerProcesses.AddRegular(sid, ev, payload); },
                () => throw new InvalidOperationException("크랩 내용물 미리보기의 실제 Form 진단"));
        },
        Sound = (name, loop, volume, pan, priority, limit) =>
        {
            RequireWorldEffectLifetime();
            if (name != "crabSteal.wav" || loop != 0 || volume != 0 || pan != 0 || priority != 1 || limit != 0)
                throw new InvalidOperationException("크랩 포획 실제 음향 인자 불일치");
            (_worldCarrierStealSound ?? throw new InvalidOperationException("크랩 수신 음향 장치 미연결"))();
        },
        Broadcast = packet =>
        {
            RequireWorldEffectLifetime();
            RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("크랩 송신 실제 Native Surface 미연결");
            storage.BroadcastAssetPacket(packet.ToArray());
        },
        MovementType = type => { RequireWorldEffectLifetime(); return PriestWorld.MovementProcessType(type); },
        RemoveMovement = (sid, type) =>
        {
            RequireWorldEffectLifetime();
            var lookup = new RawContainedLookup(Pool, (target, flags) => DestroyWorldObject(target, flags));
            _ = lookup.Find(sid, type, 0, true);
        },
        GoHome = sid =>
        {
            RequireWorldEffectLifetime();
            _ = AiCarrierTarget.GoHome(new Sid(unchecked((ushort)sid)));
        },
    };

    /// <summary>같은 실제 크랩 본체의 공유 카운터 Halt를 실행한다.</summary>
    /// <param name="parent">정지할 크랩 부모 번호다.</param>
    /// <returns>원본 42ab80의 반환 값이다.</returns>
    /// <remarks>2026-12-18 2.261에서 경로 CrabHalt와 제품 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 3938행이다.</remarks>
    public uint HaltWorldCarrierSteal(int parent)
    {
        RequireWorldEffectLifetime();
        if (_keepIsland?.IsEnemy(parent) == true) return 10; // 21차 캠페인의 적 크랩은 멈춰서 빼앗지 않는다. 2026-12-29 DN 2.495
        return (_worldCarrierSteal ?? throw new InvalidOperationException("실제 크랩 정지 미설치")).Halt(parent);
    }

    /// <summary>같은 실제 크랩 본체의 내용물 포획 Try를 실행한다.</summary>
    /// <param name="parent">내용물을 찾을 크랩 부모 번호다.</param>
    /// <returns>원본 429ed0의 반환 값이다.</returns>
    /// <remarks>2026-12-18 2.261에서 사제 공통 Halt의 CarrierPickup과 제품 결선용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 3929행이다.</remarks>
    public uint TryWorldCarrierSteal(int parent)
    {
        RequireWorldEffectLifetime();
        if (_keepIsland?.IsEnemy(parent) == true) return 10; // 21차 캠페인의 적은 아무것도 줍지 않는다(10은 계속 이동). 2026-12-29 DN 2.495
        return (_worldCarrierSteal ?? throw new InvalidOperationException("실제 크랩 포획 미설치")).Try(parent);
    }

    /// <summary>원문 new28의 예약에 해당하는 RegularProcess(0,0) 할당을 시도한다.</summary>
    /// <returns>할당에 성공하면 참이다. 실패하면 거짓이다.</returns>
    /// <remarks>2026-12-18 2.260에서 크랩의 최초 0x492 예약용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 2442행의 allocateRegular다.</remarks>
    private bool ReserveCarrierStealRegular()
    {
        if (_reservedCarrierStealRegular is not null) throw new InvalidOperationException("크랩 Regular 예약 중첩");
        try { _reservedCarrierStealRegular = new(0, 0f); return true; }
        catch (OutOfMemoryException) { return false; }
    }

    /// <summary>확보한 같은 객체에 0x492·1.0을 써서 실제 부모에 부착하고 현재 시각으로 초기화한다.</summary>
    /// <param name="sid">정기를 부착할 크랩 부모 번호다.</param>
    /// <param name="ev">원문 생성자에 전달할 사건 번호다. 0x492여야 한다.</param>
    /// <param name="payload">원문 생성자에 전달할 지연이다. 1.0이어야 한다.</param>
    /// <remarks>2026-12-18 2.260에서 크랩의 최초 0x492 예약 부착용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 2443행의 regular다.</remarks>
    private void AttachCarrierStealRegular(int sid, uint ev, float payload)
    {
        RegularProcess process = _reservedCarrierStealRegular ?? throw new InvalidOperationException("크랩 Regular 실제 예약 누락");
        if (ev != 0x492 || payload != 1f) throw new InvalidOperationException("크랩 Regular 실제 인자 불일치");
        _reservedCarrierStealRegular = null;
        process.InitializeReserved(ev, payload);
        RegularProcess attached = PlayerProcesses.AttachRegular(process, sid, false)
            ?? throw new InvalidOperationException("크랩 Regular 실제 부착 실패");
        attached.ResetTask(ev, PlayerProcessClock.Now);
    }

    /// <summary>같은 Session의 후처리 등록과 미소비 예약을 반납한다.</summary>
    /// <remarks>2026-12-18 2.260에서 크랩 후처리 수명 반납용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 4064행의 SetCarrierStealPostPop(nullptr)다.</remarks>
    private void ReleaseCarrierStealPostPopWorld()
    {
        if (_worldCarrierStealPostPop is null) return;
        _terrainPostPop?.SetCarrierStealPostPop(null);
        _livePostPop?.SetCarrierStealPostPop(null);
        _reservedCarrierStealRegular?.Dispose();
        _reservedCarrierStealRegular = null;
        _worldCarrierStealPostPop = null;
        _worldCarrierSteal = null;
        _worldCarrierStealState = null;
    }
}
