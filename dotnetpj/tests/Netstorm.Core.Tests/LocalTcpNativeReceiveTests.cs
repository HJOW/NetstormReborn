using System.Net;
using System.Net.Sockets;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 TCP에서 같은 연결과 가변 수신 프레임을 공통 분배기로 전달하는지 검사한다.
namespace Netstorm.Tests;

/// <summary>TCP의 실제 공통 프레임 분배다.</summary>
public sealed class LocalTcpNativeReceiveTests
{
    /// <summary>단일·집합 패킷을 같은 소켓 노드로 수신하고 콜백 중 닫기를 깊이0까지 지연한다.</summary>
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task ReceivesActualFrameOnSameConnectionAndDefersClose(bool aggregate)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        try
        {
            uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port; using var tcp = new LocalTcpTransport(() => 100);
            Assert.True(tcp.Connect("127.0.0.1", port, 10)); using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
            var node = Assert.IsType<PacketConnection>(tcp.Connection(10)); int calls = 0;
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
            { Now = () => 123, Record = (_, _, _) => { }, Terminate = value => value.Flags |= 0x40,
              Close = value => tcp.Close(unchecked((int)value.Sender)), Release = _ => { } });
            dispatch.Version(0x16, 1, 0); dispatch.RequireLength(0x16, 8);
            dispatch.Register(0x16, (sender, connection, packet) =>
            {
                calls++; Assert.Equal(10u, sender); Assert.Same(node, connection); Assert.Equal(1u, connection.Depth);
                Assert.Equal(new byte[] { 1, 0x16, 8, 0, 4, 5, 6, 7 }, packet.ToArray());
                tcp.Close(10); Assert.Same(node, tcp.Connection(10));
            });
            tcp.RegisterPacketReceiver(dispatch); byte[] body = [1, 0x16, 8, 0, 4, 5, 6, 7];
            byte[] wire = aggregate ? [0xff, 4, 12, 0, .. body] : body;
            await peer.GetStream().WriteAsync(wire).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            // 비차단 소켓의 실제 수신 완료까지 동일 Poll을 반복한다.
            Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return calls != 0; }, TimeSpan.FromSeconds(5)));
            Assert.Equal(1, calls); Assert.Equal(123u, node.Received); Assert.Null(tcp.Connection(10));
        }
        finally { listener.Stop(); }
    }
}
