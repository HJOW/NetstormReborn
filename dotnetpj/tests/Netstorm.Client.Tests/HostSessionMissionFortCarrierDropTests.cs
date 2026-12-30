using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Audio;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortCarrierDropTests, SpellAssets, AttackNames 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 적재 CarrierDrop 본체를 검사하는 클래스다.
// 2026-12-08 1.947에서 추가했다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 Load CarrierDrop 갈래와
// ClientHostGame.PrepareNativeCarrierDropWorld의 세션 연결 순서다.
// 생산 뒤 보상·취소·배치·집기·Drop 좌표·Drop의 순서 연결과 한 번 조립·호출자 묶음·적재 묶음 확인을 고정한다.
// 마나·사정거리·동맹·확정·요청·간헐천 장치는 커서·동맹·건설·간헐천 본체가 맡는다.
public sealed class HostSessionMissionFortCarrierDropTests
{
    /// <summary>실제 자산의 원본 표를 빌리는 표면 자산 owner다.</summary>
    private sealed class SpellAssets(IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions) : IRawSurfaceSpellAssetSource
    {
        /// <summary>실제 최초 TYPE 표다.</summary>
        public IReadOnlyList<OriginalTypeRecord> LoadedTypes { get; } = types;
        /// <summary>실제 자산 정의 목록이다.</summary>
        public IReadOnlyList<RiftTypeDefinition> Definitions { get; } = definitions;
    }

    /// <summary>같은 풀·게임의 표면·세션·장치로 운반물 설치 전에 묶는다.</summary>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types, IReadOnlyList<RiftTypeDefinition> Definitions, ClientConstructionGlobals Owner) BuildCarrierDropScene()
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
        session.Gameplay.Authority.Server = true;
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
        return (session, types, definitions, constructionOwner);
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

    /// <summary>펜스 진단·플레어 음향을 검사 대역으로 묶는다. 실제 소리 대신 순서 연결만 확인한다.</summary>
    private static MissionFortDevastationStatusHooks StatusDoubles()
    {
        return new MissionFortDevastationStatusHooks
        {
            FenceAssertion = (_, _, _) => { },
            FlareSound = (_, _, _, _) => { },
        };
    }

    /// <summary>자산 정의·효과음 조회·효과음을 검사 대역으로 묶는다. 실제 소리 대신 순서 연결만 확인한다.</summary>
    private static MissionFortDevastationEffectHooks EffectDoubles(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        return new MissionFortDevastationEffectHooks
        {
            Definitions = definitions,
            LookupSound = _ => 7u,
            EffectSound = (_, _, _, _, _, _) => { },
        };
    }

    /// <summary>번개 프레임·장치와 직접 타격 음향을 검사 대역으로 묶는다. 실제 표시 대신 순서 연결만 확인한다.</summary>
    private static MissionFortDevastationStrikeHooks StrikeDoubles()
    {
        return new MissionFortDevastationStrikeHooks
        {
            LightningFrame = new LightningFrameState(),
            LightningDevices = new LightningSystemHooks
            {
                Lifetime = new LightningLifetimeHooks { Reserve = _ => true, CreatePalette = () => 7u, BuildPalette = _ => { } },
                Frame = new LightningFrameHooks { Invalidate = (_, _, _, _) => { }, Line = (_, _, _, _, _) => { }, Sound = (_, _, _) => { } },
                Center = _ => (0f, 0f),
                Release = _ => { },
            },
            StrikeSound = (_, _) => { },
        };
    }

    /// <summary>자산 정의·파편 프레임·장치를 검사 대역으로 묶는다. 실제 표시 대신 순서 연결만 확인한다.</summary>
    private static MissionFortDevastationFlightHooks FlightDoubles(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        return new MissionFortDevastationFlightHooks
        {
            Definitions = definitions,
            ShrapnelFrame = new FieryTailFrameState(),
            ShrapnelDevices = new ShrapnelSystemHooks
            {
                Lifetime = new ShrapnelLifetimeHooks
                {
                    Reserve = _ => true,
                    Create = (_, _) => 0,
                    Pop = (_, _, _, _) => { },
                    Depend = (_, _) => { },
                    Capture = _ => new ConstructionVisualImage(),
                    Prepare = (_, _) => { },
                },
                Frame = new ShrapnelFrameHooks
                {
                    Reserve = _ => true,
                    Release = _ => { },
                    Invalidate = _ => { },
                    Pixel = _ => { },
                    RemoveForm = () => { },
                },
                Release = _ => { },
                DestroyUnpaired = _ => { },
            },
        };
    }

    /// <summary>실제 이름표 대신 토큰 0을 돌려주는 검사 대역이다. 소리 표 조립만 확인한다.</summary>
    private sealed class AttackNames : IRawSurfaceAttackSoundNames
    {
        /// <summary>실제 파일명과 무관하게 0 토큰을 돌려준다.</summary>
        public uint Lookup(string name) => 0;
    }

    /// <summary>이름표·위치음·정지·소리·벽시계를 검사 대역으로 묶는다. 실제 소리 대신 순서 연결만 확인한다.</summary>
    private static MissionFortDevastationSummonHooks SummonDoubles()
    {
        return new MissionFortDevastationSummonHooks
        {
            AttackNames = new AttackNames(),
            AttackSound = (_, _, _) => { },
            Paused = () => false,
            SoundHooks = new SoundProcessHooks
            {
                WallSeconds = () => 0,
                PlayLoopAt = (_, _, _, _) => 0,
                PlayOnceAt = (_, _, _, _, _) => 0,
                Play = (_, _, _, _, _, _) => 0,
                Stop = _ => { },
                IsPlaying = _ => 0,
            },
            WallSeconds = () => 0,
        };
    }

    /// <summary>설정·UI·입력·로그를 검사 대역으로 묶는다. 실제 화면 대신 순서 연결만 확인한다.</summary>
    private static MissionFortProductionHooks ProductionDoubles()
    {
        return new MissionFortProductionHooks
        {
            ConfigInt = _ => 0,
            Gump = _ => 0u,
            Handle = (_, _, _, _) => { },
            Command = (_, _, _) => { },
            Log = (_, _) => { },
        };
    }

    /// <summary>재정·입력 큐·Drop 표시를 검사 대역으로 묶는다. 실제 소리·입출력 대신 순서 연결만 확인한다.</summary>
    private static MissionFortCarrierDropHooks CarrierDropDoubles(ClientConstructionGlobals owner)
    {
        return new MissionFortCarrierDropHooks
        {
            Owner = owner,
            Financial = new ConstructionPlaceHooks
            {
                SendMoney = (_, _) => { },
                Format = (key, _) => key,
                TellOthers = (_, _) => { },
                TellPlayer = (_, _) => { },
                Tell = _ => { },
                SendReject = (_, _) => { },
            },
            PickupInput = new InputQueue(),
            Presentation = new CarrierDropPresentation
            {
                Popup = (_, _, _, _) => { },
                Queue = (_, _, _) => { },
                Select = (_, _, _) => { },
                Escape = (_, _, _) => { },
            },
        };
    }

    /// <summary>같은 장치에서는 Devastation 뒤에 보상·취소·배치·집기·Drop 좌표·Drop이 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsCarrierDropChainWithRealDevices()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner) = BuildCarrierDropScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions));
        session.BuildMissionFortDevastationSummonDevices(SummonDoubles());
        session.BuildMissionFortProductionDevices(ProductionDoubles());
        session.BuildMissionFortCarrierDropDevices(CarrierDropDoubles(owner));
        Assert.NotNull(session.WorldGemReward);
        Assert.NotNull(session.WorldConstructionFailure);
        Assert.NotNull(session.WorldConstructionPlace);
        Assert.NotNull(session.WorldCarrierPickup);
        Assert.NotNull(session.WorldCarrierDropPoint);
        Assert.NotNull(session.WorldCarrierDrop);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortCarrierDropDevices(CarrierDropDoubles(owner)));
    }

    /// <summary>생산 없이 운반물 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresProductionChainForCarrierDrop()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner) = BuildCarrierDropScene();
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortCarrierDropDevices(CarrierDropDoubles(owner)));
    }

    /// <summary>묵음 인자 없이 운반물 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresCarrierDropHooks()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner) = BuildCarrierDropScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions));
        session.BuildMissionFortDevastationSummonDevices(SummonDoubles());
        session.BuildMissionFortProductionDevices(ProductionDoubles());
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortCarrierDropDevices(null!));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortCarrierDropDevices(new MissionFortCarrierDropHooks { Financial = CarrierDropDoubles(owner).Financial, PickupInput = new InputQueue(), Presentation = new CarrierDropPresentation() }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortCarrierDropDevices(new MissionFortCarrierDropHooks { Owner = owner, PickupInput = new InputQueue(), Presentation = new CarrierDropPresentation() }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortCarrierDropDevices(new MissionFortCarrierDropHooks { Owner = owner, Financial = CarrierDropDoubles(owner).Financial, Presentation = new CarrierDropPresentation() }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortCarrierDropDevices(new MissionFortCarrierDropHooks { Owner = owner, Financial = CarrierDropDoubles(owner).Financial, PickupInput = new InputQueue() }));
    }

    /// <summary>적재 묶음의 CarrierDrop 몸체는 조립한 운반물 본체를 확인한다.</summary>
    [Fact]
    public void LoadHooksCarrierDropAssertsAssembledChain()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions, ClientConstructionGlobals owner) = BuildCarrierDropScene();
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.CarrierDrop!());
        Assert.Contains("CarrierDrop", error.Message);
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions));
        session.BuildMissionFortDevastationSummonDevices(SummonDoubles());
        session.BuildMissionFortProductionDevices(ProductionDoubles());
        session.BuildMissionFortCarrierDropDevices(CarrierDropDoubles(owner));
        hooks.CarrierDrop!();
    }
}
