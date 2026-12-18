using Netstorm.Core.Original;

// 크랩 최초 후처리와 0x492 정기 예약을 같은 실제 세션 분배·프로세스에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>크랩·예약 운반체 가상표의 최초 예약과 공통 장부를 세션에 결선한다.</summary>
/// <remarks>2026-12-18 2.260에서 2.257의 크랩 후처리를 제품 분배와 0x492 예약 장치에 연결하며 추가했다. 근거: cpppj client/RawCampaignSession.cpp 2428~2447행의 ConnectCarrierSteal이다.</remarks>
public sealed partial class HostSession
{
    /// <summary>같은 풀의 크랩 후처리 본체다. 연결 전에는 null이다.</summary>
    private RawCarrierStealPostPop? _worldCarrierStealPostPop;

    /// <summary>원문 new28에 해당하는 아직 부착되지 않은 크랩 정기 객체다.</summary>
    private RegularProcess? _reservedCarrierStealRegular;

    /// <summary>크랩 후처리 본체를 만들어 실제 지형·월드 공통 분배에 등록한다.</summary>
    /// <exception cref="InvalidOperationException">크랩 후처리의 지형 분배·피해 후처리가 미연결이거나 중복 연결이다.</exception>
    /// <remarks>2026-12-18 2.260에서 2.257의 크랩 후처리를 제품 분배와 실제 0x492 정기 예약에 결선하며 추가했다. 근거: cpppj client/RawCampaignSession.cpp의 ConnectCarrierSteal과 o/SquidPostPop.cpp의 SetCarrierStealPostPop이다.
    /// 10.72는 다른 포획 본문을 추정하지 않으므로 이 본체를 등록하지 않는다.</remarks>
    public void ConnectCarrierStealPostPopWorld()
    {
        // 10.78 전용 독립 몸체다. CD 세션은 종전 분배 경계를 유지한다.
        if (Pool.Edition != OriginalEdition.Patch1078) return;
        if (_worldCarrierStealPostPop is not null) throw new InvalidOperationException("크랩 후처리 장치 중복 연결");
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
    }
}
