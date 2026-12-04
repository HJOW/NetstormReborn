using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

// 실제 Game에서 메타 Tell의 창 serial과 없는 섹션을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>UberMeta.inc의 실제 현재 HTML 공장 결선을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaTellGameTests
{
    /// <summary>현재 설정에서 실제 Tell 창을 만들고 없는 섹션은 serial0을 반환한다.</summary>
    [Fact]
    public void ActualFactoryReturnsDialogSerialAndMissingSectionReturnsZero()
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
        // 제품 Game이 같은 실제 메뉴와 공장을 소유하도록 설치한다.
        void Field(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        Field("_mainMenu", menu); Field("_htmlWindows", windows); Field("_htmlText", text); Field("_htmlMenus", menus); Field("_htmlFactory", factory);
        game.BindNativeMapView(() => menu.CurrentMapView);
        try
        {
            uint serial = game.ShowNativeMetaTell("Credits"); Assert.NotEqual(0u, serial);
            uint root = menu.Tree.Reference(serial); Assert.NotEqual(0u, root); Assert.Equal(root, menu.Tree.LifeState.CurrentDialog);
            Assert.Equal(0u, game.ShowNativeMetaTell("__missing_meta_tell_test__"));
            Assert.Equal(root, menu.Tree.LifeState.CurrentDialog);
        }
        finally { game.Dispose(); }
    }
}
