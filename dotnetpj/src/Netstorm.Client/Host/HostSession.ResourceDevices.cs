// Native 장기 자원 장치와 같은 실제 세션 본체를 연결한다.
// cpppj/src/client/ClientMain.cpp 468~477행의 BindResourceDevices 일곱 항목과
// cpppj/src/client/RawCampaignSession.cpp 4690~4712행의 여섯 본문을 이식한다.
// 0.901에서 RU-1 실제 owner 조립용으로 추가됐다.
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>자원 후처리가 선택 위치에서 호출하는 실제 세션 본체다.</summary>
public sealed partial class HostSession
{
    /// <summary>원문 cc가 실제 선택된 위치만 현재 전체 owner를 요구한다. 0.901에서 추가됐다.</summary>
    /// <param name="sid">확인할 객체 번호다.</param>
    public void CheckCarrierPostPop(int sid)
    {
        // 기존 직접 Carrier 후처리와 같은 가상 확인 종단이다.
        // 근거: cpppj RawCampaignSession.cpp 4694행.
        PriestWorld.CheckCarrier(sid);
    }

    /// <summary>실제 피해 사건의 현재 큰 세계 종단이다. 0.901에서 추가됐다.</summary>
    /// <param name="sid">피해 객체 번호다.</param>
    /// <param name="event">예약 사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">실수 인자다.</param>
    public float HandleDamageableResourceRegular(int sid, uint @event, uint count, float payload)
    {
        // 사건 판정 뒤 이미 고른 지면/HP 종단을 같은 세션 자산 정기 본체로 실행한다.
        // 근거: cpppj RawCampaignSession.cpp 4708행의 Regular().DamageRegular(sid, count, true). 2026-12-19 2.294에서 이었다.
        return (_daisAssetRegular ?? throw new InvalidOperationException("피해 자원 정기의 자산 정기 본체 미연결")).DamageRegular(sid, count, native: true);
    }

    /// <summary>현재 Form 관문을 통과한 건설 재시도만 같은 부모에 전달한다. 0.901에서 추가됐다.</summary>
    /// <param name="sid">건설을 시작할 부모 번호다.</param>
    public void StartResourceConstruction(int sid)
    {
        // 실제 현재 Form 조회 뒤 선택한 건설 Start(parent, 0)만 같은 현재 상태로 실행한다.
        // 근거: cpppj RawCampaignSession.cpp 4691행. 2026-12-19 2.294에서 자산 정기의 건설 시작과 같은 본체에 이었다.
        WorldConstructionProgress.Start(sid, 0.0f);
    }

    /// <summary>선택된 실제 가상 삭제의 수락/거부를 그대로 반환한다. 0.901에서 추가됐다.</summary>
    /// <param name="sid">삭제할 객체 번호다.</param>
    /// <param name="flags">삭제 플래그다.</param>
    public bool DestroyResourceObject(int sid, uint flags)
    {
        // 근거: cpppj RawCampaignSession.cpp 4692행의 impl_->world.Destroy.
        // 실제 가상10의 bool과 부분 효과를 같은 호출자에게 돌려준다.
        return DestroyForState(sid, flags);
    }

    /// <summary>기존 최초 Pop/삭제와 동일한 실제 AI 목록 본문이다. 0.901에서 추가됐다.</summary>
    /// <param name="token">현재 Player가 가리키는 본체다.</param>
    /// <param name="sid">간헐천 SID다.</param>
    /// <param name="operation">원본 state다.</param>
    public void NotifyGeyserAi(uint token, uint sid, uint operation)
    {
        // 근거: cpppj RawCampaignSession.cpp 4693행의 impl_->aiWorld->Geyser.
        AiWorld.Geyser(token, sid, operation);
    }

    /// <summary>같은 현재 풀과 Native 표면을 사용하는 장기 Carrier 정기 본체다.</summary>
    private RawCarrierRegular? _carrierResourceRegular;

    /// <summary>Client가 pin한 현재 Runtime에서 Carrier 정기를 실제 내용물 조회와 기본 피해 처리에 전달한다.</summary>
    /// <param name="sid">부모 번호다.</param>
    /// <param name="event">사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">실수 인자다.</param>
    public float HandleCarrierResourceRegular(int sid, uint @event, uint count, float payload)
    {
        // 아직 월드를 만들기 전과 이미 반납한 월드의 수명 오류를 구별한다.
        if (_playerProcessRuntime is null && !_playerRecordsReleased && !ProcessBindingsReturned())
            throw new InvalidOperationException("운반체 정기의 실제 World 미준비");
        RequireWorldEffectLifetime();
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("운반체 정기의 실제 표면 없음");
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(storage.Pool, Pool)) throw new InvalidOperationException("운반체 정기의 같은 Native 풀 필요");
        _carrierResourceRegular ??= new RawCarrierRegular(Pool, storage.Types, () => Gameplay.Authority.Boss, new CarrierRegularHooks
        {
            Find = (parent, mask, kind, index) => storage.CarrierPre().FindContained(parent, mask, kind, index),
            // 낙하 정기(0x5105)는 같은 월드의 낙하 본체가 처리한다. 2026-12-19 2.304에서 이었다.
            Falling = (parent, count) => WorldCarrierFall.Fall(parent, count),
            DefaultFrame = type => storage.Types[checked((int)type)].DefaultFrame,
            CastTime = type => storage.BombCastTimes()[checked((int)type)],
            Create = (type, flags) => storage.FactoryExecutor().Create(type, (Netstorm.Core.Simulation.SidAllocation)flags),
            SetWord = storage.SetAssetKind, SetOwner = SetContentPreviewOwner, Pop = storage.PopAsset,
            AllocateTimer = AllocateContentPreview, ConstructTimer = ConstructContentPreview,
            Refresh = parent => storage.DisplayExecutor().Update(Pool.Slot(parent)),
            // 0x492는 현재 위험 다리 칸이면 이동 경로가 없을 때만 실제 회피를 예약한다.
            // 2026-12-18 2.260에서 2.259의 위험 다리 판정을 실제 크랩 정기에 잇는다. 근거: cpppj RawSurfaceCarrier.cpp 55~58행이다.
            NeedsEscape = (x, y) => RawCarrierNeedsEscape.Check(Pool, storage.Types, WorldFrames, storage.Hash.BorrowEntries(0), x, y) != 0,
            MovementType = type => PriestWorld.MovementProcessType(type),
            HasPath = (sid, type) => new RawContainedLookup(Pool, DestroyWorldObject).Find(sid, type) != 0,
            Escape = (sid, delay, ev) => { _ = EscapeWorldCarrier(sid, delay, ev); },
            Damageable = storage.ResourceDamageableRegular
        });
        return _carrierResourceRegular.Handle(sid, @event, count, payload);
    }

    /// <summary>아직 부착되지 않은 같은 내용물 표시 타이머 할당이다.</summary>
    private ContentPreviewProcess? _pendingContentPreview;
    /// <summary>현재 세션의 실제 시계·풀·삭제와 같은 내용물 표시 본체다.</summary>
    private RawContentPreviewProcess? _contentPreviewBody;

    /// <summary>사제·신전의 실제 전용 소유자와 그 밖의 장기 자산 소유자를 원본 가상 표로 구별한다.</summary>
    private void SetContentPreviewOwner(int sid, uint owner)
    {
        uint table = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid));
        if (table == 0x50f210 || RawVortexOwner.HandlesRawVortexOwner(Pool, sid)) SetFortObjectOwner(sid, owner);
        else (_surfaceStorage ?? throw new InvalidOperationException("내용물 표시의 실제 표면 없음")).SetAssetOwner(sid, owner);
    }

    /// <summary>같은 Session의 ProcessForm 부착과 실제 가상 삭제를 지연 연결한다.</summary>
    private RawContentPreviewProcess CurrentContentPreview()
    {
        RequireWorldEffectLifetime();
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("내용물 미리보기의 실제 표면 없음");
        return _contentPreviewBody ??= new RawContentPreviewProcess(Pool, () => ProcessTime.Value, () => GameAux.SoundProcessTypeBox.Value,
            new ContentPreviewHooks
            {
                Attach = (fields, parent, type, flags) =>
                {
                    ContentPreviewProcess pending = _pendingContentPreview ?? throw new InvalidOperationException("내용물 미리보기의 실제 예약 객체 없음");
                    if (!ReferenceEquals(fields, pending.Fields)) throw new InvalidOperationException("내용물 미리보기의 같은 필드 필요");
                    _pendingContentPreview = null;
                    _ = PlayerProcesses.Attach(pending, type, parent, flags);
                },
                Destroy = (parent, flags) => { _ = storage.DestroyAsset(parent, flags); },
                Assertion = () => storage.AssertDisplay("parent->getHead() != 0", @"\Ns\O\Baseprocess.cpp", 0xa4)
            });
    }

    /// <summary>원본 할당 시점에 실제 미부착 타이머를 확보한다.</summary>
    private bool AllocateContentPreview()
    {
        if (_pendingContentPreview is not null) throw new InvalidOperationException("내용물 미리보기의 중복 예약");
        try { _pendingContentPreview = new ContentPreviewProcess(CurrentContentPreview()); return true; }
        catch (OutOfMemoryException) { return false; }
    }

    /// <summary>확보한 같은 객체에 현재 기한을 쓰고 실제 부모에 부착한다.</summary>
    private void ConstructContentPreview(int parent, float duration)
    {
        ContentPreviewProcess pending = _pendingContentPreview ?? throw new InvalidOperationException("내용물 미리보기 생성 전 예약 없음");
        CurrentContentPreview().Construct(pending.Fields, parent, duration);
    }

}
