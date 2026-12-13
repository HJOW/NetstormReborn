using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 실제 도움말 정보 pane과 본문 파서 결선을 검사한다.

/// <summary>현재 TYPE과 같은 실제 다중 줄의 도움말 표시를 검증한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class HostQuickHelpRenderTests
{
    /// <summary>도움말 파일이 없으면 원본 빈 본문을 해석하고 실제 창을 유지한다.</summary>
    [Fact]
    public void MissingFileKeepsWindowWithoutTerminating()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var bodies = new HostQuickHelpBodies(menu, windows, text, screen); var nodes = new HostQuickHelpNodes(menu.Tree, bodies);
        HostQuickHelpWindow? help = null; int errors = 0;
        var render = new HostQuickHelpRender(bodies, text, startup, windows.Parser!.Globals, () => help!.State, new()
        {
            Type = _ => throw new InvalidOperationException("예상 밖 TYPE 조회"), Description = _ => "", HitPoints = _ => 0,
            Translate = value => value, Config = _ => "", Substitute = value => value, ManaType = () => 103,
            Command = _ => { }, Stream = (_, _) => throw new InvalidOperationException("예상 밖 스트림")
        });
        help = new HostQuickHelpWindow(menu, text, screen, nodes, bodies, new(), new()
        {
            Translate = value => value, Config = _ => "missing.help", Substitute = value => value,
            Load = _ => null, LoadError = _ => errors++, Scripted = () => false, HelpFrame = _ => null,
            Picture = (_, _, _, _) => throw new InvalidOperationException("예상 밖 그림"), Render = render.Render
        });
        uint token = help.Construct(0); help.Attach(token, 20, 40, menu.Tree.Create.Entries[0]); help.Show(token, 0, "introHelp");
        var node = Assert.IsType<QuickHelpContentNode>(menu.Tree.Node(token)); var body = Assert.IsType<HtmlBodyGumpNode>(menu.Tree.Node(node.Body));
        Assert.Equal(1, errors); Assert.Null(help.State.HelpData); Assert.Equal((byte)'\n', body.Body[0]); Assert.NotEqual(0u, body.Text);
        nodes.CloseAll();
    }

    /// <summary>실제 TYPE 정보와 주제 본문이 같은 도움말 창의 별도 다중 줄에 표시된다.</summary>
    [Fact]
    public void TypeInformationAndTopicUseActualWindowAndPane()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var game = new ClientGameplayGlobals(); var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, game.Authority, game.GameAux);
        var tables = new HostAssetTables(startup, storage); var assets = new MarkupGameAssets(tables.TypeTable, tables.Definitions, new Netstorm.Client.Display.ShapeDatabase(tables.ShapeImage));
        byte[] colors = SpriteColorMapBuilder.BuildSpriteColorMaps(screen.LogicalPalette).Shadow; text.BindPictures(assets, () => colors, startup.Configuration);
        var bodies = new HostQuickHelpBodies(menu, windows, text, screen); var nodes = new HostQuickHelpNodes(menu.Tree, bodies);
        HostQuickHelpWindow? help = null;
        var render = new HostQuickHelpRender(bodies, text, startup, windows.Parser!.Globals, () => help!.State, new()
        {
            Type = type => QuickHelpHtml.ReadAssetQuickHelpType(tables.TypeTable.Types, tables.Definitions, type),
            Description = type => tables.TypeTable.Types[(int)type].Description,
            HitPoints = type => tables.TypeTable.Types[(int)type].MaxHitPoints,
            Translate = value => value, Config = _ => "Influence", Substitute = value => value,
            ManaType = () => checked((uint)assets.FindType("mana")), Command = _ => { },
            Stream = (_, _) => throw new InvalidOperationException("예상 밖 도움말 스트림")
        });
        help = new HostQuickHelpWindow(menu, text, screen, nodes, bodies, new(), new()
        {
            Translate = value => value, Config = _ => "help.dat", Substitute = value => value,
            Load = _ => "<a name=\"unitType\"><info><p>BODY</a>", LoadError = _ => throw new InvalidOperationException("도움말 파일 오류"),
            Scripted = () => false, HelpFrame = _ => null, Picture = (_, _, _, _) => throw new InvalidOperationException("예상 밖 도움말 그림"),
            Render = render.Render
        });
        uint token = help.Construct(0); help.Attach(token, 20, 40, menu.Tree.Create.Entries[0]); help.Show(token, 128, "unitType");
        var node = Assert.IsType<QuickHelpContentNode>(menu.Tree.Node(token));
        var body = Assert.IsType<HtmlBodyGumpNode>(menu.Tree.Node(node.Body));
        Assert.Contains("BODY", Encoding.Latin1.GetString(body.Body));
        var pane = Assert.IsType<ScrollingTextGumpNode>(menu.Tree.Node(node.Information));
        Assert.True(text.Buffers.Binding(pane.Buffer).State.LineCount > 0); Assert.Equal(0u, help.State.InfoMode);
        nodes.CloseAll(); Assert.Null(menu.Tree.Node(token));
    }
}
