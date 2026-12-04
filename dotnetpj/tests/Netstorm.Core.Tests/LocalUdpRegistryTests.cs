using System.Net;
using System.Net.Sockets;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 UDP 연결표·원문 수신과 메타 소유자 수명을 검사한다.
namespace Netstorm.Tests;

/// <summary>LAN UDP의 같은 연결 물리와 공통 패킷 분배 경계다.</summary>
public sealed class LocalUdpRegistryTests
{
    /// <summary>검사마다 같은 실제 등록표를 공유할 공통 분배기를 준비한다.</summary>
    private static RawPacketDispatch Dispatch() => new(OriginalEdition.Patch1078,
        new() { Now = () => 3, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });

    /// <summary>실제 수신 중 이전 노드를 닫고 새 노드를 열어도 새 슬롯은 유지된다.</summary>
    [Fact]
    public void ReceiveCallbackReplacesCurrentNodeWithoutLosingNewSlot()
    {
        var registry = new RawConnectionRegistry(); using var udp = new LocalUdpTransport(); udp.BindNativeRegistry(registry);
        var dispatch = Dispatch(); int received = 0, observed = 0; uint replacement = 0;
        dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5); dispatch.Observe(0x70, direction => { if (direction == 0) observed++; });
        dispatch.RegisterCanonicalDirect(0x70, 0x1234, (sender, node, packet) =>
        {
            Assert.Equal(12u, sender); Assert.NotNull(node); Assert.Equal(2, node.Address[0]); Assert.Equal(127, node.Address[4]); Assert.Equal(42, packet.Span[4]);
            received++; udp.Close(); Assert.True(udp.Open(0)); replacement = registry.Cleanup().Transceivers[12];
        });
        udp.BindPacketReceiver(dispatch); Assert.True(udp.Open(0)); uint old = registry.Cleanup().Transceivers[12];
        using var peer = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        peer.SendTo(new byte[] { 1, 0x70, 5, 0, 42 }, new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
        Assert.True(SpinWait.SpinUntil(() => { udp.Poll(); return received != 0; }, TimeSpan.FromSeconds(5)));
        Assert.Equal(1, observed); Assert.False(registry.Owns(old)); Assert.NotEqual(0u, replacement);
        Assert.Equal(replacement, registry.Cleanup().Transceivers[12]); Assert.True(udp.IsOpen(12));
        udp.Close(); Assert.False(registry.Owns(replacement));
    }

    /// <summary>공통 등록표의 직접 수신도 선택한 실제 UDP 노드와 발신 주소를 사용한다.</summary>
    [Fact]
    public void RegistryDirectReceiveUsesActualCurrentUdpNode()
    {
        var registry = new RawConnectionRegistry(); using var udp = new LocalUdpTransport(); udp.BindNativeRegistry(registry);
        var dispatch = Dispatch(); bool called = false; dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5);
        dispatch.RegisterCanonicalDirect(0x70, 0x1234, (sender, connection, packet) =>
        {
            Assert.Equal(12u, sender); Assert.Same(udp.Connection(12), connection); Assert.Equal(42, packet.Span[4]);
            Assert.Equal(127, registry.Address(12)[4]); called = true;
        });
        udp.BindPacketReceiver(dispatch); Assert.True(udp.Open(0)); uint token = registry.Cleanup().Transceivers[12];
        using var peer = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        peer.SendTo(new byte[] { 1, 0x70, 5, 0, 42 }, new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
        Assert.True(SpinWait.SpinUntil(() => registry.ReceiveDirect(token).Consumed, TimeSpan.FromSeconds(5)));
        Assert.True(called); udp.Close(); Assert.False(registry.Owns(token));
    }

    /// <summary>지연 FIFO는 각 데이터그램의 발신 주소를 배송 중 복원하고 순서를 보존한다.</summary>
    [Fact]
    public void DelayedPacketsRetainEachActualSenderAddress()
    {
        var registry = new RawConnectionRegistry(); using var udp = new LocalUdpTransport(); udp.BindNativeRegistry(registry);
        double now = 0; udp.BindPacketDelay(new PacketDelayGlobals { Wall = () => now, Random = () => 0 });
        var dispatch = Dispatch(); var ports = new List<int>(); dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5);
        dispatch.RegisterCanonicalDirect(0x70, 0x1234, (_, connection, _) =>
        {
            Assert.Same(connection, udp.Connection(12)); byte[] address = registry.Address(12); ports.Add((address[2] << 8) | address[3]);
        });
        udp.BindPacketReceiver(dispatch); Assert.True(udp.Open(0));
        using var first = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); first.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        using var second = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); second.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        int port1 = ((IPEndPoint)first.LocalEndPoint!).Port, port2 = ((IPEndPoint)second.LocalEndPoint!).Port;
        first.SendTo(new byte[] { 1, 0x70, 5, 0, 1 }, new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
        Assert.True(SpinWait.SpinUntil(() => udp.Poll() == 1, TimeSpan.FromSeconds(5)));
        second.SendTo(new byte[] { 1, 0x70, 5, 0, 2 }, new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
        Assert.True(SpinWait.SpinUntil(() => udp.Poll() == 1, TimeSpan.FromSeconds(5))); Assert.Empty(ports);
        now = 1; udp.Poll(); Assert.Equal(new[] { port1, port2 }, ports);
        byte[] current = registry.Address(12); Assert.Equal(port2, (current[2] << 8) | current[3]); udp.Close();
    }

    /// <summary>UDP 수신에서 소유권을 반납해도 실제 메타 Source는 전체 Poll이 끝날 때까지 생존한다.</summary>
    [Fact]
    public void ReceivePinsActualMetaSourceUntilPumpReturns()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); var source = new MetaConnectionTransport(tcp, udp, registry);
        udp.BindNativeRegistry(registry); routes.Publish(source); var dispatch = Dispatch(); bool called = false;
        dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5);
        dispatch.RegisterCanonicalDirect(0x70, 0x1234, (_, connection, _) =>
        {
            using var borrowed = routes.Resolve(connection!); Assert.NotNull(borrowed); Assert.Same(source, borrowed.Device);
            called = true; source.Dispose(); udp.Close(); Assert.False(source.Released);
        });
        udp.BindPacketReceiver(dispatch); Assert.True(udp.Open(0));
        using var peer = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        peer.SendTo(new byte[] { 1, 0x70, 5, 0, 42 }, new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
        Assert.True(SpinWait.SpinUntil(() => { source.Pump(); return called; }, TimeSpan.FromSeconds(5)));
        Assert.True(source.Released); Assert.Equal(0u, registry.Cleanup().Transceivers[12]);
    }

    /// <summary>연속 Open에서 슬롯을 잃은 이전 노드는 Source 종료 시 따로 반납한다.</summary>
    [Fact]
    public void SourceDisposalReleasesPreviousUnpublishedUdpNode()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); var source = new MetaConnectionTransport(tcp, udp, registry);
        udp.BindNativeRegistry(registry); routes.Publish(source);
        Assert.True(udp.Open(0)); uint old = registry.Cleanup().Transceivers[12];
        Assert.True(udp.Open(0)); uint current = registry.Cleanup().Transceivers[12];
        Assert.NotEqual(old, current); Assert.True(registry.Owns(old)); Assert.True(registry.Owns(current));
        source.Dispose(); udp.Close();
        Assert.False(registry.Owns(old)); Assert.False(registry.Owns(current)); Assert.True(source.Released);
    }

    /// <summary>이전 UDP 노드가 다른 실제 슬롯에 공개돼 있으면 Source 종료에도 보존한다.</summary>
    [Fact]
    public void SourceDisposalPreservesOldNodeWithAnotherLiveAlias()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); var source = new MetaConnectionTransport(tcp, udp, registry);
        udp.BindNativeRegistry(registry); routes.Publish(source);
        Assert.True(udp.Open(0)); uint old = registry.Cleanup().Transceivers[12]; registry.PublishConnect(5, old);
        Assert.True(udp.Open(0)); uint current = registry.Cleanup().Transceivers[12]; source.Dispose();
        Assert.True(registry.Owns(old)); Assert.Equal(old, registry.Cleanup().Transceivers[5]);
        udp.Close(); Assert.False(registry.Owns(current)); Assert.False(source.Released);
        registry.Disconnect(5); Assert.False(registry.Owns(old)); Assert.True(source.Released);
    }

    /// <summary>수신 중 슬롯을 잃은 노드는 종료 요청 뒤에도 해당 콜백이 끝날 때까지 살아 있다.</summary>
    [Fact]
    public void SourceDisposalDefersUnpublishedNodeWhileReceiveIsActive()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); var source = new MetaConnectionTransport(tcp, udp, registry);
        udp.BindNativeRegistry(registry); routes.Publish(source); var dispatch = Dispatch(); bool called = false; uint old = 0;
        dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5);
        dispatch.RegisterCanonicalDirect(0x70, 0x1234, (_, connection, _) =>
        {
            Assert.Equal(1u, connection!.Depth); Assert.True(udp.Open(0)); source.Dispose();
            Assert.True(registry.Owns(old)); Assert.Equal(1u, connection.Depth); Assert.False(source.Released); called = true;
        });
        udp.BindPacketReceiver(dispatch); Assert.True(udp.Open(0)); old = registry.Cleanup().Transceivers[12];
        using var peer = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        peer.SendTo(new byte[] { 1, 0x70, 5, 0, 42 }, new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
        Assert.True(SpinWait.SpinUntil(() => { source.Pump(); return called; }, TimeSpan.FromSeconds(5)));
        Assert.False(registry.Owns(old)); Assert.True(udp.IsOpen(12)); Assert.False(source.Released);
        udp.Close(); Assert.True(source.Released);
    }

    /// <summary>단독 UDP 소유권을 수신 콜백에서 반납해도 Poll 복귀까지 실제 소켓을 보존한다.</summary>
    [Fact]
    public void DisposeInsideReceiveDefersNodeReleaseUntilPollReturns()
    {
        var registry = new RawConnectionRegistry(); var udp = new LocalUdpTransport(); udp.BindNativeRegistry(registry);
        var dispatch = Dispatch(); bool called = false; dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5);
        dispatch.RegisterCanonicalDirect(0x70, 0x1234, (_, connection, _) =>
        {
            called = true; udp.Dispose(); Assert.Same(connection, udp.Connection(12)); Assert.True(udp.IsOpen(12));
        });
        udp.BindPacketReceiver(dispatch); Assert.True(udp.Open(0)); uint token = registry.Cleanup().Transceivers[12];
        using var peer = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        peer.SendTo(new byte[] { 1, 0x70, 5, 0, 42 }, new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
        Assert.True(SpinWait.SpinUntil(() => { udp.Poll(); return called; }, TimeSpan.FromSeconds(5)));
        Assert.False(registry.Owns(token)); Assert.Equal(0u, registry.Cleanup().Transceivers[12]);
    }

    /// <summary>브로드캐스트의 가변 송신 관찰기는 같은 버퍼를 고친 뒤 실제 바이트를 보낸다.</summary>
    [Fact]
    public void BroadcastUsesMutatedPacketFromSharedObserver()
    {
        using var receiver = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        receiver.Bind(new IPEndPoint(IPAddress.Any, 0)); uint port = (uint)((IPEndPoint)receiver.LocalEndPoint!).Port;
        using var udp = new LocalUdpTransport(); var records = new List<(PacketConnection Connection, byte[] Bytes, ushort Length)>();
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078,
            new() { Now = () => 3, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { },
                Sent = (connection, bytes, length) => records.Add((connection, bytes.ToArray(), length)) });
        dispatch.ObservePacket(0x70, (packet, direction) => { Assert.Equal(1u, direction); packet.Span[4] = 99; });
        udp.BindPacketReceiver(dispatch); Assert.True(udp.Open(0)); byte[] packet = [1, 0x70, 5, 0, 42];
        Assert.True(udp.Broadcast(packet, port)); Assert.Equal(99, packet[4]);
        Assert.True(SpinWait.SpinUntil(() => receiver.Poll(0, SelectMode.SelectRead), TimeSpan.FromSeconds(5)));
        byte[] actual = new byte[32]; int count = receiver.Receive(actual); Assert.Equal(packet, actual[..count]);
        var record = Assert.Single(records); Assert.Same(udp.Connection(12), record.Connection); Assert.Equal(packet, record.Bytes); Assert.Equal(5, record.Length);
        // 연결되지 않은 UDP 일반 송신의 실제 실패도 시도 후 같은 기록 장치에 전달한다.
        Assert.False(udp.Send(packet)); Assert.Equal(2, records.Count); Assert.Equal(packet, records[1].Bytes); udp.Close();
    }
}
