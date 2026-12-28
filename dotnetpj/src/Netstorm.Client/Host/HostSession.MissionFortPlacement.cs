using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Input;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 미션 Fort 로그인 뒤 게임 모듈 적재의 배치 본체를 두는 네임스페이스다. 2026-12-08 1.932에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 게임 배치 파이프라인의 실제 장치 묶음이다.</summary>
/// <remarks>2026-12-08 1.932에서 R6 SL-9 (d) 적재 Placement 본체용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3582~3600행의 <c>ConnectGameplayPlacement</c>·<c>MayPlaceGameplay</c> 가운데
/// bare 장면의 지역 파이프라인 갈래다. Native 저장소의 건설 전역 갈래는 다음 묶음에서 잇는다.
/// <c>BuildMissionFortLoadHooks</c>의 Placement 몸체는 이 파이프라인이 붙은 뒤에 잇는다.</remarks>
public sealed partial class HostSession
{
    /// <summary>미션 게임 배치의 실제 판단 파이프라인이다. 조립하기 전에는 null이다.</summary>
    private RawCanonPlacementPipeline? _missionFortPlacementPipeline;

    /// <summary>미션 게임 배치의 처리 중 조회·갱신 상태다. 조립하기 전에는 null이다.</summary>
    private CanonPlacementPipelineState? _missionFortPlacementState;

    /// <summary>미션 게임 배치의 현재 앵커 상태다. 조립하기 전에는 null이다.</summary>
    private PlayerPlacementAnchorState? _missionFortPlacementAnchor;

    /// <summary>미션 게임 배치의 원본 별도 추가 목록이다. 조립하기 전에는 null이다.</summary>
    private RawPostPopList? _missionFortPlacementAdditional;

    /// <summary>미션 게임 배치의 객체 내용물 처리 자료다. 조립하기 전에는 null이다.</summary>
    private ContainedFinderState? _missionFortPlacementContained;

    /// <summary>미션 게임 배치의 100행 지역 자료다. 호출 때마다 섬 기록에서 다시 읽는다.</summary>
    private readonly CanonPlacementIslandRegion[] _missionFortPlacementRegions = new CanonPlacementIslandRegion[100];

    /// <summary>미션 게임 배치가 읽는 타입별 프레임 자료다. 조립하기 전에는 null이다.</summary>
    private PriestPlainCanonType[]? _missionFortPlacementFrames;

    /// <summary>미션 게임 배치가 읽는 타입별 핫스폿 자료다. 조립하기 전에는 null이다.</summary>
    private PriestTypeHotspot[]? _missionFortPlacementHotspots;

    /// <summary>미션 게임 배치 파이프라인 입력 묶음이다. 조립하기 전에는 null이다.</summary>
    private CanonPlacementPipelineData? _missionFortPlacementData;

    /// <summary>원문 패턴 전역 8개의 실제 이름이다. 로딩 순서에서 70+적재 번호를 찾는다.</summary>
    private static readonly string[] MissionFortPlacementPatterns =
    [
        "puzzlePiece", "bridge", "island", "noIsland", "thunderCannon", "rainCannon", "windArcher", "windBlocker",
    ];

    /// <summary>같은 세션의 지형·섬·장부 장치로 미션 게임 배치 파이프라인을 조립한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="definitions">로딩 순서와 같은 타입 정의 목록이다. 프레임·패턴 번호를 만든다.</param>
    /// <param name="shapes">같은 순서의 표시 셰이프 목록이다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <remarks>2026-12-08 1.932에서 추가했다. Native 저장소가 있으면 건설 전역의 파이프라인을 빌리고,
    /// bare 장면에서는 농지 파이프라인(0.614)과 같은 세션 장치로 지역 파이프라인을 조립한다.
    /// 동맹·충돌 실제 값은 호출 때 읽고, 건설 확정 패턴·아웃포스트 목록 결선은 다음 묶음에서 잇는다.</remarks>
    public void BuildMissionFortPlacementDevices(IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, IReadOnlyList<SquidDisplayShape> shapes)
    {
        // 묶음 인자와 중복 조립 계약이 어긋난 배치 조립을 거부한다
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(shapes);
        if (_missionFortPlacementPipeline is not null)
        {
            throw new InvalidOperationException("미션 게임 배치 장치 중복 연결");
        }

        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("미션 게임 배치 공간 해시 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("미션 게임 배치 점유지 미연결");
        IReadOnlyList<OriginalTypeRecord> popTypes = _terrainPopTypes ?? throw new InvalidOperationException("미션 게임 배치 지형 TYPE 미연결");
        IReadOnlyList<SquidDisplayShape> popShapes = _terrainPopShapes ?? throw new InvalidOperationException("미션 게임 배치 표시 셰이프 미연결");
        if (!ReferenceEquals(types, popTypes) || !ReferenceEquals(shapes, popShapes))
        {
            throw new ArgumentException("미션 게임 배치 TYPE·셰이프는 지형 Pop 장치와 같은 인스턴스여야 한다");
        }

        uint expected = Pool.Edition == OriginalEdition.Patch1078 ? 188u : 171u;
        if ((uint)types.Count != expected || shapes.Count != types.Count)
        {
            throw new ArgumentException("미션 게임 배치 타입·셰이프 크기 오류");
        }

        if (RiftTypeTable.FirstAssetTypeNumber + definitions.Count > WorldFrames.Length)
        {
            throw new ArgumentException("미션 게임 배치 정의가 프레임 표 폭을 넘는다");
        }

        var frames = new PriestPlainCanonType[types.Count];
        // 모든 타입 번호마다 빈 프레임 표를 먼저 둔다
        for (int index = 0; index < frames.Length; ++index)
        {
            frames[index] = new PriestPlainCanonType();
        }

        // 자산 순서대로 프레임 코드와 기본 프레임을 채운다
        for (int asset = 0; asset < definitions.Count; ++asset)
        {
            int number = RiftTypeTable.FirstAssetTypeNumber + asset;
            frames[number].Frames = definitions[asset].FrameTable();
            frames[number].DefaultFrame = definitions[asset].SpecialFrames.DefaultFrame;
        }

        var hotspots = new PriestTypeHotspot[types.Count];
        // 모든 타입 번호마다 TYPE 정의 기준점을 넣는다
        for (int index = 0; index < hotspots.Length; ++index)
        {
            hotspots[index] = new PriestTypeHotspot(types[index].HotspotX, types[index].HotspotY);
        }

        var state = new CanonPlacementPipelineState();
        IReadOnlyList<string> order = RiftTypeLoadOrder.Get(Pool.Edition);
        // 패턴 이름마다 로딩 순서에서 첫 일치를 찾아 70+적재 번호를 둔다
        for (int index = 0; index < MissionFortPlacementPatterns.Length; ++index)
        {
            int found = -1;
            // 로딩 순서에서 첫 일치를 찾는다
            for (int slot = 0; slot < order.Count; ++slot)
            {
                if (RiftTypeDefinition.AsciiEqual(order[slot], MissionFortPlacementPatterns[index]))
                {
                    found = slot;
                    break;
                }
            }

            if (found < 0)
            {
                throw new InvalidOperationException("미션 게임 배치 패턴 타입을 찾을 수 없다: " + MissionFortPlacementPatterns[index]);
            }

            state.Geometry.PatternTypes[index] = unchecked((uint)(RiftTypeTable.FirstAssetTypeNumber + found));
        }

        // 원문 540cb0의 초기 DWORD처럼 동맹 검사를 켠다
        state.Permission.UseAlliances = 1;
        // 강제 배치·충돌 genus·서버 판정은 같은 장기 전역에서 읽는다
        state.Placement.SharedForcePlacement = () => GameAux.MissionSettings[1];
        state.Collision.SharedIgnoredGenus = () => GameAux.ConstructionDisplaceGenusBox.Value;
        state.Collision.SharedServer = () => Gameplay.Authority.Server;
        var anchor = new PlayerPlacementAnchorState
        {
            GraphReady = _worldGraph is not null ? 1u : 0u,
            FenceType = 90,
            WindArcherType = 140,
            SharedFullDeck = () => Gameplay.FullDeckBox.Value,
        };
        var additional = new RawPostPopList();
        var contained = new ContainedFinderState();
        var data = new CanonPlacementPipelineData
        {
            Types = types,
            Frames = frames,
            Shapes = shapes,
            Hotspots = hotspots,
            Spots = spots,
            Islands = hash.BorrowEntries(0),
            Regions = _missionFortPlacementRegions,
        };
        var pipeline = new RawCanonPlacementPipeline(Pool, hash, data, TerrainBookkeeping, additional, contained, state);
        _missionFortPlacementFrames = frames;
        _missionFortPlacementHotspots = hotspots;
        _missionFortPlacementState = state;
        _missionFortPlacementAnchor = anchor;
        _missionFortPlacementAdditional = additional;
        _missionFortPlacementContained = contained;
        _missionFortPlacementData = data;
        _missionFortPlacementPipeline = pipeline;
    }

    /// <summary>조립한 같은 파이프라인을 빌린다. 조립하기 전에는 예외다.</summary>
    /// <returns>같은 월드의 실제 게임 배치 파이프라인이다.</returns>
    /// <remarks>2026-12-08 1.932에서 추가했다. 적재 Placement 몸체가 같은 인스턴스를 실행한다.</remarks>
    public RawCanonPlacementPipeline MissionFortPlacementPipeline => _missionFortPlacementPipeline ?? throw new InvalidOperationException("미션 게임 배치 파이프라인 미연결");

    /// <summary>적재 Cursor 몸체의 커서 장치를 같은 세션에 연결한다. 배치 판정은 미션 파이프라인으로 잇는다.</summary>
    /// <param name="placement">호출자가 미리 묶은 배치 장치다. 비어 있으면 세션 실제 MayPlace와 R6 명시 거부로 채운다.</param>
    /// <remarks>2026-12-08 1.934에서 R6 SL-9 (d) 적재 Cursor 본체용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3643행의 <c>cursor</c> 조립 가운데 배치 판정 갈래다.
    /// 원문 <c>game.placement.mayPlace</c>는 <c>MayPlaceGameplay</c>를 부르므로 같은 세션 파이프라인으로 잇고,
    /// 지역·입력·음향 갈래는 호출자·R6에서 잇는다.</remarks>
    public void BuildMissionFortCursorDevices(CursorPlacementHooks? placement = null)
    {
        // 배치 파이프라인이 없으면 커서 배치 판정을 연결하지 않는다
        _ = MissionFortPlacementPipeline;
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("미션 커서 장치의 실제 TYPE 미연결");
        CursorPlacementHooks actual = placement?.Copy() ?? new CursorPlacementHooks();
        actual.MayPlace ??= query => MayPlaceMissionFortGameplay(query) ? 1u : 0u;
        BuildCursorDevices(types, placement: actual);
    }

    /// <summary>현재 실제 전역·100개 섬을 읽은 뒤 원문 전체 MayPlace를 실행한다.</summary>
    /// <param name="query">판정할 실제 배치 질의다.</param>
    /// <returns>배치 가능하면 참이다.</returns>
    /// <remarks>2026-12-08 1.932에서 추가했다. 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3590~3600행의 <c>MayPlaceGameplay</c>다.
    /// 건설 확정 패턴 일치는 조립 값을 쓰고 실제 확정 장치 결선은 다음 묶음에서 잇는다.</remarks>
    public bool MayPlaceMissionFortGameplay(CanonPlacementQuery query)
    {
        if (_keepIsland?.HidesPlacement(query) == true) return false; // 21차 캠페인의 가려진 구역에는 놓지 못한다. 2026-12-29 DN 2.495
        // 조립한 파이프라인·상태·앵커가 없으면 판정하지 않는다
        CanonPlacementPipelineState state = _missionFortPlacementState ?? throw new InvalidOperationException("미션 게임 배치 파이프라인 미연결");
        RawCanonPlacementPipeline pipeline = _missionFortPlacementPipeline ?? throw new InvalidOperationException("미션 게임 배치 파이프라인 미연결");
        PlayerPlacementAnchorState anchor = _missionFortPlacementAnchor ?? throw new InvalidOperationException("미션 게임 배치 파이프라인 미연결");

        // 현재 실제 전역으로 같은 장기 상태를 갱신한다
        state.Placement.LocalPlayer = unchecked((int)MissionPlayer.BattleOwner);
        state.Permission.Editor = WorldGlobals.Editor;
        state.Permission.GraphReady = anchor.GraphReady;
        Array.Copy(Gameplay.PlayerRecords.Alliances, state.Permission.Alliances, state.Permission.Alliances.Length);
        state.Anchor.GraphReady = anchor.GraphReady;
        state.Anchor.InvalidGraph = anchor.InvalidGraph;
        state.Anchor.IgnoreRestrictions = anchor.IgnoreRestrictions;
        state.Anchor.FenceType = anchor.FenceType;
        state.Anchor.WindArcherType = anchor.WindArcherType;
        state.Anchor.SharedFullDeckSource = anchor.SharedFullDeckSource;
        state.Anchor.SharedFullDeck = anchor.SharedFullDeck;
        state.Anchor.GraphAssertion = anchor.GraphAssertion;
        state.Collision.ClientMode = Gameplay.Authority.Server ? 1u : 0u;
        state.Collision.IgnoredGenus = GameAux.ConstructionDisplaceGenusBox.Value;

        // 실제 100행의 현재 제한·존재만 읽으며 이전 미션의 사본을 사용하지 않는다
        ReadOnlySpan<byte> records = IslandRecords;
        state.Relations.IslandCount = BinaryPrimitives.ReadUInt32LittleEndian(records);
        // 100행을 순서대로 다시 읽는다
        for (int index = 0; index < _missionFortPlacementRegions.Length; ++index)
        {
            _missionFortPlacementRegions[index] = new CanonPlacementIslandRegion
            {
                Restricted = BinaryPrimitives.ReadUInt32LittleEndian(records[(4 + index * 32)..]),
                Exists = BinaryPrimitives.ReadUInt32LittleEndian(records[(8 + index * 32)..]),
            };
        }

        return pipeline.MayPlace(query);
    }
}
