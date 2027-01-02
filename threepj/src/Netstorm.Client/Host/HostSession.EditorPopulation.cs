using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 신규 Fort의 임시 배치→실제 population→임시 객체 삭제를 같은 Native World에서 실행한다.
namespace Netstorm.Client.Host;

/// <summary>CPP WithIslandPopulation/PopulateAlternateFortIsland의 실제 현재 장치 연결이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제 Editor Surface와 준비된 지형/배치를 확인하고 현재120BYTE/섬/TYPE 모듈을 빌린다.</summary>
    private RawFortFinishOwner EditorPopulationPlacement(ClientSurfaceGlobals surface, Action<uint, string>? log)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(surface);
        if (!ReferenceEquals(surface.Storage, _surfaceStorage) || !ReferenceEquals(surface.Gameplay, Gameplay)
            || !ReferenceEquals(surface.Kernel, Kernel) || !surface.Storage.UsesNativeTransmissionDevices())
            throw new ArgumentException("Editor population의 같은 실제 Native Surface 필요", nameof(surface));
        if (!OwnerMode.Fort || OwnerMode.Battle || OwnerMode.Challenge || BridgeState.Battle || BridgeState.Mission)
            throw new InvalidOperationException("Editor population의 실제 일반 Fort 모드 필요");
        var terrain = TerrainBinding ?? throw new InvalidOperationException("Editor population 실제 지형 바인딩 미연결");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("Editor population 현재 TYPE 미연결");
        if (!ReferenceEquals(types, surface.Storage.Types) || _farmSingle is null || _fortFactory is null || _farmFrames is null)
            throw new InvalidOperationException("Editor population 실제 TYPE/Factory/배치/기본 프레임 미연결");
        var finish = new RawFortFinishOwner(Pool, types, IslandResidences, IslandModes, new()
        {
            RegionBounds = terrain.Islands.Bounds, WallSeconds = surface.WallSeconds,
            Place = (random, request) => _farmSingle.Place(random, request),
            InvalidType = () => (log ?? throw new InvalidOperationException("Editor population 실제 잘못된 TYPE 로그 미연결"))(0x1d, "AddRandom: Invalid Type\n"),
        });
        finish.BindPlayerRecords(PlayerRecords); return finish;
    }

    /// <summary>원문0046e630의 builder 진단→현재 임시 TYPE AddRandom→Populate(0)→반환SID 전체 삭제를 실행한다.</summary>
    public void PopulateAlternateEditorFortIsland(ClientSurfaceGlobals surface, RawIslandBuilderState builder, Action? refreshProduction, Action<uint, string>? log)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(builder);
        ChunkRect cell = builder.Bounds;
        if (cell.Left == -1 || cell.Top == -1 || cell.Right == -1 || cell.Bottom == -1)
            throw new InvalidOperationException("Editor Fort 섬 채우기 원문 진단:cRect.isValid()");
        RawFortFinishOwner finish = EditorPopulationPlacement(surface, log);
        uint created = RawAddRandom.AddRandomObjects(GameAux.SecondTimerFactoryTypeBox.Value, 1, new()
        {
            WallSeconds = surface.WallSeconds, Local = () => MissionPlayer.BattleOwner,
            Island = (owner, region) => RawFortTerritorySave.FindFortTerritoryIsland(IslandRecords, OwnerMode.Fort, unchecked((int)owner), region),
            Place = finish.PlaceRandom,
        });
        CreateNativeIslandPopulation(surface, finish, refreshProduction).Populate(0);
        if (created != 0)
        {
            if (created > ushort.MaxValue || created >= Pool.Capacity)
                throw new ArgumentOutOfRangeException(nameof(created), "Editor population 임시 객체 현재 SID 물리 범위");
            DestroyWorldObject((int)created, 0);
        }
    }

    /// <summary>현재 실제 World/섬/HP/공장/프레임/가상 소유자·공간을 같은 population 본체에 연결한다.</summary>
    private RawIslandPopulation CreateNativeIslandPopulation(ClientSurfaceGlobals surface, RawFortFinishOwner finish, Action? refreshProduction)
    {
        RawSquidReward hp = surface.Storage.Reward();
        return new RawIslandPopulation(Pool, World, World, TerrainBinding!.Islands, finish,
            new(Gameplay.Authority, IslandModes, GameAux), new()
            {
                Assertion = reason => throw new InvalidOperationException($"Editor Fort 섬 채우기 원문 population 진단:{reason}"),
                WallSeconds = surface.WallSeconds,
                Position = sid => { float[] point = surface.Storage.NeighborsExecutor().Center(sid); return (point[0], point[1]); },
                Destroy = DestroyWorldObject,
                Create = (type, flags) => _fortFactory!.Create(type, (SidAllocation)flags),
                DefaultFrame = type => type >= 70 && type < _farmFrames!.Length ? _farmFrames[(int)type].DefaultFrame
                    : throw new ArgumentOutOfRangeException(nameof(type), "Editor population 현재 TYPE 기본 프레임 범위"),
                TypeHitPoints = hp.TypeHitPoints, HasHitPoints = hp.HasHitPoints,
                SetOwner = SetFortObjectOwner, Pop = PopWorldObject,
                RefreshProduction = () => (refreshProduction ?? throw new InvalidOperationException("Editor population 실제 생산 통지 미연결"))(),
            });
    }

    /// <summary>0040d900의 DWORD 감김16배→float 저장 뒤0040e2b0의 실제 사제 초기 배치를 실행한다.</summary>
    public void PopulateInitialEditorFortPriest(ClientSurfaceGlobals surface, int region, Action? refreshProduction, Action<uint, string>? log)
    {
        RawFortFinishOwner finish = EditorPopulationPlacement(surface, log); ChunkRect rect = World.Bounds(region);
        CreateNativeIslandPopulation(surface, finish, refreshProduction).ReplaceInitial(new(
            (float)unchecked(rect.Left << 4), (float)unchecked(rect.Top << 4),
            (float)unchecked(rect.Right << 4), (float)unchecked(rect.Bottom << 4)), region);
    }
}
