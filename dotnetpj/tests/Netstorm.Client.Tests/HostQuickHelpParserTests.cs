using System.Text;
using System.Text.RegularExpressions;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

namespace Netstorm.Client.Tests; // 실제 도움말 본문과 링크 토큰 수명을 같은 공통 트리에서 검사한다.

/// <summary>QuickHelp 전용 HTML의 실제 본문과 링크 소유 경계를 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class HostQuickHelpParserTests
{
    /// <summary>서로 다른 본문의 링크는 다른 토큰을 쓰고 노드 반납 뒤 해석되지 않는다.</summary>
    [Fact]
    public void RenderPublishesActualBodyAndIndependentLiveLinks()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var bodies = new HostQuickHelpBodies(menu, windows, text, screen);
        var firstParser = new HostQuickHelpParser(bodies, menu.Tree, new());
        var secondParser = new HostQuickHelpParser(bodies, menu.Tree, new());
        uint first = bodies.Create(), second = bodies.Create();
        // 빠른 도움말 렌더링에 넣는 앵커와 링크가 있는 HTML 원문이다.
        const string source = "<a name=\"Top\">Hello <a href=\"#Target\">Go</a></a>";
        firstParser.Render(first, 0, "Top", false, source, new(), new(), new(), new());
        secondParser.Render(second, 0, "Top", false, source, new(), new(), new(), new());
        // 파서가 쓴 실제 본문과 그 안의 토큰을 읽고 같은 링크 바이트로 해석한다.
        uint Link(uint body)
        {
            var node = Assert.IsType<HtmlBodyGumpNode>(menu.Tree.Node(body));
            string output = Encoding.Latin1.GetString(node.Body, 0, Array.IndexOf(node.Body, (byte)0));
            Match match = Regex.Match(output, @"~\[T(\d+)\]"); Assert.True(match.Success, output);
            return uint.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        }
        uint firstLink = Link(first), secondLink = Link(second); Assert.NotEqual(firstLink, secondLink);
        Assert.True(firstParser.TryResolveLink(firstLink, out string firstText)); Assert.Equal("Target", firstText);
        Assert.True(secondParser.TryResolveLink(secondLink, out string secondText)); Assert.Equal("Target", secondText);
        Assert.False(firstParser.TryResolveLink(secondLink, out _));
        bodies.CloseAll(); Assert.False(firstParser.TryResolveLink(firstLink, out _)); Assert.False(secondParser.TryResolveLink(secondLink, out _));
    }
}
