using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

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
        // 같은 serial의 죽은 노드는 건너뛰고 선택된 DWORD만 비우며 transient는 보존한다.
        var selected = new UIntBox { Value = replacement }; uint live = menu.Tree.Create.Entries.Skip(1).Single(candidate => candidate != 0 && menu.Tree.Node(candidate) is { } current && current.Serial == replacement && (current.Flags & 0x10000) == 0);
        Assert.NotEqual(0u, live); menus.CloseHtmlSerial(selected, () => changes++);
        Assert.Equal(0u, selected.Value); Assert.Equal(replacement, windows.State.TransientSerial); Assert.NotEqual(0u, menu.Tree.Node(live)!.Flags & 0x10000); Assert.Equal(6, changes);
        selected.Value = replacement; menus.CloseHtmlSerial(selected, () => changes++); Assert.Equal(0u, selected.Value); Assert.Equal(7, changes);
        menus.CloseHtmlSerial(selected, () => changes++); Assert.Equal(8, changes);
        uint root = menu.Tree.Create.Entries[0]; uint rootFlags = menu.Tree.Node(root)!.Flags; selected.Value = menu.Tree.Node(root)!.Serial;
        menus.CloseHtmlSerial(selected, () => changes++); Assert.Equal(0u, selected.Value); Assert.Equal(rootFlags, menu.Tree.Node(root)!.Flags); Assert.Equal(9, changes);
        windows.CloseAll();
    }

    /// <summary>선택된 진행 창 반납(Retire) 뒤 Show·Close·Retire 재호출을 거부하고 Dispose는 멱등 유지한다.</summary>
    /// <remarks>2026-12-06 1.809 H-1f3c에서 선택 로딩 UI 반납 수명 계약을 검증하려고 추가했다.</remarks>
    [Fact]
    public void RetireClosesOpenProgressWindowAndRefusesFurtherCalls()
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
        var loading = new HostMissionLoading(menu, windows, factory, () => { });
        Assert.False(loading.IsOpen); Assert.False(loading.Retired);
        uint serial = loading.Show("Loading", () => "Cancel");
        Assert.True(loading.IsOpen);
        var node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(menu.Tree.Reference(serial)));

        loading.Retire();
        Assert.True(loading.Retired);
        Assert.False(loading.IsOpen);
        Assert.Equal(0u, windows.State.TransientSerial);
        Assert.NotEqual(0u, node.Flags & 0x10000);
        Assert.Throws<InvalidOperationException>(() => loading.Show("After", () => "Cancel"));
        Assert.Throws<InvalidOperationException>(() => loading.Close());
        Assert.Throws<InvalidOperationException>(() => loading.Retire());
        loading.Dispose();
        windows.CloseAll();
    }
}
