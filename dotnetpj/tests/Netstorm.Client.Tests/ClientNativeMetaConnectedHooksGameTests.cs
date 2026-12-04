using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

// 실제 Game의 메타 연결 완료 상태의 하위 장치 결선을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Game의 메타 연결 상태의 실제 창과 모달을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaConnectedHooksGameTests
{
    /// <summary>현재 진행 창과 모달 serial 및 선택된 수송 장치를 연결한다.</summary>
    [Fact]
    public void GameConnectedHooksUseActualProgressAndModalSerial()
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
            uint login = 0, port = 0;
            var hooks = game.BindNativeMetaConnectedHooks(value => login = value, value => port = value);
            Assert.Null(hooks.ModalSerial!()); Assert.NotNull(hooks.Display); Assert.NotNull(hooks.Request);
            hooks.RootLogin!(11); hooks.Listen!(2711); Assert.Equal(11u, login); Assert.Equal(2711u, port);
            hooks.Progress!(hooks.Translate!("Communicating with Challenge Server."));
            uint progress = windows.State.TransientSerial; Assert.NotEqual(0u, progress);
            hooks.CloseProgress!(); Assert.Equal(0u, windows.State.TransientSerial);
            uint tell = game.ShowNativeMetaTell("Credits"); Assert.NotEqual(0u, tell);
            Assert.Equal(tell, hooks.ModalSerial!());
        }
        finally { game.Dispose(); }
    }
}
