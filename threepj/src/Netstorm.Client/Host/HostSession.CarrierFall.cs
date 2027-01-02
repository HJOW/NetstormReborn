// cpppj/src/client/RawCampaignSession.cpp의 운반체 낙하 조립(2535~2564행)이다.
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>지면을 잃은 운반체의 낙하를 같은 월드의 풀·Player·프로세스에 잇는다.</summary>
/// <remarks>2026-12-19 2.304에서 추가했다.</remarks>
public sealed partial class HostSession
{
    /// <summary>첫 호출에 조립하는 같은 월드의 낙하 본체다.</summary>
    private RawCarrierFall? _worldCarrierFall;

    /// <summary>같은 월드의 운반체 낙하 본체를 조립해 빌려준다.</summary>
    public RawCarrierFall WorldCarrierFall
    {
        get
        {
            RequireWorldEffectLifetime();
            if (_worldCarrierFall is not null) return _worldCarrierFall;
            RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("운반체 낙하의 실제 표면 없음");
            var finderState = new ContainedFinderState();
            return _worldCarrierFall = new RawCarrierFall(Pool, () => PlayerRecords, () => Gameplay.Authority.Boss, () => GameAux.PriestTypeBox.Value, new CarrierFallHooks
            {
                HasRegular = (sid, ev) => PlayerProcesses.FindEvent(sid, ev) is not null,
                FindTask = sid => PlayerProcesses.FindEventMasked(sid, 0xfff0u, 0x5100u),
                ConstructTask = (sid, task, shared) => PlayerProcesses.AttachRegular(new RegularProcess(task, 5.0f), sid, shared),
                Now = () => ProcessTime.Value,
                MovementType = type => PriestWorld.MovementProcessType(type),
                RemoveMovement = (sid, type) => _ = new RawContainedLookup(Pool, (form, flags) => DestroyWorldObject(form, flags)).Find(sid, type, 0, true),
                ClearSelection = () => _ = SelectViaActiveSelection(0, 0, 1),
                FindKind = (parent, kind) =>
                {
                    // mask 없이 내용물 TYPE이 같은 첫 Form을 고른다.
                    var finder = new RawContainedFinder(Pool, finderState);
                    // 부모가 담은 객체 중 TYPE이 kind인 첫 Form을 찾아 돌려준다.
                    for (int form = finder.Begin(parent); form != 0; form = finder.Next())
                        if (System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(form)[18..]) == kind) return form;
                    return 0;
                },
                Find = (parent, mask, kind, index) => PriestWorld.Carrier.FindContained(parent, mask, kind, index),
                Create = (type, flags) => storage.FactoryExecutor().Create(type, (SidAllocation)flags),
                SetWord = storage.SetAssetKind,
                SetOwner = SetContentPreviewOwner,
                Destroy = (sid, flags) => DestroyWorldObject(sid, flags),
                Unpop = (sid, flags) => UnpopWorldObject(sid, flags),
                Pop = storage.PopAsset,
                FallWalker = sid => _ = PriestWorld.FallWalker(sid),
            });
        }
    }

    /// <summary>사제가 아닌 walker의 낙하 검사다. 운반체면 낙하를 시작한다.</summary>
    /// <param name="sid">검사 대상이다.</param>
    private bool FallOtherWalker(int sid)
    {
        // cpppj RawCampaignSession.cpp 1235행처럼 운반체와 벌룬·클라우드 플로터(같은 실제+44 427750)를 같은 운반체 낙하 시작으로 보낸다.
        // 그 밖의 walker는 cpppj도 "다른 실제 Walker 낙하 미연결"로 거부한다. (벌룬 갈래는 2026-12-24 DN 2.415, R6-03)
        uint table = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid));
        if (!RawCarrierRegular.HandlesVtable(table) && !RawBalloonBody.HandlesVtable(table))
            throw new InvalidOperationException("운반체가 아닌 walker 낙하 미복원");
        return WorldCarrierFall.Begin(sid);
    }
}
