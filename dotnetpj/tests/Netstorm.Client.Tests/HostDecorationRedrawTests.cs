using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 실제 메뉴 트리의 장식 파생 다시 그리기를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>장식과 메뉴의 현재 표시 여부·갱신 순서 검사다.</summary>
public sealed class HostDecorationRedrawTests
{
    /// <summary>실제 화면과 등록 트리로 장식을 만들고 현재 부모 표시를 확인한다.</summary>
    [Fact]
    public void DecorationUsesActualVisibleHierarchyAndDirtyRectangle()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var dirty = new List<ScreenRect>();
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { },
            Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, invalidateDecoration: dirty.Add);
        var tree = menu.Tree; uint decoration = tree.AllocateNode(new GumpDecorationNode());
        menu.Decoration.Construct(decoration, 20, 10);
        tree.TreeHooks.Attach!(decoration, 12, 8, tree.Create.Entries[0], 1);
        dirty.Clear(); tree.FrameHooks.Redraw!(decoration, false);
        Assert.Equal(new ScreenRect(11, 7, 35, 21), Assert.Single(dirty));
        dirty.Clear(); tree.Node(decoration)!.Flags &= ~1u; tree.FrameHooks.Redraw!(decoration, false); Assert.Empty(dirty);
        tree.Node(decoration)!.Flags |= 1u; tree.Node(tree.Create.Entries[0])!.Flags &= ~1u;
        tree.FrameHooks.Redraw!(decoration, false); Assert.Empty(dirty);
        tree.Node(tree.Create.Entries[0])!.Flags |= 1u; tree.Lifetime.Kill(decoration); tree.Lifetime.Cleanup();
    }

    /// <summary>현재 메뉴 파생은 장식 영역을 먼저 요청하고 메뉴 본체를 뒤이어 갱신한다.</summary>
    [Fact]
    public void MenuRedrawDispatchesActualDecorationBeforeBase()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var events = new List<string>();
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { },
            Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, invalidateDecoration: _ => events.Add("장식"));
        var tree = menu.Tree; var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { });
        windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        _ = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => events.Add("메뉴"));
        uint decoration = tree.AllocateNode(new GumpDecorationNode()); menu.Decoration.Construct(decoration, 20, 10);
        tree.TreeHooks.Attach!(decoration, 12, 8, tree.Create.Entries[0], 1);
        uint token = tree.AllocateNode(new MenuGumpNode()); tree.Factory.Construct(token, 13, 10, 10, 1);
        ((MenuGumpNode)tree.Node(token)!).Fancy = decoration;
        events.Clear(); tree.FrameHooks.Redraw!(token, false);
        Assert.Equal(new[] { "장식", "메뉴" }, events);
        tree.Node(decoration)!.Flags &= ~1u; events.Clear(); tree.FrameHooks.Redraw!(token, false);
        Assert.Equal(new[] { "메뉴" }, events);
        tree.Lifetime.Kill(token); tree.Lifetime.Kill(decoration); tree.Lifetime.Cleanup(); windows.CloseAll();
    }
}
