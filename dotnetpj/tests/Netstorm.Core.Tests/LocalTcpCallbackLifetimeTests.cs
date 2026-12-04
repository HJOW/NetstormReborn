using System.Net;
using System.Net.Sockets;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 TCP 콜백이 복귀할 때까지 같은 장치가 유지되는지 검사한다.
namespace Netstorm.Tests;

/// <summary>TCP 송신 관찰기와 Poll의 실제 수명 대여다.</summary>
public sealed class LocalTcpCallbackLifetimeTests
{
    /// <summary>관찰기에서 외부 소유권을 반납해도 같은 노드가 송신 복귀까지 유지된다.</summary>
    [Fact]
    public async Task SendObserverRetainsSocketUntilReturn()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        try
        {
            uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port; var tcp = new LocalTcpTransport();
            Assert.True(tcp.Connect("127.0.0.1", port, 10));
            using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5)); _ = tcp.Poll();
            var node = Assert.IsType<PacketConnection>(tcp.Connection(10)); var dispatch = Dispatch();
            dispatch.Registration(0x16).PacketObserver = (packet, _) => { packet.Span[2] = 4; tcp.Dispose(); Assert.Same(node, tcp.Connection(10)); };
            tcp.RegisterPacketObservers(dispatch); Assert.True(tcp.SendMutable(10, new byte[] { 1, 0x16, 0, 0 }));
            Assert.Null(tcp.Connection(10)); Assert.Throws<ObjectDisposedException>(() => tcp.Listen(0)); tcp.Dispose();
        }
        finally { listener.Stop(); }
    }

    /// <summary>접속 알림에서 소유권을 반납해도 같은 Poll이 끝난 뒤에만 장치를 반납한다.</summary>
    [Fact]
    public async Task PollCallbackRetainsSocketUntilReturn()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        try
        {
            uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port; var tcp = new LocalTcpTransport();
            Assert.True(tcp.Connect("127.0.0.1", port, 10));
            using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
            bool called = false; tcp.RegisterDispatch(frame => { if (frame[1] == 1) { called = true; tcp.Dispose(); Assert.True(tcp.HasConnection(10)); } return true; });
            _ = tcp.Poll(); Assert.True(called); Assert.Null(tcp.Connection(10)); Assert.Throws<ObjectDisposedException>(() => tcp.Listen(0));
        }
        finally { listener.Stop(); }
    }

    /// <summary>실제 송신 관찰기 표를 가진 독립 분배기다.</summary>
    private static RawPacketDispatch Dispatch() => new(OriginalEdition.Patch1078, new()
    { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
}
