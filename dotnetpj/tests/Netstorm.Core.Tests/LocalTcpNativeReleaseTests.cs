using Netstorm.Net;

// TCP 소켓 닫기와 같은 물리 노드 반납을 구분해 검사한다.
namespace Netstorm.Tests;

/// <summary>TCP 공통 분배기의 실제 close·release 경계다.</summary>
public sealed class LocalTcpNativeReleaseTests
{
    /// <summary>소켓 닫기 뒤 같은 노드를 유지하고 별도 반납 뒤에만 제거한다.</summary>
    [Fact]
    public void NativeCloseAndReleaseSelectSameActualNode()
    {
        using var server = new LocalTcpTransport(); using var tcp = new LocalTcpTransport();
        server.Listen(0, "127.0.0.1"); Assert.True(tcp.Connect("127.0.0.1", server.ListeningPort(), 10));
        var node = Assert.IsType<PacketConnection>(tcp.Connection(10));
        Assert.Throws<InvalidOperationException>(() => tcp.ReleaseNativeConnection(node));
        Assert.Throws<InvalidOperationException>(() => tcp.CloseNativeConnection(new PacketConnection()));
        tcp.CloseNativeConnection(node); Assert.Same(node, tcp.Connection(10)); Assert.False(tcp.IsOpen(10));
        node.Depth = 1; Assert.Throws<InvalidOperationException>(() => tcp.ReleaseNativeConnection(node));
        node.Depth = 0; tcp.ReleaseNativeConnection(node); Assert.Null(tcp.Connection(10));
    }

    /// <summary>이미 반납된 노드는 전체 닫기에서 과거 flags를 다시 쓰지 않는다.</summary>
    [Fact]
    public void CloseAllDoesNotChangeAlreadyReleasedNode()
    {
        using var server = new LocalTcpTransport(); using var tcp = new LocalTcpTransport();
        server.Listen(0, "127.0.0.1"); Assert.True(tcp.Connect("127.0.0.1", server.ListeningPort(), 10));
        var node = Assert.IsType<PacketConnection>(tcp.Connection(10)); uint flags = node.Flags;
        tcp.CloseNativeConnection(node); tcp.ReleaseNativeConnection(node); tcp.CloseAll();
        Assert.Equal(flags, node.Flags);
    }
}
