using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

namespace Netstorm.Client.Tests; // 게임 하위 메뉴와 실제 공통 Gump 결합을 검사한다.

/// <summary>원본 메뉴 본체가 같은 controlled 스택과 문자열 고리를 사용하는지 확인한다.</summary>
public sealed class GameMenuBindingTests
{
    /// <summary>개별 참가자 작성 장치는 같은 Gump 스택과 명령·자식 노드를 사용한다.</summary>
    [Fact]
    public void PlayerMenuBindsRealControlledMenus()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        var hooks = new PlayerMenuHooks { Mission = () => true };
        PlayerMenuControlsBinding.Bind(hooks, menus.Widgets, menus.Controls, menus.Menu);
        uint child = 0;
        menus.OpenAttached(() =>
        {
            hooks.BeginFancy!(); hooks.Title!("Player Alice\n"); hooks.Header!("Priest: Alive\n");
            hooks.BeginVertical!(); hooks.Item!("Find", 0x020000b8, 3, 1, 1);
            hooks.Checked!(1, "Ignore", 0x020000ee, 4); child = hooks.TakeMenu!();
            hooks.Submenu!("Actions", child); uint root = hooks.TakeMenu();
            menus.Widgets.Attach(root, 0, 0, menu.Tree.Create.Entries[0], 0); return root;
        }, () => { });
        Assert.True(hooks.Mission!());
        var node = Assert.IsType<MenuGumpNode>(menu.Tree.Node(child));
        Assert.Contains(node.Items.Take((int)node.ItemCount), item => item.Command == 0x020000b8 && item.Parameter == 3);
        Assert.Contains(node.Items.Take((int)node.ItemCount), item => item.Command == 0x020000ee && item.Parameter == 4);
        Assert.Equal(0u, menus.State.Index); menus.RequestClosePopups(() => { }); menu.Tree.Lifetime.Cleanup(); windows.CloseAll();
    }

    /// <summary>편집 Game 하위의 숫자·문자열 명령을 실제 메뉴 노드에 작성하고 루트에 붙인다.</summary>
    [Fact]
    public void EditorGameMenuBindsRealControlsAndStringRing()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        var hooks = new GameMenuGameHooks
        {
            Translate = value => value,
            Global = address => address switch
            {
                0x5c85a4 => 1, 0x59507c => 1,
                0x5429fc => 0x020000c2, 0x542948 => 0x02000095, 0x542944 => 0x02000094,
                _ => throw new ArgumentOutOfRangeException(nameof(address))
            }
        };
        GameMenuControlsBinding.Bind(hooks, menus.Widgets, menus.Controls, menus.Menu, strings.Store);
        menus.OpenAttached(() =>
        {
            uint token = new RawGameMenuGame(hooks).Open();
            menus.Widgets.Attach(token, 0, 0, menu.Tree.Create.Entries[0], 0); return token;
        }, () => { });
        var node = Assert.IsType<MenuGumpNode>(menu.Tree.Node(menus.Popup));
        Assert.Equal(menu.Tree.Create.Entries[0], node.Parent); Assert.Equal(0u, menus.State.Index);
        var testBattle = Assert.Single(node.Items.Take((int)node.ItemCount), item => item.Command == 0x020000c2);
        var mainMenu = Assert.Single(node.Items.Take((int)node.ItemCount), item => item.Command == 0x02000095);
        Assert.Equal(0u, testBattle.Parameter); Assert.Equal("LeaveEditMode", strings.Resolve(mainMenu.Parameter));
        Assert.Contains(node.Items.Take((int)node.ItemCount), item => item.Command == 0x02000094);
        menus.RequestClosePopups(() => { }); menu.Tree.Lifetime.Cleanup(); windows.CloseAll();
    }
}
