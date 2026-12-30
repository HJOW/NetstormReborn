using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Core.Original;

// AGENTS 12차 스커미시의 월드 생성이다. 근거: cpppj RawCampaignSession.cpp의 BuildSkirmishWorld·ReadSkirmishTerritory.
namespace Netstorm.Client.Host;

/// <summary>스커미시 시작 섬 한 칸이다.</summary>
/// <param name="Fort">원본 d 폴더의 fort 이름이다.</param>
/// <param name="Territory">그 fort 안의 전투 영역 번호(0..19)다.</param>
/// <param name="Bytes">fort 파일 전체 내용이다.</param>
public sealed record SkirmishIslandSource(string Fort, int Territory, byte[] Bytes);

/// <summary>스커미시 월드를 만드는 계획이다.</summary>
/// <param name="Islands">소유자 1..N+1 순서의 시작 섬이다.</param>
/// <param name="Central">중앙섬 영역 기록 6바이트다.</param>
/// <param name="MapSize">맵 크기 옵션(0..3, 링 간격 3/4/5/6칸)이다.</param>
public sealed record SkirmishWorldPlan(IReadOnlyList<SkirmishIslandSource> Islands, byte[] Central, int MapSize);

/// <summary>제품의 한 게임 세션을 담당하는 부분 클래스다.</summary>
public sealed partial class HostSession
{
    /// <summary>스커미시 섬의 객체를 읽는 동안만 참이다. Fort stream 수명 관문을 연다.</summary>
    private bool _skirmishBuilding;

    /// <summary>빈 미션 월드에 중앙섬과 참가자별 시작 섬을 LAN 전투 규칙으로 만든다.</summary>
    /// <remarks>
    /// 사용법: 빈 fort의 미션 월드 적재 직후, 로컬 기술·AI 생성 앞에 한 번 부른다. 간헐천은 뒤이은 randGeysers가 만든다.
    /// 객체 소유자를 참가자로 두기 위해 네 모드를 잠시 끄고 예외가 나도 되돌린다. 2026-12-19 2.320에서 추가했다.
    /// </remarks>
    /// <param name="surface">미션이 빌린 같은 장기 Surface다.</param>
    /// <param name="plan">시작 계획이다.</param>
    /// <param name="types">같은 TYPE 표다.</param>
    /// <param name="conversion">fort TYPE 이름 변환의 장기 저장소다.</param>
    /// <param name="log">진단 기록이다.</param>
    public void BuildSkirmishWorld(ClientSurfaceGlobals surface, SkirmishWorldPlan plan, RiftTypeTable types,
        FortTypeConversionStorage conversion, Action<uint, string> log)
    {
        ArgumentNullException.ThrowIfNull(surface); ArgumentNullException.ThrowIfNull(plan); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(conversion); ArgumentNullException.ThrowIfNull(log);
        if (plan.Islands.Count is 0 or > 8) throw new ArgumentOutOfRangeException(nameof(plan), "스커미시 참가자 수 범위");
        var terrain = TerrainBinding ?? throw new InvalidOperationException("스커미시 지형 미설치");
        var popTypes = _terrainPopTypes ?? throw new InvalidOperationException("스커미시 TYPE 미설치");
        var state = _fortState ?? throw new InvalidOperationException("스커미시 직렬화 모드 미설치");
        if (_farmSingle is null || _fortFactory is null || _farmFrames is null)
            throw new InvalidOperationException("스커미시 배치·공장 미설치");

        // MP 전투 규칙: 맵 크기 옵션과 군도 밀도를 정한다. 참가자가 많으면 섬 기록 100개를 넘지 않게 낮춘다.
        BattleOptions[6] = (byte)Math.Clamp(plan.MapSize, 0, 3);
        int density = plan.Islands.Count > 4 ? 0 : 1;
        BattleOptions[7] = (byte)density;
        uint minimum = density == 0 ? 10u : 15u, maximum = density == 0 ? 30u : 35u;
        GameAux.ArchipelagoMinimumBox.Value = unchecked((int)minimum); GameAux.ArchipelagoMaximumBox.Value = unchecked((int)maximum);
        // 섬 비율 범위의 절반에서 난수 하나를 뽑는다.
        uint Sample() => Game.Next(maximum / 2 - minimum / 2) + minimum / 2;
        GameAux.ArchipelagoPercent = Sample() + Sample();
        if (plan.Islands.Count > 4) GameAux.ArchipelagoPercent = 5u + Game.Next(4u);

        bool savedMission = state.Mission, savedChaff = state.ChaffMode, savedLinks = surface.Storage.Links.Mission, savedModes = IslandModes.ChaffMode;
        // 단일 플레이어는 자신이 서버다. 미션 적재 중에는 아직 거짓이라 시작 섬의 객체 읽기를 건너뛰었다.
        bool savedBoss = Gameplay.Authority.Boss;
        Gameplay.Authority.Boss = true;
        state.Mission = false; state.ChaffMode = false; surface.Storage.Links.Mission = false; IslandModes.ChaffMode = false;
        _skirmishBuilding = true;
        try
        {
            TerrainGenerationInputs input = BuildTerrainGenerationInputs();
            input.Placement = (owner, record) => surface.Construction.PlayerBounds().Placement(owner, record);
            input.LogPercent = percent => log(0x1d, "Archipelago Percentage: " + percent.ToString(System.Globalization.CultureInfo.InvariantCulture));
            input.Growth = new() { Checking = new(() => AiChecking.Read()), Assertion = surface.Storage.AssertDisplay };
            terrain.BindGenerationInputs(TerrainFarm, input);
            var finish = new RawFortFinishOwner(Pool, popTypes, IslandResidences, IslandModes, new()
            {
                RegionBounds = terrain.Islands.Bounds, WallSeconds = surface.WallSeconds,
                Place = (random, request) => _farmSingle.Place(random, request),
                InvalidType = () => log(0x1d, "AddRandom: Invalid Type"),
            });
            finish.BindPlayerRecords(PlayerRecords);
            RawIslandPopulation population = CreateNativeIslandPopulation(surface, finish, null);
            var central = new RawCentralIsland(Pool, World, terrain.Islands, WorldFrames, () => GameAux.PuzzlePieceType,
                new(OwnerMode, Gameplay.Authority, GameAux, IslandModes), new()
                {
                    Assertion = (expression, line) => surface.Storage.AssertDisplay(expression, "\\Ns\\O\\Islandbuilder.cpp", line),
                    Placement = record => surface.Construction.PlayerBounds().OriginPlacement(record),
                    Generate = (builder, region) => terrain.GenerateOriginal(builder.Owner, builder.Bounds, region, Game, TerrainCrt,
                        BuildTerrainStampHooks(popTypes), (area, selected, quantity) => PlaceFarm(area, selected, quantity)),
                    Residence = population.Residence,
                    Partition = () => new RawIslandPartition(Pool, surface.Storage.Hash.BorrowEntries(0), WorldFrames, () => GameAux.TerrainType,
                        terrain.Islands, () => surface.WorldRedraw.Value = unchecked(surface.WorldRedraw.Value + 1),
                        sid => RawSquidRegion.GetSquidRegion(Pool, popTypes, sid, unchecked((uint)TerrainGlobals.NoRegion), TerrainDiagnostics.Region),
                        (sid, region) => RawSquidRegion.SetSquidRegion(Pool, popTypes, sid, region, unchecked((uint)TerrainGlobals.NoRegion), TerrainDiagnostics.Region)).Split(),
                    Graph = surface.Storage.GraphExecutor().Rebuild,
                    BuilderAssertion = reason => log(0x1d, "중앙섬 IslandBuilder 진단:" + reason), DecoderDiagnostics = TerrainDiagnostics.DecoderDiagnostics,
                });
            central.Build(plan.Central); // 섬 목록이 비어 있어야 하므로 중앙섬을 먼저 만든다.

            RawFortObjectLoad objects = BuildNativeFortObjectLoader(surface, state);
            var islandForts = new CampaignTemplateStorage(Templates.SerializationGlobals, Templates.SectionNamesOwner);
            var selected = new int[9];
            var islands = new RawBattleIsland(Pool, World, terrain.Islands, WorldFrames, () => GameAux.PuzzlePieceType, new()
            {
                Assertion = _ => surface.Storage.AssertDisplay("playerId != INVALID_PLAYER_ID", "\\Ns\\O\\Islandbuilder.cpp", 0x10f),
                Territory = (owner, records) => ReadSkirmishTerritory(islandForts, owner, selected[owner], records),
                Placement = (owner, record) => surface.Construction.PlayerBounds().Placement(unchecked((int)owner), record),
                Region = (owner, region) => BinaryPrimitives.WriteUInt32LittleEndian(PlayerRecords.AsSpan(checked((int)owner * 180 + 0x78), 4), region),
                Generate = (builder, region) => terrain.GenerateOriginal(builder.Owner, builder.Bounds, region, Game, TerrainCrt,
                    BuildTerrainStampHooks(popTypes), (area, farmRegion, quantity) => PlaceFarm(area, farmRegion, quantity)),
                Boss = () => Gameplay.Authority.Boss,
                Objects = (owner, first, end) => ReadFortObjectStreams(objects, owner, conversion, first, end, islandForts),
                Graph = surface.Storage.GraphExecutor().Rebuild,
                BuilderAssertion = reason => log(0x1d, "전투섬 IslandBuilder 진단:" + reason), DecoderDiagnostics = TerrainDiagnostics.DecoderDiagnostics,
            });
            // 참가자마다 자기 시작 섬 fort를 지역 Template에 싣고 전투섬을 만든 뒤 반납한다.
            for (uint owner = 1; owner <= plan.Islands.Count; owner++)
            {
                SkirmishIslandSource source = plan.Islands[(int)owner - 1];
                FortTemplate fort = FortTemplate.Parse(source.Bytes, types);
                islandForts.InstallFile(owner, fort, source.Bytes, "\\D\\" + source.Fort + ".FORT", types.Types.Count);
                selected[owner] = source.Territory;
                try
                {
                    islands.Build(owner);
                }
                catch (Exception exception)
                {
                    throw new InvalidOperationException($"스커미시 시작 섬 owner={owner} fort={source.Fort} territory={source.Territory}: {exception.Message}", exception);
                }
                islandForts.Clear(owner);
            }
        }
        finally
        {
            _skirmishBuilding = false;
            Gameplay.Authority.Boss = savedBoss;
            state.Mission = savedMission; state.ChaffMode = savedChaff; surface.Storage.Links.Mission = savedLinks; IslandModes.ChaffMode = savedModes;
        }
    }

    /// <summary>지역 Template의 영역 표를 읽고 고른 영역만 전투섬(플래그 4)이 되게 한다.</summary>
    /// <remarks>cpppj ReadSkirmishTerritory와 같이 범위 밖 번호는 표를 그대로 둔다.</remarks>
    private void ReadSkirmishTerritory(CampaignTemplateStorage storage, uint slot, int choice, Span<byte> records)
    {
        RawFortWorldLoad.ReadTerritory(Pool.Edition, slot, records,
            () => _islandLoadingDepth.Value, value => _islandLoadingDepth.Value = value, new()
            {
                TemplatePresent = storage.HasManager, Territory = storage.SelectTerritory,
                Assertion = reason => throw new InvalidOperationException("스커미시 Territory 원문 진단:" + reason),
            });
        if (choice is < 0 or >= 20) return;
        // 모든 영역의 전투 표지를 끄고 고른 영역만 켠다.
        for (int index = 0; index < 20; index++) records[index * 6 + 1] &= unchecked((byte)~4);
        records[choice * 6 + 1] |= 4;
    }
}
