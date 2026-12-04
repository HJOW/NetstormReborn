using Netstorm.Net;
using Netstorm.Client.Player;
using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

// 실제 Game의 메타 접속 상태의 실제 Game 장치 결선을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Game의 메타 접속 상태의 실제 서버 목록과 진행 창을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaTransportGameTests
{
    /// <summary>실제 Game 수명의 동일 전송과 TCP 연결 Source를 공개하고 반납한다.</summary>
    [Fact]
    public void GameOwnsAndPublishesSameActualMetaTransport()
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
            game.Dispose(); disposed = true; Assert.True(source.Released); Assert.False(source.Tcp.HasConnection(10));
            Assert.Equal(0u, connections.Registry.Cleanup().Transceivers[10]); Assert.False(connections.Registry.Owns(token));
            Assert.Throws<ObjectDisposedException>(() => source.SharedNetwork());
        }
        finally { if (!disposed) game.Dispose(); }
    }
}
