using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 내부 전송과 공유 Registry로 Source 수명/이전 노드/단일ID 순회를 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>수신 콜백과 Session 교체 중에도 실제 장치와 마지막 쓰기를 보존한다.</summary>
public sealed class CompositeMissionTransportTests
{
    /// <summary>실제 장기 Client 입력과 외부 장치 관찰이다.</summary>
    private sealed class Devices
    {
        /// <summary>같은 실제 Player9 저장소다.</summary>
        public byte[] Players { get; } = new byte[1620];
        /// <summary>현재 실제 서버 권한이다.</summary>
        public bool Server { get; set; } = true;
        /// <summary>같은 장기 Registry다.</summary>
        public RawConnectionRegistry Registry { get; } = new();
        /// <summary>종료/반납의 실제 같은 노드를 관찰한다.</summary>
        public List<(string Kind, PacketConnection Node)> Effects { get; } = [];
        /// <summary>외부 시계 입력이며 매 조회를 구별한다.</summary>
        private uint _now = 100;
        /// <summary>실제 전송이 호출하는 장치를 제공한다.</summary>
        public PacketDispatchHooks Hooks() => new()
        {
            Now = () => ++_now, Record = (_, _, _) => { }, Terminate = node => Effects.Add(("terminate", node)), Close = node => Effects.Add(("close", node)), Release = node => Effects.Add(("release", node)), Players = () => Players,
        };
        /// <summary>현재 실제 Client 물리를 유지하는 내부 Source를 아직 열지 않고 생성한다.</summary>
        public CompositeMissionTransport Source(PacketRegistrationTable? table = null) => new(CompositeTransportRole.InternalMission, Players, () => Server, Hooks(), Registry, this, table);
        /// <summary>같은 Registry의 실제 Source 경로를 노드 생성 전에 바인딩한다.</summary>
        public ClientPacketSources Sources() { var sources = new ClientPacketSources(); sources.BindRegistry(Registry); return sources; }
    }
    /// <summary>실제 송신/수신을 구별할 독립 메시지 입력이다.</summary>
    private static byte[] Message(byte value = 77) => [1, 0x24, 5, 0, value];
    /// <summary>이 검사에서 선택되지 않는 로그인도 실제 실패 수신기로 등록한다.</summary>
    private static void NoLogin(CompositeMissionTransport source) => source.InternalTransport.RegisterLogin((_, _, _) => throw new InvalidOperationException("이 입력에 없는 로그인"));
    /// <summary>실제 내부 connect/accept/owner 배치를 선택한다.</summary>
    private static void Assigned(CompositeMissionTransport source)
    {
        NoLogin(source); source.Serve(6799); source.Connect(new byte[20], 6799); Assert.Equal(0, source.Poll()); source.Assign(-1, 1);
    }

    /// <summary>실제 pending 로그인→재배치→같은 Client9 응답과 표/Player 보존을 검증한다.</summary>
    [Fact]
    public void ActualLoginAndReplyUseOneRegistryTableAndPendingNode()
    {
        var devices = new Devices(); devices.Players[180 + 0x50] = 1; byte[] before = devices.Players.ToArray(); ClientPacketSources sources = devices.Sources(); using var source = devices.Source(); sources.Publish(source);
        int login = 0, reply = 0, observed = 0;
        source.InternalTransport.RegisterLogin((sender, node, packet) =>
        {
            Assert.Equal(uint.MaxValue, sender); Assert.Same(source.InternalTransport.Server, node); Assert.Equal(1u, node.Depth); using NativeBattleSource? selected = sources.Resolve(node); Assert.NotNull(selected); Assert.Same(source, selected.Device);
            Assert.Equal("Alice", LocalMissionPackets.ReadLocalMissionLogin(packet).Handle); login++; source.Assign(-1, 1); Assert.True(source.SendMutable(1, Message(88))); source.Flush();
        });
        source.Dispatch.Version(0x24, 1, 0); source.Dispatch.ObservePacket(0x24, (_, sending) => { if (sending != 0) observed++; });
        source.Dispatch.Register(0x24, (sender, node, packet) => { Assert.Equal(9u, sender); Assert.Same(source.InternalTransport.Client, node); Assert.Equal((byte)88, packet.Span[4]); reply++; });
        source.Serve(6799); Assert.False(source.Exists(9)); Assert.Equal(0u, devices.Registry.Cleanup().Pending[1]); source.Serve(9999); Assert.Equal(6799u, source.InternalTransport.Port()); source.Connect(new byte[20], 9999);
        var request = LocalMissionPackets.MakeLocalMissionLogin(1, "Alice", new byte[] { 1, 2, 3 }); Assert.True(source.Send(9, request.BytesMemory())); source.Flush(); Assert.Equal(2, source.Poll());
        Assert.Equal(1, login); Assert.Equal(1, reply); Assert.Equal(1, observed); Assert.Equal(1u, source.InternalTransport.Owner()); Assert.Same(source.Dispatch.Registrations, source.InternalTransport.Dispatch.Registrations); Assert.Equal(before, devices.Players);
        source.CloseRoom(); Assert.DoesNotContain(devices.Registry.Cleanup().Transceivers, token => token != 0);
    }

    /// <summary>외부 owner 반납 뒤에도 등록 노드/배송 대여가 실제 장치를 유지하고 마지막에만 반납한다.</summary>
    [Fact]
    public void RegisteredNodesAndDeliveryKeepActualSourceUntilLastRelease()
    {
        var devices = new Devices(); ClientPacketSources sources = devices.Sources(); var source = devices.Source(); sources.Publish(source); Assigned(source);
        NativeBattleSource delivery = Assert.IsType<NativeBattleSource>(sources.Resolve(source.InternalTransport.Client)); var weak = new WeakNativeBattleSource(delivery); delivery.Dispose(); source.Dispose(); Assert.False(source.Released);
        NativeBattleSource restored = Assert.IsType<NativeBattleSource>(weak.Lock()); Assert.Same(source, restored.Device); Assert.Null(sources.Resolve(new PacketConnection { Sender = 9 }));
        source.CloseRoom(); Assert.False(source.Released); restored.Dispose(); Assert.True(source.Released); Assert.Null(weak.Lock()); Assert.Null(sources.Resolve(source.InternalTransport.Client));
    }

    /// <summary>새 미션의 Poll이 이전 Source server1의 실제 type2 종료를 소비하여 재사용 칸을 반납한다.</summary>
    [Fact]
    public void NewSourcePollConsumesOldActualServerEndAndCloseRoomKeepsOtherOwners()
    {
        var devices = new Devices(); ClientPacketSources sources = devices.Sources(); using var old = devices.Source(); sources.Publish(old); Assigned(old); PacketConnection oldServer = old.InternalTransport.Server; old.Close(9); Assert.Same(oldServer, old.Connection(1));
        using var current = devices.Source(old.Dispatch.Registrations); sources.Publish(current); NoLogin(current); current.Serve(6799); current.Connect(new byte[20], 6799); int ended = 0; current.Dispatch.Register(2, (_, node, _) => { Assert.Same(oldServer, node); ended++; old.Close(1); });
        Assert.Throws<InvalidOperationException>(() => current.Connection(1)); Assert.Throws<InvalidOperationException>(() => current.Send(1, Message())); Assert.Equal(0, current.Poll()); Assert.Equal(1, ended);
        Assert.Equal(0u, devices.Registry.Cleanup().Transceivers[1]); Assert.Contains(devices.Effects, effect => effect.Kind == "release" && ReferenceEquals(effect.Node, oldServer)); Assert.Same(current.InternalTransport.Server, current.Connection(-1));
        old.CloseRoom(); Assert.True(current.IsOpen(9)); Assert.Same(current.InternalTransport.Server, current.Connection(-1)); current.CloseRoom();
    }

    /// <summary>외부 실제 가상 장치도 같은 pending각1회와 현재 정상ID 재선택 순서를 사용한다.</summary>
    [Fact]
    public void GlobalIdPassUsesActualRegisteredCallbacksAndRereadsAfterReplacement()
    {
        var devices = new Devices(); using var source = devices.Source(); var trace = new List<string>();
        var pendingNode = new PacketConnection(); uint pending = devices.Registry.Track(pendingNode, () => { }, () => { }, receive: () => { trace.Add("pending"); return new(true, true); }); Assert.Equal(-1, devices.Registry.Accept(pending));
        var replacementNode = new PacketConnection(); uint replacement = devices.Registry.Track(replacementNode, () => { }, () => { }, flush: () => trace.Add("new-flush"), receive: () => { trace.Add("new-receive"); return new(true, false); });
        var initialNode = new PacketConnection(); uint initial = devices.Registry.Track(initialNode, () => { }, () => { }, flush: () => { trace.Add("old-flush"); devices.Registry.PublishConnect(0, replacement); }, receive: () => { trace.Add("old-receive"); devices.Registry.PublishConnect(0, replacement); return new(true, true); });
        devices.Registry.Register(0, initial); source.Flush(); Assert.Equal(new[] { "old-flush" }, trace); trace.Clear(); devices.Registry.PublishConnect(0, initial);
        Assert.Equal(3, source.Poll()); Assert.Equal(new[] { "pending", "old-receive", "new-receive" }, trace); source.CloseRoom(); Assert.Equal(replacement, devices.Registry.Cleanup().Transceivers[0]); Assert.Equal(pending, devices.Registry.Cleanup().Pending[1]);
        devices.Registry.CloseAll(); devices.Registry.ShutdownTrackedDevices();
    }

    /// <summary>실제 수신 callback 안에서 외부/노드가 반납돼도 Poll의 끝까지 장치를 유지한다.</summary>
    [Fact]
    public void ReleaseInsideActualReceiveWaitsForPollEndAndResetsGuards()
    {
        var devices = new Devices(); devices.Players[180 + 0x50] = 1; ClientPacketSources sources = devices.Sources(); var source = devices.Source(); sources.Publish(source); Assigned(source); using PacketRegistrationLease lease = source.BindSession(devices); bool received = false;
        source.Dispatch.Version(0x24, 1, 0); source.Dispatch.Register(0x24, (_, node, _) =>
        {
            Assert.True(source.ConnectionCallbackActive()); Assert.Equal(1u, node.Depth); Assert.Throws<InvalidOperationException>(() => source.Poll()); source.Dispose(); source.CloseRoom(); Assert.False(source.Released); received = true;
        });
        Assert.True(source.Send(9, Message())); source.Flush(); _ = source.Poll(); Assert.True(received); Assert.True(source.Released); Assert.Equal(0u, source.InternalTransport.Client.Depth | source.InternalTransport.Server.Depth); Assert.False(source.ConnectionCallbackActive());
    }

    /// <summary>App 최종 정리는 실제 Source를 pin한 채 노드→listener 순서로 닫고 약한 경로를 비운다.</summary>
    [Fact]
    public void ShutdownRetainsSourceAcrossNodeAndListenerCleanup()
    {
        var devices = new Devices(); ClientPacketSources sources = devices.Sources(); var source = devices.Source(); sources.Publish(source); Assigned(source); source.Dispose(); Assert.False(source.Released); bool closed = false;
        sources.Shutdown(() => { devices.Registry.CloseAll(); Assert.False(source.Released); closed = true; }); Assert.True(closed); Assert.True(source.Released); Assert.Null(sources.Resolve(source.InternalTransport.Client));
    }

    /// <summary>실제 수신 실패 뒤 coordinator와 backend guard가 모두 회수돼 다음Poll을 허용한다.</summary>
    [Fact]
    public void ReceiveFailurePreservesExceptionAndAllowsNextPoll()
    {
        var devices = new Devices(); ClientPacketSources sources = devices.Sources(); using var source = devices.Source(); sources.Publish(source); Assigned(source); var failure = new InvalidOperationException("명시 수신 실패");
        source.Dispatch.Version(0x24, 1, 0); source.Dispatch.Register(0x24, (_, _, _) => throw failure); Assert.True(source.Send(9, Message())); source.Flush(); Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => source.Poll())); Assert.Equal(0, source.Poll()); source.CloseRoom();
    }

    /// <summary>지원하지 않는 역할과 누락 분배 후크는 생성 전 거부하며 Registry를 건드리지 않는다.</summary>
    [Fact]
    public void InvalidRoleAndBrokenHooksFailBeforeTouchingRegistry()
    {
        var devices = new Devices();
        Assert.Throws<ArgumentOutOfRangeException>(() => new CompositeMissionTransport((CompositeTransportRole)99, devices.Players, () => devices.Server, devices.Hooks(), devices.Registry, devices));
        var broken = new PacketDispatchHooks { Now = null, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } };
        Assert.Throws<ArgumentException>(() => new CompositeMissionTransport(CompositeTransportRole.LanHost, devices.Players, () => devices.Server, broken, devices.Registry, devices));
        Assert.All(devices.Registry.Cleanup().Transceivers, token => Assert.Equal(0u, token)); Assert.Empty(devices.Effects);
    }

    /// <summary>b3e1: 메타 인계 없는 단독 LAN Host/Client가 실제 루프백 TCP 수락·재배치·양방향 송수신·정리까지 수행한다.</summary>
    [Fact]
    public void StandaloneLanHostAndClientCompleteLoopbackHandshakeAndCleanup()
    {
        var hostDevices = new Devices { Server = true };
        var clientDevices = new Devices { Server = false };
        var hostSources = hostDevices.Sources();
        var clientSources = clientDevices.Sources();
        using var host = new CompositeMissionTransport(CompositeTransportRole.LanHost, hostDevices.Players, () => hostDevices.Server, hostDevices.Hooks(), hostDevices.Registry, hostDevices);
        using var client = new CompositeMissionTransport(CompositeTransportRole.LanClient, clientDevices.Players, () => clientDevices.Server, clientDevices.Hooks(), clientDevices.Registry, clientDevices);
        hostSources.Publish(host);
        clientSources.Publish(client);

        Assert.NotNull(host.SharedNetwork().Tcp);
        Assert.Null(host.SharedNetwork().Udp);
        Assert.Same(host.SharedNetwork().Tcp, host.SharedNetwork().Lifetime);
        Assert.True(host.SharesNetwork(host.SharedNetwork()));
        Assert.NotNull(client.SharedNetwork().Tcp);
        Assert.True(client.SharesNetwork(client.SharedNetwork()));
        Assert.True(client.CanPromoteToLanHost);

        hostDevices.Players[180 + 0x50] = 1;
        clientDevices.Players[180 * 8 + 0x50] = 1;
        NoLogin(host);
        var hostReceived = new List<byte>();
        var clientReceived = new List<byte>();
        host.Dispatch.Version(0x24, 1, 0);
        host.Dispatch.Register(0x24, (_, _, packet) => hostReceived.Add(packet.Span[4]));
        client.Dispatch.Version(0x24, 1, 0);
        client.Dispatch.Register(0x24, (_, _, packet) => clientReceived.Add(packet.Span[4]));

        host.Serve(0);
        uint port = host.SharedNetwork().Tcp!.ListeningPort();
        Assert.NotEqual(0u, port);
        client.ConnectPeerText("127.0.0.1", port);

        // 실제 비동기 루프백 수락이 완료될 때까지 양쪽을 폴링한다.
        for (int turn = 0; turn < 100 && (!host.Exists(-1) || client.Status(9) != 1); turn++)
        {
            host.Poll();
            client.Poll();
            if (!host.Exists(-1) || client.Status(9) != 1) Thread.Sleep(5);
        }

        Assert.True(host.Exists(-1));
        Assert.Equal(1, client.Status(9));
        host.Assign(-1, 1);
        Assert.True(host.Exists(1));

        Assert.True(client.Send(9, Message(42)));
        Assert.True(host.Send(1, Message(84)));
        client.Flush();
        host.Flush();

        // 양쪽이 모두 메시지를 받을 때까지 최대 100번 폴링한다.
        for (int turn = 0; turn < 100 && (hostReceived.Count == 0 || clientReceived.Count == 0); turn++)
        {
            host.Poll();
            client.Poll();
            if (hostReceived.Count == 0 || clientReceived.Count == 0) Thread.Sleep(5);
        }

        Assert.Equal(new byte[] { 42 }, hostReceived);
        Assert.Equal(new byte[] { 84 }, clientReceived);

        client.CloseRoom();
        host.CloseRoom();
        Assert.All(hostDevices.Registry.Cleanup().Transceivers, token => Assert.Equal(0u, token));
        Assert.All(clientDevices.Registry.Cleanup().Transceivers, token => Assert.Equal(0u, token));
        client.Dispose();
        host.Dispose();
        Assert.True(client.Released);
        Assert.True(host.Released);
    }

    /// <summary>b3e1: RebindWorld가 내부→LAN 역할 전환 시 기존 연결·등록표·후크를 유지하고 Client→Host 승격을 허용한다.</summary>
    [Fact]
    public void RebindWorldSwitchesBetweenInternalAndLanRolesPreservingRegistrationsAndConnections()
    {
        var devices = new Devices { Server = true };
        var sources = devices.Sources();
        using var transport = devices.Source();
        sources.Publish(transport);
        Assigned(transport);
        uint existingToken = devices.Registry.Cleanup().Transceivers[1];
        Assert.NotEqual(0u, existingToken);

        int calls = 0;
        transport.Dispatch.Version(0x24, 1, 0);
        transport.Dispatch.Register(0x24, (_, _, _) => calls++);

        // 콜백 활성 중이 아니면 InternalMission -> LanHost 전환과 기존 내부 연결 유지를 허용한다.
        var reboundOwner = new object();
        transport.RebindWorld(CompositeTransportRole.LanHost, devices.Players, () => devices.Server, devices.Hooks(), reboundOwner);
        Assert.Equal(CompositeTransportRole.LanHost, transport.Role);
        Assert.NotNull(transport.SharedNetwork().Tcp);
        Assert.Equal(existingToken, devices.Registry.Cleanup().Transceivers[1]);
        Assert.True(transport.SharesNetwork(transport.SharedNetwork()));

        Assert.True(transport.Send(9, Message(55)));
        transport.Flush();
        Assert.Equal(1, transport.Poll());
        Assert.Equal(1, calls);

        // Editor와 일반/LAN 간 교차 전환 및 잘못된 역할은 거부한다.
        Assert.Throws<NotSupportedException>(() => transport.RebindWorld(CompositeTransportRole.Editor, devices.Players, () => devices.Server, devices.Hooks(), reboundOwner));
        Assert.Throws<ArgumentOutOfRangeException>(() => transport.RebindWorld((CompositeTransportRole)99, devices.Players, () => devices.Server, devices.Hooks(), reboundOwner));
        transport.CloseRoom();

        // 단독 LAN Client도 Serve(port) 호출 시 host로 승격한다.
        var lanClientDevices = new Devices { Server = true };
        using var lanClient = new CompositeMissionTransport(CompositeTransportRole.LanClient, lanClientDevices.Players, () => lanClientDevices.Server, lanClientDevices.Hooks(), lanClientDevices.Registry, lanClientDevices);
        lanClient.Dispatch.Version(0x27, 1, 0);
        lanClient.Dispatch.Register(0x27, (_, _, _) => { });
        Assert.True(lanClient.CanPromoteToLanHost);
        lanClient.Serve(0);
        Assert.Equal(CompositeTransportRole.LanHost, lanClient.Role);
        Assert.False(lanClient.CanPromoteToLanHost);
        Assert.NotEqual(0u, lanClient.SharedNetwork().Tcp!.ListeningPort());
        lanClient.CloseRoom();
    }

    /// <summary>b3e2: CompositeTransportRole.Editor가 자체 생성 및 기존 EditorLocalTransport 인계를 지원하고 수명을 정상 반납한다.</summary>
    [Fact]
    public void EditorRoleSupportsFreshAndBorrowedEditorTransportAndFullLifecycle()
    {
        var devices = new Devices { Server = true };
        var sources = devices.Sources();
        using var composite = new CompositeMissionTransport(CompositeTransportRole.Editor, devices.Players, () => devices.Server, devices.Hooks(), devices.Registry, devices);
        sources.Publish(composite);

        Assert.Equal(CompositeTransportRole.Editor, composite.Role);
        Assert.Same(composite.EditorTransport, composite.SharedNetwork().Editor);
        Assert.Same(composite, composite.SharedNetwork().Composite);
        Assert.True(composite.SharesNetwork(composite.SharedNetwork()));
        Assert.Throws<InvalidOperationException>(() => _ = composite.InternalTransport);

        int received = 0;
        composite.Dispatch.Version(0x24, 1, 0);
        composite.Dispatch.Register(0x24, (_, _, _) => received++);

        composite.Serve(6799);
        Assert.True(composite.IsOpen(9));
        Assert.Equal(1, composite.Status(9));
        Assert.Equal(0, composite.Poll());
        Assert.True(composite.IsOpen(-1));
        composite.Assign(-1, 1);
        Assert.Same(composite.EditorTransport.Pending, composite.Connection(1));

        // ClientPacketSources.Resolve 결과가 Editor와 Composite 모두를 동일하게 가리킨다.
        using (var resolved = sources.Resolve(composite.EditorTransport.Client))
        {
            Assert.NotNull(resolved);
            Assert.Same(composite, resolved.Network.Composite);
            Assert.Same(composite.EditorTransport, resolved.Network.Editor);
        }

        Assert.True(composite.Send(9, Message(91)));
        composite.Flush();
        Assert.Equal(1, composite.Poll());
        Assert.Equal(1, received);
        composite.CloseRoom();
        composite.Dispose();
        Assert.True(composite.Released);
        Assert.True(composite.EditorTransport.Released);

        // 기존 EditorLocalTransport를 인계한 경우 외부 반납 전까지 유지한다.
        var borrowDevices = new Devices { Server = true };
        var borrowSources = borrowDevices.Sources();
        using var ownedEditor = new EditorLocalTransport(borrowDevices.Players, () => borrowDevices.Server, borrowDevices.Hooks(), borrowDevices.Registry);
        borrowSources.Publish(ownedEditor);
        using NativeBattleSource borrowSource = Assert.IsType<NativeBattleSource>(borrowSources.Resolve(ownedEditor.Listener));
        var wrapped = new CompositeMissionTransport(CompositeTransportRole.Editor, borrowDevices.Players, () => borrowDevices.Server, borrowDevices.Hooks(), borrowDevices.Registry, borrowDevices, network: borrowSource.Network);
        Assert.Same(ownedEditor, wrapped.EditorTransport);
        borrowSource.Dispose();
        wrapped.Dispose();
        Assert.True(wrapped.Released);
        Assert.False(ownedEditor.Released);
    }
    /// <summary>이전 실제 장치의 수신 예외를 보존하고 두 Poll guard를 회수해 다음 진입을 허용한다.</summary>
    [Fact]
    public void ForeignReceiveFailureIsPreservedAndBothPollGuardsReset()
    {
        var devices = new Devices(); using var source = devices.Source(); bool fail = true; var expected = new InvalidOperationException("실제 이전 수신 실패");
        uint token = devices.Registry.Track(new PacketConnection(), () => { }, () => { }, receive: () => { if (fail) { fail = false; throw expected; } return default; }); devices.Registry.Register(12, token);
        Assert.Same(expected, Assert.Throws<InvalidOperationException>(() => source.Poll())); Assert.Equal(0, source.Poll()); Assert.Equal(token, devices.Registry.Cleanup().Transceivers[12]); devices.Registry.CloseAll();
    }

}
