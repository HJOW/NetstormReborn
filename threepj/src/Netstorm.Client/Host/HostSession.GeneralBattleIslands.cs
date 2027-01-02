using System.Buffers.Binary;
using Netstorm.Core.Original;

// Login의 참가자 전투섬과 특수 중앙섬을 같은 Native 월드·Template·객체에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 일반 전투의 실제 Territory와 객체 stream을 원문 순서로 소비하는 장치다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 일반 전투 모드를 빌리는 같은 객체 로더다.</summary>
    private RawFortObjectLoad? _generalBattleFortObjects;
    /// <summary>고정 Template의 첫 전투 Territory를 선택하는 실제 본체다.</summary>
    private RawBattleIsland? _generalBattleIslands;
    /// <summary>원문 생성 효과 뒤 실패하더라도 같은 초기화를 재실행하지 않는 표식이다.</summary>
    private bool _generalBattleIslandsStarted;
    /// <summary>같은 Client의 장기 TYPE 변환표이며 실제 stream 호출 동안만 현재 토큰을 빌린다.</summary>
    private FortTypeConversionStorage? _generalBattleFortConversion;
    /// <summary>특수 중앙섬의 같은 Builder 진단을 실제 Game 로그에 연결한다.</summary>
    private Action<RawIslandBuilderAssertion>? _generalBattleIslandAssertion;

    /// <summary>실제 준비된 중앙섬/옵션/게임 모듈 뒤 참가자 섬의 객체·지형·Graph 장치를 한 번 연결한다.</summary>
    public void PrepareGeneralBattleIslandDevices(ClientSurfaceGlobals surface, FortTypeConversionStorage conversion, Action<uint, string> log)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(conversion); ArgumentNullException.ThrowIfNull(log);
        RequireGeneralBattleWorld(); RequireGeneralBattleTerrainWorld();
        if (!_nativeLoaded || _generalBattleModulesPreparing || _generalBattleZoneStarted || _generalBattleCentral is null || _generalBattleIslandsStarted
            || !ReferenceEquals(surface.Storage, _surfaceStorage) || !ReferenceEquals(surface.Gameplay, Gameplay) || !ReferenceEquals(surface.Kernel, Kernel))
            throw new InvalidOperationException("일반 전투 섬의 같은 실제 준비/중앙섬/한 번 연결 계약");
        var terrain = TerrainBinding ?? throw new InvalidOperationException("일반 전투 섬의 실제 지형 미설치");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("일반 전투 섬의 실제 TYPE 미설치");
        var state = _fortState ?? throw new InvalidOperationException("일반 전투 섬의 실제 직렬화 모드 미설치");
        if (state.Mission || state.Fort || state.Special || state.ChaffMode || !ReferenceEquals(types, surface.Storage.Types))
            throw new InvalidOperationException("일반 전투 섬의 비미션 실제 모드/TYPE 필요");
        _generalBattleIslandsStarted = true;
        _generalBattleFortConversion = conversion;
        _generalBattleFortObjects = BuildNativeFortObjectLoader(surface, state);
        _generalBattleIslandAssertion = reason => log(0x1d, "전투섬 IslandBuilder 진단:" + reason);
        _generalBattleIslands = new(Pool, World, terrain.Islands, WorldFrames, () => GameAux.PuzzlePieceType, new()
        {
            Assertion = _ => surface.Storage.AssertDisplay("playerId != INVALID_PLAYER_ID", "\\Ns\\O\\Islandbuilder.cpp", 0x10f),
            Territory = (owner, records) => ReadGeneralBattleTerritory(Templates, owner, records, surface),
            Placement = (owner, record) => surface.Construction.PlayerBounds().Placement(unchecked((int)owner), record),
            Region = (owner, region) =>
            {
                if (owner >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "전투섬 실제 Player9 범위");
                BinaryPrimitives.WriteUInt32LittleEndian(PlayerRecords.AsSpan((int)owner * 180 + 0x78, 4), region);
            },
            Generate = (builder, region) => terrain.GenerateOriginal(builder.Owner, builder.Bounds, region, Game, TerrainCrt,
                BuildTerrainStampHooks(types), (area, selected, quantity) => PlaceFarm(area, selected, quantity)),
            Boss = () => Gameplay.Authority.Boss,
            Objects = (owner, first, end) => ReadFortObjectStreams(_generalBattleFortObjects, owner, conversion, first, end),
            Graph = surface.Storage.GraphExecutor().Rebuild,
            BuilderAssertion = _generalBattleIslandAssertion, DecoderDiagnostics = TerrainDiagnostics.DecoderDiagnostics,
        });
    }

    /// <summary>실제 반환 Territory stream의 현재120BYTE를 원문 reader로 읽으며 현재 Template를 파싱 사본으로 바꾸지 않는다.</summary>
    private void ReadGeneralBattleTerritory(CampaignTemplateStorage storage, uint slot, Span<byte> records, ClientSurfaceGlobals surface)
    {
        RequireGeneralBattleTerrainWorld();
        RawFortWorldLoad.ReadTerritory(Pool.Edition, slot, records,
            () => _islandLoadingDepth.Value, value => _islandLoadingDepth.Value = value, new()
            {
                TemplatePresent = storage.HasManager, Territory = storage.SelectTerritory,
                Assertion = reason => throw new InvalidOperationException("일반 전투 Territory 원문 진단:" + reason),
            });
    }

    /// <summary>현재 고정 Template의 참가자 섬과 권한별 객체를 만들고 실제 Player+78/Graph를 갱신한다.</summary>
    public void BuildGeneralBattleIsland(uint owner)
    {
        RequireGeneralBattleTerrainWorld();
        (_generalBattleIslands ?? throw new InvalidOperationException("일반 전투 참가자 섬 장치 미설치")).Build(owner);
    }

    /// <summary>원문 지역 SURROUNDED Template의 전체20영역·정상 지형·실제 객체를 같은 월드에 배치한다. 지역 파일의 생성/반납은 호출자가 소유한다.</summary>
    public void BuildGeneralBattleSurroundedCentral(CampaignTemplateStorage storage, ClientSurfaceGlobals surface)
    {
        ArgumentNullException.ThrowIfNull(storage); ArgumentNullException.ThrowIfNull(surface); RequireGeneralBattleTerrainWorld();
        if (_generalBattleIslands is null || _generalBattleFortObjects is null || _generalBattleFortConversion is null
            || !ReferenceEquals(storage.SerializationGlobals, Templates.SerializationGlobals) || !ReferenceEquals(storage.SectionNamesOwner, Templates.SectionNamesOwner)
            || ReferenceEquals(storage, Templates) || !ReferenceEquals(surface.Storage, _surfaceStorage))
            throw new InvalidOperationException("특수 중앙섬의 같은 Client 지역 Template/실제 섬 장치 필요");
        var terrain = TerrainBinding!; var types = _terrainPopTypes!;
        Span<byte> records = stackalloc byte[120];
        ReadGeneralBattleTerritory(storage, 0, records, surface);
        var builderState = new RawIslandBuilderState { DecoderDiagnostics = TerrainDiagnostics.DecoderDiagnostics };
        var builder = new RawIslandBuilder(World, World, terrain.Islands, WorldFrames, () => GameAux.PuzzlePieceType, builderState, _generalBattleIslandAssertion);
        builder.PlaceAll(records, 0, 20);
        terrain.GenerateOriginal(builderState.Owner, builderState.Bounds, TerrainGlobals.NoRegion, Game, TerrainCrt,
            BuildTerrainStampHooks(types), (area, selected, quantity) => PlaceFarm(area, selected, quantity));
        ReadFortObjectStreams(_generalBattleFortObjects, 0, _generalBattleFortConversion, 0, 20, storage);
    }
}
