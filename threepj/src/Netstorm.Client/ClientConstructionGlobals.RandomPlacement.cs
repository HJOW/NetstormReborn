using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 지역 난수 부모와 단일 Factory/HP/가상 Pop을 같은 장기 Client 물리에 연결한다.
namespace Netstorm.Client;

/// <summary>너겟 보충도 World/Player를 만들지 않고 실제 장기 배치 본체를 사용한다.</summary>
public sealed partial class ClientConstructionGlobals
{
    /// <summary>기존 지형/후처리와 같은 현재 모드·지역·거주 구역 상태다.</summary>
    private readonly FortFinishOwnerState _finishOwnerState;
    /// <summary>현재 단일 배치와 지형 역할/편집 소유자 덮어쓰기를 보존한다.</summary>
    private readonly FortRandomPlacementState _randomPlacementState = new();
    /// <summary>현재 역할 getter를 처음 한 번만 결합하는 표식이다.</summary>
    private bool _randomPlacementBound;
    /// <summary>같은 Client/섬 후처리의 상태를 초기화 없이 빌린다.</summary>
    public FortFinishOwnerState FinishOwnerState => _finishOwnerState;
    /// <summary>현재 실제 두 TYPE만 연결하고 원래 편집 소유자/상태를 유지한다.</summary>
    public FortRandomPlacementState RandomPlacementState()
    {
        if (_boundsGameplay is null) throw new InvalidOperationException("단일 난수 배치의 실제 Client backing 미결합");
        if (!_randomPlacementBound)
        {
            _randomPlacementState.SharedIslandType = () => _storage.GameAux().TerrainType; _randomPlacementState.SharedEdgeFarmType = () => _storage.GameAux().EdgeFarmType; _randomPlacementBound = true;
        }
        return _randomPlacementState;
    }
    /// <summary>기존 spot/finder/MayPlace·지역/프레임·Factory/HP/owner/Pop 순서를 실제 장기 장치로 실행한다.</summary>
    public uint PlaceRandomSingle(GameRandom localRandom, FortRandomPlaceRequest request)
    {
        var hooks = new FortRandomPlacementHooks
        {
            MayPlace = MayPlace, ChunkRegion = (x, y) => unchecked((sbyte)_storage.Chunks.At(x, y).Island),
            RegionOwner = region => RawIslandRecordQueries.Owner(_storage.Islands.Records, region, () => _storage.AssertDisplay("exists( islandId )", @"\Ns\O\Islandlist.cpp", 0x2fb)),
            Create = (type, flags) => _storage.FactoryExecutor().Create(type, (SidAllocation)flags),
            Construct = (sid, type) => { _ = _storage.FactoryExecutor().Construct(type, sid); },
            HasHitPoints = sid => _storage.Reward().HasHitPoints(sid), TypeHitPoints = type => _storage.Reward().TypeHitPoints(type),
            SetOwner = _storage.SetAssetOwner, Unpop = _storage.UnpopAsset, Repop = _storage.RepopAsset,
            Pop = (sid, x, y, flags) => _storage.PopAsset(sid, x, y, flags),
        };
        var single = new RawFortRandomPlacement(_storage.Pool, _storage.Hash, _storage.Spots, _storage.Types, _storage.Frames, _random, RandomPlacementState(), hooks);
        return single.Place(localRandom, request);
    }
    /// <summary>현재 wall/지역0 seed·현재 오벨리스크 TYPE와1000회 실제 AddRandom 배치를 조립한다.</summary>
    public void PlaceBattleNuggets(FortRandomRectangle rectangle, uint quantity)
    {
        ClientGameplayGlobals gameplay = _boundsGameplay ?? throw new InvalidOperationException("너겟 배치의 실제 Client backing 미결합");
        var placement = new RawFortFinishOwner(_storage.Pool, _storage.Types, _storage.SidLists.Residences, _finishOwnerState, new()
        {
            RegionBounds = region => RawIslandRecordQueries.Bounds(_storage.Islands.Records, region, () => _storage.AssertDisplay("exists( islandId )", @"\Ns\O\Islandlist.cpp", 0x2ba)),
            WallSeconds = _wallSeconds, InvalidType = () => _storage.TraceGraph(0x1d, "[29] AddRandom: Invalid Type\n"), Place = PlaceRandomSingle,
        });
        RawBattleNuggetPlacement.Run(rectangle, quantity, new()
        {
            Single = () => gameplay.World.MissionPost, Boss = () => gameplay.Authority.Boss, BuriedType = () => GemState.BuriedType,
        }, new()
        {
            SingleAssertion = () => _storage.AssertDisplay("!inSingle", @"\Ns\O\Addrandom.cpp", 0xb4), WallSeconds = _wallSeconds,
            RegionZero = () => PlayerBounds().RegionRecord(0),
            Place = (random, bounds, region, count, type, force) => { _ = placement.PlaceRandom(random, bounds, region, count, type, force); },
        });
    }
    /// <summary>현재 권한/미션·Fort/Editor 관문 뒤에만 실제 Bounds와 지역 배치를 요구한다.</summary>
    public void ReplenishNuggets()
    {
        ClientGameplayGlobals gameplay = _boundsGameplay ?? throw new InvalidOperationException("너겟 보충의 실제 Client backing 미결합");
        var body = new RawNuggetReplenish(PlayerBounds, new()
        {
            Boss = () => gameplay.Authority.Boss, Single = () => gameplay.World.MissionPost, Fort = () => _storage.OwnerMode.Fort,
            Editor = () => gameplay.World.Editor, ArchipelagoSpan = () => _storage.GameAux().WorldGeyserMargin,
        }, new() { Assertion = line => _storage.AssertDisplay("boss", @"\Ns\O\Nugget.cpp", line), Place = PlaceBattleNuggets });
        body.Run();
    }
}
