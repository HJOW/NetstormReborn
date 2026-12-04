using System.Net;
using System.Net.Sockets;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 TCP 연결에서 가변 송신 관찰기와 현재 노드 재확인을 검사한다.
namespace Netstorm.Tests;

/// <summary>TCP 가변 패킷 송신의 공유 관찰기다.</summary>
public sealed class LocalTcpMutableSendTests
{
    /// <summary>관찰기가 선언 길이를 쓰면 원본 집합 프레임이 실제 루프백에 전송된다.</summary>
    [Fact]
    public async Task ObserverFinalizesMutablePacketBeforeRealSocketSend()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        try
        {
            uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port; using var tcp = new LocalTcpTransport();
            Assert.True(tcp.Connect("127.0.0.1", port, 10));
            using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
            _ = tcp.Poll();
            var dispatch = Dispatch(); int count = 0;
            dispatch.Registration(0x16).PacketObserver = (packet, direction) =>
            { Assert.Equal(1u, direction); count++; packet.Span[2] = 6; packet.Span[3] = 0; };
            tcp.RegisterPacketObservers(dispatch); byte[] message = [1, 0x16, 0, 0, 42, 43, 99];
            Assert.True(tcp.SendMutable(10, message)); tcp.Flush(); Assert.Equal(1, count);
            byte[] received = new byte[10]; await peer.GetStream().ReadExactlyAsync(received).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(new byte[] { 0xff, 4, 10, 0, 1, 0x16, 6, 0, 42, 43 }, received); Assert.Equal(6, message[2]);
            Assert.Throws<InvalidOperationException>(() => tcp.Send(10, new byte[] { 0xff, 4, 4, 0 }));
        }
        finally { listener.Stop(); }
    }

    /// <summary>관찰기에서 해당 연결을 닫으면 이전 노드에 송신하지 않는다.</summary>
    [Fact]
    public async Task ClosedCurrentNodeIsNotSentAfterObserver()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        try
        {
            uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port; using var tcp = new LocalTcpTransport();
            Assert.True(tcp.Connect("127.0.0.1", port, 10));
            using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
            _ = tcp.Poll();
            var dispatch = Dispatch(); dispatch.Registration(0x16).PacketObserver = (packet, _) => { packet.Span[2] = 4; tcp.Close(10); };
            tcp.RegisterPacketObservers(dispatch); byte[] message = [1, 0x16, 0, 0];
            Assert.False(tcp.SendMutable(10, message)); Assert.Equal(4, message[2]);
        }
        finally { listener.Stop(); }
    }

    /// <summary>실제 공유 등록표를 가진 독립 분배기를 생성한다.</summary>
    private static RawPacketDispatch Dispatch() => new(OriginalEdition.Patch1078, new()
    { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
}
