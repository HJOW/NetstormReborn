using Netstorm.Net;
using System.Net;
using System.Net.Sockets;
using Netstorm.Client.Player;
using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 실제 Game의 메타 접속 상태의 실제 Game 장치 결선을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Game의 메타 접속 상태의 실제 서버 목록과 진행 창을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaTransportGameTests
{
    /// <summary>실제 Game 수명의 동일 전송과 TCP 연결 Source를 공개하고 반납한다.</summary>
    // 루프백 I/O 뒤에도 SDL 창을 생성한 스레드에서 조회·반납한다.
    [Fact]
    public void GameOwnsAndPublishesSameActualMetaTransport() => SdlGameTestThread.Run(async () =>
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var queue = new InputQueue(); var game = new ClientHostGame(new HostFrameDriver(screen, queue), HostOptions.Parse([]), startup);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var strings = new ScriptStringRing(); var windows = new HostHtmlWindows(menu, queue, () => 42, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 42, _ => 0, _ => { });
        // 제품 Game과 공통 창 트리가 같은 소유자를 사용한다.
        void Field(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        Field("_mainMenu", menu); Field("_htmlWindows", windows); Field("_htmlText", text); Field("_htmlMenus", menus); Field("_htmlFactory", factory);
        game.BindNativeMapView(() => menu.CurrentMapView);
        bool disposed = false;
        try
        {
            // 게임의 비공개 필드를 읽는다.
            T ReadField<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            var gameplay = ReadField<ClientGameplayGlobals>("_gameplay"); var connections = ReadField<ClientConnectionGlobals>("_connections");
            Assert.Throws<InvalidOperationException>(() => game.EnsureNativeMetaTransport()); ClientPlayerRuntime.Initialize(gameplay);
            var source = game.EnsureNativeMetaTransport(); Assert.Same(source, game.EnsureNativeMetaTransport());
            Assert.Same(connections.Registry, source.Registry); Assert.False(source.Tcp.IsListening());
            using var server = new LocalTcpTransport(); server.Listen(0, "127.0.0.1");
            Assert.True(source.Tcp.Connect("127.0.0.1", server.ListeningPort(), 10));
            var node = Assert.IsType<PacketConnection>(source.Tcp.Connection(10));
            uint token = connections.Registry.Cleanup().Transceivers[10];
            Assert.NotEqual(0u, token); Assert.Same(node, connections.Registry.Node(token));
            using (var borrowed = connections.PacketSources.Resolve(node))
            { Assert.NotNull(borrowed); Assert.Same(source, borrowed.Device); Assert.Same(source.Tcp, borrowed.Network.Tcp); Assert.Same(source.Udp, borrowed.Network.Udp); }
            // 같은 실제 Game 전역의 UDP와 패킷 표를 프레임 송수신에 연결한다.
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
            { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
            typeof(ClientHostGame).GetMethod("InstallClientPacketDefaults", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, [dispatch]);
            int incoming = 0; dispatch.Observe(0x70, null); dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5);
            dispatch.RegisterCanonicalDirect(0x70, 0x1234, (sender, connection, packet) =>
            { Assert.Equal(12u, sender); Assert.Same(source.Udp.Connection(12), connection); incoming = packet.Span[4]; });
            var udp = game.BindOwnedNativeMetaUdp(); Assert.Same(source.Udp, udp); Assert.True(udp.Open(0));
            var udpNode = Assert.IsType<PacketConnection>(udp.Connection(12)); uint udpToken = connections.Registry.Cleanup().Transceivers[12];
            Assert.NotEqual(0u, udpToken); Assert.Same(udpNode, connections.Registry.Node(udpToken));
            using (var borrowed = connections.PacketSources.Resolve(udpNode)) { Assert.NotNull(borrowed); Assert.Same(source, borrowed.Device); }
            using var peer = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            peer.SendTo(new byte[] { 1, 0x70, 5, 0, 42 }, new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
            var frame = typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.True(SpinWait.SpinUntil(() => { source.Pump(); return incoming != 0; }, TimeSpan.FromSeconds(5)));
            Assert.Equal(42, incoming); Assert.NotNull(udpNode.DelayQueue);
            var delay = connections.PacketDelays(); Assert.Same(ReadField<ClientSurfaceGlobals>("_surfaceGlobals"), delay.Wall!.Target);
            Assert.Same(ReadField<CrtRandom>("_crtRandom"), delay.Random!.Target);
            // 실제 발견 패킷의 발신 주소가 상태36의 IP:포트 문자열에 들어간다.
            int peerPort = ((IPEndPoint)peer.LocalEndPoint!).Port; uint activeSearchToken = 0;
            var listener = new TcpListener(IPAddress.Any, 0); listener.Start();
            try
            {
                uint challengePort = (uint)((IPEndPoint)listener.LocalEndpoint).Port;
                peer.SendTo(ClientLocalServerSearch.MakePacket(1, challengePort), new IPEndPoint(IPAddress.Loopback, (int)udp.ListeningPort()));
                var state = ReadField<ClientLocalStateGlobals>("_localState").State;
                Assert.True(SpinWait.SpinUntil(() => { frame.Invoke(game, null); return BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span) == 36; }, TimeSpan.FromSeconds(5)));
                using var accepted = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
                ReadOnlySpan<byte> address = state.Phase.Span[8..]; int end = address.IndexOf((byte)0); Assert.True(end >= 0);
                Assert.Equal($"127.0.0.1:{peerPort}", System.Text.Encoding.Latin1.GetString(address[..end]));
                Assert.Equal(challengePort, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span[0x30..]));
                Assert.Equal(26u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
                Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x34..]));
                Assert.False(connections.Registry.Owns(udpToken)); Assert.True(source.Tcp.IsOpen(11));
                // 존재하지 않는 고유 서버 이름으로 실제37의 파일 부재 경로를 검사한다.
                _ = startup.Configuration.Set("rootServerExe", "missing-" + Guid.NewGuid().ToString("N") + ".exe");
                Assert.True(udp.Open(0)); uint searchToken = connections.Registry.Cleanup().Transceivers[12];
                BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 37); frame.Invoke(game, null);
                // Windows가 아니면 R.exe 대신 Node.js 서버를 찾고, 없으면 이유를 예약한 뒤 접속 실패 20으로 돌아간다(2.492). 2026-12-29 DN 2.506
                if (OperatingSystem.IsWindows())
                {
                    Assert.Equal(37u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span)); Assert.Equal(34u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
                }
                else { Assert.Equal(20u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span)); Assert.NotNull(ReadField<string>("_nodeServerNotice")); }
                Assert.False(udp.IsOpen(12));
                Assert.False(connections.Registry.Owns(searchToken));
                // 같은 실제 장치의 로컬 주소가 즉시26 또는 주소 부재20을 선택한다.
                connections.Registry.Disconnect(11); byte[] localAddress = udp.LocalAddress();
                _ = startup.Configuration.SetInt("rootServerBasePort", (int)challengePort);
                BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 38); BinaryPrimitives.WriteUInt32LittleEndian(state.Immediate.Span, 0);
                Assert.Equal(LocalMissionParentResult.Commit, game.RunOwnedNativeMetaLocalAddressState());
                if (localAddress[0] == 0 && localAddress[1] == 0)
                    Assert.Equal(20u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span));
                else
                {
                    Assert.Equal(26u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span));
                    Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span[0x34..]));
                    var host = new IPAddress(localAddress.AsSpan(4, 4));
                    if (LocalNetworkPolicy.IsLanAddress(host))
                    {
                        using var self = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
                        Assert.True(source.Tcp.IsOpen(11));
                    }
                }
                // 같은 Game의 실제 팔레트와 검색 포트로34→35 및 브로드캐스트를 진행한다.
                connections.Registry.Disconnect(11);
                typeof(ClientHostGame).GetMethod("PrepareNativeAssetTables", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
                typeof(ClientHostGame).GetMethod("PrepareNativeRenderer", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
                var surface = ReadField<ClientSurfaceGlobals>("_surfaceGlobals"); var colors = game.ColorSortInput;
                colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
                colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
                using var discovery = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                discovery.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); discovery.Bind(new IPEndPoint(IPAddress.Any, 0));
                uint searchPort = (uint)((IPEndPoint)discovery.LocalEndPoint!).Port;
                ReadField<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = (int)searchPort;
                BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 34); frame.Invoke(game, null);
                Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
                Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span)); Assert.True(udp.IsOpen(12));
                activeSearchToken = connections.Registry.Cleanup().Transceivers[12]; Assert.NotEqual(0u, activeSearchToken);
                Assert.True(SpinWait.SpinUntil(() => discovery.Poll(0, SelectMode.SelectRead), TimeSpan.FromSeconds(5)));
                byte[] announced = new byte[32]; int received = discovery.Receive(announced);
                Assert.Equal(12, received); Assert.Equal(0x66, announced[1]); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(announced.AsSpan(4)));
                Assert.Equal(ReadField<ClientLocalStateGlobals>("_localState").LocalServerToken.Value, BinaryPrimitives.ReadUInt32LittleEndian(announced.AsSpan(8)));
                // 메타 접속 완료 상태의 실제 TCP Source가 다음7과 구역 토큰에만 약한 예약을 남긴다.
                BinaryPrimitives.WriteUInt32LittleEndian(state.Phase.Span, 29); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 0);
                Assert.True(source.Tcp.Connect("127.0.0.1", challengePort, 11));
                using var battlePeer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
                _ = source.Tcp.Poll(); Assert.IsType<PacketConnection>(source.Tcp.Connection(11));
                byte[] zone = new byte[15]; zone[0] = 1; zone[1] = 0x1a; zone[2] = 15;
                await battlePeer.GetStream().WriteAsync(zone);
                Assert.True(SpinWait.SpinUntil(() => { source.Pump(); return game.NativeBattleStartPending(); }, TimeSpan.FromSeconds(5)));
                uint zoneToken = BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x80..]);
                Assert.NotEqual(0u, zoneToken); Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
                Assert.True(game.NativeBattleStartPending()); Assert.False(source.Tcp.HasConnection(11));
                BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken + 1); Assert.False(game.NativeBattleStartPending());
                BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken); Assert.True(game.NativeBattleStartPending());
                BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 3); Assert.False(game.NativeBattleStartPending());
                Assert.Throws<InvalidOperationException>(() => game.PollPendingNativeBattleStart(_ => { }));
                // 기존 예약을 먼저 비운 뒤 월드 부모를 실행하므로 동기 재진입의 새 예약이 살아남는다.
                BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
                NativeBattleSource? borrowedSource = null; var failure = new IOException("전투 World 시험 실패");
                var actual = Assert.Throws<IOException>(() => game.PollPendingNativeBattleStart(current =>
                {
                    borrowedSource = Assert.IsType<NativeBattleSource>(current); Assert.Same(source, borrowedSource.Device);
                    Assert.False(game.NativeBattleStartPending()); Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
                    BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
                    BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken + 1);
                    var replacement = connections.PacketSources.Resolve(Assert.IsType<PacketConnection>(udp.Connection(12)));
                    game.DispatchOwnedNativeBattleStart(Assert.IsType<NativeBattleSource>(replacement), false);
                    throw failure;
                }));
                Assert.Same(failure, actual); Assert.Throws<ObjectDisposedException>(() => { _ = borrowedSource!.Device; });
                Assert.True(game.NativeBattleStartPending());
                // 원래 Source가 대기 중 종료되면 빈 Source를 그대로 월드 부모에 전달한다.
                udp.Close(); source.Dispose(); Assert.True(source.Released);
                var missingFailure = new IOException("Source 종료 후 시험 실패");
                var missing = Assert.Throws<IOException>(() => game.PollPendingNativeBattleStart(current =>
                { Assert.Null(current); Assert.False(game.NativeBattleStartPending()); throw missingFailure; }));
                Assert.Same(missingFailure, missing); Assert.False(game.NativeBattleStartPending());
                Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            }
            finally { listener.Stop(); }
            game.Dispose(); disposed = true; Assert.True(source.Released); Assert.False(source.Tcp.HasConnection(10));
            Assert.Equal(0u, connections.Registry.Cleanup().Transceivers[10]); Assert.False(connections.Registry.Owns(token));
            Assert.Equal(0u, connections.Registry.Cleanup().Transceivers[12]); Assert.False(connections.Registry.Owns(udpToken));
            Assert.False(connections.Registry.Owns(activeSearchToken));
            Assert.Throws<ObjectDisposedException>(() => source.SharedNetwork());
        }
        finally { if (!disposed) game.Dispose(); }
    });
}
