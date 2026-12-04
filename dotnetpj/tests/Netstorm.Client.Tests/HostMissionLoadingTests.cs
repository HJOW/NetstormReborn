using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

// 실제 자산과 공통 트리의 진행 HTML 연결을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>진행 창의 실제 생성·갱신·지연 정리를 검사한다.</summary>
public sealed class HostMissionLoadingTests
{
    /// <summary>동일 창을 갱신하고 닫은 뒤 새 serial로 다시 만든다.</summary>
    [Fact]
    public void ActualHtmlFactoryUpdatesAndRetiresCurrentProgress()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows); var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        using var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0,
            _ => throw new InvalidOperationException());
        int changes = 0; var loading = new HostMissionLoading(menu, windows, factory, () => changes++);
        uint serial = loading.Show("Contacting Root Server.", () => "Cancel");
        Assert.NotEqual(0U, serial); Assert.Equal(serial, windows.State.TransientSerial);
        uint token = menu.Tree.Reference(serial); var node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(token));
        Assert.Equal(0U, node.UpdateDepth); Assert.NotEqual(0U, node.Body); Assert.True(node.ControlCount > 0);
        Assert.Equal(serial, loading.Show("Waiting", () => "Cancel")); Assert.Same(node, menu.Tree.Node(token));
        Assert.Equal(0U, node.UpdateDepth); Assert.True(node.ControlCount > 0);
        loading.Close(); Assert.Equal(0U, windows.State.TransientSerial); Assert.NotEqual(0U, node.Flags & 0x10000);
        uint replacement = loading.Show("Again", () => "Cancel"); Assert.NotEqual(serial, replacement);
        Assert.Equal(replacement, windows.State.TransientSerial);
        // 삭제 대기 노드가 앞에 있어도 같은 serial의 살아 있는 창을 찾는다.
        node.Serial = replacement;
        Assert.Equal(replacement, loading.Show("Still waiting", () => "Cancel")); Assert.Equal(5, changes);
        windows.CloseAll();
    }
}
