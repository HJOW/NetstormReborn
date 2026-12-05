using Netstorm.Core.Original;

// 실제 로컬 생성·현재 예산/옵션·전체 지형 배치를 같은 Host 수명에 결합한다.
namespace Netstorm.Client.Host;

/// <summary>실제 Game의 현재 설정/시각/Guide와 로그 및 선택적 스커미시 참가자 조회다.</summary>
public sealed record HostWorldGeyserServices
{
    /// <summary>현재 키/기본값을 같은 Config에서 조회한다.</summary>
    public required Func<string, int, int> ConfigInt { get; init; }
    /// <summary>각 시각 seed가 요구하는 현재 실제 벽시각이다.</summary>
    public required Func<double> WallSeconds { get; init; }
    /// <summary>현재 Guide의 demo를 조회하며 선택된 전체 배치에서만 호출한다.</summary>
    public required Func<uint> Demo { get; init; }
    /// <summary>실제 Game 진단 로그 장치다.</summary>
    public required Action<string> Log { get; init; }
    /// <summary>존재하면 매 예산 조회에 현재 사람+AI 수를 공급한다. 없으면 CPP처럼0이다.</summary>
    public Func<uint>? SkirmishPlayers { get; init; }
}
/// <summary>RawCampaignSession::GenerateWorldGeysers의 실제 World/건설 조립 부모다.</summary>
public sealed partial class HostSession
{
    /// <summary>이번 World가 빌린 실제 Game 하위다. 생성 자체와 현재 값 조회는 지연한다.</summary>
    private HostWorldGeyserServices? _worldGeyserServices;
    /// <summary>로컬 준비 뒤 실제 함수 참조만 한 번 결합한다. 지형/Player/시계는 조회하지 않는다.</summary>
    public void BuildWorldGeyserWorldDevices(HostWorldGeyserServices services)
    {
        ArgumentNullException.ThrowIfNull(services); RequireLocalGeyserWorld();
        if (_worldGeyserServices is not null || services.ConfigInt is null || services.WallSeconds is null || services.Demo is null || services.Log is null) throw new ArgumentException("세계 간헐천의 실제 Game 하위/한 번 결합 계약", nameof(services));
        _worldGeyserServices = services with { };
    }
    /// <summary>현재 살아 있는 같은 World에서 원문 전체 생성 부모를 구성하고 실행한다.</summary>
    public void GenerateWorldGeysers()
    {
        RequireLocalGeyserWorld(); HostWorldGeyserServices effects = _worldGeyserServices ?? throw new InvalidOperationException("세계 간헐천 실제 Game 하위 미설치");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("세계 간헐천 실제 Native 저장소 미설치");
        var terrain = TerrainBinding ?? throw new InvalidOperationException("세계 간헐천 실제 지형 미설치");
        var pipeline = _farmPipeline ?? throw new InvalidOperationException("세계 간헐천 실제 지형 배치 파이프라인 미설치");
        ClientConstructionGlobals owner = _worldConstructionConfirmOwner!;
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(storage.Types, _terrainPopTypes) || !ReferenceEquals(storage.Frames.PhysicalArray, WorldFrames) || !ReferenceEquals(PlacementState, owner.RandomPlacementState())) throw new InvalidOperationException("세계 간헐천의 같은 실제 TYPE/프레임/배치 상태 필요");
        RawWorldGeyserBounds bounds = CurrentWorldGeyserBounds();
        FortRandomPlacementHooks singleHooks = MakeFarmWorldHooks(terrain.Islands, pipeline, Reward);
        // Native World의 실제 가상 공간/후처리와 현재 전체 MayPlace를 사용하며 적재 기본 판정으로 대신하지 않는다.
        singleHooks.MayPlace = owner.MayPlace; singleHooks.Unpop = storage.UnpopAsset; singleHooks.Repop = storage.RepopAsset;
        singleHooks.Pop = (sid, x, y, flags) => storage.PopAsset(sid, x, y, flags);
        var single = new RawFortRandomPlacement(Pool, storage.Hash, storage.Spots, storage.Types, storage.Frames, Game, PlacementState, singleHooks);
        var placement = new RawFortFinishOwner(Pool, storage.Types, IslandResidences, IslandModes, new()
        {
            RegionBounds = terrain.Islands.Bounds, WallSeconds = effects.WallSeconds,
            InvalidType = () => throw new InvalidOperationException("세계 간헐천 장식의 실제 잘못된 TYPE 하위 미연결"), Place = single.Place,
        });
        placement.BindPlayerRecords(PlayerRecords);
        var hooks = new WorldGeyserHooks
        {
            Log = effects.Log, Local = GenerateLocalGeysers, ConfigInt = effects.ConfigInt, WallSeconds = effects.WallSeconds,
            Budget = () => WorldGeyserBudget(effects.SkirmishPlayers?.Invoke() ?? 0, true), Density = () => RawWorldGeyser.Density(BattleOptions[17]), Spacing = () => RawWorldGeyserSpacing.Spacing(BattleOptions[6]),
            Demo = () => effects.Demo() != 0 ? 1u : 0u, Whole = bounds.Whole, Partition = bounds.Partition,
            Decorate = (random, area, region, quantity, type, force) => { _ = placement.PlaceRandom(random, area, region, quantity, type, force); },
            Populate = PopulateGeysers,
        };
        new RawWorldGeyser(Pool.Edition, new() { Battle = () => OwnerMode.Battle, Options = BattleOptions, DecorationTypes = GameAux.WorldDecorationTypes, ShuffleEvenCells = true }, hooks).Generate();
    }
    /// <summary>World 반납에서 Game 대여만 끊고 실제 전역/장부는 보존한다.</summary>
    private void ReleaseWorldGeyserWorld() => _worldGeyserServices = null;
}
