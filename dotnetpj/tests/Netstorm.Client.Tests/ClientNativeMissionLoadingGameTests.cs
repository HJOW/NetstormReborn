using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

// 실제 Game의 진행 HTML 장치 결선을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Game의 현재 실제 공통 창을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMissionLoadingGameTests
{
    /// <summary>실제 진행 창 serial을 재사용하고 현재 소유자에서 닫는다.</summary>
    [Fact]
    public void GameShowsUpdatesAndClosesActualProgress()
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
            uint serial = game.ShowNativeLoginWaiting("Connecting"); Assert.NotEqual(0u, serial);
            uint token = menu.Tree.Reference(serial); var node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(token));
            Assert.Equal(serial, windows.State.TransientSerial); Assert.Equal(serial, game.ShowNativeLoginWaiting("Waiting"));
            game.CloseNativeMissionLoading(); Assert.Equal(0u, windows.State.TransientSerial); Assert.NotEqual(0u, node.Flags & 0x10000);
        }
        finally { game.Dispose(); }
    }
}
