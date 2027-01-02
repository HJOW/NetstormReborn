using Netstorm.Assets;
using Netstorm.Client.Automation;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 길게 누르기 UI 대상·제외 조회와 실제 GUI 연결 검사다.
// CP LongPressUiTests.cpp의 도움말·비활성 버튼·캡처 조회와 생산 HUD 우클릭 도움말 흐름을 DN 실제 트리로 확인한다.
// 2026-12-07 DN-LPRC-2c용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>도움말·rightEvent·오른쪽 태그 대상과 조각·합성 입력 제외를 실제 트리로 검증한다.</summary>
public sealed class HostLongPressUiTests
{
    /// <summary>World/Session 없이 실제 Client owner와 공통 글꼴/자산으로 UI 장면을 준비한다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>실제 장기 게임 전역이다.</summary>
        public readonly ClientGameplayGlobals Game = new();
        /// <summary>실제 현재 동일 물리다.</summary>
        public readonly RawSurfaceStorage Storage;
        /// <summary>같은 실제 화면이다.</summary>
        public readonly Screen Screen;
        /// <summary>실제 같은 메뉴/트리다.</summary>
        public readonly HostMainMenu Menu;
        /// <summary>실제 일반 UI 소유자다.</summary>
        public readonly HostHtmlWindows Html;
        /// <summary>같은 실제 한 줄/스타일/그림 자산이다.</summary>
        public readonly HostHtmlText Text;
        /// <summary>같은 실제 controlled 메뉴 입력/팝업 장치다.</summary>
        public readonly HostHtmlMenus Menus;
        /// <summary>실제 현재 옵션이다.</summary>
        public readonly byte[] Options = new byte[87];
        /// <summary>여러 생성 세대가 장기 전역을 빌린다.</summary>
        public readonly ProductionMaintenanceGlobals Globals = new();
        /// <summary>World 없는 실제 현재 SP owner다.</summary>
        public readonly ClientSpGlobals Sp = new(new GameRandom(17), new() { Value = 23 }, new(), () => 1234567);
        /// <summary>버튼 효과음을 낸 횟수다.</summary>
        public int ButtonSounds;
        /// <summary>현재 원본 벽시각이다.</summary>
        public double Wall = 123.25;
        /// <summary>도움말 메뉴의 실제 기록이다.</summary>
        public readonly List<string> HelpLog = [];
        /// <summary>실제 생산 처리기의 현재 세대다.</summary>
        public HostProductionWindows? Panel;
        /// <summary>실제 우클릭 도움말 처리기다.</summary>
        public GumpHelp? Help;
        /// <summary>새 파일 적재 없이 같은 최초 자산/문자/물리에 모든 UI를 연결한다.</summary>
        public Scene(int width = 1024, int height = 768)
        {
            string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data); var startup = new HostStartupScene(data); Screen = new(width, height); Assert.True(Screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(Screen);
            Menu = new(startup, Screen, new() { Now = () => Wall, Poll = _ => default, Sound = () => ButtonSounds++, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }); Html = new(Menu, new(), () => Wall, _ => { }); Html.BindParser(startup, _ => { }); Text = new(Menu, Html, Screen, _ => default, (_, _) => { }, _ => { }, _ => { }); Text.Bind(Html);
            Storage = new(authority: Game.Authority, gameAux: Game.GameAux);
            var assets = new HostAssetTables(startup, Storage); Text.BindPictures(new(assets.TypeTable, assets.Definitions, new(assets.ShapeImage)), () => SpriteColorMapBuilder.BuildSpriteColorMaps(Screen.LogicalPalette).Shadow, startup.Configuration); Menus = new(Menu, Html, Text, startup, Screen, (_, _) => { }); Menus.BindInput(new(), _ => { }, (_, _) => { }); Globals.BackgroundType = Menu.BackgroundType;
        }
        /// <summary>실제 원문 입력/효과와 우클릭 도움말을 연결한다.</summary>
        public HostProductionWindows NewPanel()
        {
            var tree = Menu.Tree;
            Help = new(tree.Create, new GumpHelpState(), new GumpHelpHooks
            {
                Node = tree.Node,
                Text = token => tree.ReadOwnedText(token),
                BeginMenu = _ => { HelpLog.Add("begin"); Menus.Widgets.BeginVertical(0); },
                Title = token => { HelpLog.Add("title:" + tree.ReadOwnedText(token)); Menus.Controls.AddTitle(System.Text.Encoding.Latin1.GetBytes(tree.ReadOwnedText(token))); },
                Entry = (_, _, topic, _, _, _) => { HelpLog.Add("entry:" + topic); Menus.Controls.AddText(System.Text.Encoding.Latin1.GetBytes(topic), 0, 0); },
                AttachMenu = (x, y, parent) => { HelpLog.Add($"attach:{x},{y}"); uint current = Menus.Menu.TakeCurrent(); Menus.Widgets.Attach(current, x, y, parent, 0); },
                Sound = name => HelpLog.Add("sound:" + name),
            });
            var help = Help;
            return Panel = new(tree, Text, new() { Storage = Storage, Gameplay = Game, Players = Game.PlayerRecords, Options = Options, Sp = Sp }, Globals, new()
            {
                Now = () => Wall, Sound = _ => { }, Tell = _ => { }, ConfigInt = (_, fallback) => fallback, Translate = value => value, Changed = () => { }, BaseHandle = (token, code, first, second) => help.Handle(token, code, first, second), Redraw = (_, _) => { }, ClosePopups = () => Menus.RequestClosePopups(() => { }), MenuInstances = () => Menus.State.Instances,
            });
        }
        /// <summary>자기 생산 세대와 실제 기존 UI를 각각 반납한다.</summary>
        public void Dispose() { Panel?.Dispose(); Html.CloseAll(); }
    }

    // 조회 장치를 실제 트리·캡처·커서에 잇는다.
    private static HostLongPressUiQuery RealQuery(Scene scene)
    {
        var query = new HostLongPressUiQuery
        {
            IsCaptured = () => scene.Menu.Tree.LifeState.Focus != 0,
            HoldsPiece = () => scene.Game.Cursor.Preview != 0,
            Hit = (x, y) => HostLongPressUiHit.Hit(scene.Menu.Tree, new ScreenPoint(x, y),
                (token, at) => scene.Text.Widgets.HasRightTagAt(token, at)),
        };
        return query;
    }

    // 실제 펌프에 실제 조회를 연결한다.
    private static HostLongPressPump RealPump(Scene scene, out InputQueue queue)
    {
        queue = new InputQueue();
        var pump = new HostLongPressPump(new ConfigInterface(null)) { QueryFacts = (x, y) => RealQuery(scene).Query(x, y) };
        return pump;
    }

    /// <summary>도움말·rightEvent 대상은 보류하고 제외·빈 곳은 즉시 전달한다.</summary>
    [Fact]
    public void ClassMatrixMatchesContract()
    {
        var query = new HostLongPressUiQuery();
        // 도움말 대상은 보류한다.
        query.Hit = (_, _) => new LongPressUiHit(true, true, false, 7, 9);
        LongPressFacts help = query.Query(1, 2);
        Assert.Equal(LongPressSurface.Ui, help.Surface);
        Assert.True(LongPress.Decide(help with { Enabled = true, Physical = true }).Hold);
        // 끌기·입력 UI는 원래 동작을 우선한다.
        query.Hit = (_, _) => new LongPressUiHit(true, false, true, 7, 9);
        LongPressFacts excluded = query.Query(1, 2);
        Assert.False(LongPress.Decide(excluded with { Enabled = true, Physical = true }).Hold);
        Assert.Equal(LongPressReason.ExcludedUi, LongPress.Decide(excluded with { Enabled = true, Physical = true }).Reason);
        // 빈 곳은 대상이 아니다.
        query.Hit = (_, _) => default;
        Assert.False(LongPress.Decide(query.Query(1, 2) with { Enabled = true, Physical = true }).Hold);
    }

    /// <summary>캡처·조각 상태는 조회 대상과 무관하게 즉시 전달한다.</summary>
    [Fact]
    public void CaptureAndPiecePreventHold()
    {
        var query = new HostLongPressUiQuery
        {
            Hit = (_, _) => new LongPressUiHit(true, true, false, 7, 9),
            IsCaptured = () => true,
        };
        LongPressFacts captured = query.Query(1, 2);
        Assert.True(captured.Captured);
        Assert.False(LongPress.Decide(captured with { Enabled = true, Physical = true }).Hold);
        query.IsCaptured = () => false;
        query.HoldsPiece = () => true;
        LongPressFacts piece = query.Query(1, 2);
        Assert.True(piece.PieceHeld);
        Assert.False(LongPress.Decide(piece with { Enabled = true, Physical = true }).Hold);
    }

    /// <summary>생산 예산 아이콘을 길게 누르면 오른쪽 클릭으로 바뀌어 같은 도움말이 열린다.</summary>
    [Fact]
    public void RealBudgetIconHoldOpensHelpViaConversion()
    {
        using var scene = new Scene();
        var tree = scene.Menu.Tree;
        var panel = scene.NewPanel();
        uint token = panel.Construct();
        panel.Attach(token, 0, 0, tree.Create.Entries[0], 0);
        var root = Assert.IsType<ProductionRootNode>(panel.Node(token));
        ScreenRect bounds = tree.Collection.Bounds(root.Budget);
        int cx = (bounds.Left + bounds.Right) / 2, cy = (bounds.Top + bounds.Bottom) / 2;
        // 실제 조회는 예산 도움말 대상을 돌려준다.
        HostLongPressUiQuery ui = RealQuery(scene);
        LongPressFacts facts = ui.Query(cx, cy);
        Assert.Equal(LongPressSurface.Ui, facts.Surface);
        Assert.True(facts.UiRightEffect);
        HostLongPressPump pump = RealPump(scene, out InputQueue queue);
        pump.LeftDown(cx, cy, 0, 100, queue);
        Assert.True(queue.Empty);
        pump.Tick(100 + 1.5, queue);
        var converted = new List<InputEvent>();
        // 입력 큐를 비우며 변환된 이벤트를 모두 모은다.
        while (!queue.Empty) converted.Add(queue.Pop(false));
        Assert.Equal(2, converted.Count);
        Assert.Equal(InputCode.RightButton, converted[0].Code);
        Assert.Equal(InputCode.RightButton | InputCode.Release, converted[1].Code);
        // 변환된 오른쪽 누름은 실제 우클릭과 같은 도움말을 연다.
        Assert.NotNull(scene.Help);
        scene.HelpLog.Clear();
        Assert.Equal(1u, scene.Help.Handle(root.Budget, converted[0].Code, unchecked((uint)converted[0].X), unchecked((uint)converted[0].Y)));
        Assert.Contains("title:Storm Power Available", scene.HelpLog);
        Assert.Contains(scene.HelpLog, entry => entry.StartsWith("entry:") && entry.Contains("moneyGumpHelp"));
        panel.Close();
    }

    /// <summary>비활성 버튼은 도움말이 있어도 대상이 아니며 켜면 다시 대상이 된다.</summary>
    [Fact]
    public void RealDisabledButtonNotTarget()
    {
        using var scene = new Scene();
        var tree = scene.Menu.Tree;
        ScreenPoint? center = scene.Menu.ControlPoint("Help");
        Assert.NotNull(center);
        uint token = tree.Events.Pick(center.Value, 0);
        Assert.NotEqual(0u, token);
        Assert.IsType<StoneButtonGumpNode>(tree.Node(token));
        var query = RealQuery(scene);
        // 도움말이 있는 버튼만 켜져 있을 때 대상이다.
        tree.Node(token)!.AlternateTextPointer = 1;
        Assert.True(LongPress.Decide(query.Query(center.Value.X, center.Value.Y) with { Enabled = true, Physical = true }).Hold);
        tree.Buttons.SetEnabled(token, false);
        Assert.False(LongPress.Decide(query.Query(center.Value.X, center.Value.Y) with { Enabled = true, Physical = true }).Hold);
        tree.Buttons.SetEnabled(token, true);
        tree.Node(token)!.AlternateTextPointer = 0;
    }

    /// <summary>도움말 없는 메인 메뉴 버튼은 누른 순간에 눌린 그림과 효과음이 나고, 떼면 원래 그림으로 돌아온다.</summary>
    /// <remarks>2027-01-02 DN 2.528에서 추가했다. 전에는 길게 누르기가 누름을 뗄 때까지 미뤄 눌린 그림이 보이지 않았다.</remarks>
    [Fact]
    public void RealPlainButtonPressesImmediately()
    {
        using var scene = new Scene();
        var tree = scene.Menu.Tree;
        ScreenPoint center = scene.Menu.ControlPoint("Help")!.Value;
        uint token = tree.Events.Pick(center, 0);
        var stone = Assert.IsType<StoneButtonGumpNode>(tree.Node(token));
        Assert.Equal(0u, stone.AlternateTextPointer);
        HostLongPressPump pump = RealPump(scene, out InputQueue queue);
        // 큐에 쌓인 사건을 실제 공통 트리에 차례로 보낸다.
        void Deliver()
        {
            // 누름과 뗌이 들어온 순서를 지킨다.
            while (!queue.Empty) { InputEvent item = queue.Pop(false); tree.Input.Route(item.Code, unchecked((uint)item.X), unchecked((uint)item.Y)); }
        }
        pump.LeftDown(center.X, center.Y, 0, 100, queue);
        Deliver();
        Assert.NotEqual(0u, stone.Pressed);
        Assert.NotEqual(0u, Assert.IsType<GumpBackgroundNode>(tree.Node(stone.Background)).BackgroundFlags & GumpBackgroundFlags.Pressed);
        Assert.Equal(1, scene.ButtonSounds);
        // 오래 눌러도 오른쪽 누름으로 바뀌지 않는다.
        pump.Tick(103, queue);
        Assert.True(queue.Empty);
        // 메뉴 명령을 실행하지 않도록 버튼 밖에서 뗀다.
        pump.LeftUp(0, 0, 0, queue);
        Deliver();
        Assert.Equal(0u, stone.Pressed);
        Assert.Equal(0u, Assert.IsType<GumpBackgroundNode>(tree.Node(stone.Background)).BackgroundFlags & GumpBackgroundFlags.Pressed);
        Assert.Equal(1, scene.ButtonSounds);
    }

    /// <summary>실제 캡처·조각 상태는 실제 트리 조회보다 먼저 제외한다.</summary>
    [Fact]
    public void RealCaptureAndPieceExclude()
    {
        using var scene = new Scene();
        var tree = scene.Menu.Tree;
        var panel = scene.NewPanel();
        uint token = panel.Construct();
        panel.Attach(token, 0, 0, tree.Create.Entries[0], 0);
        var root = Assert.IsType<ProductionRootNode>(panel.Node(token));
        ScreenRect bounds = tree.Collection.Bounds(root.Budget);
        int cx = (bounds.Left + bounds.Right) / 2, cy = (bounds.Top + bounds.Bottom) / 2;
        var query = RealQuery(scene);
        Assert.True(LongPress.Decide(query.Query(cx, cy) with { Enabled = true, Physical = true }).Hold);
        tree.LifeState.Focus = root.Budget;
        Assert.True(query.Query(cx, cy).Captured);
        tree.LifeState.Focus = 0;
        scene.Game.Cursor.Preview = 5;
        Assert.True(query.Query(cx, cy).PieceHeld);
        scene.Game.Cursor.Preview = 0;
        panel.Close();
    }

    /// <summary>모달이 열리면 모달 안의 적중만 인정한다.</summary>
    [Fact]
    public void RealModalScopesToDialog()
    {
        using var scene = new Scene();
        var tree = scene.Menu.Tree;
        var panel = scene.NewPanel();
        uint token = panel.Construct();
        panel.Attach(token, 0, 0, tree.Create.Entries[0], 0);
        var root = Assert.IsType<ProductionRootNode>(panel.Node(token));
        ScreenRect bounds = tree.Collection.Bounds(root.Budget);
        int cx = (bounds.Left + bounds.Right) / 2, cy = (bounds.Top + bounds.Bottom) / 2;
        Assert.True(tree.Input.AddDialog(root.Budget));
        var query = RealQuery(scene);
        Assert.True(LongPress.Decide(query.Query(cx, cy) with { Enabled = true, Physical = true }).Hold);
        ScreenPoint? outside = scene.Menu.ControlPoint("Help");
        Assert.NotNull(outside);
        Assert.False(LongPress.Decide(query.Query(outside.Value.X, outside.Value.Y) with { Enabled = true, Physical = true }).Hold);
        tree.LifeState.CurrentDialog = 0;
        tree.LifeState.DialogCount = 0;
        panel.Close();
    }

    /// <summary>끌기·문자 입력 UI는 원래 동작을 우선한다.</summary>
    [Fact]
    public void RealExcludedNodesPassThrough()
    {
        using var scene = new Scene();
        var tree = scene.Menu.Tree;
        uint entry = tree.AllocateNode(new TextEntryGumpNode());
        var entryNode = Assert.IsType<TextEntryGumpNode>(tree.Node(entry));
        entryNode.Flags |= 1; entryNode.BaseWidth = entryNode.Width = 200; entryNode.BaseHeight = entryNode.Height = 20;
        tree.Tree.Attach(entry, 400, 500, tree.Create.Entries[0], 0);
        uint scroller = tree.AllocateNode(new ScrollGumpNode());
        var scrollNode = Assert.IsType<ScrollGumpNode>(tree.Node(scroller));
        scrollNode.Flags |= 1; scrollNode.BaseWidth = scrollNode.Width = 20; scrollNode.BaseHeight = scrollNode.Height = 200;
        tree.Tree.Attach(scroller, 600, 100, tree.Create.Entries[0], 0);
        var query = RealQuery(scene);
        LongPressFacts text = query.Query(410, 510);
        Assert.Equal(LongPressSurface.Ui, text.Surface);
        Assert.True(text.UiExcluded);
        Assert.False(LongPress.Decide(text with { Enabled = true, Physical = true }).Hold);
        LongPressFacts scroll = query.Query(610, 110);
        Assert.True(scroll.UiExcluded);
        Assert.False(LongPress.Decide(scroll with { Enabled = true, Physical = true }).Hold);
    }

    /// <summary>태그 조각 위의 오른쪽 태그는 오른쪽 동작 대상이다.</summary>
    [Fact]
    public void RealRightTagHoldConverts()
    {
        var widget = new ScrollingWidgetScene();
        widget.Construct();
        widget.AppendAndDraw("A\n"u8, 42);
        ScreenRect bounds = widget.Scene.Collection.Bounds(30);
        var point = new ScreenPoint(bounds.Left, bounds.Top + 1);
        Assert.True(widget.Widgets.HasRightTagAt(30, point));
        var pump = new HostLongPressPump(new ConfigInterface(null))
        {
            QueryFacts = (_, _) => new LongPressFacts { Surface = LongPressSurface.Ui, UiRightEffect = true },
        };
        var queue = new InputQueue();
        pump.LeftDown(point.X, point.Y, 0, 50, queue);
        Assert.True(queue.Empty);
        pump.Tick(50 + 1.5, queue);
        var converted = new List<InputEvent>();
        // 입력 큐를 비우며 변환된 이벤트를 모두 모은다.
        while (!queue.Empty) converted.Add(queue.Pop(false));
        Assert.Equal(2, converted.Count);
        Assert.Equal(InputCode.RightButton, converted[0].Code);
        // 변환된 오른쪽 누름은 실제 위젯과 같은 오른쪽 태그 사건을 낸다.
        int before = widget.Scene.Notices.Count;
        Assert.Equal(1u, widget.Widgets.Handle(30, converted[0].Code, unchecked((uint)converted[0].X), unchecked((uint)converted[0].Y)));
        Assert.Equal((widget.State.RightTagEvent, widget.Node.Serial, 42U), widget.Scene.Notices[^1]);
        Assert.Equal(before + 1, widget.Scene.Notices.Count);
    }

    /// <summary>합성 스크립트 클릭은 변환 없이 원본 코드로만 큐에 들어간다.</summary>
    [Fact]
    public void ScriptClickBypassesConversion()
    {
        var queue = new InputQueue();
        var screen = new Screen(1024, 768);
        var runner = new UiScriptRunner(UiScript.Parse(["1\tclick\tscreen:100,200"]), queue, screen);
        runner.BeforeInput(1);
        var events = new List<InputEvent>();
        // 큐에 남은 이벤트를 모두 꺼내 왼쪽 클릭이 변환되지 않았는지 확인한다.
        while (!queue.Empty) events.Add(queue.Pop(false));
        Assert.Equal(2, events.Count);
        Assert.Equal(new InputEvent(InputCode.LeftButton, 100, 200), events[0]);
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Release, 100, 200), events[1]);
        Assert.DoesNotContain(events, e => (e.Code & InputCode.RightButton) != 0);
    }
}
