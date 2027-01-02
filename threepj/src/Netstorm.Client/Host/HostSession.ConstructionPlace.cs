using Netstorm.Core.Original;

// 일반 건설 배치가 같은 Native 공장·HP·소유자·SP와 공간을 사용하도록 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Session의 실제 건설 배치 본체와 장기 Client 물리 대여다.</summary>
public sealed partial class HostSession
{
    /// <summary>준비된 실제 배치 본체이며 반납하면 참조를 제거한다.</summary>
    private RawConstructionPlace? _worldConstructionPlace;
    /// <summary>준비 전과 반납 뒤에는 배치 본체를 공개하지 않는다.</summary>
    public RawConstructionPlace WorldConstructionPlace { get { RequireConstructionPlaceWorld(); return _worldConstructionPlace!; } }
    /// <summary>반납 전 준비 여부만 읽으며 현재 게임값은 조회하지 않는다. 2026-12-02 H-1f1b23에서 추가됐다.</summary>
    public bool ConstructionPlaceWorldReady => _worldConstructionPlace is not null;

    /// <summary>같은 장기 물리와 실제 비용·화면 장치를 빌리고 객체나 게임값은 생성하지 않는다.</summary>
    public void BuildConstructionPlaceWorldDevices(ClientConstructionGlobals owner, ConstructionPlaceHooks presentation)
    {
        ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(presentation); RequireConstructionFailureWorld();
        if (_worldConstructionPlace is not null) throw new InvalidOperationException("실제 건설 배치 중복 설치");
        if (!ReferenceEquals(owner, _worldConstructionFailureOwner)) throw new ArgumentException("건설 배치의 같은 실제 Client owner 필요", nameof(owner));
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("건설 배치의 실제 Native 저장소 미연결");
        ConstructionFailureWorld world = owner.FailureWorld();
        RawSquidFactory factory = _fortFactory ?? throw new InvalidOperationException("건설 배치의 실제 공장 미연결");
        SquidOwner ownerDevice = _playerOwner ?? throw new InvalidOperationException("건설 배치의 실제 소유권 미연결");
        _ = _fortBuilding ?? throw new InvalidOperationException("건설 배치의 실제 표면 장치 미연결");
        var state = new ConstructionPlaceState
        {
            LifetimeCheck = RequireConstructionPlaceWorld,
            SharedLocalPlayer = () => { RequireConstructionPlaceWorld(); return MissionPlayer.BattleOwner; },
            SharedPlayerKnown = () => { RequireConstructionPlaceWorld(); return MissionPlayer.PlayerKnown; },
            SharedAuthority = () => { RequireConstructionPlaceWorld(); return Gameplay.Authority.Boss; },
            SharedServer = () => { RequireConstructionPlaceWorld(); return Gameplay.Authority.Server; },
            ChargeBlockedRead = () => { RequireConstructionPlaceWorld(); return WorldGlobals.MissionPost; },
            SharedNuggetType = GameAux.NuggetTypeBox, SharedNoIslandType = BridgeState.NoIslandTypeBox,
            SharedBridgeTypeRead = () => { RequireConstructionPlaceWorld(); return BridgeState.BridgeType; },
            PatternTypesRead = () => { RequireConstructionPlaceWorld(); return owner.FailureWorld().PatternTypes; },
            DecoderDiagnostics = world.Diagnostics,
        };
        ConstructionPlaceHooks hooks = RawConstructionPlace.MakeHooks(Pool, factory, ownerDevice, Reward, Sp, state, presentation) with
        {
            Take = (type, sid) => { RequireConstructionPlaceWorld(); return factory.Take(type, sid); },
            NotifySurface = sid => { RequireConstructionPlaceWorld(); FixedPacketNeed(_fortBuilding).NotifySurface(sid); },
            SetOwner = (sid, player) => { RequireConstructionPlaceWorld(); SetWorldObjectOwner(sid, player); },
            // 실제 건설도 CPP runtime.pop처럼 현재 월드의 Gun·Asset 전체 후처리를 거친다.
            Pop = (sid, x, y, flags) => { RequireConstructionPlaceWorld(); PopWorldObject(sid, x, y, flags); },
            Assertion = (expression, file, line) => { RequireConstructionPlaceWorld(); storage.AssertDisplay(expression, file, line); },
        };
        var place = new RawConstructionPlace(Pool, world.Types, world.Frames, state, Reward, hooks);
        place.BindCurrentPlayers(() => { RequireConstructionPlaceWorld(); return PlayerRecords; });
        _worldConstructionPlace = place;
    }

    /// <summary>실제 Session의 반납과 배치 준비를 둘 다 확인한다.</summary>
    private void RequireConstructionPlaceWorld()
    {
        RequireWorldEffectLifetime(); if (_worldConstructionPlace is null) throw new InvalidOperationException("실제 건설 배치 미설치");
    }

    /// <summary>장기 Client 물리를 초기화하지 않고 이번 Session 대여만 끊는다.</summary>
    private void ReleaseConstructionPlaceWorld() => _worldConstructionPlace = null;
}
