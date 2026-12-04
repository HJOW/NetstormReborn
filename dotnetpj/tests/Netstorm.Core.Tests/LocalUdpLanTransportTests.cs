using System.Net;
using System.Net.Sockets;
using Netstorm.Net;

// 실제 UDP 소켓의 로컬 인터페이스와 브로드캐스트를 검사한다.
namespace Netstorm.Tests;

/// <summary>메타 검색이 사용하는 LAN UDP 물리 경계다.</summary>
public sealed class LocalUdpLanTransportTests
{
    /// <summary>임의 포트의 와일드카드 수신은 현재 호스트 IPv4와 루프백을 모두 받는다.</summary>
    [Fact]
    public void WildcardReceivesFromHostAddressAndLoopback()
    {
        using var udp = new LocalUdpTransport(); Assert.True(udp.Open(0)); uint port = udp.ListeningPort(); Assert.NotEqual(0u, port);
        var received = new List<byte[]>(); udp.RegisterDispatch(frame => { received.Add(frame.ToArray()); return true; });
        IPAddress host = Dns.GetHostAddresses(Dns.GetHostName()).FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address)) ?? IPAddress.Loopback;
        using var peer = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        byte[] first = [1, 0x66, 5, 0, 42]; byte[] second = [1, 0x66, 5, 0, 43];
        peer.SendTo(first, new IPEndPoint(host, (int)port)); peer.SendTo(second, new IPEndPoint(IPAddress.Loopback, (int)port));
        Assert.True(SpinWait.SpinUntil(() => { udp.Poll(); return received.Count == 2; }, TimeSpan.FromSeconds(5)));
        Assert.Contains(received, packet => packet.SequenceEqual(first)); Assert.Contains(received, packet => packet.SequenceEqual(second));
        udp.Close(); Assert.Equal(0u, udp.ListeningPort());
    }

    /// <summary>실제 제한 브로드캐스트는 OS가 고른 상대 포트의 수신기에 원문 바이트를 전달한다.</summary>
    [Fact]
    public void BroadcastReachesWildcardListenerOnEphemeralPort()
    {
        using var receiver = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        receiver.Bind(new IPEndPoint(IPAddress.Any, 0)); uint port = (uint)((IPEndPoint)receiver.LocalEndPoint!).Port;
        using var udp = new LocalUdpTransport(); Assert.True(udp.Open(0));
        byte[] packet = [1, 0x66, 5, 0, 44]; Assert.True(udp.Broadcast(packet, port));
        Assert.True(SpinWait.SpinUntil(() => receiver.Poll(0, SelectMode.SelectRead), TimeSpan.FromSeconds(5)));
        byte[] actual = new byte[32]; int count = receiver.Receive(actual); Assert.Equal(packet, actual[..count]);
    }
}
