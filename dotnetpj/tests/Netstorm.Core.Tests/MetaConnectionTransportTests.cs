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
}
