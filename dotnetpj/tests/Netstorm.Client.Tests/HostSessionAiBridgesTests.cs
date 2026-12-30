using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionAiBridgesTests 형식이 있다.
namespace Netstorm.Client.Tests;

// R6-live3 다리 본체 결선을 검사하는 클래스다.
// 2026-12-10 1.963에서 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2932~2942행의 전략 조립이다.
public sealed class HostSessionAiBridgesTests
{
    /// <summary>실제 자료로 장면을 만든다. 배치 판정·에너지·그래프까지 조립한다.</summary>
    /// <returns>세션과 같은 실제 TYPE 표다.</returns>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types) BuildScene()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
        session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        byte[] shpRaw = startup.Files.ReadAllBytes("d/_shapes.shp");
        var shapes = TerrainDisplayShapes.Build(definitions, new Netstorm.Assets.ShapeDatabase(shpRaw));
        session.BuildTerrainPopDevices(table.Types, shapes);
        session.BuildFortObjectDevices(table.Types, session.WorldFrames);
        session.BuildIslandPostPopDevices(table.Types, session.WorldFrames);
        session.BuildPlayerWorldHooks();
        session.BuildTerrainBinding(table.Types, session.TerrainDiagnostics, new IslandRuntimeHooks
        {
            SetResidenceOwner = (_, _) => { },
            Assertion = _ => { },
        });
        session.BuildRegionOwnershipDevices(table.Types, () => 1u);
        session.BuildWorldGraphDevices(table.Types);
        session.BuildMissionFortPlacementDevices(table.Types, definitions, shapes);
        return (session, table.Types);
    }

    /// <summary>현재 본체 DWORD를 쓴다.</summary>
    /// <param name="body">쓸 바이트 범위다.</param>
    /// <param name="offset">쓸 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    private static void Put(Span<byte> bytes, int offset, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(offset, 4), value);

    /// <summary>AI 본체를 세션 메모리에 확보하고 소유자에 등록한다.</summary>
    /// <param name="session">검사 대상 세션이다.</param>
    /// <param name="owner">등록할 소유자 번호다.</param>
    /// <returns>확보한 본체 토큰이다.</returns>
    private static uint PrepareBrain(HostSession session, uint owner)
    {
        uint brain = session.AiBrainMemory.Allocate(RawAiBrainConstructor.BytesCount);
        session.AiBrains[owner] = brain;
        Put(session.AiBrainMemory.Bytes(brain), 0x260, owner);
        return brain;
    }

    /// <summary>다리 후보·검색·계획·전략 본체가 모두 연결된다.</summary>
    [Fact]
    public void AiBridgesDevicesAreBuilt()
    {
        (HostSession session, _) = BuildScene();
        Assert.NotNull(session.AiBridgeCandidates);
        Assert.NotNull(session.AiBridgeSearch);
        Assert.NotNull(session.AiBridgePlanning);
        Assert.NotNull(session.AiBridgeStrategies);
    }

    /// <summary>다리 작업이 없는 brain의 갱신은 아무 것도 하지 않는다.</summary>
    [Fact]
    public void EmptyBrainUpdateDoesNothing()
    {
        (HostSession session, _) = BuildScene();
        session.MissionPlayer.PlayerKnown = 1u;
        uint brain = PrepareBrain(session, 1);
        session.AiBridgeStrategies.Update(brain);
        Assert.Empty(session.AiRuntimeDiagnostics);
        Assert.Empty(session.AiRuntimeLogs);
    }

    /// <summary>게이트가 닫힌 brain은 기술 조회를 건드리지 않고 돌아간다.</summary>
    [Fact]
    public void GatedBrainSkipsWithoutTechnologyLookup()
    {
        (HostSession session, _) = BuildScene();
        session.MissionPlayer.PlayerKnown = 1u;
        uint brain = PrepareBrain(session, 1);
        // 0x294 다리 작업 번호만 두고 0x248 bit12를 끈다.
        Put(session.AiBrainMemory.Bytes(brain), 0x294, 1u);
        session.AiBridgeStrategies.Update(brain);
        Assert.Empty(session.AiRuntimeDiagnostics);
        Assert.Empty(session.AiRuntimeLogs);
    }
}
