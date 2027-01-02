using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Core.Original;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 편집기 "Add Island" 창이 쓰는 지도 미리보기·후보 섬·실제 배치를 현재 세션에 연결한다.
// 근거: cpppj src/client/RawCampaignEditorIsland.inc다. 2026-12-19 2.326에서 추가했다(그전에는 창이 없어 새 맵에 섬을 만들 수 없었다).
namespace Netstorm.Client.Host;

/// <summary>편집기 섬 추가의 세션 쪽 접합이다.</summary>
public sealed partial class HostSession
{
    /// <summary>섬 미리보기 지도의 한 변 청크 수다.</summary>
    public const int EditorIslandMapSide = 14;

    /// <summary>창의 후보 섬 수다. 저장 영역 20행과는 별개다.</summary>
    public const int EditorIslandChoiceCount = 21;

    /// <summary>현재 소유자의 저장 영역을 14×14 지도에 다시 배치한다. 영역 표가 없으면 거짓이다.</summary>
    /// <param name="owner">편집 중인 Template 소유자 번호다.</param>
    /// <param name="target">채울 14×14 미리보기 지도다.</param>
    public bool BuildEditorIslandMap(uint owner, ChunkMap target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (EditorTemplateManager(owner) == 0) return false;
        var records = new byte[120];
        // 창은 편집 설치가 끝난 세션에서 열리므로 설치 전 전용 읽기 대신 원문 읽기 본체를 직접 쓴다.
        RawFortWorldLoad.ReadTerritory(Pool.Edition, owner, records, () => _islandLoadingDepth.Value, value => _islandLoadingDepth.Value = value, new()
        {
            TemplatePresent = selected => EditorTemplateManager(selected) != 0, Territory = Templates.SelectTerritory,
            Assertion = reason => throw new InvalidOperationException($"섬 추가 Territory 원문 진단:{reason}"),
        });
        target.Reset();
        var builder = new RawIslandBuilder(target, World, EditorIslandRuntime(), WorldFrames, () => GameAux.PuzzlePieceType,
            new RawIslandBuilderState(new ChunkRect(0, 0, EditorIslandMapSide, EditorIslandMapSide), owner is >= 1 and <= 8 ? owner : 0),
            reason => throw new InvalidOperationException($"섬 추가 지도 원문 진단:{reason}"));
        builder.PlaceAll(records, 0, 20);
        return true;
    }

    /// <summary>미리보기 지도를 팔레트 비트맵으로 그린다.</summary>
    /// <param name="map">14×14 지도다.</param>
    /// <param name="owner">색을 정하는 소유자다. 후보 섬은 0이다.</param>
    /// <param name="types">타입 목록이다.</param>
    /// <param name="shapes">SHP 자산이다.</param>
    /// <param name="green">현재 화면의 녹색 색 번호를 돌려준다.</param>
    public TerrainBitmapImage BuildEditorIslandImage(ChunkMap map, uint owner, TypeCatalog types, ShapeDatabase shapes, Func<uint> green)
    {
        ArgumentNullException.ThrowIfNull(map); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(shapes); ArgumentNullException.ThrowIfNull(green);
        return ClientEditorIslandBitmap.Build(types, shapes, Pool.Edition, map, owner is >= 1 and <= 8 ? owner : 0,
            new ChunkRect(0, 0, EditorIslandMapSide, EditorIslandMapSide), TerrainGlobals, Gameplay.TerrainBitmaps, green);
    }

    /// <summary>후보 섬 6바이트 기록만 놓은 지도를 만든다.</summary>
    public ChunkMap BuildEditorIslandChoiceMap(ReadOnlySpan<byte> record)
    {
        var map = new ChunkMap(EditorIslandMapSide, EditorIslandMapSide);
        var builder = new RawIslandBuilder(map, World, EditorIslandRuntime(), WorldFrames, () => GameAux.PuzzlePieceType,
            new RawIslandBuilderState(new ChunkRect(0, 0, EditorIslandMapSide, EditorIslandMapSide), 0),
            reason => throw new InvalidOperationException($"섬 추가 후보 원문 진단:{reason}"));
        _ = builder.Place(record[..6], 0, true);
        return map;
    }

    /// <summary>아직 켜지지 않은 후보 행을 게임 난수로 채운다.</summary>
    /// <param name="choices">6바이트×21행 후보 저장소다.</param>
    public void SeedEditorIslandChoices(Span<byte> choices)
    {
        // 원문처럼 모든 행의 현재 표지를 다시 읽고 비활성 행만 채운다.
        for (uint index = 0; index < EditorIslandChoiceCount; index++)
        {
            Span<byte> record = choices.Slice((int)index * 6, 6);
            if ((record[1] & 1) == 0) RawFortTerritorySave.SeedFortTerritoryRecord(record, index, limit => Game.Next(limit));
        }
    }

    /// <summary>미리보기 지도의 그 자리에 섬을 놓을 수 있는지 판정한다. 월드는 바꾸지 않는다.</summary>
    public bool CanPlaceEditorIsland(uint owner, ChunkMap preview, ReadOnlySpan<byte> record)
    {
        ArgumentNullException.ThrowIfNull(preview);
        var state = new RawIslandBuilderState(new ChunkRect(0, 0, preview.XLength(), preview.YLength()), owner is >= 1 and <= 8 ? owner : 0);
        return RawIslandPlacement.CanPlaceIsland(Pool.Edition, preview, WorldFrames, () => GameAux.PuzzlePieceType, state, record[..6],
            reason => throw new InvalidOperationException($"섬 추가 판정 원문 진단:{reason}"));
    }

    /// <summary>미리보기에서 고른 자리에 실제 월드 섬을 만들고 영역 표를 저장한다.</summary>
    /// <param name="owner">편집 중인 Template 소유자 번호다.</param>
    /// <param name="preview">현재 미리보기 지도다.</param>
    /// <param name="record">청크 위치를 넣은 6바이트 기록이다. 놓으면 표지가 바뀐다.</param>
    /// <param name="surface">현재 Client 표면이다.</param>
    /// <param name="writeTerritory">새 섬을 포함한 영역 표를 저장한다.</param>
    /// <param name="refreshProduction">생산 덱을 갱신한다.</param>
    /// <param name="log">원문 진단을 남긴다.</param>
    /// <returns>놓을 수 없는 자리면 거짓이고 월드는 그대로다.</returns>
    public bool DropEditorIsland(uint owner, ChunkMap preview, Span<byte> record, ClientSurfaceGlobals surface,
        Action<uint> writeTerritory, Action refreshProduction, Action<uint, string> log)
    {
        ArgumentNullException.ThrowIfNull(preview); ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(writeTerritory); ArgumentNullException.ThrowIfNull(refreshProduction);
        ArgumentNullException.ThrowIfNull(log);
        var terrain = TerrainBinding ?? throw new InvalidOperationException("섬 추가의 지형 미설치");
        var popTypes = _terrainPopTypes ?? throw new InvalidOperationException("섬 추가의 TYPE 미설치");
        if (_farmSingle is null || _fortFactory is null || _farmFrames is null)
            throw new InvalidOperationException("섬 추가의 배치·공장 미설치");
        var finish = new RawFortFinishOwner(Pool, popTypes, IslandResidences, IslandModes, new()
        {
            RegionBounds = terrain.Islands.Bounds, WallSeconds = surface.WallSeconds,
            Place = (random, request) => _farmSingle.Place(random, request),
            InvalidType = () => log(0x1d, "AddRandom: Invalid Type"),
        });
        finish.BindPlayerRecords(PlayerRecords);
        RawIslandPopulation population = CreateNativeIslandPopulation(surface, finish, refreshProduction);
        TerrainGenerationInputs input = BuildTerrainGenerationInputs();
        input.Placement = (selected, territory) => surface.Construction.PlayerBounds().Placement(selected, territory);
        input.LogPercent = percent => log(0x1d, "Archipelago Percentage: " + percent.ToString(System.Globalization.CultureInfo.InvariantCulture));
        input.Growth = new() { Checking = new(() => AiChecking.Read()), Assertion = surface.Storage.AssertDisplay };
        terrain.BindGenerationInputs(TerrainFarm, input);
        var state = new RawIslandBuilderState(new ChunkRect(0, 0, preview.XLength(), preview.YLength()), owner is >= 1 and <= 8 ? owner : 0);
        var add = new RawIslandAdd(World, terrain.Islands, WorldFrames, () => GameAux.PuzzlePieceType, state, () => OwnerMode.Fort, population,
            reason => throw new InvalidOperationException($"섬 추가 원문 진단:{reason}"), new IslandAddHooks
            {
                FortAssertion = () => throw new InvalidOperationException("섬 추가의 Fort 모드 원문 진단"),
                Generate = (builder, region) => terrain.GenerateOriginal(builder.Owner, builder.Bounds, region, Game, TerrainCrt,
                    BuildTerrainStampHooks(popTypes), (area, farmRegion, quantity) => PlaceFarm(area, farmRegion, quantity)),
                Graph = surface.Storage.GraphExecutor().Rebuild,
                Territory = writeTerritory,
            });
        return add.TryDrop(preview, record);
    }

    /// <summary>섬 생성기가 쓰는 현재 섬 런타임이다.</summary>
    private RawIslandRuntime EditorIslandRuntime() => TerrainBinding?.Islands ?? throw new InvalidOperationException("섬 추가의 현재 지형 바인딩 미연결");
}
