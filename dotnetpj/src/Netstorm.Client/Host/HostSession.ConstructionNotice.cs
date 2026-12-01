using Netstorm.Core.Original;

// 건설 확정 통지가 같은 실제 World의 현재 물리와 사제 이동을 사용하도록 결합한다.
namespace Netstorm.Client.Host;

/// <summary>같은 세션의 건설 통지 본체와 단기 World 대여다.</summary>
public sealed partial class HostSession
{
    /// <summary>세션 반납 전의 실제 건설 통지 본체다.</summary>
    private RawConstructionNotice? _worldConstructionNotice;
    /// <summary>준비된 실제 건설 통지 본체를 빌린다.</summary>
    public RawConstructionNotice WorldConstructionNotice { get { RequireConstructionNoticeWorld(); return _worldConstructionNotice!; } }

    /// <summary>현재 배치·사제·경로·화면을 결합하며 준비 자체는 게임 효과를 내지 않는다.</summary>
    public void BuildConstructionNoticeWorldDevices(ClientConstructionGlobals owner, Action refresh)
    {
        ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(refresh); RequireConstructionPlaceWorld();
        if (_worldConstructionNotice is not null) throw new InvalidOperationException("실제 건설 통지 중복 설치");
        if (!ReferenceEquals(owner, _worldConstructionFailureOwner)) throw new ArgumentException("건설 통지의 같은 Client owner 필요", nameof(owner));
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("건설 통지의 실제 저장소 미연결");
        _ = PriestWorld; _ = WorldGunTarget;
        var lookup = new RawPriestLookup(Pool, PriestState.Priests);
        var contained = new RawContainedLookup(Pool, (sid, flags) => { RequireConstructionNoticeWorld(); _ = storage.DestroyAsset(sid, flags); });
        var state = new ConstructionNoticeState
        {
            SharedAuthority = () => { RequireConstructionNoticeWorld(); return Gameplay.Authority.Boss; },
            SharedLocalPlayer = () => { RequireConstructionNoticeWorld(); return MissionPlayer.BattleOwner; },
            SharedMoveLocalBuilder = () => { RequireConstructionNoticeWorld(); return owner.MoveLocalBuilder; },
            SharedHistory = Gameplay.Camera.ConstructionHistory, SharedDaisType = GameAux.DaisTypeBox, SharedPriestType = GameAux.PriestTypeBox,
        };
        var effects = new ConstructionNoticeHooks
        {
            MoveBuilder = (player, sid, low, high) => { RequireConstructionNoticeWorld(); _ = WorldConstructionBuilder.Move(player, sid, low, high); },
            FindPriest = player => { RequireConstructionNoticeWorld(); return unchecked((int)lookup.Find(player)); },
            ContainedType = type => { RequireConstructionNoticeWorld(); return PriestWorld.MovementProcessType(type); },
            RemoveContained = (sid, type) => { RequireConstructionNoticeWorld(); _ = contained.Find(sid, type, 0, true); },
            Approach = (sid, x, y, flags) =>
            {
                RequireConstructionNoticeWorld(); GunTargetRect rect = WorldGunTarget.Footprint(sid, false);
                var approach = new RawBoardApproach((px, py) => { RequireConstructionNoticeWorld(); return owner.GraphAt(px, py); },
                    () => storage.AssertDisplay("0", @"\Ns\O\Boardcoord.cpp", 0x235));
                return approach.Find([rect.Left, rect.Top, rect.Right, rect.Bottom], x, y, flags, new(() => AiChecking.Read()));
            },
            TryMove = (sid, x, y, target) => { RequireConstructionNoticeWorld(); return StartPriestPath(new(sid, new(x, y), 0, unchecked((uint)target), 0, 0, 0)) is not null; },
            Destroy = (sid, flags) => { RequireConstructionNoticeWorld(); _ = storage.DestroyAsset(sid, flags); },
            Start = (sid, bits) => { RequireConstructionNoticeWorld(); WorldConstructionProgress.Start(sid, BitConverter.UInt32BitsToSingle(bits)); },
            Refresh = () => { RequireConstructionNoticeWorld(); refresh(); },
        };
        _worldConstructionNotice = new(Pool, storage.Types, state, RawConstructionNotice.MakeHooks(Pool, WorldConstructionClear, WorldConstructionPlace, effects, PriestWorld.PriestState));
    }
    /// <summary>준비 전과 세션 반납 후 실제 통지 효과를 거부한다.</summary>
    private void RequireConstructionNoticeWorld()
    {
        RequireConstructionPlaceWorld(); if (_worldConstructionNotice is null) throw new InvalidOperationException("실제 건설 통지 미설치");
    }
    /// <summary>장기 Client 물리를 보존하고 이번 통지 대여만 끊는다.</summary>
    private void ReleaseConstructionNoticeWorld() => _worldConstructionNotice = null;
}
