using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortBuilderTests, SpellAssets 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 적재 Builder 본체를 검사하는 클래스다.
// 2026-12-08 1.948에서 추가했다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 Load Builder 갈래와
// ClientHostGame.PrepareNativeBuilderWorld의 세션 연결 순서다.
// 에너지·취소·배치·건설 운반의 순서 연결과 한 번 조립·호출자 묶음·적재 묶음 확인을 고정한다.
public sealed class HostSessionMissionFortBuilderTests
{
    /// <summary>실제 자산의 원본 표를 빌리는 표면 자산 owner다.</summary>
    private sealed class SpellAssets(IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions) : IRawSurfaceSpellAssetSource
    {
        /// <summary>실제 최초 TYPE 표다.</summary>
        public IReadOnlyList<OriginalTypeRecord> LoadedTypes { get; } = types;
        /// <summary>실제 자산 정의 목록이다.</summary>
        public IReadOnlyList<RiftTypeDefinition> Definitions { get; } = definitions;
    }

    /// <summary>같은 풀·게임의 표면·세션·장치로 건설 운반 설치 전에 묶는다.</summary>
    private static (HostSession Session, ClientSurfaceGlobals Surface, IReadOnlyList<OriginalTypeRecord> Types, IReadOnlyList<RiftTypeDefinition> Definitions, ClientConstructionGlobals Owner) BuildBuilderScene()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var random = new GameRandom(1);
        var game = new ClientGameplayGlobals();
        game.Authority.Server = true;
        var local = new ClientLocalStateGlobals(game, new AmbientSoundState());
        var kernel = new Kernel();
        var surfaceSp = new ClientSpGlobals(new GameRandom(17), new UIntBox { Value = 1 }, new UIntBox(), () => 1760000000);
        surfaceSp.Store.Initialize();
        var serializationGlobals = new FortSerializationGlobals();
        var templates = new CampaignTemplateStorage(serializationGlobals);
        var surface = new ClientSurfaceGlobals(game, new ClientClockGlobals(local), kernel, () => 0,
            new RawSurfaceTransmissionDevices { Broadcast = _ => { }, Connected = _ => false, Send = (_, _) => { } },
            owner =>
            {
                owner.Storage.BindSerializationGlobals(serializationGlobals);
                owner.Storage.BindGumpType(game.GumpFormTypeBox);
                owner.Storage.BindProcessDevices(new RawSurfaceProcessDevices { Selected = () => 0, ClearSelection = () => { } });
                owner.Storage.BindDisplayDevices(new RawSurfaceDisplayBindings { View = () => new SquidDisplayView(), Suppressed = () => false, Invalidate = (_, _) => { } });
                owner.Storage.BindRewardDevices(new RawSurfaceRewardDevices { Sp = surfaceSp.Store, Editor = game.World.EditorBox, RefreshSp = () => { }, CreditWallet = (_, _) => { } });
                owner.Storage.BindDeletionDevices(new RawSurfaceDeletionDevices { RememberPlacement = (_, _, _) => { }, UnitLost = _ => { } });
                owner.Storage.BindPostPopDevices(new SquidPostPopDevices { AiNotice = (_, _, _) => { }, LocalOwner = () => game.Player.BattleOwner, RecheckSelection = () => throw new InvalidOperationException("예상 밖 선택 갱신") });
                owner.BindPlayerRecords(game.PlayerRecords);
                owner.Storage.BindContentDevices(new RawSurfaceContentDevices { Cursor = game.Cursor.PreviewBox, LocalOwner = game.Player.BattleOwnerBox, ContentType = game.ContentFormTypeBox,
                    Effects = new ContentLifetimeHooks { CancelCursor = () => game.Cursor.Preview = 0, LocalNotice = _ => { }, RemoteNotice = _ => { }, Sound = (_, _) => { } } });
                owner.BindNativeDamageableDevices(_ => { });
            });
        var session = new HostSession(kernel, random, new CrtRandom(), sharedGameplay: surface.Gameplay, pool: surface.Storage.Pool, sharedSurface: surface, sharedTemplates: templates);
        session.MissionPlayer.PlayerKnown = 1;
        session.MissionPlayer.BattleOwner = 1;
        surface.Storage.BindResourceDevices(new RawSurfaceResourceDevices
        {
            Random = () => session.Game,
            CarrierCheck = session.CheckCarrierPostPop,
            DamageableRegular = session.HandleDamageableResourceRegular,
            StartConstruction = session.StartResourceConstruction,
            Destroy = session.DestroyResourceObject,
            CarrierRegular = session.HandleCarrierResourceRegular,
            GeyserRegistration = (_, _) => throw new InvalidOperationException("예상 밖 간헐천 등록"),
        });
        surface.BindNativeGemRewardDevices(session.Game);
        ClientConstructionGlobals constructionOwner = surface.Construction;
        constructionOwner.BindPlayerBounds(game);
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
        session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        byte[] shpRaw = startup.Files.ReadAllBytes("d/_shapes.shp");
        var builtShapes = TerrainDisplayShapes.Build(definitions, new ShapeDatabase(shpRaw));
        surface.Storage.InitializeAssetTables(table.Types, session.WorldFrames, builtShapes, new SpellAssets(table.Types, definitions));
        IReadOnlyList<OriginalTypeRecord> types = surface.Storage.Types;
        List<SquidDisplayShape> shapes = surface.Storage.Shapes;
        session.BuildTerrainPopDevices(types, shapes);
        session.BuildFortObjectDevices(types, session.WorldFrames);
        session.BuildIslandPostPopDevices(types, session.WorldFrames);
        session.BuildPlayerWorldHooks();
        session.BuildTerrainBinding(types, session.TerrainDiagnostics, new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => { },
            Assertion = _ => { },
        });
        session.BindSpReseed(() => 0x12345678u);
        session.Sp.BindTrackingOffset(new IntBox());
        return (session, surface, types, definitions, constructionOwner);
    }

    /// <summary>화면·음향 장치를 검사 대역으로 묶는다. 실제 표시는 그리지 않고 순서 연결만 확인한다.</summary>
    private static MissionFortBuildingHooks BuildingDoubles()
    {
        return new MissionFortBuildingHooks
        {
            BurningFrame = new BurningFrameState(),
            BurningPalette = new BurningDrawPalette(),
            BurningFrameNumber = () => 100u,
            BurningHooks = new BurningSystemHooks
            {
                Visual = new BurningVisualHooks { Reserve = _ => true, CreatePalette = () => 7u, Gradient = (_, _, _, _) => { }, BuildPalette = _ => { } },
                Frame = new BurningFrameHooks { Capture = _ => throw new InvalidOperationException("호출 금지"), StopSound = _ => { } },
                Invalidate = _ => { },
                Clip = () => new DisplayRect(0, 0, 0, 0),
                Pixel = (_, _, _) => { },
                Release = _ => { },
            },
            DamageLog = (_, _) => { },
            WallSeconds = () => 100.0,
            RemoveWarning = () => { },
            WarningSound = () => { },
            WarningText = () => { },
            ConstructionFrame = new ConstructionFrameState(),
            ConstructionPalette = new ConstructionFramePalette(),
            ConstructionVisual = new ConstructionVisualHooks { Reserve = _ => true, Attach = (_, _) => { }, CreatePalette = () => 3u, Gradient = (_, _, _, _) => { }, BuildPalette = _ => { }, Capture = _ => throw new InvalidOperationException("호출 금지"), ReleaseParticles = () => { } },
            ConstructionHooks = new ConstructionFrameHooks { Invalidate = _ => { }, Draw = _ => { }, Kill = _ => { } },
            ProgressDevices = new ConstructionProcessHooks
        {
            Attach = (_, _, _, _) => null,
            LoadSound = _ => 0u,
            ReserveSound = () => true,
            AttachSound = (_, _, _, _) => { },
            Refresh = () => { },
            ReadySound = _ => 0u,
            Play = _ => { },
            PlayAt = (_, _, _, _) => { },
        },
        };
    }

    /// <summary>같은 풀·TYPE의 실제 입력 이름 장치다. 언어는 0이며 치환은 그대로 둔다.</summary>
    private static RawSquidName SquidNames(HostSession session, IReadOnlyList<OriginalTypeRecord> types) =>
        new(session.Pool, types, new() { Language = () => 0, Substitute = text => text.ToArray() });

    /// <summary>의식·수송·경로를 같은 세션의 실제 운동 부모로 묶는다. 경로 검색 대여도 함께 연결한다.</summary>
    private static void BuildMotionChain(HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        session.BuildDaisRegularDevices(types);
        session.BindSquidPacketDevices(surface.Storage, SquidNames(session, types), new());
        session.BuildMissionFortMotionDevices(definitions, session.BuildMotionRootEffects(definitions));
    }

    /// <summary>재정 장치를 검사 대역으로 묶는다. 실제 통지 대신 순서 연결만 확인한다.</summary>
    private static ConstructionPlaceHooks FinancialDoubles()
    {
        return new ConstructionPlaceHooks
        {
            SendMoney = (_, _) => { },
            Format = (key, _) => key,
            TellOthers = (_, _) => { },
            TellPlayer = (_, _) => { },
            Tell = _ => { },
            SendReject = (_, _) => { },
        };
    }

    /// <summary>건설 owner·재정·자산을 검사 대역으로 묶는다. 실제 화면 대신 순서 연결만 확인한다.</summary>
    private static MissionFortBuilderHooks BuilderDoubles(ClientConstructionGlobals owner, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        return new MissionFortBuilderHooks
        {
            Owner = owner,
            Financial = FinancialDoubles(),
            Definitions = definitions,
        };
    }

    /// <summary>같은 장치에서는 운동 뒤에 에너지·취소·배치·건설 운반이 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsBuilderChainWithRealDevices()
    {
        (HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner) = BuildBuilderScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        BuildMotionChain(session, surface, types, definitions);
        session.BuildMissionFortBuilderDevices(BuilderDoubles(owner, definitions));
        Assert.NotNull(session.WorldGemReward);
        Assert.NotNull(session.EnergySupply);
        Assert.NotNull(session.WorldConstructionFailure);
        Assert.NotNull(session.WorldConstructionPlace);
        Assert.NotNull(session.WorldConstructionBuilder);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortBuilderDevices(BuilderDoubles(owner, definitions)));
    }

    /// <summary>운동 없이 건설 운반 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresMotionChainForBuilder()
    {
        (HostSession session, _, _, IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner) = BuildBuilderScene();
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortBuilderDevices(BuilderDoubles(owner, definitions)));
    }

    /// <summary>묶음 인자 없이 건설 운반 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresBuilderHooks()
    {
        (HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner) = BuildBuilderScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        BuildMotionChain(session, surface, types, definitions);
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortBuilderDevices(null!));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortBuilderDevices(new MissionFortBuilderHooks { Financial = FinancialDoubles(), Definitions = definitions }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortBuilderDevices(new MissionFortBuilderHooks { Owner = owner, Definitions = definitions }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortBuilderDevices(new MissionFortBuilderHooks { Owner = owner, Financial = FinancialDoubles() }));
    }

    /// <summary>적재 묶음의 Builder 몸체는 조립한 건설 운반 본체를 확인한다.</summary>
    [Fact]
    public void LoadHooksBuilderAssertsAssembledChain()
    {
        (HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner) = BuildBuilderScene();
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.Builder!());
        Assert.Contains("Builder", error.Message);
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        BuildMotionChain(session, surface, types, definitions);
        session.BuildMissionFortBuilderDevices(BuilderDoubles(owner, definitions));
        hooks.Builder!();
    }

    /// <summary>Dais 부모 슬롯을 할당하고 가상표·타입을 채운다.</summary>
    /// <param name="session">피해 사슬이 연결된 세션이다.</param>
    /// <returns>채운 Dais 부모 번호다.</returns>
    private static int PrepareDaisSid(HostSession session)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Fill(0);
        Put(raw, 0, 0x00507950u);
        raw[RawSidPool.TypeOffset] = 165;
        return sid;
    }

    /// <summary>값을 리틀 엔디언으로 슬롯에 쓴다.</summary>
    /// <param name="bytes">대상 슬롯 바이트다.</param>
    /// <param name="offset">쓰기 시작 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    private static void Put(Span<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes[offset..], value);

    /// <summary>룬 부모 슬롯을 할당하고 가상표·타입을 채운다. 2.039에서 추가했다.</summary>
    /// <param name="session">룬 장치가 연결된 세션이다.</param>
    /// <returns>채운 룬 부모 번호다.</returns>
    private static int PrepareRuneSid(HostSession session)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Fill(0);
        Put(raw, 0, 0x005075d8u);
        raw[RawSidPool.TypeOffset] = 166;
        return sid;
    }

    /// <summary>표식된 가짜 부족 좌표를 센다. 2.042에서 추가했다.</summary>
    /// <param name="session">가짜 부족 장치가 연결된 세션이다.</param>
    /// <returns>살아 있는 104번 표식 수다.</returns>
    private static int CountDryMarkers(HostSession session)
    {
        int found = 0;
        // 객체 풀을 훑어 소유 값 93인 104번 타입 표식의 수를 센다.
        for (int sid = 1; sid < session.Pool.Capacity; sid++)
        {
            ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
            if ((raw[RawSidPool.StateOffset] & RawSidPool.FreeBit) == 0 && raw[RawSidPool.TypeOffset] == 104
                && (raw[12] | (raw[13] << 8)) == 93)
            {
                found++;
            }
        }

        return found;
    }

    /// <summary>가짜 부족 표식 정리는 같은 풀의 표식을 실제 삭제로 지운다.</summary>
    /// <remarks>2026-12-13 2.042에서 R4-4 잔여 연결 가짜 표식 월드 수명 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2992~2993행의 탐색·가짜 조립이다.
    /// Mark로 남긴 표식이 ClearMarkers 뒤에 풀에서 사라짐을 고정한다.</remarks>
    [Fact]
    public void BuilderFakeDryClearMarkersRemovesMarkedSids()
    {
        (HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, _) = BuildBuilderScene();
        session.BuildRegionOwnershipDevices(types, () => 1u);
        session.BindSquidPacketDevices(surface.Storage, new RawSquidName(session.Pool, types, new() { Language = () => 0, Substitute = text => text.ToArray() }), new());
        session.BuildWorldDeletionRootDevices();
        Assert.Equal(0, CountDryMarkers(session));
        session.AiDryGeometry.Mark(new RawPathPoint(128f, 128f));
        Assert.Equal(1, CountDryMarkers(session));
        session.AiDryGeometry.ClearMarkers();
        Assert.Equal(0, CountDryMarkers(session));
    }

    /// <summary>적재 사슬의 룬 후처리는 소유 Dais의 건설을 시작한다.</summary>
    /// <remarks>2026-12-13 2.039에서 R4-4 잔여 연결 룬 건설 시작용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignRitual.inc 93행의 rune startConstruction 조립이다.
    /// flags 2의 룬 후처리 가상 분배가 소유 Dais 조회·건설 시간(제단 없어 10초) 뒤 같은 진행 본체의 건설 프로세스를 부모에 부착함을 고정한다. 표시 캡처는 검사 대역의 8×8 예비로 대신한다.
    /// Dais는 후처리 분배 대상이 아니라 Pop으로 등록할 수 없으므로, 찾기가 읽는 공간 해시에만 RawSquidPopParent.Run의 버킷 연결과 같은 방식으로 직접 등록한다.</remarks>
    [Fact]
    public void BuilderDamageChainStartsRuneConstruction()
    {
        (HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, _) = BuildBuilderScene();
        MissionFortBuildingHooks doubles = BuildingDoubles();
        doubles.ConstructionVisual.Capture = _ => new ConstructionVisualImage { Width = 8, Height = 8, HotspotX = 4, HotspotY = 4, Pixels = new byte[64] };
        session.BuildMissionFortBuildingDevices(doubles);
        BuildMotionChain(session, surface, types, definitions);
        int dais = PrepareDaisSid(session);
        Span<byte> draw = session.Pool.AllocatedBytes(dais);
        BinaryPrimitives.WriteSingleLittleEndian(draw[14..], 128f);
        BinaryPrimitives.WriteSingleLittleEndian(draw[18..], 128f);
        ref ushort head = ref session.TerrainPopHash!.Bucket(0, 128f, 128f);
        BinaryPrimitives.WriteUInt16LittleEndian(draw[4..], head);
        head = unchecked((ushort)dais);
        int rune = PrepareRuneSid(session);
        Span<byte> rraw = session.Pool.AllocatedBytes(rune);
        BinaryPrimitives.WriteSingleLittleEndian(rraw[14..], 128f);
        BinaryPrimitives.WriteSingleLittleEndian(rraw[18..], 128f);
        session.TerrainPostPop.PostPopVirtual(rune, 2);
        bool started = false;
        // 커널의 프로세스를 훑어 룬에 대한 건설 프로세스가 시작됐는지 찾는다.
        for (uint pid = 1; pid <= session.Kernel.Capacity(); pid++)
        {
            if (session.Kernel.Get(pid) is ConstructionProcess process && process.Parent() == rune && process.BelongsTo(session.WorldConstructionProgress))
            {
                started = true;
                break;
            }
        }
        Assert.True(started);
    }

    /// <summary>적재 사슬의 피해 분배는 Dais 지면 사건을 HP까지 처리한다.</summary>
    /// <remarks>2026-12-13 2.037에서 R4-4 잔여 연결 Dais 자산 HP 분배용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 1558~31행의 asset regular hitPoints 조립이다.
    /// 지면 충돌·HP 분배·일반 피격·파괴가 같은 세션 본체로 이어져 6699가 -1을 돌려줌을 고정한다.</remarks>
    [Fact]
    public void BuilderDamageChainHandlesDaisGroundEvent()
    {
        (HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, _) = BuildBuilderScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        BuildMotionChain(session, surface, types, definitions);
        session.BuildGunImpactDevices((_, _) => { });
        int sid = PrepareDaisSid(session);
        RegularHandler? handler = session.PlayerProcesses.Regular();
        Assert.NotNull(handler);
        Assert.Equal(-1.0f, handler(sid, 6699, 0, 0.7f));
    }

    /// <summary>옆 건물이 부서질 때 예약되는 피해(6699)는 제네레이터처럼 고유 정기가 없는 건물의 HP도 줄인다.</summary>
    /// <param name="table">공통 피해 부모를 쓰는 10.78 가상표다.</param>
    /// <param name="type">그 가상표를 쓰는 TYPE 번호다.</param>
    /// <remarks>2026-12-25 2.469에서 추가했다. 이전에는 워크샾·신전·제단만 처리하고 나머지는 예약된 피해를 버렸다.
    /// 근거: cpppj RawCampaignSession.cpp 1809행과 CampaignDamageableRegularTables.inc다.</remarks>
    [Theory]
    [InlineData(0x00501ea0u, 75)]
    [InlineData(0x00501ea0u, 77)]
    [InlineData(0x0050ea08u, 79)]
    [InlineData(0x0050e940u, 78)]
    [InlineData(0x0050b6e8u, 128)]
    public void BuilderDamageChainHandlesCommonDamageableTables(uint table, byte type)
    {
        (HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, _) = BuildBuilderScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        BuildMotionChain(session, surface, types, definitions);
        session.BuildGunImpactDevices((_, _) => { });
        int sid = PrepareDaisSid(session);
        Put(session.Pool.AllocatedBytes(sid), 0, table);
        session.Pool.AllocatedBytes(sid)[RawSidPool.TypeOffset] = type;
        Put(session.Pool.AllocatedBytes(sid), 26, 700u);
        RegularHandler handler = session.PlayerProcesses.Regular() ?? throw new InvalidOperationException("정기 분배기 없음");
        // 소유자 2가 준 피해 400이다. 상위 WORD가 소유자, 하위 WORD가 피해량이다.
        Assert.Equal(0.0f, handler(sid, 6699, 0x20000u + 400u, 0.7f));
        Assert.Equal(300u, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(sid)[26..]));
        // 표 밖의 사건은 앞처럼 payload를 그대로 돌려준다.
        Assert.Equal(0.7f, handler(sid, 0x7777, 0, 0.7f));
    }

    /// <summary>적재 사슬의 건설 재시도는 부착 조회 뒤 건설 진행 시작까지 이어진다.</summary>
    /// <remarks>2026-12-13 2.038에서 R4-4 잔여 연결 Dais 자산 부착 조회·건설 시작용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignAssetBindings.cpp 169행의 findAttached 조립과 RawCampaignSession.cpp 33~35행의 startConstruction 조립이다.
    /// abstract 표시가 선 건설 재시도가 내용물 조회(비어 있음)를 거쳐 진행 시작까지 이어져 0을 돌려줌을 고정한다.
    /// 표시 캡처는 검사 대역의 8×8 예비(RawShapeToBuffer 예비와 같은 크기)로 대신한다.</remarks>
    [Fact]
    public void BuilderDamageChainHandlesDaisConstructionRetry()
    {
        (HostSession session, ClientSurfaceGlobals surface, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, _) = BuildBuilderScene();
        MissionFortBuildingHooks doubles = BuildingDoubles();
        doubles.ConstructionVisual.Capture = _ => new ConstructionVisualImage { Width = 8, Height = 8, HotspotX = 4, HotspotY = 4, Pixels = new byte[64] };
        session.BuildMissionFortBuildingDevices(doubles);
        BuildMotionChain(session, surface, types, definitions);
        int sid = PrepareDaisSid(session);
        int extra = session.Pool.Edition == OriginalEdition.Patch1078 ? 40 : 35;
        session.Pool.AllocatedBytes(sid)[extra] |= 1;
        RegularHandler? handler = session.PlayerProcesses.Regular();
        Assert.NotNull(handler);
        Assert.Equal(0.0f, handler(sid, 6700, 0, 0.7f));
    }
}
