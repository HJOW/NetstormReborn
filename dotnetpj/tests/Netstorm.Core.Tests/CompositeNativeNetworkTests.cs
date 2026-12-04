using System.Net;
using System.Net.Sockets;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 메타 소켓/등록표를 인계한 일반 전투 수송의 현재 노드와 수명을 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>별도 게임 창 없이 실제 루프백 TCP와 같은 Source 장부를 사용한다.</summary>
public sealed class CompositeNativeNetworkTests
{
    /// <summary>모든 값이 빈 network는 종전처럼 새 내부 장치 생성이며 메타 인계로 오해하지 않는다.</summary>
    [Fact]
    public void EmptyNetworkKeepsInternalCreationContract()
    {
        byte[] players = new byte[1620];
        using var transport = new CompositeMissionTransport(CompositeTransportRole.InternalMission, players, () => false, Hooks(players), new(), players, network: new());
        Assert.Equal(CompositeTransportRole.InternalMission, transport.Role); Assert.NotNull(transport.InternalTransport);
        Assert.Null(transport.SharedNetwork().Tcp); Assert.Null(transport.SharedNetwork().Udp);
    }

    /// <summary>같은 현재 노드/분배기에 연결할 실제 시계·기록·닫기 경계다.</summary>
    private static PacketDispatchHooks Hooks(byte[] players) => new()
    {
        Now = () => 1, Players = () => players, Record = (_, _, _) => { },
        Terminate = _ => { }, Close = _ => { }, Release = _ => { },
    };

    /// <summary>원문 AF_INET·network endian 포트·loopback IPv4와 TCP 표식을 포함한 실제20BYTE 주소다.</summary>
    private static byte[] NativeAddress(uint port)
    {
        byte[] address = new byte[20]; address[0] = 2; address[2] = (byte)(port >> 8); address[3] = (byte)port;
        address[4] = 127; address[7] = 1; address[16] = LocalTcpTransport.TcpProtocolBit; return address;
    }

    /// <summary>실제 State8 전송 진입점이 binary20BYTE의 내장/명시 포트를 사용하고 기존9는 주소를 읽기 전에 재사용한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TypedCompositeConnectUsesRealEndpointAndReusesCurrentNine(bool explicitPort)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        try
        {
            byte[] players = new byte[1620]; var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
            var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); using var meta = new MetaConnectionTransport(tcp, udp, registry);
            tcp.BindNativeRegistry(registry); udp.BindNativeRegistry(registry); routes.Publish(meta);
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, Hooks(players)); tcp.BindPacketReceiver(dispatch); udp.BindPacketReceiver(dispatch);
            using var transport = new CompositeMissionTransport(CompositeTransportRole.LanClient, players, () => false, Hooks(players), registry, players, network: meta.SharedNetwork());
            routes.Publish(transport);
            try
            {
                uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port;
                transport.Connect(NativeAddress(explicitPort ? 1u : port), explicitPort ? port : 0);
                using TcpClient peer = await listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                transport.Poll(); Assert.Equal(1, transport.Status(9)); PacketConnection node = Assert.IsType<PacketConnection>(transport.Connection(9));
                byte[] actual = transport.Address(9); Assert.Equal(port, ((uint)actual[2] << 8) | actual[3]); Assert.Equal(127, actual[4]);
                transport.Connect(new byte[20], uint.MaxValue); Assert.Same(node, transport.Connection(9)); Assert.False(listener.Pending());
            }
            finally { transport.CloseRoom(); }
        }
        finally { listener.Stop(); }
    }

    /// <summary>실제 새 TCP 노드가 없을 때 주소 물리·프로토콜·공인 IPv4를 소켓 생성 전에 거부한다.</summary>
    [Fact]
    public void InvalidTypedAddressNeverCreatesTcpNode()
    {
        using var tcp = new LocalTcpTransport();
        Assert.Throws<ArgumentException>(() => tcp.Connect(new byte[19].AsMemory(), 6799));
        byte[] family = NativeAddress(6799); family[0] = 3;
        Assert.Throws<ArgumentException>(() => tcp.Connect(family.AsMemory(), 0));
        // TCP 누락과 서로 섞일 수 없는 원문 프로토콜 표식을 각각 거부한다.
        foreach (byte protocol in new byte[] { 0, 0x18, 0x30 })
        {
            byte[] address = NativeAddress(6799); address[16] = protocol;
            Assert.Throws<ArgumentException>(() => tcp.Connect(address.AsMemory(), 0));
        }
        byte[] external = NativeAddress(6799); Array.Fill(external, (byte)8, 4, 4);
        Assert.Throws<ArgumentException>(() => tcp.Connect(external.AsMemory(), 0)); Assert.False(tcp.HasConnection(9));
    }

    /// <summary>일반 UDP의 실제 미접속 송신 실패에서도 같은 Memory 시작 위치·미작성 tail·호출자 바이트를 보존한다.</summary>
    [Fact]
    public void CompositeUdpMutableObserverUsesOriginalMemorySliceBeforeRealSendFailure()
    {
        byte[] players = new byte[1620]; var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); using var meta = new MetaConnectionTransport(tcp, udp, registry);
        tcp.BindNativeRegistry(registry); udp.BindNativeRegistry(registry); routes.Publish(meta);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, Hooks(players)); tcp.BindPacketReceiver(dispatch); udp.BindPacketReceiver(dispatch); Assert.True(udp.Open(0));
        using var transport = new CompositeMissionTransport(CompositeTransportRole.LanClient, players, () => false, Hooks(players), registry, players, network: meta.SharedNetwork());
        routes.Publish(transport); int observed = 0;
        transport.Dispatch.ObservePacket(0x24, (packet, direction) =>
        {
            Assert.Equal(1u, direction); Assert.Equal(6, packet.Length); observed++;
            packet.Span[2] = 5; packet.Span[3] = 0; packet.Span[4] = 99;
        });
        try
        {
            byte[] buffer = [0xaa, 1, 0x24, 0, 0, 7, 8, 0xbb];
            Assert.False(transport.SendMutable(12, buffer.AsMemory(1, 6))); Assert.Equal(1, observed);
            Assert.Equal(new byte[] { 0xaa, 1, 0x24, 5, 0, 99, 8, 0xbb }, buffer);
        }
        finally { transport.CloseRoom(); }
    }

    /// <summary>기존 실제 TCP9를 인계해 가변 송신/수신하고 마지막 배송이 끝날 때 전체 소유자를 반납한다.</summary>
    [Fact]
    public async Task ExistingTcpIsUsedForSendReceiveAndSurvivesMetaExternalRelease()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        try
        {
            byte[] players = new byte[1620]; var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
            var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); using var meta = new MetaConnectionTransport(tcp, udp, registry);
            tcp.BindNativeRegistry(registry); udp.BindNativeRegistry(registry); routes.Publish(meta);
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, Hooks(players)); tcp.BindPacketReceiver(dispatch); udp.BindPacketReceiver(dispatch);
            uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port;
            Assert.True(tcp.Connect("127.0.0.1", port, 9));
            using TcpClient peer = await listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            PacketConnection node = Assert.IsType<PacketConnection>(tcp.Connection(9));
            using var transport = new CompositeMissionTransport(CompositeTransportRole.LanClient, players, () => false, Hooks(players), registry, players, network: meta.SharedNetwork());
            routes.Publish(transport); using NativeBattleSource delivery = Assert.IsType<NativeBattleSource>(routes.Resolve(node));
            Assert.Same(transport, delivery.Device); Assert.Same(tcp, delivery.Network.Tcp); Assert.Same(udp, delivery.Network.Udp);
            Assert.Same(dispatch.Registrations, transport.Dispatch.Registrations); Assert.Same(node, transport.Connection(9));
            Assert.True(transport.SharesNetwork(meta.SharedNetwork())); Assert.True(transport.SharesNetwork(transport.SharedNetwork()));
            Assert.Throws<InvalidOperationException>(() => transport.InternalTransport);
            meta.Dispose(); Assert.False(meta.Released);
            // 실제 연결 완료 알림을 소비한 뒤 원문 buffered 집합 프레임을 송신한다.
            transport.Poll(); Assert.Equal(1, transport.Status(9));
            // 실제 기존9가 있으면 문자열을 해석하기 전에 같은 TCP를 재사용한다.
            transport.ConnectPeerText("이 문자열은 기존9의 재사용 뒤에는 조회하지 않는다", port);
            transport.Dispatch.Observe(0x24, static _ => { }); transport.Dispatch.Version(0x24, 1, 0); transport.Dispatch.RequireLength(0x24, 5);
            bool received = false; transport.Dispatch.Register(0x24, (_, actual, packet) => { Assert.Same(node, actual); Assert.Equal(99, packet.Span[4]); received = true; });
            byte[] outgoing = [1, 0x24, 5, 0, 77]; Assert.True(transport.SendMutable(9, outgoing)); transport.Flush();
            byte[] actualBytes = new byte[9];
            await peer.GetStream().ReadExactlyAsync(actualBytes, TestContext.Current.CancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.Equal(new byte[] { 0xff, 4, 9, 0, 1, 0x24, 5, 0, 77 }, actualBytes);
            await peer.GetStream().WriteAsync(new byte[] { 1, 0x24, 5, 0, 99 }, TestContext.Current.CancellationToken);
            DateTime end = DateTime.UtcNow.AddSeconds(5);
            // 실제 OS 수신 준비까지 같은 복합 Poll만 실행하며 성공 플래그는 등록된 수신기가 쓴다.
            while (!received && DateTime.UtcNow < end) { transport.Poll(); if (!received) await Task.Delay(1, TestContext.Current.CancellationToken); }
            Assert.True(received); Assert.Equal(1, transport.Status(9));
            transport.Dispose(); Assert.False(transport.Released); transport.CloseRoom(); Assert.False(meta.Released);
            delivery.Dispose(); Assert.True(transport.Released); Assert.True(meta.Released); Assert.Equal(0u, registry.Cleanup().Transceivers[9]);
        }
        finally { listener.Stop(); }
    }

    /// <summary>다른 표를 가진 실제 두 장치와 불완전한 network를 반납 대여 생성 전에 거부한다.</summary>
    [Fact]
    public void MismatchedTablesAndMissingOwnerAreRejectedWithoutRetainingMeta()
    {
        byte[] players = new byte[1620]; var registry = new RawConnectionRegistry(); var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport();
        using var meta = new MetaConnectionTransport(tcp, udp, registry); tcp.BindNativeRegistry(registry); udp.BindNativeRegistry(registry);
        tcp.BindPacketReceiver(new(OriginalEdition.Patch1078, Hooks(players))); udp.BindPacketReceiver(new(OriginalEdition.Patch1078, Hooks(players)));
        Assert.Throws<ArgumentException>(() => new CompositeMissionTransport(CompositeTransportRole.LanClient, players, () => false, Hooks(players), registry, players, network: meta.SharedNetwork()));
        Assert.Throws<ArgumentException>(() => new CompositeMissionTransport(CompositeTransportRole.LanClient, players, () => false, Hooks(players), registry, players, network: new() { Tcp = tcp, Udp = udp }));
        meta.Dispose(); Assert.True(meta.Released);
    }
}
