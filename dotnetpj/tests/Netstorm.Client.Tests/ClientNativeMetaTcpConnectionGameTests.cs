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
    [Fact]
    public async Task GameConnectStateSendsRootLoginToActualLoopbackSocket()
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
        try
        {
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
                uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port; using var tcp = new LocalTcpTransport();
                info.Servers.Add($"127.0.0.1:{port};Local;37"); var hooks = game.BindNativeMetaTcpConnectionHooks(tcp, dispatch);
                BinaryPrimitives.WriteUInt32LittleEndian(local.State.Current.Span, 21);
                ClientMetaConnectionState.Run(21, local.State, hooks); Assert.True(tcp.HasConnection(10));
                using var peer = await listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
                _ = tcp.Poll(); hooks.RootLogin!(10); tcp.Flush();
                byte[] received = new byte[22]; await peer.GetStream().ReadExactlyAsync(received).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
                Assert.Equal(new byte[] { 0xff, 4, 22, 0, 1, 0x16, 18, 0, 0, 1 }, received[..10]);
                Assert.Equal(37, BinaryPrimitives.ReadInt32LittleEndian(received.AsSpan(10)));
                Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(received.AsSpan(14)));
                Assert.Equal(1234u, BinaryPrimitives.ReadUInt32LittleEndian(received.AsSpan(18)));
            }
            finally { listener.Stop(); }
        }
        finally { game.Dispose(); }
    }
}
