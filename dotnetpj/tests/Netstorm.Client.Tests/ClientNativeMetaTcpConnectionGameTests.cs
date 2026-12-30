using System.Net;
using System.Net.Sockets;
using Netstorm.Net;
using Netstorm.Client.Player;
using Netstorm.Core.Original;
using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

// 실제 Game의 메타 TCP와 실제 패킷 송신을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Game의 메타 접속 상태의 실제 TCP 송신을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaTcpConnectionGameTests
{
    /// <summary>실제 서버 행과 TCP를 선택하고 현재 Game의 Root 요청을 실제 유선에 쓴다.</summary>
    // 루프백 I/O 뒤에도 SDL 창을 생성한 스레드에서 조회·반납한다.
    [Fact]
    public void GameConnectStateSendsRootLoginToActualLoopbackSocket() => SdlGameTestThread.Run(async () =>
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
            var local = ReadField<ClientLocalStateGlobals>("_localState"); var info = ReadField<ClientNsInfoGlobals>("_nsInfoGlobals");
            var gameplay = ReadField<ClientGameplayGlobals>("_gameplay"); var surface = ReadField<ClientSurfaceGlobals>("_surfaceGlobals");
            var subscriber = ReadField<ClientSubscriberGlobals>("_subscriberGlobals");
            ClientPlayerRuntime.Initialize(gameplay); surface.Storage.OwnerMode.Challenge = true;
            gameplay.CoreData.Select(gameplay.Player, 1, 1, 1); gameplay.CoreData.Current.Span[..10].Clear();
            gameplay.CoreData.Current.Span[5] = 7; subscriber.MySubscriber.Value = 1234;
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
            { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
            typeof(ClientHostGame).GetMethod("InstallClientPacketDefaults", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, [dispatch]);
            var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
            try
            {
                uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port; var source = game.EnsureNativeMetaTransport(); var tcp = source.Tcp;
                info.Servers.Add($"127.0.0.1:{port};Local;37");
                var frame = typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!;
                // 게임의 프레임 입력 처리를 한 번 부른다.
                void Frame() => frame.Invoke(game, null);
                var connections = ReadField<ClientConnectionGlobals>("_connections");
                // 실제 연결이 없는 실패 경로도 같은 10번의 초기 패킷을 반납해야 한다.
                byte[] bootstrap = new byte[28]; bootstrap[0] = 1; bootstrap[1] = 0x7c; bootstrap[2] = 28;
                connections.Registry.StoreConnectPacket(10, bootstrap, dispatch);
                Assert.NotEqual(0u, connections.Registry.Cleanup().Buffers[10]);
                BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 22); Frame();
                Assert.Equal(0u, connections.Registry.Cleanup().Buffers[10]);
                BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 21);
                Frame(); Assert.True(tcp.HasConnection(10)); Assert.NotNull(tcp.Connection(10)!.DelayQueue);
                var delay = connections.PacketDelays();
                Assert.Same(surface, delay.Wall!.Target); Assert.Same(ReadField<CrtRandom>("_crtRandom"), delay.Random!.Target);
                uint token = connections.Registry.Cleanup().Transceivers[10];
                Assert.NotEqual(0u, token); Assert.Same(tcp.Connection(10), connections.Registry.Node(token));
                using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
                // 프레임이 접속 완료와 로그인 송신을 자연스럽게 소비한다.
                Assert.True(SpinWait.SpinUntil(() => { Frame(); return BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span) == 23; }, TimeSpan.FromSeconds(5)));
                byte[] received = new byte[22]; await peer.GetStream().ReadExactlyAsync(received).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
                Assert.Equal(new byte[] { 0xff, 4, 22, 0, 1, 0x16, 18, 0, 0, 1 }, received[..10]);
                Assert.Equal(37, BinaryPrimitives.ReadInt32LittleEndian(received.AsSpan(10)));
                Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(received.AsSpan(14)));
                Assert.Equal(1234u, BinaryPrimitives.ReadUInt32LittleEndian(received.AsSpan(18)));
                // 시험 전용 5바이트는 원본 Tell 가변 길이 관찰기를 사용하지 않는다.
                int incoming = 0; dispatch.Observe(0x70, null); dispatch.Version(0x70, 1, 0); dispatch.RequireLength(0x70, 5);
                dispatch.RegisterCanonicalDirect(0x70, 0x1234, (sender, connection, packet) =>
                { Assert.Equal(10u, sender); Assert.Same(tcp.Connection(10), connection); incoming = packet.Span[4]; });
                await peer.GetStream().WriteAsync(new byte[] { 1, 0x70, 5, 0, 42 });
                // 실제 TCP가 같은 현재 등록표의 수신기를 부를 때까지 진행한다.
                Assert.True(SpinWait.SpinUntil(() => { Frame(); return incoming != 0; }, TimeSpan.FromSeconds(5)));
                Assert.Equal(42, incoming);
                // 연결 상태 30~32도 같은 Game 프레임과 현재 UI·상태 저장소를 사용한다.
                local.MetaConnected.Value = 1;
                BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 30); Frame();
                Assert.Equal(30u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span)); Assert.Equal(0u, local.MetaConnected.Value);
                BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 31); Frame();
                Assert.Equal(31u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span)); Assert.Equal(1u, local.MetaConnected.Value);
                BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 32); Frame();
                Assert.Equal(20u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span));
                Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
                BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 0);
                BinaryPrimitives.WriteUInt32LittleEndian(local.State.Phase.Span, 23);
                // 같은 Game의 현재 CS와 실제 9번 TCP로 게임 로그인 요청을 보낸다.
                var challenge = ReadField<ClientChallengeGlobals>("_challenge"); Assert.True(challenge.Prepare());
                gameplay.Player.BattleOwner = 1;
                BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(1).Span[0xa4..], 1);
                BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(1).Span[0xa8..], 3);
                BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(1).Span[0x38..], 2);
                challenge.Participant(2).Span[0x64] = 4;
                BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(2).Span[4..], 5678);
                var peerHooks = game.BindOwnedNativeMetaPeerHooks();
                var challengeListener = new TcpListener(IPAddress.Loopback, 0); challengeListener.Start();
                try
                {
                    uint challengePort = (uint)((IPEndPoint)challengeListener.LocalEndpoint).Port;
                    peerHooks.Connect!(11, System.Text.Encoding.Latin1.GetBytes("tcp,127.0.0.1:1,ignored\0"), challengePort);
                    using var challengePeer = await challengeListener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
                    _ = tcp.Poll(); Assert.True(peerHooks.Open!(11));
                    // State29가 실제 연결 완료 표시·11번 로그인과 리스너를 준비한다.
                    gameplay.GameServerPort.Value = 0; gameplay.Player.PlayerKnown = 0;
                    BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 29); Frame();
                    Assert.Equal(29u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span));
                    Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
                    Assert.Equal(1u, local.MetadataMode.Value); Assert.Equal(1u, local.MetaConnected.Value);
                    Assert.True(tcp.IsListening()); Assert.NotEqual(0u, tcp.ListeningPort());
                    byte[] refresh = new byte[22]; await challengePeer.GetStream().ReadExactlyAsync(refresh).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
                    Assert.Equal(new byte[] { 0xff, 4, 22, 0, 1, 0x16, 18, 0 }, refresh[..8]);
                    Assert.Equal(1234u, BinaryPrimitives.ReadUInt32LittleEndian(refresh.AsSpan(18)));
                    // 예약된 State33이 다음 Game 프레임에서 자기 Master를 감시한다.
                    BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(1).Span[0x38..], 1);
                    challenge.Participant(1).Span[0x64] = 4; gameplay.Player.PlayerKnown = 1;
                    Frame();
                    Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span));
                    Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
                    byte[] notice = new byte[16]; await challengePeer.GetStream().ReadExactlyAsync(notice).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
                    Assert.Equal(new byte[] { 0xff, 4, 16, 0, 1, 0x1f, 12, 0 }, notice[..8]);
                    Assert.Equal(1234u, BinaryPrimitives.ReadUInt32LittleEndian(notice.AsSpan(8)));
                    Assert.Equal(0x2004u, BinaryPrimitives.ReadUInt32LittleEndian(notice.AsSpan(12)));
                    Assert.Equal(0x2004u, BinaryPrimitives.ReadUInt32LittleEndian(challenge.Participant(1).Span[0x64..]));
                    // 이후 Root 종료 검사는 별도의 기존 접속 단계로 되돌려 확인한다.
                    BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 0);
                    BinaryPrimitives.WriteUInt32LittleEndian(local.State.Phase.Span, 23); gameplay.Player.PlayerKnown = 0;
                    BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(1).Span[0x38..], 2);
                    peerHooks.CloseConnection!(11);
                }
                finally { challengeListener.Stop(); }
                var gameListener = new TcpListener(IPAddress.Loopback, 0); gameListener.Start();
                try
                {
                    uint gamePort = (uint)((IPEndPoint)gameListener.LocalEndpoint).Port;
                    peerHooks.Connect!(9, System.Text.Encoding.Latin1.GetBytes("127.0.0.1\0"), gamePort);
                    using var gamePeer = await gameListener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
                    _ = tcp.Poll(); Assert.True(peerHooks.Open!(9)); Assert.Equal(1, peerHooks.Status!(9));
                    peerHooks.SendLogin!(); tcp.Flush();
                    byte[] gameWire = new byte[32]; await gamePeer.GetStream().ReadExactlyAsync(gameWire).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
                    Assert.Equal(new byte[] { 0xff, 4, 32, 0, 1, 0x7c, 28, 0 }, gameWire[..8]);
                    Assert.Equal(5678u, BinaryPrimitives.ReadUInt32LittleEndian(gameWire.AsSpan(12)));
                    Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(gameWire.AsSpan(16)));
                    Assert.Equal(1234u, BinaryPrimitives.ReadUInt32LittleEndian(gameWire.AsSpan(20)));
                    Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(gameWire.AsSpan(24)));
                    Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(gameWire.AsSpan(28)));
                    peerHooks.CloseConnection!(9);
                }
                finally { gameListener.Stop(); }
                peer.Close();
                // 실제 상대 종료도 지연 큐를 거쳐 현재 Game 등록과 다음 상태에 반영한다.
                Assert.True(SpinWait.SpinUntil(() => { Frame(); return !connections.Registry.Owns(token); }, TimeSpan.FromSeconds(5)));
                Assert.Equal(0u, connections.Registry.Cleanup().Transceivers[10]);
                Assert.Equal(20u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
                game.Dispose(); disposed = true;
                Assert.True(source.Released); Assert.Equal(0u, connections.Registry.Cleanup().Transceivers[10]);
                Assert.False(connections.Registry.Owns(token));
            }
            finally { listener.Stop(); }
        }
        finally { if (!disposed) game.Dispose(); }
    });
}
