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
