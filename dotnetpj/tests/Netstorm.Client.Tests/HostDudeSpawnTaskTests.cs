using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 TYPE/SHP·공장·Pop·Regular가 같은 Session의 Dude 생성/task에 연결되는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>독립 typed/공유 Native의 실제 생성·등록·작업 예약과 수명 검증이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>생성 준비가 상태를 초기화하지 않고 실제 factory의 Dude를 최초 Pop한 뒤 같은 Host에 예약한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DudeSpawnAndTaskUseActualFactoryPopAndRegular(bool native)
    {
        var (session, _, _) = native ? WorldDeletionRootScene(sharedNative: true) : DudePostPopRootScene();
        try
        {
            uint free = session.Pool.FreeCount, used = session.SidLists.Dudes.Count, random = session.Game.State();
            session.BuildDudeSpawnTaskDevices();
            Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(used, session.SidLists.Dudes.Count); Assert.Equal(random, session.Game.State());
            Assert.Same(session.SidLists.Dudes, session.WorldDudeSpawnState.Population);
            Assert.Throws<InvalidOperationException>(session.BuildDudeSpawnTaskDevices);
            int born = session.WorldDudeSpawn.Spawn(50, 60, 1);
            Assert.NotEqual(0, born); Assert.Equal(70, session.Pool.Slot(born)[10]);
            Assert.Equal(0x00508cc8u, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(born)));
            Assert.Equal(1, session.Pool.Slot(born)[34]); Assert.Equal(used + 1, session.SidLists.Dudes.Count);
            Assert.Contains((uint)born, session.SidLists.Dudes.Items().ToArray());
            Assert.Equal(session.WorldFrames[70].Run((byte)'I').First, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(born)[36..]));
            session.PlayerProcessClock.Now = 1_000_000_000d;
            session.WorldDudeTask.Set(born, 0x5103, .1f);
            RegularProcess? process = session.PlayerProcesses.FindEventMasked(born, 0xfff0, 0x5100); Assert.NotNull(process);
            Assert.Equal(0x5103u, process.Event()); Assert.Equal(5f, process.Payload()); Assert.Equal(0u, process.Count());
            Assert.Equal(BitConverter.DoubleToUInt64Bits(1_000_000_000d + (double).1f), BitConverter.DoubleToUInt64Bits(process.Time()));
            Assert.Equal(0x5103, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(born)[12..]));
            session.WorldDudeSpawnState.Blocked = true; free = session.Pool.FreeCount;
            Assert.Equal(0, session.WorldDudeSpawn.Spawn(50, 60, 1)); Assert.Equal(free, session.Pool.FreeCount);
        }
        finally { session.ReleasePlayerRecordViews(); }
        Assert.Throws<ObjectDisposedException>(() => session.WorldDudeSpawn);
        Assert.Throws<ObjectDisposedException>(() => session.WorldDudeTask);
    }
}
