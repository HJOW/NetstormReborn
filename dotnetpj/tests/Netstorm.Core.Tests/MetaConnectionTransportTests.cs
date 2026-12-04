using Netstorm.Net;

// 실제 TCP 연결 주소로 같은 메타 전송 소유자와 배송 수명을 선택한다.
namespace Netstorm.Tests;

/// <summary>메타 TCP·UDP 묶음의 실제 Source 대여다.</summary>
public sealed class MetaConnectionTransportTests
{
    /// <summary>동일 노드로 TCP·UDP 전체를 빌리고 배송이 끝난 뒤에만 반납한다.</summary>
    [Fact]
    public void ActualTcpNodeSelectsSharedOwnerUntilBorrowEnds()
    {
        using var server = new LocalTcpTransport(); server.Listen(0, "127.0.0.1");
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); var source = new MetaConnectionTransport(tcp, udp, registry);
        routes.Publish(source); Assert.True(tcp.Connect("127.0.0.1", server.ListeningPort(), 10));
        var node = Assert.IsType<PacketConnection>(tcp.Connection(10)); using var borrowed = routes.Resolve(node);
        Assert.NotNull(borrowed); Assert.Same(source, borrowed.Device); Assert.Same(tcp, borrowed.Network.Tcp);
        Assert.Same(udp, borrowed.Network.Udp); Assert.Same(source, borrowed.Network.Lifetime);
        Assert.Null(routes.Resolve(new PacketConnection())); source.Dispose(); Assert.False(source.Released); Assert.True(tcp.HasConnection(10));
        borrowed.Dispose(); Assert.True(source.Released); Assert.False(tcp.HasConnection(10));
    }

    /// <summary>TCP 알림 콜백에서 외부 소유권을 반납해도 전체 메타 Source는 Poll 복귀까지 유지된다.</summary>
    [Fact]
    public async Task TcpPollPinsWholeMetaSourceUntilCallbackReturns()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); listener.Start();
        try
        {
            uint port = (uint)((System.Net.IPEndPoint)listener.LocalEndpoint).Port; var tcp = new LocalTcpTransport();
            var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), new RawConnectionRegistry());
            Assert.True(tcp.Connect("127.0.0.1", port, 10));
            using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
            bool called = false; tcp.RegisterDispatch(frame =>
            {
                if (frame[1] == 1) { called = true; Assert.Throws<InvalidOperationException>(source.Pump); source.Dispose(); Assert.False(source.Released); Assert.True(tcp.HasConnection(10)); }
                return true;
            });
            source.Pump(); Assert.True(called); Assert.True(source.Released); Assert.False(tcp.HasConnection(10));
        }
        finally { listener.Stop(); }
    }
}
