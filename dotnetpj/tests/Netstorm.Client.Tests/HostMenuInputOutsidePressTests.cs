using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;

// UI 밖 누름이 열린 팝업 닫기로 이어지는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>공통 Gump가 소비하지 않은 누름에서만 팝업 닫기 장치를 부르는지 확인한다.</summary>
/// <remarks>2026-12-22 2.377에서 배포 ZIP의 객체 팝업이 바깥 클릭에 닫히지 않던 결함(DN-POPUP-1)으로 추가했다.</remarks>
public sealed class HostMenuInputOutsidePressTests
{
    /// <summary>좌/우 누름은 한 번씩 닫기를 부르고 뗌과 다른 사건은 부르지 않는다.</summary>
    /// <param name="code">보낼 입력 코드다.</param>
    /// <param name="expected">닫기 장치의 기대 호출 수다.</param>
    [Theory]
    [InlineData(InputCode.LeftButton, 1)]
    [InlineData(InputCode.RightButton, 1)]
    [InlineData(InputCode.LeftButton | InputCode.Release, 0)]
    [InlineData(InputCode.RightButton | InputCode.Release, 0)]
    [InlineData(InputCode.MiddleButton, 0)]
    public void OnlyUnconsumedButtonPressClosesPopups(uint code, int expected)
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var input = new InputQueue();
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var strings = new ScriptStringRing(); var windows = new HostHtmlWindows(menu, input, () => 42, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(input, _ => { }, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 42, _ => 0, _ => { });
        var menuInput = new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        int closed = 0;
        menuInput.OutsidePress = () => closed++;

        // 지도 영역의 빈 좌표로 보내 메인 메뉴 버튼이 소비하지 않게 한다.
        menuInput.Dispatch(new InputEvent(code, 512, 60));

        Assert.Equal(expected, closed);
    }
}
