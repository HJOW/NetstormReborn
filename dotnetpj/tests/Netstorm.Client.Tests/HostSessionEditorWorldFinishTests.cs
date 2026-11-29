using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 제품과 같은 실제 자산·Pool·공간/Player 장치를 빌려 Editor 마지막 처리를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Editor 맵 후처리의 실제 생성/등록/Unpop/Release·Graph 결선과 부분 실패다.</summary>
public sealed class HostSessionEditorWorldFinishTests
{
    /// <summary>실자산과 같은 지형/요새/Player 공간을 준비한다. Graph 생략은 선택 지점의 실제 실패 확인에만 쓴다.</summary>
    private static (HostSession Session, IReadOnlyList<OriginalTypeRecord> Types) Scene(bool graph = true)
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data); var startup = new HostStartupScene(data);
        var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom());
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files); session.FillWorldFrames(definitions);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        var shapes = TerrainDisplayShapes.Build(definitions, new ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp")));
        session.BuildTerrainPopDevices(table.Types, shapes); session.BuildFortObjectDevices(table.Types, session.WorldFrames);
        session.BuildIslandPostPopDevices(table.Types, session.WorldFrames);
        if (graph) session.BuildWorldGraphDevices(table.Types); session.BuildPlayerWorldHooks(); return (session, table.Types);
    }
    /// <summary>실제 공장/Pop으로 noIsland를 만든다. 검사 때문에 Pool·표·loaded를 직접 채우지 않는다.</summary>
    private static int PlaceNoIsland(HostSession session, IReadOnlyList<OriginalTypeRecord> types, uint predictable = 1)
    {
        TerrainStampHooks stamp = session.BuildTerrainStampHooks(types); int sid = stamp.Create!(157, predictable); stamp.Pop!(sid, 20, 30, 0x02000061); return sid;
    }
    /// <summary>실제 noIsland의 표면/spot을 공통 Unpop 뒤 지우고 같은 Pool에 한 번 반납한다.</summary>
    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    public void ActualNoIslandIsUnpoppedAndReleasedWithoutPublishingLoaded(uint predictable)
    {
        var (session, types) = Scene();
        try
        {
            int sid = PlaceNoIsland(session, types, predictable); uint free = session.Pool.FreeCount, returned = predictable == 0 ? 1u : 0u; Assert.Equal(sid, session.TerrainPopHash!.Cell(0, 20, 30));
            uint random = session.Game.State(); session.FinishEditorMap();
            Assert.NotEqual(0, session.Pool.Slot(sid)[RawSidPool.StateOffset] & RawSidPool.FreeBit); Assert.Equal(free + returned, session.Pool.FreeCount); Assert.Equal(0, session.TerrainPopHash.Cell(0, 20, 30));
            Assert.Equal(0, session.TerrainPopSpots![30 * 256 + 20]); Assert.False(session.NativeLoaded); Assert.Equal(random, session.Game.State());
            session.FinishEditorMap(); Assert.Equal(free + returned, session.Pool.FreeCount);
        }
        finally { session.ReleasePlayerProcesses(); }
    }
    /// <summary>마지막 Graph가 없으면 선택된 위치에서 실패하며 앞서 마친 실제 Unpop/반납을 되돌리지 않는다.</summary>
    [Fact]
    public void MissingGraphPreservesEarlierRealRemoval()
    {
        var (session, types) = Scene(false);
        try
        {
            int sid = PlaceNoIsland(session, types, 0); uint free = session.Pool.FreeCount;
            Assert.Throws<InvalidOperationException>(session.FinishEditorMap); Assert.NotEqual(0, session.Pool.Slot(sid)[RawSidPool.StateOffset] & RawSidPool.FreeBit); Assert.Equal(free + 1, session.Pool.FreeCount);
            Assert.Equal(0, session.TerrainPopHash!.Cell(0, 20, 30)); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerProcesses(); }
    }
    /// <summary>미설치 Session을 성공 처리하거나 대체 World/표를 만들지 않는다.</summary>
    [Fact]
    public void MissingWorldDoesNotCreateFallbackState()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom()); uint free = session.Pool.FreeCount;
        Assert.Throws<InvalidOperationException>(session.FinishEditorMap); Assert.Null(session.TerrainPopHash); Assert.Equal(free, session.Pool.FreeCount); Assert.False(session.NativeLoaded);
    }
    /// <summary>실제 섬과 같은 점의 noIsland는 Finder에서 섬을 확인해 보존한다.</summary>
    [Fact]
    public void ActualIslandKeepsNoIslandAtTheSameInteriorPoint()
    {
        var (session, types) = Scene();
        try
        {
            TerrainStampHooks stamp = session.BuildTerrainStampHooks(types); int island = stamp.Create!(94, 1); stamp.Pop!(island, 20, 30, 0x02000061);
            int support = PlaceNoIsland(session, types); byte[] before = session.Pool.Slot(support).ToArray(); uint free = session.Pool.FreeCount;
            session.FinishEditorMap(); Assert.Equal(before, session.Pool.Slot(support).ToArray()); Assert.Equal(free, session.Pool.FreeCount);
            Assert.Equal(0, session.Pool.Slot(island)[RawSidPool.StateOffset] & RawSidPool.FreeBit); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerProcesses(); }
    }
}
