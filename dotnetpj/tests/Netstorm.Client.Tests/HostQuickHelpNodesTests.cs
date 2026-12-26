using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

namespace Netstorm.Client.Tests; // 전용 도움말 창의 실제 크기별 할당과 소유 수명을 검사한다.

/// <summary>원본 전용 창이 요청하는 파생 노드와 부분 생성 정리를 검증한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class HostQuickHelpNodesTests
{
    /// <summary>전용 도움말을 실제 모달로 열고 재사용한 뒤 버튼 입력으로 닫는다.</summary>
    [Fact]
    public void InputOpensReusesAndClosesActualModal()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        var bodies = new HostQuickHelpBodies(menu, windows, text, screen); var nodes = new HostQuickHelpNodes(menu.Tree, bodies);
        var parser = new HostQuickHelpParser(bodies, menu.Tree, new()); var popup = new QuickHelpPopupState(); HostQuickHelpWindow? help = null;
        help = new HostQuickHelpWindow(menu, text, screen, nodes, bodies, popup, new()
        {
            Translate = value => value, Config = _ => "help.dat", Substitute = value => value,
            Load = _ => "<a name=\"introHelp\">Hello</a>", LoadError = _ => throw new InvalidOperationException("예상 밖 도움말 파일 오류"),
            Scripted = () => false, HelpFrame = _ => null, Picture = (_, _, _, _) => throw new InvalidOperationException("예상 밖 도움말 그림"),
            Render = (body, type, topic, _, stream) => parser.Render(body, type, topic, stream != 0,
                help!.State.HelpData ?? throw new InvalidOperationException("실제 도움말 캐시 없음"), help.State.HtmlMode, new(), new(), new())
        });
        int changes = 0; var input = new HostQuickHelpInput(menus, help, nodes, text, screen, popup, new()
        {
            TypeName = _ => "", Translate = value => value, Text = _ => "", Lookup = _ => -1,
            Link = _ => { }, Learn = _ => { }, Queue = (_, _, _) => { }, Battle = () => false, Challenge = () => false,
            ScriptName = () => "", AlternateSerial = () => 0, Changed = () => changes++
        });
        uint token = input.Open(0, 0, 0); var node = Assert.IsType<QuickHelpContentNode>(menu.Tree.Node(token));
        Assert.Equal(token, menu.Tree.LifeState.CurrentDialog);
        var body = Assert.IsType<HtmlBodyGumpNode>(menu.Tree.Node(node.Body));
        Assert.Contains("Hello", Encoding.Latin1.GetString(body.Body));
        Assert.Equal(token, input.Open(0, 0, 0));
        uint serial = Assert.IsAssignableFrom<GumpCreateNode>(menu.Tree.Node(node.LearnButton)).Serial;
        Assert.Equal(1u, menu.Tree.EventHooks.Handle!(token, 0x0200002c, serial, 0));
        Assert.True(changes >= 3); menu.Tree.Lifetime.Cleanup(); Assert.Null(menu.Tree.Node(token));
    }

    /// <summary>전용 창은 실제 자식과 본문을 생성·배치하고 원본 도움말 파서 결과를 표시한다.</summary>
    [Fact]
    public void WindowConstructsLaysOutAndShowsActualBody()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var bodies = new HostQuickHelpBodies(menu, windows, text, screen); var nodes = new HostQuickHelpNodes(menu.Tree, bodies);
        var parser = new HostQuickHelpParser(bodies, menu.Tree, new()); HostQuickHelpWindow? help = null;
        help = new HostQuickHelpWindow(menu, text, screen, nodes, bodies, new(), new()
        {
            Translate = value => value, Config = _ => "help.dat", Substitute = value => value,
            Load = _ => "<a name=\"introHelp\">Hello</a>", LoadError = _ => throw new InvalidOperationException("예상 밖 도움말 파일 오류"),
            Scripted = () => false, HelpFrame = _ => null, Picture = (_, _, _, _) => throw new InvalidOperationException("예상 밖 도움말 그림"),
            Render = (body, type, topic, _, stream) => parser.Render(body, type, topic, stream != 0,
                help!.State.HelpData ?? throw new InvalidOperationException("실제 도움말 캐시 없음"), help.State.HtmlMode, new(), new(), new())
        });
        uint token = help.Construct(0); var node = Assert.IsType<QuickHelpContentNode>(menu.Tree.Node(token));
        Assert.NotEqual(0u, help.State.Id); Assert.NotEqual(0u, node.Body); Assert.NotEqual(0u, node.LearnButton); Assert.NotEqual(0u, node.BackButton);
        uint root = menu.Tree.Create.Entries[0]; help.Attach(token, 20, 40, root); help.Show(token, 0, "introHelp"); help.Attach(token, 20, 40, root);
        var bodyNode = Assert.IsType<HtmlBodyGumpNode>(menu.Tree.Node(node.Body));
        string body = Encoding.Latin1.GetString(bodyNode.Body, 0, Array.IndexOf(bodyNode.Body, (byte)0));
        Assert.Contains("Hello", body); Assert.NotEqual(0u, bodyNode.Text); Assert.Equal(root, node.Parent);
        // 본문 기본 글자색은 cpppj의 설명 색(219,213,203)이며 흰색(기본 7번)이 아니다. (2026-12-26 2.477)
        uint bodyColor = Assert.IsType<ScrollingTextGumpNode>(menu.Tree.Node(bodyNode.Text)).TextContext[2];
        Assert.Equal(screen.FindColor(219, 213, 203), bodyColor); Assert.NotEqual(screen.Colors().Basic[7], bodyColor);
        // 그림·본문 칸의 테두리는 바깥 틀과 같은 질감 프레임 0을 쓴다.
        Assert.Equal(0u, Assert.IsType<GumpBackgroundNode>(menu.Tree.Node(node.BodyBackground)).Frame); Assert.Equal(0u, Assert.IsType<GumpBackgroundNode>(menu.Tree.Node(node.PictureBackground)).Frame);
        uint bodyToken = node.Body; nodes.CloseAll(); Assert.Null(menu.Tree.Node(token)); Assert.Null(menu.Tree.Node(bodyToken)); Assert.NotNull(menu.Tree.Node(root));
    }

    /// <summary>원본 크기마다 실제 노드 종류와 본문 소유자를 구분하고 미등록 노드를 반환한다.</summary>
    [Fact]
    public void AllocatesActualDerivedNodesAndReleasesPartialConstruction()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var bodies = new HostQuickHelpBodies(menu, windows, text, screen); var nodes = new HostQuickHelpNodes(menu.Tree, bodies);
        var expected = new (int Size, Type Node)[]
        {
            (0xd0, typeof(QuickHelpContentNode)), (0x40a4, typeof(HtmlBodyGumpNode)), (0x170, typeof(StoneButtonGumpNode)),
            (0xb4, typeof(ImageGumpNode)), (0xb8, typeof(GumpBackgroundNode)), (0xc4, typeof(GumpDecorationNode)),
            (0xd8, typeof(ScrollingTextGumpNode))
        };
        var tokens = new List<uint>();
        // 각 요청의 물리 노드와 본문만 별도 소유자에 속하는지 확인한다.
        foreach (var (size, nodeType) in expected)
        {
            uint token = nodes.Allocate(size); tokens.Add(token); Assert.Equal(nodeType, Assert.IsAssignableFrom<GumpCreateNode>(menu.Tree.Node(token)).GetType());
            Assert.Equal(size == 0x40a4, bodies.Owns(token)); Assert.Equal(size != 0x40a4, nodes.Owns(token));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => nodes.Allocate(0xff));
        uint unrelatedBody = bodies.Create(), root = menu.Tree.Create.Entries[0]; nodes.CloseAll();
        Assert.All(tokens, token => Assert.Null(menu.Tree.Node(token))); Assert.NotNull(menu.Tree.Node(root)); Assert.NotNull(menu.Tree.Node(unrelatedBody));
        bodies.CloseAll(); Assert.Null(menu.Tree.Node(unrelatedBody));
    }
}
