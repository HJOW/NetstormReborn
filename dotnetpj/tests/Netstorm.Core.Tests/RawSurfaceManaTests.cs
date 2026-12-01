using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 같은 Native 저장소의 마나 볼트 도착·정기·실제 Host 예약을 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>독립 원문 본체를 현재 장기 풀·전역·정기 Host에 결합한다.</summary>
public sealed class RawSurfaceManaTests
{
    /// <summary>선택한 실제 효과만 호출하는 Native 장기 저장소다.</summary>
    private static RawSurfaceStorage Storage()
    {
        var types = Enumerable.Range(0, 188).Select(i => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(i), FootX = 1, FootY = 1, MaxHitPoints = 100 }).ToArray();
        var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([new((byte)'A', (byte)'P', 1, 0)])).ToArray();
        var shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape { Loaded = true, FrameCount = 1 }).ToArray();
        // 모든 TYPE의 실제 프레임0 헤더를 명시 입력으로 제공한다.
        foreach (SquidDisplayShape shape in shapes) shape.Frames.Add(new() { Width = 32, Height = 32, CellWidth = 1, CellHeight = 1 });
        var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, types, frames, shapes);
        storage.BindTransmissionDevices(new() { Broadcast = _ => { }, Connected = _ => false, Send = (_, _) => { } }); storage.BindProcessDevices(new() { Selected = () => 0, ClearSelection = () => { } });
        storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => false, Invalidate = (_, _) => { } }); storage.BindDisplayDiagnostics(new StringBox(), (_, _, _) => { }); storage.BindGraphTrace((_, _) => { }); return storage;
    }

    /// <summary>정기 도착은 별도 실제 예약을 붙이며 같은 장기 간격을 현재 값으로 읽는다.</summary>
    [Fact]
    public void NativeArrivalUsesDedicatedReservationSharedIntervalAndActualHost()
    {
        RawSurfaceStorage storage = Storage(); var kernel = new Kernel(32); var clock = new FrameTimeBox { Value = new FrameTime { Game = 7.5 } }; storage.Processes().BindDevices(kernel, clock);
        var sounds = new List<string>(); var devices = new RawSurfaceManaDevices { Sound = (_, _, name) => sounds.Add(name), Project = (x, y) => ((int)x, (int)y), Inverse = (x, y) => (x, y) };
        storage.BindManaDevices(devices); Assert.Throws<ArgumentException>(() => storage.BindManaDevices(devices)); RawManaBoltArrival arrival = storage.ManaArrival(); RawManaBoltRegular regular = storage.ManaRegular(); Assert.Same(arrival, storage.ManaArrival()); Assert.Same(regular, storage.ManaRegular()); Assert.Same(storage.ManaInterval, storage.ManaState().SharedInterval);
        int bolt = storage.Pool.Allocate(SidAllocation.Server), target = storage.Pool.Allocate(SidAllocation.Server); Span<byte> boltRaw = storage.Pool.RawSlot(bolt), targetRaw = storage.Pool.RawSlot(target); boltRaw.Clear(); targetRaw.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(boltRaw, 0x509810); boltRaw[10] = 105; boltRaw[34] = 1; BinaryPrimitives.WriteSingleLittleEndian(boltRaw[14..], 20.75f); BinaryPrimitives.WriteSingleLittleEndian(boltRaw[18..], 21.9f);
        targetRaw[10] = 100; targetRaw[34] = 1; targetRaw[40] = 1; BinaryPrimitives.WriteSingleLittleEndian(targetRaw[14..], 20.5f); BinaryPrimitives.WriteSingleLittleEndian(targetRaw[18..], 21.5f); storage.Hash.Bucket(1, 20.5f, 21.5f) = (ushort)target;
        Assert.True(storage.AllocateResourceRegular()); storage.ManaInterval.Value = .25f; Assert.Equal(1000u, arrival.Arrive(bolt)); RegularProcess process = Assert.IsType<RegularProcess>(storage.Processes().Host().FindEvent(bolt, 1));
        Assert.Equal(.25f, process.Payload()); Assert.Equal(7.5, process.Time()); Assert.Equal(46, storage.Pool.Slot(process.Form())[10]); Assert.Equal(new[] { "sunCannonRaiseLower5.wav" }, sounds);
        storage.ConstructResourceRegular(bolt, 99, .5f); Assert.NotNull(storage.Processes().Host().FindEvent(bolt, 99)); Assert.Equal(2, kernel.Size());
        storage.ManaInterval.Value = .125f; Assert.Equal(.125f, storage.HandleDefaultRegular(bolt, 0, 1, 9)); Assert.False(storage.Borrowed());
    }

    /// <summary>장치는 첫 Native 연결만 허용하고 선택된 음향 누락을 숨기지 않는다.</summary>
    [Fact]
    public void NativeManaRequiresFirstCompleteDevicesOnlyAtSelectedEffect()
    {
        RawSurfaceStorage storage = Storage(); Assert.Throws<ArgumentException>(() => storage.BindManaDevices(new())); RawManaBoltArrival arrival = storage.ManaArrival(); Assert.Throws<InvalidOperationException>(() => arrival.Arrive(50));
        storage.BindManaDevices(new() { Sound = (_, _, _) => { }, Project = (_, _) => (0, 0), Inverse = (_, _) => (0, 0) }); Assert.Same(arrival, storage.ManaArrival()); Assert.Throws<ArgumentException>(() => storage.BindManaDevices(new()));
    }
}
