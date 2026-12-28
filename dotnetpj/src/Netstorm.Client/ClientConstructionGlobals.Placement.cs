using System.Buffers.Binary;
using Netstorm.Core.Original;

// 원문 ClientConstructionPlacement.cpp의 전체 게임 배치를 같은 장기 Client 물리에 연결한다.
namespace Netstorm.Client;

/// <summary>농지 적재용과 구별한 실제 게임 상태·기준점/추가목록과 전체 배치 본체다.</summary>
public sealed partial class ClientConstructionGlobals
{
    /// <summary>첫 장기 결합에서 보유하고 현재 거부/미리보기 상태를 유지한다.</summary>
    private CanonPlacementPipelineState? _placementState;
    /// <summary>현재 외부 그래프/전체 덱과 TYPE를 같은 본체에 복사할 기준점 상태다.</summary>
    private PlayerPlacementAnchorState? _placementAnchor;
    /// <summary>공통 공장·아웃포스트 목록과 별개인 원문의 장기 추가목록이다.</summary>
    private readonly RawPostPopList _placementAdditional = new();
    /// <summary>매 MayPlace 진입에 실제100행의 제한/존재를 다시 읽는 같은 배열이다.</summary>
    private readonly CanonPlacementIslandRegion[] _placementRegions = new CanonPlacementIslandRegion[100];
    /// <summary>장기 상태/실제 지도·자산이 모두 준비된 뒤 공개하는 전체 본체다.</summary>
    private RawCanonPlacementPipeline? _placementPipeline;
    /// <summary>배치·통지의 Graph 조회가 빌리는 같은 장기 기준점이다.</summary>
    private RawPlayerPlacementAnchor? _currentAnchor;
    /// <summary>AI 배치 요청 동안 같은 Client가 공유하는 로컬 건설 사제 이동 플래그다.</summary>
    public bool MoveLocalBuilder { get; set; }
    /// <summary>현재 장기 기준점과 표면·목록을 그대로 빌려 Graph를 읽는다.</summary>
    public uint GraphAt(float x, float y)
    {
        return CurrentPlacementAnchor().GraphAt(x, y);
    }
    /// <summary>같은 현재 목록·표면과 장기 기준점 상태를 한 번 결합한다.</summary>
    private RawPlayerPlacementAnchor CurrentPlacementAnchor()
    {
        PlayerPlacementAnchorState state = PlacementAnchor();
        return _currentAnchor ??= new(_storage.Pool, _storage.Types, _storage.Hash.BorrowEntries(0), _storage.PostPopState, _placementAdditional, _boundsGameplay!.ProductionFinder, state);
    }
    /// <summary>현재 작업장·추가 목록과 실제 Graph에서 건설 기준점을 선택한다.</summary>
    public uint LocateAnchor(uint player, uint type, float x, float y) => CurrentPlacementAnchor().Locate(player, type, x, y);
    /// <summary>원문 최초 Graph/useAlliances1을 한 번만 설치하고 게임값은 초기화하지 않는다.</summary>
    private void BindPlacementGlobals()
    {
        if (_placementState is not null) return;
        ClientGameplayGlobals gameplay = _boundsGameplay ?? throw new InvalidOperationException("게임 배치의 실제 Client backing 미결합");
        SurfacePlacementAssets metadata = _storage.PlacementAssets(); var state = new CanonPlacementPipelineState(metadata.Geometry.DecoderDiagnostics);
        Array.Copy(metadata.Geometry.PatternTypes, state.Geometry.PatternTypes, state.Geometry.PatternTypes.Length);
        state.Placement.SharedForcePlacement = () => _storage.GameAux().MissionSettings[1];
        state.Collision.SharedIgnoredGenus = () => _storage.GameAux().ConstructionDisplaceGenusBox.Value; state.Collision.SharedServer = () => gameplay.Authority.Server;
        state.Permission.UseAlliances = 1;
        _placementAnchor = new() { GraphReady = 1, FenceType = 90, WindArcherType = 140, SharedFullDeck = () => gameplay.FullDeckBox.Value, GraphAssertion = _storage.AssertDisplay };
        _placementState = state;
    }
    /// <summary>현재 거부/미리보기 상태를 빌리며 조회가 기존 상태를 초기화하지 않는다.</summary>
    public CanonPlacementPipelineState PlacementState() { BindPlacementGlobals(); return _placementState!; }
    /// <summary>후속 도착/건설도 공유할 같은 실제 그래프 기준점 상태다.</summary>
    public PlayerPlacementAnchorState PlacementAnchor() { BindPlacementGlobals(); return _placementAnchor!; }
    /// <summary>첫 Client 뒤 World 교체에서도 주소와 내용을 보존하는 별도 목록이다.</summary>
    public RawPostPopList PlacementAdditional() { BindPlacementGlobals(); return _placementAdditional; }
    /// <summary>전체 기하·픽셀·충돌·지형·관계·기준점을 같은 풀/장부/현재 finder에 연결한다.</summary>
    public RawCanonPlacementPipeline PlacementPipeline()
    {
        CanonPlacementPipelineState state = PlacementState(); if (_placementPipeline is not null) return _placementPipeline;
        var metadata = _storage.PlacementAssets(); ClientGameplayGlobals gameplay = _boundsGameplay!;
        return _placementPipeline = new(_storage.Pool, _storage.Hash, new()
        {
            Types = _storage.Types, Frames = metadata.Frames, Shapes = _storage.Shapes, Hotspots = metadata.Hotspots,
            Spots = _storage.Spots, Islands = _storage.Hash.BorrowEntries(0), Regions = _placementRegions,
        }, _storage.PostPopState, _placementAdditional, gameplay.ProductionFinder, state);
    }
    /// <summary>풀려난 사제의 자리를 고르는 배치 검사다. 일반 배치와 모양·충돌·미리보기 상태를 함께 쓰고 지형 배열만 따로 둔다.</summary>
    private RawPriestPlacement? _priestPlacement;
    /// <summary>사제 전용 지형 상태다. 무인도 타입은 검사할 때마다 현재 값으로 맞춘다.</summary>
    private readonly PriestPlacementTerrainState _priestTerrain = new();
    /// <summary>모양 → 지형 → 기하 → 충돌 → 미리보기 순서로 묶은 사제 배치 본체를 한 번 만들어 빌려준다.</summary>
    /// <remarks>근거: webpj raw-campaign-session-construction.js의 #bindPriestPlacement(E1269). 이 결선이 없어 붙잡힌 사제가 든 건물이 부서지면 게임이 종료됐다. 2026-12-25 DN 2.468에서 추가했다.</remarks>
    public RawPriestPlacement PriestPlacement()
    {
        if (_priestPlacement is not null) return _priestPlacement;
        CanonPlacementPipelineState state = PlacementState(); var metadata = _storage.PlacementAssets(); RawSidPool pool = _storage.Pool; ushort[] surfaces = _storage.Hash.BorrowEntries(0);
        var terrain = new RawPriestPlacementTerrain(pool, _storage.Types, metadata.Frames, surfaces, _priestTerrain);
        var geometry = new RawPriestPlacementGeometry(pool, _storage.Types, metadata.Frames, state.Geometry, RawPriestPlacementTerrain.MakePriestTerrainGeometryHooks(pool, terrain));
        var collision = new RawPriestPlacementCollision(pool, _storage.Hash, _storage.Types, state.Collision, state.Preview,
            RawPriestPlacementGeometry.MakePriestGeometryCollisionHooks(pool, geometry, RawPriestPlacementTerrain.MakePriestTerrainCollisionHooks(pool, terrain, new())));
        var preview = new RawPriestPlacementPreview(pool, _storage.Types, _storage.Spots, surfaces, state.Preview,
            RawPriestPlacementGeometry.MakePriestGeometryPreviewHooks(pool, geometry, RawPriestPlacementCollision.MakePriestPlacementCollisionHooks(pool, collision, new())));
        var shape = new RawPriestPlacementShape(pool, _storage.Types, metadata.Frames, _storage.Shapes, metadata.Hotspots, state.Geometry, state.Shape);
        return _priestPlacement = new(pool, _storage.Types, state.Placement, RawPriestPlacementShape.MakePriestShapePlacementHooks(pool, shape, RawPriestPlacementPreview.MakePriestPlacementPreviewHooks(pool, preview, new())));
    }
    /// <summary>사제 배치 검사 직전에 로컬 자리·클라이언트 모드·무시 genus·무인도 타입을 현재 값으로 맞춘다.</summary>
    /// <remarks>2026-12-25 DN 2.468에서 추가했다. MayPlace가 일반 배치마다 하는 갱신의 사제 몫이다.</remarks>
    public void RefreshPriestPlacement()
    {
        CanonPlacementPipelineState state = PlacementState(); ClientGameplayGlobals gameplay = _boundsGameplay!;
        state.Placement.LocalPlayer = unchecked((int)gameplay.Player.BattleOwner);
        state.Collision.ClientMode = gameplay.Authority.Server ? 1u : 0; state.Collision.IgnoredGenus = _storage.GameAux().ConstructionDisplaceGenusBox.Value;
        _priestTerrain.NoIslandType = _storage.Links.NoIslandType;
    }
    /// <summary>아무것도 놓지 못하는 구역에 걸치는지 묻는 함수다. 평소 null이라 원래 판정만 한다.</summary>
    /// <remarks>21차 캠페인의 가려진 위쪽 구역에만 쓴다. 2026-12-29 DN 2.495(DN-KYIS-02)에서 추가했다.</remarks>
    public Func<CanonPlacementQuery, bool>? Hidden { get; set; }

    /// <summary>현재 실제 전역/100개 섬을 읽은 뒤 원문 전체 MayPlace를 실행한다.</summary>
    public bool MayPlace(CanonPlacementQuery query)
    {
        if (Hidden?.Invoke(query) == true) return false;
        CanonPlacementPipelineState state = PlacementState(); ClientGameplayGlobals gameplay = _boundsGameplay!; PlayerPlacementAnchorState anchor = PlacementAnchor();
        state.Placement.LocalPlayer = unchecked((int)gameplay.Player.BattleOwner); state.Permission.Editor = gameplay.World.Editor;
        state.Permission.GraphReady = anchor.GraphReady; Array.Copy(gameplay.PlayerRecords.Alliances, state.Permission.Alliances, state.Permission.Alliances.Length);
        state.Anchor.GraphReady = anchor.GraphReady; state.Anchor.InvalidGraph = anchor.InvalidGraph; state.Anchor.IgnoreRestrictions = anchor.IgnoreRestrictions;
        state.Anchor.FenceType = anchor.FenceType; state.Anchor.WindArcherType = anchor.WindArcherType; state.Anchor.SharedFullDeckSource = anchor.SharedFullDeckSource;
        state.Anchor.SharedFullDeck = anchor.SharedFullDeck; state.Anchor.GraphAssertion = anchor.GraphAssertion;
        state.Collision.ClientMode = gameplay.Authority.Server ? 1u : 0; state.Collision.IgnoredGenus = _storage.GameAux().ConstructionDisplaceGenusBox.Value;
        RawGameAuxState aux = _storage.GameAux(); uint[] patterns = [aux.PuzzlePieceType, _storage.Links.BridgeType, _storage.Links.IslandType, _storage.Links.NoIslandType, aux.ThunderCannonTypeBox.Value, aux.RainCannonTypeBox.Value, aux.WindArcherTypeBox.Value, aux.WindBlockerTypeBox.Value];
        Array.Copy(patterns, state.Geometry.PatternTypes, patterns.Length); ReadOnlySpan<byte> records = _storage.Islands.Records;
        state.Relations.IslandCount = BinaryPrimitives.ReadUInt32LittleEndian(records);
        // 실제100행의 현재 제한/존재만 읽으며 이전 미션의 사본을 사용하지 않는다.
        for (int index = 0; index < _placementRegions.Length; index++)
        {
            _placementRegions[index] = new() { Restricted = BinaryPrimitives.ReadUInt32LittleEndian(records[(4 + index * 32)..]), Exists = BinaryPrimitives.ReadUInt32LittleEndian(records[(8 + index * 32)..]) };
        }
        return PlacementPipeline().MayPlace(query);
    }
}
