using Netstorm.Core.Original;
using Netstorm.Net;

// Login metadata의 중앙섬을 실제 Native 지형/거주 구역/군도/Graph 부모에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 일반 전투 월드 생성 장치이며 직접 임시 지형을 만들지 않는다.</summary>
public sealed partial class HostSession
{
    /// <summary>이번 Native Session에 준비한 실제 중앙섬 본체다.</summary>
    private RawCentralIsland? _generalBattleCentral;
    /// <summary>앞선 준비 효과를 보존하고 중복 재진입을 거부하는 표식이다.</summary>
    private bool _generalBattleTerrainStarted;

    /// <summary>Login 준비 뒤에도 같은 실제 전투/월드 수명을 요구하며 현재 State 번호는 제한하지 않는다.</summary>
    private void RequireGeneralBattleTerrainWorld()
    {
        RequireWorldEffectLifetime();
        if (_generalBattleRequest is null || _surfaceStorage is null || !_surfaceStorage.UsesNativeTransmissionDevices()
            || !OwnerMode.Battle || OwnerMode.Fort || OwnerMode.Challenge || WorldGlobals.MissionPost
            || _fortState is null || _fortState.Mission || WorldGlobals.Editor != 0)
            throw new InvalidOperationException("일반 전투 지형의 같은 실제 Native 비미션 월드 필요");
    }

    /// <summary>같은 Client의 건설 범위·현재 지형 입력·실제 population/Graph를 중앙섬 생성에 한 번 연결한다.</summary>
    public void PrepareGeneralBattleTerrainDevices(ClientSurfaceGlobals surface, Action refreshProduction, Action<uint, string> log)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(refreshProduction); ArgumentNullException.ThrowIfNull(log);
        RequireGeneralBattleWorld(); RequireGeneralBattleTerrainWorld();
        if (!_nativeLoaded || _generalBattleModulesPreparing || _generalBattleZoneStarted || _generalBattleOptions is null || _generalBattleTerrainStarted
            || !ReferenceEquals(surface.Storage, _surfaceStorage) || !ReferenceEquals(surface.Gameplay, Gameplay) || !ReferenceEquals(surface.Kernel, Kernel)
            || _campaignTransport is null || _campaignTransport.Transport.Role is not (CompositeTransportRole.LanHost or CompositeTransportRole.LanClient))
            throw new InvalidOperationException("일반 전투 지형의 실제 옵션/준비/수송/한 번 연결 계약");
        var terrain = TerrainBinding ?? throw new InvalidOperationException("일반 전투 중앙섬의 실제 지형 미설치");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("일반 전투 중앙섬의 실제 TYPE 미설치");
        if (!ReferenceEquals(types, surface.Storage.Types) || _farmSingle is null || _fortFactory is null || _farmFrames is null)
            throw new InvalidOperationException("일반 전투 중앙섬의 같은 TYPE/실제 배치/공장 필요");
        _generalBattleTerrainStarted = true;
        TerrainGenerationInputs input = BuildTerrainGenerationInputs();
        input.Placement = (owner, record) => { RequireGeneralBattleTerrainWorld(); return surface.Construction.PlayerBounds().Placement(owner, record); };
        input.LogPercent = percent => log(0x1d, "\nArchipelago Percentage: " + percent.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n");
        input.Growth = new() { Checking = new(() => AiChecking.Read()), Assertion = surface.Storage.AssertDisplay };
        terrain.BindGenerationInputs(TerrainFarm, input);
        var finish = new RawFortFinishOwner(Pool, types, IslandResidences, IslandModes, new()
        {
            RegionBounds = terrain.Islands.Bounds, WallSeconds = surface.WallSeconds,
            Place = (random, request) => { RequireGeneralBattleTerrainWorld(); return _farmSingle.Place(random, request); },
            InvalidType = () => log(0x1d, "AddRandom: Invalid Type\n"),
        });
        finish.BindPlayerRecords(PlayerRecords);
        RawIslandPopulation population = CreateNativeIslandPopulation(surface, finish, refreshProduction);
        _generalBattleCentral = new(Pool, World, terrain.Islands, WorldFrames, () => GameAux.PuzzlePieceType,
            new(OwnerMode, Gameplay.Authority, GameAux, IslandModes), new()
            {
                Assertion = (expression, line) => surface.Storage.AssertDisplay(expression, "\\Ns\\O\\Islandbuilder.cpp", line),
                Placement = record => { RequireGeneralBattleTerrainWorld(); return surface.Construction.PlayerBounds().OriginPlacement(record); },
                Generate = (builder, region) => terrain.GenerateOriginal(builder.Owner, builder.Bounds, region, Game, TerrainCrt,
                    BuildTerrainStampHooks(types), (area, selected, quantity) => PlaceFarm(area, selected, quantity)),
                Residence = population.Residence,
                Partition = () => new RawIslandPartition(Pool, surface.Storage.Hash.BorrowEntries(0), WorldFrames, () => GameAux.TerrainType,
                    terrain.Islands, () => surface.WorldRedraw.Value = unchecked(surface.WorldRedraw.Value + 1),
                    sid => RawSquidRegion.GetSquidRegion(Pool, types, sid, unchecked((uint)TerrainGlobals.NoRegion), TerrainDiagnostics.Region),
                    (sid, region) => RawSquidRegion.SetSquidRegion(Pool, types, sid, region, unchecked((uint)TerrainGlobals.NoRegion), TerrainDiagnostics.Region)).Split(),
                Graph = surface.Storage.GraphExecutor().Rebuild,
                BuilderAssertion = reason => log(0x1d, "중앙섬 IslandBuilder 진단:" + reason), DecoderDiagnostics = TerrainDiagnostics.DecoderDiagnostics,
            });
    }

    /// <summary>현재 실제 중앙섬을 생성하며 원점/현재 중심·지형·거주 구역·군도·Graph 순서를 보존한다.</summary>
    public void BuildGeneralBattleCentralIsland(ReadOnlySpan<byte> record)
    {
        RequireGeneralBattleTerrainWorld();
        (_generalBattleCentral ?? throw new InvalidOperationException("일반 전투 중앙섬 장치 미설치")).Build(record);
    }
}
