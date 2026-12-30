using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortPlacementTests 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 미션 게임 배치 파이프라인 실결선을 검사하는 클래스다.
// 2026-12-08 1.932에서 추가했다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 ConnectGameplayPlacement·MayPlaceGameplay다.
// 세션 장치 조립과 강제 배치 판정·한 번 조립 계약을 고정한다.
public sealed class HostSessionMissionFortPlacementTests
{
    /// <summary>실제 자료로 미션 게임 배치 장면을 만든다. 지형·요새·섬·그래프·바인딩까지 연결한다.</summary>
    /// <returns>세션·타입 표·정의·셰이프 묶음이다.</returns>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types, IReadOnlyList<RiftTypeDefinition> Definitions, List<SquidDisplayShape> Shapes) BuildPlacementScene()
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
        session.BuildWorldGraphDevices(table.Types);
        session.WireTerrainPostPopGraph();
        session.TerrainDiagnostics.Context = _ => { };
        session.TerrainDiagnostics.Stamp = _ => { };
        session.BuildTerrainBinding(table.Types, session.TerrainDiagnostics, new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => { },
            Assertion = _ => { },
        });
        return (session, table.Types, definitions, shapes);
    }

    /// <summary>같은 장치에서는 파이프라인이 연결되고 강제 배치가 참이며 중복 조립을 거부한다.</summary>
    [Fact]
    public void BuildsPipelineAndForcePlaces()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, List<SquidDisplayShape> shapes) = BuildPlacementScene();
        session.BuildMissionFortPlacementDevices(types, definitions, shapes);
        Assert.True(ReferenceEquals(session.Pool, session.MissionFortPlacementPipeline.Pool));
        // 강제 배치를 켜면 같은 파이프라인이 참을 돌려준다.
        session.GameAux.MissionSettings[1] = 1;
        Assert.True(session.MayPlaceMissionFortGameplay(new CanonPlacementQuery(152, 0, 50f, 60f, 0, 1, 0)));
        session.GameAux.MissionSettings[1] = 0;
        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortPlacementDevices(types, definitions, shapes));
    }

    /// <summary>장치가 없으면 명시 예외로 멈춘다.</summary>
    [Fact]
    public void RequiresDevices()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        var types = new List<OriginalTypeRecord>();
        // 공장 규격 188개를 빈 기록으로 채우는 반복문이다.
        for (int i = 0; i < OriginalConstructors.TypeCount; ++i)
        {
            types.Add(new OriginalTypeRecord());
        }

        var definitions = new List<RiftTypeDefinition>();
        var shapes = new List<SquidDisplayShape>();
        // 타입 개수와 같은 빈 셰이프를 넣는 반복문이다.
        for (int i = 0; i < types.Count; ++i)
        {
            shapes.Add(new SquidDisplayShape());
        }

        Assert.Throws<InvalidOperationException>(() => session.BuildMissionFortPlacementDevices(types, definitions, shapes));
        Assert.Throws<InvalidOperationException>(() => session.MayPlaceMissionFortGameplay(new CanonPlacementQuery(152, 0, 50f, 60f, 0, 1, 0)));
    }

    /// <summary>적재 묶음의 Placement 몸체는 조립한 파이프라인을 확인한다.</summary>
    [Fact]
    public void LoadHooksPlacementAssertsAssembledPipeline()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, List<SquidDisplayShape> shapes) = BuildPlacementScene();
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        Assert.Throws<InvalidOperationException>(() => hooks.Placement!());
        session.BuildMissionFortPlacementDevices(types, definitions, shapes);
        hooks.Placement!();
    }

    /// <summary>적재 묶음의 Cursor 몸체는 세션 커서를 연결하고 배치 판정을 파이프라인으로 잇는다.</summary>
    [Fact]
    public void LoadHooksCursorBuildsDevicesWithRealMayPlace()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, List<SquidDisplayShape> shapes) = BuildPlacementScene();
        session.BuildPlayerWorldHooks();
        session.BuildMissionFortPlacementDevices(types, definitions, shapes);
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        hooks.Cursor!();
        Assert.NotNull(session.CursorPlacement);
        Assert.Throws<InvalidOperationException>(() => hooks.Cursor!());
    }

    /// <summary>파이프라인 없이 Cursor 몸체는 명시 실패로 둔다.</summary>
    [Fact]
    public void LoadHooksCursorThrowsWithoutPlacement()
    {
        (HostSession session, _, _, _) = BuildPlacementScene();
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.Cursor!());
        Assert.Contains("파이프라인", error.Message);
    }

    /// <summary>지형 Pop 장치와 다른 인스턴스를 넘기면 거부한다.</summary>
    [Fact]
    public void RejectsMismatchedStorage()
    {
        (HostSession session, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeDefinition> definitions, List<SquidDisplayShape> shapes) = BuildPlacementScene();
        var otherTypes = new List<OriginalTypeRecord>(types);
        var otherShapes = new List<SquidDisplayShape>(shapes);
        Assert.Throws<ArgumentException>(() => session.BuildMissionFortPlacementDevices(otherTypes, definitions, otherShapes));
    }
}
