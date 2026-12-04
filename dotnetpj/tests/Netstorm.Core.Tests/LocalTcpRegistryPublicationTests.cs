using Netstorm.Net;

// 실제 TCP 노드를 공통 Registry에 등록하고 같은 Source 수명으로 반납한다.
namespace Netstorm.Tests;

/// <summary>TCP의 실제 연결 등록과 반납이다.</summary>
public sealed class LocalTcpRegistryPublicationTests
{
    /// <summary>실제 TCP10을 같은 객체로 공개하고 Registry 종료까지 전체 Source가 살아 있다.</summary>
    [Fact]
    public void RegistryRetainsActualTcpNodeAndWholeSource()
    {
        using var server = new LocalTcpTransport(); server.Listen(0, "127.0.0.1");
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry);
        Assert.True(tcp.Connect("127.0.0.1", server.ListeningPort(), 10));
        var connection = Assert.IsType<PacketConnection>(tcp.Connection(10)); uint token = registry.Cleanup().Transceivers[10];
        Assert.NotEqual(0u, token); Assert.Same(connection, registry.Node(token));
        Assert.Throws<InvalidOperationException>(() => registry.SendMutable(10, new byte[] { 1, 0x16, 4, 0 }, new byte[1620]));
        source.Dispose(); Assert.False(source.Released); registry.Disconnect(10);
        Assert.True(source.Released); Assert.Equal(0u, registry.Cleanup().Transceivers[10]); Assert.False(tcp.HasConnection(10));
    }

    /// <summary>실제 수락 노드를 공통 pending에 공개하고 같은 닫기·반납 장치로 정리한다.</summary>
    [Fact]
    public void RegistryPublishesActualAcceptedPendingNode()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        using var peer = new LocalTcpTransport(); Assert.True(peer.Connect("127.0.0.1", tcp.ListeningPort(), 10));
        // 실제 비차단 accept가 공통 pending을 공개할 때까지 Poll한다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint token = registry.Cleanup().Pending[1]; Assert.Same(tcp.Connection(-1), registry.Node(token));
        registry.ClosePending(); Assert.Null(tcp.Connection(-1)); source.Dispose(); Assert.True(source.Released);
    }
}
