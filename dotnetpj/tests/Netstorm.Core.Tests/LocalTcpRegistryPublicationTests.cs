using Netstorm.Core.Original;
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
    /// <summary>등록된 같은 수락 소켓의 준비·버퍼·flush 가상이 실제 유선 집합으로 이어진다.</summary>
    [Fact]
    public async Task RegistryInvokesActualPendingSocketDevices()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        using var peer = new System.Net.Sockets.TcpClient(); await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 비차단 accept가 같은 실제 pending을 공개할 때까지 기다린다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint token = registry.Cleanup().Pending[1]; var node = registry.Node(token);
        Assert.Equal(1, registry.SocketReadiness(token)); registry.SetBufferedNative(token); Assert.NotEqual(0u, node.Flags & 2);
        Assert.True(tcp.Send(-1, new byte[] { 1, 0x16, 4, 0 })); Assert.Equal(0, peer.Available);
        registry.FlushDirect(token); byte[] wire = new byte[8]; await peer.GetStream().ReadExactlyAsync(wire).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new byte[] { 0xff, 4, 8, 0, 1, 0x16, 4, 0 }, wire);
        registry.ClosePending(); source.Dispose(); Assert.True(source.Released);
    }

    /// <summary>공통 표 송신이 관찰기의 길이 변경을 반영해 실제 수락 소켓으로 전달한다.</summary>
    [Fact]
    public async Task RegistrySendsThroughSelectedSocketAndObserver()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
        { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        int calls = 0; dispatch.Registration(0x16).PacketObserver = (packet, direction) =>
        { Assert.Equal(1u, direction); calls++; packet.Span[2] = 6; };
        tcp.RegisterPacketObservers(dispatch);
        using var peer = new System.Net.Sockets.TcpClient(); await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 실제 수락이 현재 공통 표에 공개될 때까지 진행한다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        byte[] packet = [1, 0x16, 0, 0, 42, 43, 99];
        Assert.True(registry.SendMutable(-1, packet, ReadOnlyMemory<byte>.Empty));
        byte[] wire = new byte[6]; await peer.GetStream().ReadExactlyAsync(wire).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new byte[] { 1, 0x16, 6, 0, 42, 43 }, wire); Assert.Equal(1, calls);
        registry.ClosePending(); source.Dispose(); Assert.True(source.Released);
    }

    /// <summary>공통 표 직접 수신이 실제 프레임과 상대 종료를 같은 노드에서 처리한다.</summary>
    [Fact]
    public async Task RegistryReceivesFrameAndPeerCloseFromSelectedSocket()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        var received = new List<byte>(); tcp.RegisterDispatch(frame => { received.Add(frame[1]); return true; });
        using var peer = new System.Net.Sockets.TcpClient(); await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 실제 수락 노드가 공통 pending에 공개될 때까지 진행한다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint token = registry.Cleanup().Pending[1]; await peer.GetStream().WriteAsync(new byte[] { 1, 0x16, 4, 0 });
        // 부분 수신이 끝날 때까지 같은 실제 노드를 직접 호출한다.
        Assert.True(SpinWait.SpinUntil(() => registry.ReceiveDirect(token).Consumed, TimeSpan.FromSeconds(5)));
        Assert.Contains((byte)0x16, received); peer.Close();
        // 상대 종료 알림이 같은 노드의 실제 반납과 별칭 제거에 도달할 때까지 진행한다.
        Assert.True(SpinWait.SpinUntil(() => { if (!registry.Owns(token)) return true; _ = registry.ReceiveDirect(token); return !registry.Owns(token); }, TimeSpan.FromSeconds(5)));
        Assert.Contains((byte)2, received); Assert.Equal(0u, registry.Cleanup().Pending[1]);
        source.Dispose(); Assert.True(source.Released);
    }

    /// <summary>수신 콜백에서 재배치한 노드를 이후 현재 슬롯으로 다시 찾는다.</summary>
    [Fact]
    public async Task ReceiveCallbackMovesCurrentRegistrySlot()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        tcp.RegisterDispatch(frame => { if (frame[1] == 0x16) registry.Assign(-1, 3, 1, registry.SetBufferedNative); return true; });
        using var peer = new System.Net.Sockets.TcpClient(); await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 수락 노드의 실제 pending 공개를 기다린다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint token = registry.Cleanup().Pending[1]; PacketConnection original = registry.Node(token);
        await peer.GetStream().WriteAsync(new byte[] { 1, 0x16, 4, 0 });
        // 프레임 콜백이 같은 노드를 현재 3번 슬롯으로 옮길 때까지 진행한다.
        Assert.True(SpinWait.SpinUntil(() => registry.ReceiveDirect(token).Consumed, TimeSpan.FromSeconds(5)));
        Assert.Null(tcp.Connection(-1)); Assert.Same(original, tcp.Connection(3));
        Assert.True(tcp.HasConnection(3)); Assert.True(tcp.IsOpen(3)); Assert.Equal(1, tcp.Status(3));
        Assert.Equal(original.Address, tcp.Address(3));
        Assert.False(tcp.Send(-1, new byte[] { 1, 0x16, 4, 0 }));
        Assert.True(tcp.Send(3, new byte[] { 1, 0x16, 4, 0 })); tcp.FlushOne(3);
        byte[] wire = new byte[8]; await peer.GetStream().ReadExactlyAsync(wire).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new byte[] { 0xff, 4, 8, 0, 1, 0x16, 4, 0 }, wire);
        tcp.Close(3); Assert.Null(tcp.Connection(3)); source.Dispose(); Assert.True(source.Released);
    }

    /// <summary>직접 수신 콜백의 연결표 반납과 Source 반납을 호출 복귀까지 안전하게 유지한다.</summary>
    [Fact]
    public async Task DirectReceiveCallbackCanReleaseRegistryNodeAndSource()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        bool called = false;
        tcp.RegisterDispatch(frame =>
        {
            if (frame[1] == 0x16)
            {
                called = true; registry.Disconnect(-1); source.Dispose();
                Assert.False(source.Released); Assert.Equal(0u, registry.Cleanup().Pending[1]);
            }
            return true;
        });
        using var peer = new System.Net.Sockets.TcpClient(); await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 수락 노드가 같은 공통 pending에 공개될 때까지 진행한다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint token = registry.Cleanup().Pending[1]; await peer.GetStream().WriteAsync(new byte[] { 1, 0x16, 4, 0 });
        // 실제 수신 콜백이 연결과 외부 소유권을 반납할 때까지 진행한다.
        Assert.True(SpinWait.SpinUntil(() => registry.ReceiveDirect(token).Consumed, TimeSpan.FromSeconds(5)));
        Assert.True(called); Assert.False(registry.Owns(token)); Assert.True(source.Released);
    }

    /// <summary>원본 분배 깊이에서 연결표 반납을 요청하면 복귀 후 같은 실제 노드를 정리한다.</summary>
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task NativeReceiveDefersRegistryReleaseUntilCallbackReturns(bool aggregate)
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
        {
            Now = () => 123, Record = (_, _, _) => { },
            Terminate = _ => throw new InvalidOperationException("다른 Source 종료 사용"),
            Close = _ => throw new InvalidOperationException("다른 Source 닫기 사용"),
            Release = _ => throw new InvalidOperationException("다른 Source 반납 사용")
        });
        dispatch.Version(0x16, 1, 0); dispatch.RequireLength(0x16, 4); bool called = false;
        tcp.BindPacketReceiver(dispatch);
        dispatch.Register(0x16, (_, connection, _) =>
        {
            called = true; Assert.Equal(1u, connection.Depth); registry.Disconnect(-1); source.Dispose();
            Assert.True(registry.Owns(registry.TokenFor(connection))); Assert.False(source.Released);
        });
        using var peer = new System.Net.Sockets.TcpClient(); await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 실제 수락 노드가 현재 공통 pending에 공개될 때까지 진행한다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint token = registry.Cleanup().Pending[1];
        byte[] wire = aggregate ? [0xff, 4, 8, 0, 1, 0x16, 4, 0] : [1, 0x16, 4, 0];
        await peer.GetStream().WriteAsync(wire);
        // 같은 실제 노드가 수신할 때까지 호출하고 콜백 반환 뒤 반납을 확인한다.
        Assert.True(SpinWait.SpinUntil(() => registry.ReceiveDirect(token).Consumed, TimeSpan.FromSeconds(5)));
        Assert.True(called); Assert.Equal(0u, registry.Cleanup().Pending[1]); Assert.False(registry.Owns(token)); Assert.True(source.Released);
    }

    /// <summary>수신 종료 중 별칭을 새 노드로 교체하고 재진입해도 새 연결을 유지한다.</summary>
    [Fact]
    public async Task NativeReceiveReleasePreservesReplacementAliasDuringReentry()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
        { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        dispatch.Version(0x16, 1, 0); dispatch.RequireLength(0x16, 4); tcp.BindPacketReceiver(dispatch);
        using var first = new System.Net.Sockets.TcpClient(); using var second = new System.Net.Sockets.TcpClient();
        try
        {
            await first.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
            await second.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
            // 두 실제 수락 노드가 공통 pending에 게시될 때까지 진행한다.
            Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[2] != 0; }, TimeSpan.FromSeconds(5)));
            var slots = registry.Cleanup(); uint old = slots.Pending[1], replacement = slots.Pending[2];
            PacketConnection oldNode = registry.Node(old), replacementNode = registry.Node(replacement); registry.PublishConnect(3, old);
            bool called = false; dispatch.Register(0x16, (_, connection, _) =>
            {
                called = true; Assert.Same(oldNode, connection); Assert.Equal(1u, connection.Depth);
                registry.Disconnect(-1); registry.PublishConnect(3, replacement); source.Dispose();
                _ = registry.ReceiveDirect(old); Assert.True(registry.Owns(old)); Assert.False(source.Released);
            });
            await first.GetStream().WriteAsync(new byte[] { 1, 0x16, 4, 0 });
            // 이전 노드의 실제 수신과 callback을 마친다.
            Assert.True(SpinWait.SpinUntil(() => registry.ReceiveDirect(old).Consumed, TimeSpan.FromSeconds(5)));
            Assert.True(called); Assert.False(registry.Owns(old)); Assert.Equal(0u, slots.Pending[1]);
            Assert.Equal(replacement, slots.Transceivers[3]); Assert.Same(replacementNode, tcp.Connection(3));
            Assert.Equal(replacement, slots.Pending[2]); Assert.Equal(1u, slots.Sync.PendingCount);
            slots.Transceivers[3] = 0; registry.ClosePending(); Assert.False(registry.Owns(replacement));
        }
        finally { source.Dispose(); }
        Assert.True(source.Released);
    }

    /// <summary>상대 종료 알림에서 같은 노드를 재수신해도 종료 알림은 한 번만 발생한다.</summary>
    [Fact]
    public async Task TerminateCallbackCanReenterDirectReceiveWithoutDuplicateNotification()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        uint token = 0; int notifications = 0;
        tcp.RegisterDispatch(frame =>
        {
            if (frame[1] == 2)
            {
                notifications++;
                if (notifications == 1) _ = registry.ReceiveDirect(token);
            }
            return true;
        });
        using var peer = new System.Net.Sockets.TcpClient(); await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 실제 수락 노드가 현재 공통 pending에 공개될 때까지 진행한다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        token = registry.Cleanup().Pending[1]; peer.Close();
        // 종료 통지와 재진입이 같은 노드의 최종 반납까지 진행되는지 확인한다.
        Assert.True(SpinWait.SpinUntil(() => { if (!registry.Owns(token)) return true; _ = registry.ReceiveDirect(token); return !registry.Owns(token); }, TimeSpan.FromSeconds(5)));
        Assert.Equal(1, notifications); Assert.Equal(0u, registry.Cleanup().Pending[1]); source.Dispose(); Assert.True(source.Released);
    }

    /// <summary>다른 Source의 현재 준비값을 주소 해석 전에 한 번만 읽어 재사용한다.</summary>
    [Fact]
    public void ConnectReusesCurrentForeignRegistryNodeBeforeParsing()
    {
        var registry = new RawConnectionRegistry(); int calls = 0; int readiness = -1;
        uint token = registry.Track(new PacketConnection(), () => { }, () => { }, readiness: () => { calls++; return readiness; });
        registry.PublishConnect(10, token); using var tcp = new LocalTcpTransport(); tcp.BindNativeRegistry(registry);
        Assert.True(tcp.ConnectPeerText(null!, 0, 10)); Assert.Equal(1, calls);
        readiness = 0;
        Assert.Throws<ArgumentException>(() => tcp.ConnectPeerText("127.0.0.999", 100, 10));
        Assert.Equal(2, calls); Assert.Equal(token, registry.Cleanup().Transceivers[10]);
        registry.Disconnect(10);
    }

    /// <summary>TCP 직접 재배치가 같은 Registry 슬롯과 실제 노드의 버퍼 상태를 함께 바꾼다.</summary>
    [Fact]
    public async Task TcpAssignMovesRegistrySlotAndSameSocket()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        using var peer = new System.Net.Sockets.TcpClient(); await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 실제 소켓 수락과 공통 pending 공개를 기다린다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint token = registry.Cleanup().Pending[1]; PacketConnection node = registry.Node(token);
        tcp.AssignConnection(-1, 3);
        Assert.Equal(0u, registry.Cleanup().Pending[1]); Assert.Equal(token, registry.Cleanup().Transceivers[3]);
        Assert.Equal(3u, node.Sender); Assert.NotEqual(0u, node.Flags & 2); Assert.Same(node, tcp.Connection(3));
        Assert.Throws<InvalidOperationException>(() => tcp.AssignConnection(-1, 4));
        tcp.Close(3); Assert.False(registry.Owns(token)); source.Dispose(); Assert.True(source.Released);
    }

    /// <summary>클라이언트 수락 노드는 서버 슬롯을 거부하고 같은 실제 소켓을 9번에 배치한다.</summary>
    [Fact]
    public async Task ClientAssignUsesSlotNineAndPreservesActualSocket()
    {
        var registry = new RawConnectionRegistry(); var tcp = new LocalTcpTransport();
        var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        using var peer = new System.Net.Sockets.TcpClient();
        try
        {
            await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
            // 실제 수락이 현재 pending 표에 공개될 때까지 진행한다.
            Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
            uint token = registry.Cleanup().Pending[1]; PacketConnection node = registry.Node(token);
            Assert.Throws<InvalidOperationException>(() => tcp.AssignConnection(-1, 3, false));
            Assert.Equal(token, registry.Cleanup().Pending[1]);
            tcp.AssignConnection(-1, 9, false);
            Assert.Equal(0u, registry.Cleanup().Pending[1]); Assert.Equal(token, registry.Cleanup().Transceivers[9]);
            Assert.Equal(9u, node.Sender); Assert.NotEqual(0u, node.Flags & 2); Assert.Same(node, tcp.Connection(9));
            registry.Disconnect(9); Assert.False(registry.Owns(token));
        }
        finally { source.Dispose(); }
        Assert.True(source.Released);
    }

    /// <summary>진단 중 pending 슬롯이 교체되면 복귀 뒤 현재 실제 TCP 노드를 재배치한다.</summary>
    [Fact]
    public async Task NativeAssignRereadsActualPendingSocketAfterAssertion()
    {
        var registry = new RawConnectionRegistry(); var tcp = new LocalTcpTransport();
        var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        using var first = new System.Net.Sockets.TcpClient(); using var second = new System.Net.Sockets.TcpClient();
        try
        {
            await first.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
            await second.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
            // 실제 두 소켓이 대기 슬롯에 공개될 때까지 진행한다.
            Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[2] != 0; }, TimeSpan.FromSeconds(5)));
            var slots = registry.Cleanup(); uint old = slots.Pending[1], replacement = slots.Pending[2];
            PacketConnection oldNode = registry.Node(old), replacementNode = registry.Node(replacement); int diagnostics = 0;
            registry.AssignNative(-1, 3, 0, (_, _, line) =>
            {
                Assert.Equal(0xb3u, line); diagnostics++;
                (slots.Pending[1], slots.Pending[2]) = (slots.Pending[2], slots.Pending[1]);
            });
            Assert.Equal(1, diagnostics); Assert.Equal(replacement, slots.Transceivers[3]);
            Assert.Equal(0u, slots.Pending[1]); Assert.Equal(old, slots.Pending[2]);
            Assert.Same(replacementNode, tcp.Connection(3)); Assert.Same(oldNode, tcp.Connection(-2));
            Assert.Equal(3u, replacementNode.Sender); Assert.NotEqual(0u, replacementNode.Flags & 2);
            Assert.Equal(uint.MaxValue, oldNode.Sender); Assert.Equal(0u, oldNode.Flags & 2);
            registry.Disconnect(3); registry.ClosePending(); Assert.False(registry.Owns(old)); Assert.False(registry.Owns(replacement));
        }
        finally { source.Dispose(); }
        Assert.True(source.Released);
    }

    /// <summary>대기 번호를 재사용해도 이전에 재배치한 실제 노드의 닫힘을 Poll이 처리한다.</summary>
    [Fact]
    public async Task PollClosesMovedSocketAfterPendingNumberIsReused()
    {
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        using var first = new System.Net.Sockets.TcpClient(); await first.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 첫 수락 노드를 3번에 배치해 같은 pending 번호를 다시 비운다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint token = registry.Cleanup().Pending[1]; PacketConnection moved = registry.Node(token); tcp.AssignConnection(-1, 3);
        using var second = new System.Net.Sockets.TcpClient(); await second.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
        // 두 번째 실제 소켓이 이전과 같은 pending 번호를 다시 차지한다.
        Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[1] != 0; }, TimeSpan.FromSeconds(5)));
        uint next = registry.Cleanup().Pending[1]; Assert.NotEqual(token, next); moved.Flags |= 0x40;
        tcp.BeginPoll(); tcp.EndPoll();
        Assert.False(registry.Owns(token)); Assert.Equal(0u, registry.Cleanup().Transceivers[3]);
        Assert.True(registry.Owns(next)); Assert.Same(registry.Node(next), tcp.Connection(-1));
        registry.ClosePending(); source.Dispose(); Assert.True(source.Released);
    }

    /// <summary>과거 대기 번호가 사전에 남아도 공통 표의 빈 31칸을 모두 수락한다.</summary>
    [Fact]
    public async Task AcceptCapacityUsesRegistryAfterHighPendingSlotIsMoved()
    {
        var registry = new RawConnectionRegistry(); var old = new List<uint>();
        // 다른 Source가 사용하는 앞쪽 30개 pending을 실제 표에 등록한다.
        for (int index = 0; index < 30; index++)
        {
            uint token = registry.Track(new PacketConnection(), () => { }, () => { });
            old.Add(token); registry.Accept(token);
        }
        var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); tcp.Listen(0, "127.0.0.1");
        var peers = new List<System.Net.Sockets.TcpClient>();
        try
        {
            var movedPeer = new System.Net.Sockets.TcpClient(); peers.Add(movedPeer);
            await movedPeer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
            // 실제 소켓을 31번째 pending에 수락한 후 3번으로 옮긴다.
            Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[31] != 0; }, TimeSpan.FromSeconds(5)));
            uint moved = registry.Cleanup().Pending[31]; tcp.AssignConnection(-31, 3);
            // 앞쪽 30칸의 다른 Source 별칭을 모두 반환한다.
            foreach (uint token in old) registry.Forget(token);
            // 새 실제 접속 31개를 대기열에 넣는다.
            for (int index = 0; index < 31; index++)
            {
                var peer = new System.Net.Sockets.TcpClient(); peers.Add(peer);
                await peer.ConnectAsync("127.0.0.1", (int)tcp.ListeningPort()).WaitAsync(TimeSpan.FromSeconds(5));
            }
            // 과거 -31 사전 항목과 별개로 공통 표의 31번째 새 소켓을 수락한다.
            Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Pending[31] != 0; }, TimeSpan.FromSeconds(5)));
            Assert.Equal(31u, registry.Cleanup().Sync.PendingCount); Assert.NotEqual(moved, registry.Cleanup().Pending[31]);
            Assert.Same(registry.Node(moved), tcp.Connection(3));
        }
        finally
        {
            registry.ClosePending(); registry.Disconnect(3); source.Dispose();
            // 검사가 실패해도 실제 상대 소켓을 모두 닫는다.
            foreach (var peer in peers) peer.Dispose();
        }
        Assert.True(source.Released);
    }

    /// <summary>접속 초기 패킷은 복제해 보관하고 실제 연결 알림 뒤 같은 소켓으로 보낸다.</summary>
    [Fact]
    public async Task ConnectPacketWaitsForRealConnectNotification()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); listener.Start();
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
        { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        int observed = 0; dispatch.ObservePacket(0x58, (_, direction) => { Assert.Equal(1u, direction); observed++; });
        tcp.BindPacketReceiver(dispatch);
        try
        {
            uint port = (uint)((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            byte[] packet = [1, 0x58, 5, 0, 77]; Assert.True(tcp.Connect("127.0.0.1", port, 10, packet)); packet[4] = 1;
            using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.NotEqual(0u, registry.Cleanup().Buffers[10]); Assert.Equal(0, peer.Available); Assert.Equal(1, observed);
            // 실제 연결 통지에서 복제 패킷을 전송 장치에 전달하고 저장 슬롯을 비운다.
            Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return registry.Cleanup().Buffers[10] == 0; }, TimeSpan.FromSeconds(5)));
            tcp.FlushOne(10); byte[] wire = new byte[9]; await peer.GetStream().ReadExactlyAsync(wire).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(new byte[] { 0xff, 4, 9, 0, 1, 0x58, 5, 0, 77 }, wire); Assert.Equal(2, observed);
            registry.Disconnect(10); source.Dispose(); Assert.True(source.Released);
        }
        finally { listener.Stop(); }
    }

    /// <summary>상대 종료도 지연 FIFO에 보관하고 앞선 수신 뒤 실제 종료를 배송한다.</summary>
    [Fact]
    public async Task DelayedPeerShutdownWaitsForQueuedPacketsAndTermination()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); listener.Start();
        var registry = new RawConnectionRegistry(); var tcp = new LocalTcpTransport();
        var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry); tcp.BindNativeRegistry(registry);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
        { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
        var events = new List<int>(); dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5);
        dispatch.RegisterCanonicalDirect(0x70, 0x1234, (_, _, packet) => events.Add(packet.Span[4]));
        dispatch.RegisterCanonicalDirect(2, 0x1235, (_, _, _) => { events.Add(2); registry.Disconnect(10); });
        tcp.BindPacketReceiver(dispatch); double wall = 0;
        try
        {
            uint port = (uint)((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            Assert.True(tcp.Connect("127.0.0.1", port, 10));
            using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
            // 연결 알림을 즉시 마친 다음 같은 실제 노드에 지연 FIFO를 설치한다.
            _ = tcp.Poll(); tcp.BindPacketDelay(new PacketDelayGlobals { Wall = () => wall, Random = () => 0 });
            uint token = registry.Cleanup().Transceivers[10]; PacketConnection node = registry.Node(token);
            await peer.GetStream().WriteAsync(new byte[] { 1, 0x70, 5, 0, 42 }); peer.Close();
            // 상대 종료까지 수신해도 FIFO 기한 전에는 노드와 등록을 보유한다.
            Assert.True(SpinWait.SpinUntil(() => { _ = tcp.Poll(); return (node.Flags & 0x10) != 0; }, TimeSpan.FromSeconds(5)));
            Assert.Empty(events); Assert.True(registry.Owns(token)); Assert.Same(node, tcp.Connection(10));
            _ = tcp.Poll(); Assert.Empty(events); Assert.True(registry.Owns(token));
            wall = 1; _ = tcp.Poll();
            Assert.Equal(new[] { 42, 2 }, events); Assert.False(registry.Owns(token)); Assert.Null(tcp.Connection(10));
        }
        finally { listener.Stop(); source.Dispose(); }
        Assert.True(source.Released);
    }

    /// <summary>접속 거부의 준비 조회는 소켓만 닫고 실제 연결 등록과 종료 통지를 보존한다.</summary>
    [Fact]
    public void RefusedConnectReadinessClosesSocketWithoutReleasingRegistryNode()
    {
        using var reserved = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork,
            System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
        reserved.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0));
        uint port = (uint)((System.Net.IPEndPoint)reserved.LocalEndPoint!).Port;
        var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var source = new MetaConnectionTransport(tcp, new LocalUdpTransport(), registry);
        routes.Publish(source); tcp.BindNativeRegistry(registry); int terminated = 0;
        tcp.RegisterDispatch(frame => { if (frame[1] == 2) terminated++; return true; });
        Assert.True(tcp.Connect("127.0.0.1", port, 10)); uint token = registry.Cleanup().Transceivers[10];
        // 리스너가 없는 예약 포트의 비동기 접속 오류가 드러날 때까지 조회한다.
        Assert.True(SpinWait.SpinUntil(() => tcp.Status(10) < 0, TimeSpan.FromSeconds(5)));
        Assert.False(tcp.IsOpen(10)); Assert.True(tcp.HasConnection(10)); Assert.True(registry.Owns(token));
        Assert.Equal(0, tcp.Status(10)); Assert.Equal(0, terminated); Assert.NotEqual(0, tcp.LastError());
        registry.Disconnect(10); source.Dispose(); Assert.True(source.Released);
    }
}
