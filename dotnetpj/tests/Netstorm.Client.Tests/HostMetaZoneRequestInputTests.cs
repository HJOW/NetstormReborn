using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 실제 일반 입력에서 e8 영역 하강 확인의 자연 결선을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/UberGump.cpp 1742행의 영역 하강 일반 입력을 검사한다.</summary>
public sealed class HostMetaZoneRequestInputTests
{
    /// <summary>창·음향을 열지 않고 실제 메뉴 트리와 입력 분배기를 조립한다.</summary>
    /// <returns>메뉴·입력 분배기와 변경 횟수다.</returns>
    private static (HostMainMenu Menu, HostMenuInput Router, Func<int> Changes) ZoneRequestMenuScene()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null; int changes = 0;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 },
            action => router!.Post(action));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        menus.BindInput(queue, _ => { }, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => { });
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => changes++, action => throw new InvalidOperationException(action.ToString()));
        return (menu, router, () => changes);
    }

    /// <summary>e8 누름은 현재 부호 있는 번호의 확인을 시도하고 일반 입력 꼬리로 소비된다.</summary>
    [Fact]
    public void ZoneDescendPressIsConsumedWithoutUnhandledCommand()
    {
        var (_, router, changes) = ZoneRequestMenuScene();
        Assert.False(router.Dispatch(new(0x020000e8, 0, -12)));
        Assert.Equal(1, changes());
    }

    /// <summary>e8 뗌은 확인창 없이 소비만 된다.</summary>
    [Fact]
    public void ZoneDescendReleaseIsConsumedWithoutEffect()
    {
        var (_, router, changes) = ZoneRequestMenuScene();
        Assert.False(router.Dispatch(new(0x020000e8 | InputCode.Release, 7, 8)));
        Assert.Equal(0, changes());
    }

    /// <summary>이웃 명령(0xa4)은 그대로 미연결 분기로 간다.</summary>
    [Fact]
    public void NeighborCommandStillReachesUnhandled()
    {
        var (_, router, _) = ZoneRequestMenuScene();
        Assert.Throws<InvalidOperationException>(() => router.Dispatch(new(0x020000a4, 0, 0)));
    }
}
