using Netstorm.Net;

// 실제 TCP 소켓과 같은 패킷 연결 객체의 필드를 검사한다.
namespace Netstorm.Tests;

/// <summary>연결·수락·재배치 동안 동일한 실제 TCP 노드를 검사한다.</summary>
public sealed class LocalTcpConnectionIdentityTests
{
    /// <summary>실제 연결과 수락이 서로 다른 객체를 갖고 재배치는 기존 객체를 보존한다.</summary>
    [Fact]
    public void ActualSocketNodeKeepsConnectionIdentityAcrossAssignment()
    {
        uint serverTime = 200, clientTime = 100;
        using var server = new LocalTcpTransport(() => serverTime++); using var client = new LocalTcpTransport(() => clientTime++);
        server.Listen(0, "127.0.0.1"); uint port = server.ListeningPort(); Assert.True(client.Connect("127.0.0.1", port, 10));
        var outgoing = Assert.IsType<PacketConnection>(client.Connection(10));
        Assert.Equal(10u, outgoing.Sender); Assert.Equal(0x26u, outgoing.Flags);
        Assert.Equal(100u, outgoing.Received); Assert.Equal(101u, outgoing.Heartbeat); Assert.Equal(2, outgoing.Address[0]);
        // 실제 accept가 준비될 때까지 같은 비차단 Poll을 다시 수행한다.
        Assert.True(SpinWait.SpinUntil(() => { _ = server.Poll(); return server.Connection(-1) is not null; }, TimeSpan.FromSeconds(5)));
        var pending = Assert.IsType<PacketConnection>(server.Connection(-1)); Assert.NotSame(outgoing, pending);
        Assert.Equal(uint.MaxValue, pending.Sender); Assert.Equal(0x24u, pending.Flags);
        Assert.Equal(200u, pending.Received); Assert.Equal(201u, pending.Heartbeat);
        server.AssignConnection(-1, 1); Assert.Null(server.Connection(-1)); Assert.Same(pending, server.Connection(1));
        Assert.Equal(1u, pending.Sender); Assert.Equal(0x26u, pending.Flags);
        client.Close(10); Assert.NotEqual(0u, outgoing.Flags & 0x40); Assert.False(client.IsOpen(10));
        Assert.True(client.OwnsConnection(outgoing)); _ = client.Poll(); Assert.False(client.OwnsConnection(outgoing));
    }

    /// <summary>수신 깊이가 남은 노드는 닫힘 표시만 하고 마지막 복귀 뒤 실제 소켓을 반납한다.</summary>
    [Fact]
    public void ClosedNodeRemainsAliveUntilReceiveDepthReturnsToZero()
    {
        using var server = new LocalTcpTransport(); using var client = new LocalTcpTransport();
        server.Listen(0, "127.0.0.1"); Assert.True(client.Connect("127.0.0.1", server.ListeningPort(), 10));
        var connection = Assert.IsType<PacketConnection>(client.Connection(10)); connection.Depth = 2;
        client.Close(10); Assert.True(client.HasConnection(10)); Assert.False(client.IsOpen(10)); Assert.Same(connection, client.Connection(10));
        _ = client.Poll(); Assert.Same(connection, client.Connection(10));
        connection.Depth = 0; _ = client.Poll(); Assert.Null(client.Connection(10));
    }
}
