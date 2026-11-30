using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 TYPE/SHP·공장·Pop·Regular가 같은 Session의 Dude 생성/task에 연결되는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>독립 typed/공유 Native의 실제 생성·등록·작업 예약과 수명 검증이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>typed/Native Session의 배출이 실제 현재 난수·owner·Pop·Regular를 공유하고 반납 뒤 거부한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DudeDropParentsShareActualSessionAndRandom(bool native)
    {
        var (session, _, _) = native ? WorldDeletionRootScene(sharedNative: true) : DudePostPopRootScene();
        try
        {
            session.BuildDudeSpawnTaskDevices(); int source = session.WorldDudeSpawn.Spawn(50, 60, 1);
            uint before = session.SidLists.Dudes.Count, randomBefore = session.Game.State(); session.PlayerProcessClock.Now = 1_000_000_000d;
            session.DropWorldDude(source, 3, false); Assert.Equal(before + 1, session.SidLists.Dudes.Count); Assert.Equal(randomBefore, session.Game.State());
            int point = (int)session.SidLists.Dudes.Items()[checked((int)before)];
            Assert.Equal(50.5f, BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(point)[14..]));
            Assert.Equal(59.5f, BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(point)[18..])); Assert.Equal(1, session.Pool.Slot(point)[34]);
            RegularProcess? regular = session.PlayerProcesses.FindEventMasked(point, 0xfff0, 0x5100); Assert.NotNull(regular);
            Assert.Equal(0x5104u, regular.Event()); Assert.Equal(1_000_000_000d + (double)(float)(3d * .7f), regular.Time());
            var expected = new GameRandom(randomBefore); expected.Next(65536); expected.Next(65536);
            session.DropWorldDude(source, 2, true); Assert.Equal(before + 2, session.SidLists.Dudes.Count); Assert.Equal(expected.State(), session.Game.State());
            int random = (int)session.SidLists.Dudes.Items()[checked((int)before + 1)]; regular = session.PlayerProcesses.FindEventMasked(random, 0xfff0, 0x5100); Assert.NotNull(regular);
            Assert.Equal(0x5103u, regular.Event()); Assert.Equal(1_000_000_000d + (double)(float)(2d * .1f), regular.Time()); Assert.Equal(1, session.Pool.Slot(random)[34]);
            session.WorldDudeSpawnState.Blocked = true; uint free = session.Pool.FreeCount; randomBefore = session.Game.State();
            session.DropWorldDude(source, 1, false); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(randomBefore, session.Game.State());
        }
        finally { session.ReleasePlayerRecordViews(); }
        Assert.Throws<ObjectDisposedException>(() => session.DropWorldDude(50, 0, false));
    }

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
