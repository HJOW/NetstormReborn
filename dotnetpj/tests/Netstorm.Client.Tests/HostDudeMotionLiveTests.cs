using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 패킷 수신기 설치 전 Native 대피의 실제 BFS/24 경로·속도·정지/도착을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 실제 지형/공장·현재 시계·원문 경로를 사용하는 창 없는 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 현재 반응과 음향을 같은 로컬 Motion에 결합한다.</summary>
    private static void PrepareDudeMotion(BombStrikeContext scene)
    {
        PrepareDudeNotice(scene); scene.Audio.BindDudeMotion(scene.Session, Assert.IsAssignableFrom<IRawSurfaceSpellAssetSource>(scene.Surface.Storage.Source()).Definitions);
    }
    /// <summary>실제 도장으로 경로 시작/목적지와 거주 구역 발자국을 덮는 연속 지면을 만든다.</summary>
    private static void StampDudeMotionGround(BombStrikeContext scene)
    {
        TerrainStampHooks stamp = scene.Session.BuildTerrainStampHooks(scene.Types);
        // 각 행/칸에 실제 다른 지면 SID를 최초 Pop한다.
        for (int y = 57; y <= 63; y++)
            // 시작에서 거주 구역 출입구까지 같은 실제 공간/Graph를 연결한다.
            for (int x = 49; x <= 57; x++) { int ground = stamp.Create!(97, 1); stamp.Pop!(ground, x, y, 0x02000061); }
        // 실제 적재 마무리처럼 같은 지면의254 초기 Graph를 재구성한 뒤 경로를 요청한다.
        scene.Session.RebuildWorldGraph(false);
    }
    /// <summary>수신기 없는 준비는 같은 물리/Host 시계·장기 검색만 빌리며 게임 값을 바꾸지 않는다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeDudeMotionPreparesBeforePacketReceiversWithoutReset()
    {
        using var scene = new BombStrikeContext(); HostSession session = scene.Session; uint free = session.Pool.FreeCount, random = session.Game.State(); byte[] players = session.PlayerRecords.ToArray(); int kernel = session.Kernel.Size(); PrepareDudeMotion(scene);
        Assert.Same(session.Pool, session.PathStarter.Pool); Assert.Same(session.PlayerProcessClock, session.PathStartState.Clock); Assert.Same(session.PlayerProcessClock, session.PathProcessState.Clock); Assert.Same(scene.Surface.Storage.PathSearch.Work, session.PathSearch.Work);
        Assert.Same(session.GameAux.ConstructionDisplaceGenusBox, session.PathProcessState.SharedBlockingGenus); session.GameAux.ConstructionDisplaceGenusBox.Value = 0x12345678; Assert.Equal(0x12345678u, session.PathProcessState.ReadBlockingGenus());
        Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State()); Assert.Equal(players, session.PlayerRecords); Assert.Equal(kernel, session.Kernel.Size()); session.ReleasePlayerRecordViews(); Assert.Throws<InvalidOperationException>(() => session.PathStarter);
    }
    /// <summary>같은 실제 직선 경로는 빠른 이동에서 절반 시간이 걸리고 속도는 원문 정수 백업으로 복원된다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeDudeMotionSharesTemporarySpeedAndCurrentEndpoint()
    {
        double normal = DudeMotionDuration(false), quick = DudeMotionDuration(true); Assert.True(normal > 0); Assert.Equal(normal * .5, quick, 6);
    }
    /// <summary>같은 지면/시작점에서 실제24 경로를 만들고 현재 끝점의 중복 시작을 확인한다.</summary>
    [SupportedOSPlatform("windows")]
    private static double DudeMotionDuration(bool quickly)
    {
        using var scene = new BombStrikeContext(); PrepareDudeMotion(scene); StampDudeMotionGround(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); int parent = session.WorldDudeSpawn.Spawn(50, 60, 1); session.PlayerProcessClock.Now = 10; session.WorldDudeTask.Set(parent, 0x5102, 1000); float speed = session.WorldDudeSpeeds[70].Speed;
        Assert.True(session.WorldDudeNotice.Move(parent, (54, 60), quickly), $"실제 경로 관측: 시작Graph={session.PathSearch.GraphAt(new(50, 60))}, 끝Graph={session.PathSearch.GraphAt(new(54, 60))}, 시작spot={scene.Surface.Storage.Spots[60 * 256 + 50]}, 끝spot={scene.Surface.Storage.Spots[60 * 256 + 54]}, 시작SID={session.PathSearch.SurfaceAt(new(50, 60))}, 끝SID={session.PathSearch.SurfaceAt(new(54, 60))}"); RawPathRuntime runtime = Assert.IsType<RawPathRuntime>(session.CurrentPathRuntime(parent)); Assert.True(runtime.Count > 1); int form = new RawContainedLookup(session.Pool, (_, _) => throw new InvalidOperationException("검사 현재 경로 조회에서 삭제")).Find(parent, 24); Assert.IsType<RawPathProcess>(session.PlayerProcesses.FromForm(form)); Assert.Equal((float)(int)speed, session.WorldDudeSpeeds[70].Speed);
        Assert.Equal((byte)'A', session.WorldFrames[70].Codes[BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(parent)[36..])].Side); uint free = session.Pool.FreeCount, random = session.Game.State(); Assert.True(session.WorldDudeNotice.Move(parent, (54, 60), quickly)); Assert.Same(runtime, session.CurrentPathRuntime(parent)); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(random, session.Game.State());
        return runtime.Time(runtime.Count - 1) - runtime.Time(0);
    }
    /// <summary>실제 거주 구역의 대피24 경로를 현재 프레임으로 진행하면 같은 부모 도착/삭제로 끝난다.</summary>
    [Fact]
    [SupportedOSPlatform("windows")]
    public void NativeDudeNoticeEscapesToActualResidenceAndArrivesThroughParent()
    {
        using var scene = new BombStrikeContext(); PrepareDudeMotion(scene); StampDudeMotionGround(scene); HostSession session = scene.Session; using var owner = HostMissionRuntime.Create(session, scene.Surface.Storage); int residence = session.BuildPlayerWorldHooks().Create!(89, 1); session.SetFortObjectOwner(residence, 1); session.SetWorldLoadingDepth(1); session.PopWorldObject(residence, 55, 61, 9); session.SetWorldLoadingDepth(0); Assert.Contains((uint)residence, session.SidLists.Residences.Items().ToArray());
        int parent = session.WorldDudeSpawn.Spawn(50, 60, 1); session.PlayerProcessClock.Now = 10; session.WorldDudeNotice.Around(50, 60); Assert.Equal(residence, session.WorldDudeNotice.NearestResidence(parent)); RawPathRuntime runtime = Assert.IsType<RawPathRuntime>(session.CurrentPathRuntime(parent)); Assert.True(runtime.Count > 1); int form = new RawContainedLookup(session.Pool, (_, _) => throw new InvalidOperationException("검사 대피 경로 조회에서 삭제")).Find(parent, 24); RawPathProcess path = Assert.IsType<RawPathProcess>(session.PlayerProcesses.FromForm(form));
        // 거주 구역의 다른 예약은 진행하지 않고 실제 현재 시계/경로 Frame을 도착까지 실행한다.
        for (int tick = 0; tick < 1000 && (session.Pool.Slot(parent)[11] & 3) == 0; tick++) { session.PlayerProcessClock.Now += .02; path.RunFrame(); }
        Assert.NotEqual(0, session.Pool.Slot(parent)[11] & 3); Assert.DoesNotContain((uint)parent, session.SidLists.Dudes.Items().ToArray()); Assert.Null(session.PlayerProcesses.FromForm(form)); Assert.Equal(0, session.WorldBurning.Size);
    }
}
