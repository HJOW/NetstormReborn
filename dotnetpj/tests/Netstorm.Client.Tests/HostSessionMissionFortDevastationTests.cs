using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Audio;
using Netstorm.Client.Host;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortDevastationTests, SpellAssets, AttackNames 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 적재 Devastation 본체 가운데 표적 사슬을 검사하는 클래스다.
// 2026-12-08 1.938에서 추가했다.
// 근거: cpppj src/client/RawCampaignDevastation.inc의 표적·자격 본체다.
// Dais 정기·주변 반응·다리 사건·충돌·주문 표적·폭발의 순서 연결과 한 번 조립 계약을 고정한다.
// 2026-12-08 1.939에서 상태 주문·활성화 본체 연결을 같은 파일에 이었다.
// 플레어·상태·활성화의 순서 연결과 한 번 조립·호출자 묶음 계약을 고정한다.
// 2026-12-08 1.940에서 주문 정기·효과·치유 본체 연결을 같은 파일에 이었다.
// 정기·효과·치유(힐·하드너)의 순서 연결과 한 번 조립·호출자 묶음 계약을 고정한다.
// 2026-12-08 1.941에서 트리즌·Meltdown 본체 연결을 같은 파일에 이었다.
// 트리즌·Meltdown의 순서 연결과 한 번 조립·호출자 묶음 계약을 고정한다. 요청 송신은 R11이다.
// 2026-12-08 1.942에서 번개·직접 타격 본체 연결을 같은 파일에 이었다.
// 번개 표시·직접 타격의 순서 연결과 한 번 조립·호출자 묶음 계약을 고정한다.
// 2026-12-08 1.943에서 총 표적·파편 본체 연결을 같은 파일에 이었다.
// 총 표적·파편의 순서 연결과 한 번 조립·호출자 묶음 계약을 고정한다.
// 2026-12-08 1.944에서 비행·소환 본체 연결을 같은 파일에 이었다.
// 비행·후처리·소환(Wind·맨 오 워)의 순서 연결과 한 번 조립·호출자 묶음 계약을 고정한다.
// 2026-12-08 1.945에서 적재 `Load`의 Devastation 몸체를 뒤집었다.
// 묶음 확인이 여덟 묶음 조립을 확인하고 미조립이면 Devastation 문구로 거부한다.
public sealed class HostSessionMissionFortDevastationTests
{
    /// <summary>실제 자산의 원본 표를 빌리는 표면 자산 owner다.</summary>
    private sealed class SpellAssets(IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions) : IRawSurfaceSpellAssetSource
    {
        /// <summary>실제 최초 TYPE 표다.</summary>
        public IReadOnlyList<OriginalTypeRecord> LoadedTypes { get; } = types;
        /// <summary>실제 자산 정의 목록이다.</summary>
        public IReadOnlyList<RiftTypeDefinition> Definitions { get; } = definitions;
    }

    /// <summary>같은 풀·게임의 표면·세션·장치로 표적 사슬 설치 전에 묶는다.</summary>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types, IReadOnlyList<RiftTypeDefinition> Definitions) BuildDevastationScene()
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
        return (session, types, definitions);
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

    /// <summary>같은 장치에서는 표적 사슬이 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsTargetingChainWithRealDevices()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        Assert.NotNull(session.WorldDudeNotice);
        Assert.NotNull(session.WorldBridgeEvents);
        Assert.NotNull(session.WorldBombTargets);
        Assert.NotNull(session.WorldBombBlast);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationTargetingDevices(definitions));
    }

    /// <summary>섬 바인딩 없이 표적 사슬은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresDevices()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(new HostStartupScene(data).Files);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationTargetingDevices(definitions));
    }

    /// <summary>다른 정의 목록으로는 표적 사슬이 같은 실제 자산 정의를 요구한다.</summary>
    [Fact]
    public void RejectsMismatchedDefinitions()
    {
        (HostSession session, _, _) = BuildDevastationScene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(new HostStartupScene(data).Files);
        Assert.Throws<System.ArgumentException>(() => session.BuildMissionFortDevastationTargetingDevices(new List<RiftTypeDefinition>(definitions)));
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

    /// <summary>같은 장치에서는 표적 사슬 뒤에 플레어·상태·활성화가 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsStatusChainWithRealDevices()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        Assert.NotNull(session.WorldFlare);
        Assert.NotNull(session.WorldBombStatusState);
        Assert.NotNull(session.WorldBombTimerType);
        Assert.NotNull(session.WorldBombActivation);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStatusDevices(StatusDoubles()));
    }

    /// <summary>표적 사슬 없이 상태·활성화 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresTargetingChain()
    {
        (HostSession session, _, _) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStatusDevices(StatusDoubles()));
    }

    /// <summary>묶음 인자 없이 상태·활성화 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresStatusHooks()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortDevastationStatusDevices(null!));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStatusDevices(new MissionFortDevastationStatusHooks { FlareSound = (_, _, _, _) => { } }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStatusDevices(new MissionFortDevastationStatusHooks { FenceAssertion = (_, _, _) => { } }));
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

    /// <summary>같은 장치에서는 상태·활성화 뒤에 정기·효과·치유가 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsEffectChainWithRealDevices()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        Assert.NotNull(session.WorldBombRegularState);
        Assert.NotNull(session.WorldBombEffect);
        Assert.NotNull(session.WorldBombEffectState);
        Assert.NotNull(session.WorldBombEffectTypes);
        Assert.NotNull(session.WorldGunTargetState);
        Assert.NotNull(session.WorldHealBurstType);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions)));
    }

    /// <summary>상태·활성화 없이 정기·효과·치유 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresStatusChain()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions)));
    }

    /// <summary>묶음 인자 없이 정기·효과·치유 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresEffectHooks()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortDevastationEffectDevices(null!));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationEffectDevices(new MissionFortDevastationEffectHooks { LookupSound = _ => 7u, EffectSound = (_, _, _, _, _, _) => { } }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationEffectDevices(new MissionFortDevastationEffectHooks { Definitions = definitions, EffectSound = (_, _, _, _, _, _) => { } }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationEffectDevices(new MissionFortDevastationEffectHooks { Definitions = definitions, LookupSound = _ => 7u }));
    }

    /// <summary>같은 장치에서는 효과 뒤에 트리즌·Meltdown이 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsTailChainWithRealDevices()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        Assert.NotNull(session.WorldBombTreason);
        Assert.NotNull(session.WorldMeltdown);
        Assert.NotNull(session.WorldMeltdownState);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } }));
    }

    /// <summary>효과 없이 트리즌·Meltdown 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresEffectChainForTail()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } }));
    }

    /// <summary>묶음 인자 없이 트리즌·Meltdown 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresTailHooks()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortDevastationTailDevices(null!));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks()));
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

    /// <summary>같은 장치에서는 꼬리 뒤에 번개·타격이 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsStrikeChainWithRealDevices()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        Assert.NotNull(session.WorldLightning);
        Assert.NotNull(session.WorldBombStrike);
        Assert.NotNull(session.WorldBombStrikeState);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles()));
    }

    /// <summary>꼬리 없이 번개·타격 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresTailChainForStrike()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles()));
    }

    /// <summary>묶음 인자 없이 번개·타격 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresStrikeHooks()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortDevastationStrikeDevices(null!));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStrikeDevices(new MissionFortDevastationStrikeHooks { LightningDevices = StrikeDoubles().LightningDevices, StrikeSound = (_, _) => { } }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStrikeDevices(new MissionFortDevastationStrikeHooks { LightningFrame = new LightningFrameState(), StrikeSound = (_, _) => { } }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationStrikeDevices(new MissionFortDevastationStrikeHooks { LightningFrame = new LightningFrameState(), LightningDevices = StrikeDoubles().LightningDevices }));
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

    /// <summary>같은 장치에서는 타격 뒤에 총 표적·파편이 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsFlightChainWithRealDevices()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions));
        Assert.NotNull(session.WorldGunTarget);
        Assert.NotNull(session.WorldGunTargetTypes);
        Assert.NotNull(session.WorldGunMode);
        Assert.NotNull(session.WorldShrapnel);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions)));
    }

    /// <summary>꼬리 없이 총 표적·파편 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresTailChainForFlight()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions)));
    }

    /// <summary>묶음 인자 없이 총 표적·파편 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresFlightHooks()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortDevastationFlightDevices(null!));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationFlightDevices(new MissionFortDevastationFlightHooks { ShrapnelFrame = new FieryTailFrameState(), ShrapnelDevices = FlightDoubles(definitions).ShrapnelDevices }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationFlightDevices(new MissionFortDevastationFlightHooks { Definitions = definitions, ShrapnelDevices = FlightDoubles(definitions).ShrapnelDevices }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationFlightDevices(new MissionFortDevastationFlightHooks { Definitions = definitions, ShrapnelFrame = new FieryTailFrameState() }));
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

    /// <summary>같은 장치에서는 비행 기반 뒤에 비행·후처리·소환이 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsSummonChainWithRealDevices()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions));
        session.BuildMissionFortDevastationSummonDevices(SummonDoubles());
        Assert.NotNull(session.WorldFlyerFrame);
        Assert.NotNull(session.WorldSunFlyerFrame);
        Assert.NotNull(session.WorldFlyerTarget);
        Assert.NotNull(session.WorldFlyerPostPop);
        Assert.NotNull(session.WorldWindSpell);
        Assert.NotNull(session.WorldWindSpellState);
        Assert.NotNull(session.WorldManoSpell);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationSummonDevices(SummonDoubles()));
    }

    /// <summary>비행 기반 없이 비행·후처리·소환 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresFlightChainForSummon()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationSummonDevices(SummonDoubles()));
    }

    /// <summary>묶음 인자 없이 비행·후처리·소환 연결은 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresSummonHooks()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions));
        Assert.Throws<ArgumentNullException>(() => session.BuildMissionFortDevastationSummonDevices(null!));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationSummonDevices(new MissionFortDevastationSummonHooks { AttackSound = (_, _, _) => { }, Paused = () => false, SoundHooks = SummonDoubles().SoundHooks, WallSeconds = () => 0 }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationSummonDevices(new MissionFortDevastationSummonHooks { AttackNames = new AttackNames(), Paused = () => false, SoundHooks = SummonDoubles().SoundHooks, WallSeconds = () => 0 }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationSummonDevices(new MissionFortDevastationSummonHooks { AttackNames = new AttackNames(), AttackSound = (_, _, _) => { }, SoundHooks = SummonDoubles().SoundHooks, WallSeconds = () => 0 }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationSummonDevices(new MissionFortDevastationSummonHooks { AttackNames = new AttackNames(), AttackSound = (_, _, _) => { }, Paused = () => false, WallSeconds = () => 0 }));
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortDevastationSummonDevices(new MissionFortDevastationSummonHooks { AttackNames = new AttackNames(), AttackSound = (_, _, _) => { }, Paused = () => false, SoundHooks = SummonDoubles().SoundHooks }));
    }

    /// <summary>적재 묶음의 Devastation 몸체는 조립한 여덟 묶음을 확인한다.</summary>
    [Fact]
    public void LoadHooksDevastationAssertsAssembledChain()
    {
        (HostSession session, _, IReadOnlyList<RiftTypeDefinition> definitions) = BuildDevastationScene();
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.Devastation!());
        Assert.Contains("Devastation", error.Message);
        session.BuildMissionFortBuildingDevices(BuildingDoubles());
        session.BuildMissionFortDevastationTargetingDevices(definitions);
        session.BuildMissionFortDevastationStatusDevices(StatusDoubles());
        session.BuildMissionFortDevastationEffectDevices(EffectDoubles(definitions));
        session.BuildMissionFortDevastationTailDevices(new MissionFortDevastationTailHooks { MeltdownSound = _ => { } });
        session.BuildMissionFortDevastationStrikeDevices(StrikeDoubles());
        session.BuildMissionFortDevastationFlightDevices(FlightDoubles(definitions));
        session.BuildMissionFortDevastationSummonDevices(SummonDoubles());
        hooks.Devastation!();
    }
}
