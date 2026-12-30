using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortBuildingTests 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 적재 Building 본체의 세션 장치 연결을 검사하는 클래스다.
// 2026-12-08 1.935에서 추가했다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 ConnectBuilding이다.
// 사제 월드·연소·피해·건설 표시·진행·일반 피해·공통 명령의 순서 연결과 한 번 조립 계약을 고정한다.
// 캡처 전용 색표·원격 전송·낙하 표시는 이 검사에서 다루지 않는다.
public sealed class HostSessionMissionFortBuildingTests
{
    /// <summary>실제 자료로 미션 건설 장면을 만든다. 지형·요새·섬·그래프·바인딩·월드 프레임·플레이어 월드를 연결한다.</summary>
    /// <returns>세션·타입 표·정의·셰이프 묶음이다.</returns>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types, IReadOnlyList<RiftTypeDefinition> Definitions, List<SquidDisplayShape> Shapes) BuildBuildingScene()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
        session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        byte[] shpRaw = startup.Files.ReadAllBytes("d/_shapes.shp");
        var shapes = TerrainDisplayShapes.Build(definitions, new ShapeDatabase(shpRaw));
        session.BuildTerrainPopDevices(table.Types, shapes);
        session.BuildFortObjectDevices(table.Types, session.WorldFrames);
        session.BuildIslandPostPopDevices(table.Types, session.WorldFrames);
        session.BuildPlayerWorldHooks();
        session.BuildTerrainBinding(table.Types, session.TerrainDiagnostics, new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => { },
            Assertion = _ => { },
        });
        session.BindSpReseed(() => 0x12345678u);
        session.Sp.BindTrackingOffset(new IntBox());
        return (session, table.Types, definitions, shapes);
    }

    /// <summary>화면·음향 장치를 검사 대역으로 묶는다. 실제 표시는 그리지 않고 순서 연결만 확인한다.</summary>
    private static MissionFortBuildingHooks Doubles()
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

    /// <summary>같은 장치에서는 건설 본체 여덟이 순서대로 연결되고 한 번 조립 계약을 지킨다.</summary>
    [Fact]
    public void BuildsFullChainWithDoubles()
    {
        (HostSession session, _, _, _) = BuildBuildingScene();
        session.BuildMissionFortBuildingDevices(Doubles());
        Assert.NotNull(session.WorldConstructionProgress);
        Assert.NotNull(session.WorldGeneralDamage);
        Assert.NotNull(session.WorldObjectCommand);
        Assert.NotNull(session.WorldConstruction);
        Assert.NotNull(session.WorldBurning);
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortBuildingDevices(Doubles()));
    }

    /// <summary>요새 객체 장치 없이 건설 본체는 명시 실패로 둔다.</summary>
    [Fact]
    public void RequiresDevices()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortBuildingDevices(Doubles()));
    }

    /// <summary>적재 묶음의 Building 몸체는 조립한 건설 본체를 확인한다.</summary>
    [Fact]
    public void LoadHooksBuildingAssertsAssembledChain()
    {
        (HostSession session, _, _, _) = BuildBuildingScene();
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.Building!());
        Assert.Contains("Building", error.Message);
        session.BuildMissionFortBuildingDevices(Doubles());
        hooks.Building!();
    }
}
