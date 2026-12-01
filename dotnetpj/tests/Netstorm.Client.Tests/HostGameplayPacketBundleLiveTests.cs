using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 Native 고정 수신이 현재 Session과 같은 월드에 전달되는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>게임 고정 수신의 실제 공간 효과와 Session 대여를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>고정 위치 수신은 패킷 종류를 다시 고르지 않고 실제 사제를 이동하며 반납 뒤 재사용을 거부한다.</summary>
    [Fact]
    public void NativeGameplayBundleDeliversFixedPositionToCurrentSession()
    {
        var (session, types, surface) = SquidPacketScene(new() { Broadcast = _ => { }, Connected = _ => false, Send = (_, _) => { } });
        int sid = PlacePriest(session, types, 0, 9); session.BindSquidPacketDevices(surface.Storage, SquidPacketNames(session, types), new());
        using var runtime = HostMissionRuntime.Create(session, surface.Storage);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        NativeGameplayPacketReceivers.Install(dispatch, session.Gameplay, surface.Storage);
        using var lease = dispatch.Registrations.BindSession(session.Gameplay); NativeGameplayPacketReceivers.Bind(dispatch, 0x33);
        CanonicalPacketReceiver receiver = dispatch.SnapshotReceiver(0x33)!; byte[] packet = new byte[18]; packet[1] = 0x2d;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)sid); BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(6), 50 * 65536 - 16384);
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(10), 60 * 65536 - 8192); BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(14), BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(sid)[36..]));
        receiver.Invoke(8, null, packet); Assert.Equal(49.75f, BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(sid)[14..]));
        Assert.Equal(59.875f, BinaryPrimitives.ReadSingleLittleEndian(session.Pool.Slot(sid)[18..]));
        lease.Detach(); runtime.Dispose(); Assert.Throws<InvalidOperationException>(() => receiver.Invoke(8, null, packet));
    }
}
