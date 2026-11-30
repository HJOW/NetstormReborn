using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Netstorm.Core.Original;

// 장기 Native 정기의 현재 전역/가상표·같은 가변 패킷·선택 대여/검색 배열 수명을 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 Native 어댑터를 기존 전체 RawBombRegular에 연결하는 경계 검사다.</summary>
public sealed class RawSurfaceBombRegularTests
{
    /// <summary>초기 정의만 명시 제공하고 현재 TYPE/배열의 결과를 합성하지 않는 자산 owner다.</summary>
    /// <param name="types">같은188행의 최초 TYPE다.</param>
    private sealed class Source(IReadOnlyList<OriginalTypeRecord> types) : IRawSurfaceSpellAssetSource
    {
        /// <summary>실제 Storage와 같은 최초 로딩 TYPE다.</summary>
        public IReadOnlyList<OriginalTypeRecord> LoadedTypes => types;
        /// <summary>이 장면에서 파일 숫자가 없는 명시 초기 정의 목록이다.</summary>
        public IReadOnlyList<RiftTypeDefinition> Definitions => [];
    }
    /// <summary>명시 호출 대여만 반납되는 횟수를 관측한다.</summary>
    /// <param name="release">반납 관측 함수다.</param>
    private sealed class Lease(Action release) : IRawRuntimeLease
    {
        /// <summary>선택 효과의 마지막 복귀에서 한 호출 대여를 반납한다.</summary>
        public void Dispose() => release();
    }
    /// <summary>원문 생성자/한 프레임 Run과 Native 실제 방송·현재 첫 Client owner를 설치한다.</summary>
    private static RawSurfaceStorage Storage(Action<byte[]> broadcast, Func<uint>? owner = null)
    {
        var types = Enumerable.Range(0, 188).Select(i => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(i), Flags2 = 2, FootX = 1, FootY = 1 }).ToArray();
        var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([new((byte)'A', 0, 0, 0)])).ToArray(); var shapes = Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray();
        var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, types, frames, shapes, assetSource: new Source(types));
        storage.BindTransmissionDevices(new() { Broadcast = broadcast, Connected = _ => false, Send = (_, _) => throw new IOException("미선택 대상 송신") });
        storage.BindPostPopDevices(new() { AiNotice = (_, _, _) => throw new IOException("미선택 AI"), LocalOwner = owner ?? (() => 1), RecheckSelection = () => throw new IOException("미선택 선택") });
        storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => true, Invalidate = (_, _) => throw new IOException("억제된 표시") });
        return storage;
    }
    /// <summary>같은 실제 공장에서 확보한 부모를 배치된 입력 상태로 두고 선택된 원문 VT를 입력한다.</summary>
    private static int Parent(RawSurfaceStorage storage)
    {
        int sid = storage.FactoryExecutor().Create(70); BinaryPrimitives.WriteUInt32LittleEndian(storage.Pool.RawSlot(sid), 0x503188); storage.Pool.RawSlot(sid)[11] &= 0xf8; storage.Pool.RawSlot(sid)[33] = 1; return sid;
    }
    /// <summary>현재 권한/전체 owner·초기 헤더/공유 배열과 열여섯 실제 VT를 대여 교체 뒤에도 유지한다.</summary>
    [Fact]
    public void CurrentStateAndActualVtablesSurviveWorldLeases()
    {
        uint owner = 0x12345678; var storage = Storage(_ => throw new IOException("미선택 방송"), () => owner); int sid = Parent(storage); var state = storage.BombState();
        Assert.Equal(new FormPacketHeader(0x5f, 1, 0), state.Effect); Assert.True(state.ReadBoss()); storage.Authority().Boss = false; Assert.False(state.ReadBoss()); Assert.Equal(owner, state.ReadLocalOwner()); owner = uint.MaxValue; Assert.Equal(owner, state.ReadLocalOwner());
        var body = storage.BombRegular(); int[] times = storage.BombCastTimes(); times[70] = -7;
        // TYPE 대신 실제 현재 가상표로만 연결 여부를 판단한다.
        foreach (uint table in new uint[] { 0x503188, 0x5026a0, 0x502778, 0x502840, 0x502908, 0x502b70, 0x5029d0, 0x502aa8, 0x5030c0, 0x502448, 0x502370, 0x502510, 0x5025d8, 0x502e68, 0x502f30, 0x502ff8 })
        {
            BinaryPrimitives.WriteUInt32LittleEndian(storage.Pool.RawSlot(sid), table); Assert.True(storage.HasBombRegular(sid));
        }
        BinaryPrimitives.WriteUInt32LittleEndian(storage.Pool.RawSlot(sid), 0x502c38); Assert.False(storage.HasBombRegular(sid));
        using (storage.AcquirePrepared()) { Assert.Same(state, storage.BombState()); Assert.Same(body, storage.BombRegular()); Assert.Same(times, storage.BombCastTimes()); }
        Assert.Equal(-7, storage.BombCastTimes()[70]); Assert.Equal(0, storage.BombSearchReservations());
    }
    /// <summary>같은 실제210BYTE의 방송 수정과 방송 뒤 현재 전체 owner를 로컬 수신이 본다.</summary>
    [Fact]
    public void NativeDispatchBroadcastsSameMutablePacketAndReleasesMemory()
    {
        uint owner = 1; byte[]? sent = null; int released = 0, received = 0; RawSurfaceStorage? storage = null;
        storage = Storage(packet =>
        {
            Assert.Equal(1, storage!.BombSearchReservations()); Assert.Equal(210, packet.Length); Assert.Equal(1, packet[0]); Assert.Equal(0x5f, packet[1]); Assert.Equal(4, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(2))); Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(6))); Assert.Equal(65535, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(10))); Assert.Equal(3, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(12)));
            sent = packet; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), 14); packet[209] = 7; owner = 0x12345678;
        }, () => owner);
        int sid = Parent(storage); var runtime = new RawSurfaceBombBindings
        {
            Pin = () => new Lease(() => released++),
            Targets = (_, targets) => { Assert.Equal(100, targets.Length); Assert.Equal(1, storage.BombSearchReservations()); Memory<uint> memory = storage.BombSearchBuffer(); Assert.True(memory.Span.Overlaps(targets, out int offset)); Assert.Equal(0, offset); memory.Span[0] = 0x1ffff; Assert.Equal(0x1ffffu, targets[0]); targets[1] = 3; Assert.Equal(3u, memory.Span[1]); return 2; },
            Receive = (player, connection, packet) => { received++; Assert.Equal(owner, player); Assert.Equal(0u, connection); Assert.True(MemoryMarshal.TryGetArray(packet, out ArraySegment<byte> segment)); Assert.Same(sent, segment.Array); Assert.Equal(14, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[2..])); Assert.Equal(7, packet.Span[209]); storage.Pool.RawSlot(sid)[11] |= 1; },
        };
        storage.BindBombRuntime(runtime); Assert.Equal(-1f, storage.HandleDefaultRegular(sid, 255, 1, 0.25f)); Assert.Equal(1, received); Assert.Equal(2, released); Assert.Equal(0, storage.BombSearchReservations()); Assert.Throws<InvalidOperationException>(() => storage.BombSearchBuffer()); GC.KeepAlive(runtime);
    }
    /// <summary>권한이 꺼진 미선택 후단은 불필요하며 선택된 누락/예외는 확보한 실제 배열을 반납한다.</summary>
    [Fact]
    public void MissingAndThrowingSelectedRuntimeReleasesSearchAllocation()
    {
        var storage = Storage(_ => { }); int sid = Parent(storage); storage.Authority().Boss = false;
        Assert.Equal(0.25f, storage.HandleDefaultRegular(sid, 0, 1, 0.25f)); Assert.Equal(0, storage.BombSearchReservations());
        storage.Authority().Boss = true; Assert.Throws<InvalidOperationException>(() => storage.HandleDefaultRegular(sid, 0, 1, 0.25f)); Assert.Equal(0, storage.BombSearchReservations());
        int released = 0; var runtime = new RawSurfaceBombBindings { Pin = () => new Lease(() => released++), Targets = (_, _) => throw new IOException("실제 검색 실패") }; storage.BindBombRuntime(runtime);
        Assert.Throws<IOException>(() => storage.HandleDefaultRegular(sid, 0, 1, 0.25f)); Assert.Equal(1, released); Assert.Equal(0, storage.BombSearchReservations());
        runtime.Targets = (_, _) => 0; Assert.Throws<InvalidOperationException>(() => storage.HandleDefaultRegular(sid, 0, 1, 0.25f)); Assert.Equal(3, released); Assert.Equal(0, storage.BombSearchReservations());
        runtime.Pin = () => null; Assert.Throws<InvalidOperationException>(() => storage.HandleDefaultRegular(sid, 0, 1, 0.25f)); Assert.Equal(3, released); Assert.Equal(0, storage.BombSearchReservations()); storage.ReleaseBombRuntime(runtime);
    }
    /// <summary>선택 중 자기 후단을 반납/교체해도 현재 효과를 마치고 다음 소비는 새 후단을 선택한다.</summary>
    [Fact]
    public void SelectedRuntimeCanReplaceItselfBeforeLocalReceive()
    {
        var storage = Storage(_ => { }); int sid = Parent(storage); int oldReleased = 0, newReleased = 0, received = 0;
        var next = new RawSurfaceBombBindings { Pin = () => new Lease(() => newReleased++), Receive = (_, _, _) => received++ };
        RawSurfaceBombBindings? first = null; first = new() { Pin = () => new Lease(() => oldReleased++), Targets = (_, targets) => { storage.ReleaseBombRuntime(first!); storage.BindBombRuntime(next); targets[0] = 5; return 1; } };
        storage.BindBombRuntime(first); Assert.Throws<ArgumentException>(() => storage.BindBombRuntime(next)); Assert.Throws<ArgumentException>(() => storage.ReleaseBombRuntime(next)); Assert.Equal(0f, storage.HandleDefaultRegular(sid, 0, 1, 0.25f)); Assert.Equal(1, oldReleased); Assert.Equal(1, newReleased); Assert.Equal(1, received); Assert.Equal(0, storage.BombSearchReservations()); storage.ReleaseBombRuntime(next);
    }
    /// <summary>중첩 정기의 안쪽 배열 반납 뒤에도 바깥 대상 Span과 방송 순서가 유지된다.</summary>
    [Fact]
    public void NestedDispatchKeepsDistinctActualSearchBuffers()
    {
        List<uint> targetsSent = []; var storage = Storage(packet => targetsSent.Add(BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(10)))); int sid = Parent(storage); bool nested = false; int released = 0;
        var runtime = new RawSurfaceBombBindings
        {
            Pin = () => new Lease(() => released++), Receive = (_, _, _) => { },
            Targets = (_, targets) =>
            {
                if (nested) { Assert.Equal(2, storage.BombSearchReservations()); targets[0] = 0x2222; return 1; }
                Assert.Equal(1, storage.BombSearchReservations()); targets[0] = 0x1111; nested = true; Assert.Equal(0f, storage.HandleDefaultRegular(sid, 0, 1, 0.25f)); Assert.Equal(1, storage.BombSearchReservations()); Assert.Equal(0x1111u, targets[0]); return 1;
            },
        };
        storage.BindBombRuntime(runtime); Assert.Equal(0f, storage.HandleDefaultRegular(sid, 0, 1, 0.25f)); Assert.Equal(new uint[] { 0x2222, 0x1111 }, targetsSent); Assert.Equal(4, released); Assert.Equal(0, storage.BombSearchReservations()); GC.KeepAlive(runtime);
    }
    /// <summary>count0의 현재 QA/시전 시간 플레어는 실제 첫 프레임과 권한 분기보다 먼저 선택된다.</summary>
    [Fact]
    public void FirstNoticeUsesCurrentSignedCastTimeBeforeFrame()
    {
        var storage = Storage(_ => throw new IOException("비권한 방송")); int sid = Parent(storage); storage.Authority().Boss = false; storage.BombCastTimes()[70] = -3; BinaryPrimitives.WriteUInt16LittleEndian(storage.Pool.RawSlot(sid)[12..], 55); int released = 0; List<(int, uint, uint)> calls = [];
        var runtime = new RawSurfaceBombBindings { Pin = () => new Lease(() => released++), Notice = (parent, count, ev) => calls.Add((parent, count, ev)) }; storage.BindBombRuntime(runtime);
        Assert.Equal(0.25f, storage.HandleDefaultRegular(sid, 0, 0, 0.25f)); Assert.Equal(new[] { (55, 6u, unchecked((uint)-6)) }, calls); Assert.Equal(1, released); Assert.Equal(0, storage.BombSearchReservations()); GC.KeepAlive(runtime);
    }
    /// <summary>배열 전체를 복사 없이 보내며 부분 Memory를 다른 패킷으로 몰래 합성하지 않는다.</summary>
    [Fact]
    public void BroadcastRequiresOriginalWholeMutableArray()
    {
        byte[] packet = new byte[12]; int calls = 0; var storage = Storage(actual => { calls++; Assert.Same(packet, actual); actual[0] = 7; }); storage.BroadcastAssetPacket(packet); Assert.Equal(7, packet[0]); Assert.Equal(1, calls); Assert.Throws<ArgumentException>(() => storage.BroadcastAssetPacket(packet.AsMemory(1))); Assert.Equal(1, calls);
    }
}
