using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Automation;
using Netstorm.Client.Scripting;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostStartupSceneTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>실제 배포 자산의 설정·팔레트·메뉴 GIF가 논리 화면에 연결되는지 검사한다.</summary>
public sealed class HostStartupSceneTests
{
    /// <summary>State 삭제 뒤 해제된 메뉴 별칭은 조회와 그리기에서 더 이상 사용하지 않는다.</summary>
    [Fact]
    public void StateCleanupForgetsReleasedMenuControls()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        Assert.NotNull(menu.ControlPoint("Help"));
        menu.Tree.StateRetainedType = -1;
        menu.Tree.KillStateGumps();
        menu.Tree.Lifetime.Cleanup();
        menu.ForgetReleasedControls();
        Assert.Null(menu.ControlPoint("Help")); Assert.Null(menu.ControlBounds("Help"));
        menu.Draw(screen);
        Assert.Single(menu.Tree.Create.Entries, token => token != 0);
    }

    /// <summary>실제 자산과 공통 트리에서 이름 모달을 만들고 입력·그리기·취소를 수행한다.</summary>
    [Fact]
    public void HostSaveFortDialogUsesSharedWidgetsAndCloses()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        using var entry = new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { });
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var dialog = new HostSaveFortDialog(menu, windows, text, entry, startup, screen, _ => 0, _ => { });
        uint token = dialog.Show(0, 1, "Current"); var root = Assert.IsType<SaveFortNameDialogNode>(menu.Tree.Node(token));
        Assert.Equal(token, menu.Tree.LifeState.CurrentDialog); Assert.IsType<TextGumpNode>(menu.Tree.Node(root.Title));
        var output = new byte[256]; entry.Entry.CopyText(root.Entry, output); Assert.Equal("Current", System.Text.Encoding.ASCII.GetString(output).Split('\0')[0]);
        new HostGumpDrawing(menu, text, menus, screen, entry).Draw();
        uint cancel = menu.Tree.Node(root.Cancel)!.Serial;
        Assert.Equal(1u, menu.Tree.EventHooks.Handle!(token, 0x0200002c, cancel, 0)); menu.Tree.Lifetime.Cleanup();
        Assert.Null(menu.Tree.Node(token)); Assert.Equal(0u, menu.Tree.LifeState.CurrentDialog); windows.CloseAll();
    }

    /// <summary>새 이름의 공통 UI 확인이 같은 문자열 고리와 ReadFort 입력 큐에 도달한다.</summary>
    [Fact]
    public void HostNewFortConfirmationQueuesActualRead()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var strings = new ScriptStringRing(); var notices = new List<string>();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        using var entry = new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { });
        using var editor = new HostEditorSelection(startup, strings, notices.Add, workspace: new EditorCatalogWorkspace(startup.Files, temp.Work));
        var confirm = new HostFortNameConfirmation(startup, menu, entry, queue, strings, editor.Workspace, notices.Add);
        var dialog = new HostSaveFortDialog(menu, windows, text, entry, startup, screen, confirm.Confirm, notices.Add);
        string existing = startup.Files.MatchDisk(startup.Configuration.PathSpec("fortSpec", "*"))
            .Select(path => Path.GetFileNameWithoutExtension(path.Replace('\\', '/')))
            .First(name => name.Length > 0 && name.Length < 40 && startup.Files.Locate(startup.Configuration.PathSpec("fortSpec", name)) == GameFileSource.Disk);
        // 새 이름 창은 맵 목록 뒤에 열리므로 원본 파일은 이미 작업본으로 이관되어 있다.
        editor.Workspace.Enumerate(startup.Configuration.PathSpec("fortSpec", "*"));
        uint duplicate = dialog.Show(0, 1, existing);
        Assert.Equal(1u, menu.Tree.EventHooks.Handle!(duplicate, 0x02000038, 0, 0));
        Assert.Equal(["NameRequired"], notices); Assert.True(queue.Empty); notices.Clear();
        menu.Tree.Lifetime.Kill(duplicate); menu.Tree.Lifetime.Cleanup();
        string name = "NS Test " + Guid.NewGuid().ToString("N")[..12]; uint token = dialog.Show(0, 1, name);
        Assert.Equal(1u, menu.Tree.EventHooks.Handle!(token, 0x02000038, 0, 0));
        var input = queue.Pop(false); Assert.Equal(Netstorm.Client.Mission.FortSelection.ReadFort, input.Code); Assert.Equal(input.X, input.Y);
        Assert.Equal(name, strings.Resolve(unchecked((uint)input.Y))); Assert.Empty(notices);
        editor.State.Mode = 2;
        Assert.True(editor.Dispatch(input)); Assert.Equal(name, editor.PendingName); Assert.Equal(1u, editor.State.Next[0]);
        menu.Tree.Lifetime.Cleanup(); Assert.Null(menu.Tree.Node(token)); windows.CloseAll();
    }

    /// <summary>원본과 작업본의 전체 경로 대응과 외부 경로 거부를 검사한다.</summary>
    [Fact]
    public void EditorWorkspaceMapsFullPathsWithinSiblingRoot()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var paths = new EditorWorkspacePaths(data); string expected = Path.Combine(paths.WorkRoot, "d", "example.fort");
        Assert.Equal(expected, paths.Resolve("d/example.fort"), ignoreCase: true);
        Assert.Equal(expected, paths.Resolve(Path.Combine(paths.SourceRoot, "d", "example.fort")), ignoreCase: true);
        Assert.Equal(expected, paths.Resolve(expected), ignoreCase: true);
        Assert.Throws<ArgumentException>(() => paths.Resolve("../outside.fort"));
        Assert.Throws<ArgumentException>(() => paths.Resolve(Path.Combine(Path.GetTempPath(), "outside.fort")));
    }

    /// <summary>실제 호스트 트리에서 문자 입력과 두 Slider를 생성·표시·반납한다.</summary>
    [Fact]
    public void HostTextEntryUsesSharedTreeDrawingAndLifetime()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        using var entry = new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { });
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        uint token = entry.Create(200, 30, "Map Name"u8.ToArray(), 0, 0, screen.Colors().Basic[7]);
        menu.Tree.TreeHooks.Attach!(token, 100, 100, menu.Tree.Create.Entries[0], 0);
        var node = Assert.IsType<TextEntryGumpNode>(menu.Tree.Node(token)); Assert.NotEqual(0u, node.VerticalSlider); Assert.NotEqual(0u, node.HorizontalSlider);
        var output = new byte[256]; entry.Entry.CopyText(token, output); Assert.Equal("Map Name", System.Text.Encoding.ASCII.GetString(output).Split('\0')[0]);
        Assert.Equal(1u, menu.Tree.InputHooks.Handle!(token, 'A', 0, 0)); Array.Clear(output); entry.Entry.CopyText(token, output); Assert.Equal("A", System.Text.Encoding.ASCII.GetString(output).Split('\0')[0]);
        new HostGumpDrawing(menu, text, menus, screen, entry).Draw();
        menu.Tree.Lifetime.Kill(token); menu.Tree.Lifetime.Cleanup(); Assert.Null(menu.Tree.Node(token)); windows.CloseAll();
    }
    /// <summary>저장소의 게임 데이터에서 시작 자산을 찾아 팔레트와 화면을 채운다.</summary>
    [Fact]
    public void LoadsRealTitleAndPaletteIntoLogicalScreen()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        Assert.Equal(1U, screen.PaletteLoaded);
        Assert.Contains(screen.Pixels.ToArray(), pixel => pixel != 0);
        Assert.NotEmpty(startup.Configuration.PathSpec("BackgroundGifSpec", "titleMenu"));
        string path = startup.Configuration.PathSpec("CloudFileSpec");
        var cloud = Netstorm.Client.Display.GifImage.DecodeBackgroundGif(startup.Files.ReadAllBytes(path));
        Assert.Equal(512, cloud.Width); Assert.Equal(512, cloud.Height);
        Assert.Equal(cloud.Indices[0], screen.Pixels[0]);
        var title = Netstorm.Client.Display.GifImage.DecodeGif(startup.Files.ReadAllBytes(startup.Configuration.PathSpec("BackgroundGifSpec", "titleMenu"))); // 실제 타이틀 색 번호다.
        int width = (int)(((long)title.Width * screen.Height + title.Height / 2) / title.Height), left = (screen.Width - width) / 2; // 화면 높이 확대와 중앙 위치다.
        Assert.Equal(1, left);
        // 첫 행과 마지막 행의 중앙이 구름 대신 원본 타이틀로 채워지는지 확인한다.
        foreach (int y in new[] { 0, screen.Height - 1 })
        {
            int sourceY = (int)((2L * y + 1) * title.Height / (2L * screen.Height)); // 대응하는 원본 행이다.
            Assert.Equal(title.Indices[sourceY * title.Width + title.Width / 2], screen.Pixels[y * screen.Pitch + left + width / 2]);
        }
    }
    /// <summary>호스트 설정은 실제 Config의 시작 인자로 전달되어 파일 설정에 우선한다.</summary>
    [Fact]
    public void HostOverridesReachActualConfiguration()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var options = HostOptions.Parse(["--set", "tellTips=1;maxFPS=35", "--set", "tellTips=0"]);
        var startup = new HostStartupScene(data, options.SettingsText);
        Assert.Equal(0, startup.Configuration.GetInt("tellTips"));
        Assert.Equal(35, startup.Configuration.GetInt("maxFPS"));
        Assert.Equal(75, options.FramesPerSecond); // 옛 maxFPS는 설정에 남아도 제품 프레임을 바꾸지 않는다.
    }

    /// <summary>실제 fortGump·글꼴을 사용해 메인 메뉴 여덟 버튼이 각각 타이틀 화면을 변경한다.</summary>
    [Fact]
    public void MainMenuDrawsEightRealAssetButtons()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        byte[] before = screen.Pixels.ToArray();
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => throw new InvalidOperationException("입력 전용"), Poll = _ => throw new InvalidOperationException("입력 전용"),
            Sound = () => throw new InvalidOperationException("입력 전용"), Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        menu.Draw(screen);
        // 버튼마다 해당 사각형 안에서 적어도 하나의 픽셀이 실제 자산 출력으로 달라진다.
        for (int index = 0; index < 8; index++)
        {
            int x = 1024 / 2 - 156 + (index % 4) * 79, y = 768 / 2 - 73 + (index / 4) * 23;
            bool changed = false;
            // 각 버튼의 표시 영역만 비교하며 다른 버튼의 변경은 세지 않는다.
            for (int row = y; row < y + 19 && !changed; row++)
                // 버튼 영역의 가로 75픽셀을 비교해 그려진 변화가 있는지 찾는다.
                for (int col = x; col < x + 75; col++)
                    if (before[row * screen.Pitch + col] != screen.Pixels[row * screen.Pitch + col]) { changed = true; break; }
            Assert.True(changed, $"버튼 {index} 출력이 없다");
        }
    }

    /// <summary>공통 수집·정렬 출력의 초기 여덟 버튼이 기존 실제 버튼 출력과 같은 화면을 만든다.</summary>
    [Fact]
    public void SharedDrawingPreservesInitialMenuPixels()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        menu.Draw(screen); byte[] expected = screen.Pixels.ToArray(); startup.Draw(screen);
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows); var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        new HostGumpDrawing(menu, text, menus, screen).Draw(); Assert.Equal(expected, screen.Pixels.ToArray());
        windows.CloseAll();
    }

    /// <summary>메뉴와 공유한 실제 fortGump 배경·I 모서리 장식을 생성·출력·반납한다.</summary>
    [Fact]
    public void SharedTreeDrawsActualFortGumpDecoration()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        byte[] before = screen.Pixels.ToArray(); uint initial = menu.Tree.Create.Count;
        uint token = menu.Tree.AllocateNode(new HtmlWindowGumpNode());
        menu.Decoration.Construct(token, 160, 80); menu.Tree.Tree.Move(token, 100, 100, menu.Tree.Create.Entries[0]);
        var node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(token));
        var type = new TypeCatalog(startup.Files).Find("fortGump")!;
        Assert.Equal((uint)type.RuntimeIndex, node.CornerType);
        Assert.Equal((uint)type.Definition.Frames.Find('I', TypeFrameTable.DefaultVariant, 0), node.CornerFrame);
        menu.Decoration.Draw(token, screen);
        // 각 모서리의 실제 프레임 출력 영역에서 픽셀 변경을 확인한다.
        foreach (var (cx, cy) in new[] { (100, 100), (260, 100), (260, 180), (100, 180) })
            Assert.Contains(Enumerable.Range(cy - 6, 13), y => Enumerable.Range(cx - 6, 13)
                .Any(x => before[y * screen.Pitch + x] != screen.Pixels[y * screen.Pitch + x]));
        menu.Tree.Lifetime.Kill(token); menu.Tree.Lifetime.Cleanup();
        Assert.Null(menu.Tree.Node(token)); Assert.Equal(initial, menu.Tree.Create.Count);
    }

    /// <summary>호스트 HTML 소유자가 실제 버튼·명령 큐와 공통 등록 및 창 정리를 공유한다.</summary>
    [Fact]
    public void HostHtmlOwnerRoutesActualButtonAndCleansPartialBody()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        var queue = new InputQueue(); var owner = new HostHtmlWindows(menu, queue, () => 12.5, _ => throw new InvalidOperationException());
        uint initial = menu.Tree.Create.Count; uint root = owner.Create(0, 0);
        owner.Window.AddButton(root, "Okay", 0x02000095, 7, 0);
        var html = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(root)); uint button = html.Controls[0].Child;
        menu.Tree.Stones.FitToText(button); menu.Tree.Tree.Move(root, 100, 100, menu.Tree.Create.Entries[0]);
        menu.Tree.Tree.Move(button, 5, 5, root); menu.Tree.Modal.SetModal(root, true);
        menu.Route(new(InputCode.LeftButton, 106, 106)); menu.Route(new(InputCode.LeftButton | InputCode.Release, 106, 106));
        InputEvent command = queue.Pop(false); Assert.Equal((0x02000095u, 7, 7), (command.Code, command.X, command.Y));
        Assert.Equal(0U, menu.Tree.LifeState.CurrentDialog); menu.Tree.Lifetime.Cleanup();
        Assert.Null(menu.Tree.Node(root)); Assert.Null(menu.Tree.Node(button)); Assert.Equal(0U, owner.State.Instances);
        uint partial = owner.Create(0, 0);
        Assert.Throws<InvalidOperationException>(() => owner.Window.SetBody(partial, "Pending body"));
        owner.CloseAll(); Assert.Null(menu.Tree.Node(partial)); Assert.Equal(initial, menu.Tree.Create.Count);
        Assert.Equal(12.5, owner.State.LastCloseTime);
    }

    /// <summary>실제 Config 변경을 HTML 조건에서 다시 읽고 링크가 부모 반납 때까지 유지되는지 확인한다.</summary>
    [Fact]
    public void HostHtmlParserUsesCurrentConfigAndOwnsLinksUntilRelease()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var owner = new HostHtmlWindows(menu, queue, () => 1, _ => { });
        // 원시 명령 문자열을 대화창 명령으로 해석해 입력 큐에 넣는다.
        void QueueCommand(string raw) => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new ScriptCommandHooks { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() });
        owner.BindParser(startup, QueueCommand);
        var parser = Assert.IsType<HtmlWindowTextParser>(owner.Parser);
        Assert.Throws<InvalidOperationException>(() => owner.BindParser(startup, QueueCommand));
        uint root = owner.Create(0, 0); startup.Configuration.Set("HostHtmlTest", "1");
        string output = parser.Parse(new(), root, "<?{HostHtmlTest}>Visible</?><a href=\"#Target\">Link</a><$Tell,Next>", 8192);
        Assert.Contains("Visible", output); InputEvent command = queue.Pop(false);
        Assert.Equal(0x02000095U, command.Code & 0x03ffffffU); Assert.Equal(command.X, command.Y);
        Assert.Equal("Next", strings.Resolve(unchecked((uint)command.X))); Assert.True(queue.Empty);
        var match = System.Text.RegularExpressions.Regex.Match(output, @"~\[T(\d+)\]");
        Assert.True(match.Success); uint link = uint.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal("Target", parser.Resolve(link));
        startup.Configuration.Set("HostHtmlTest", "0");
        Assert.DoesNotContain("Visible", parser.Parse(new(), root, "<?{HostHtmlTest}>Visible</?>", 8192));
        menu.Tree.Lifetime.Kill(root); Assert.Equal("Target", parser.Resolve(link));
        menu.Tree.Lifetime.Cleanup(); Assert.Throws<ArgumentOutOfRangeException>(() => parser.Resolve(link));
        owner.CloseAll();
    }

    /// <summary>실제 호스트 자산에서 HTML 본문·슬라이더·글꼴 배치와 자식 수명을 검증한다.</summary>
    [Fact]
    public void HostHtmlBodyUsesActualFontAndSharedSliderLifetime()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        var owner = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => throw new InvalidOperationException());
        var text = new HostHtmlText(menu, owner, screen, _ => default, (_, _) => { }, _ => throw new InvalidOperationException(), _ => throw new InvalidOperationException());
        text.Bind(owner); uint initial = menu.Tree.Create.Count; uint root = owner.Create(0, 0);
        owner.Window.SetBody(root, "Storm Islands\nBuild a bridge.\n");
        var html = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(root));
        var body = Assert.IsType<ScrollingTextGumpNode>(menu.Tree.Node(html.Body));
        var slider = Assert.IsType<ScrollGumpNode>(menu.Tree.Node(body.Slider));
        Assert.NotNull(menu.Tree.Node(slider.Decrement)); Assert.NotNull(menu.Tree.Node(slider.Increment)); Assert.NotNull(menu.Tree.Node(slider.Thumb));
        Assert.Equal(2, text.Buffers.Binding(body.Buffer).State.LineCount);
        Assert.Contains(text.Fragments.Fragments.Values, fragment => System.Text.Encoding.Latin1.GetString(fragment.Text).Contains("Storm", StringComparison.Ordinal));
        text.Text.FitContent(html.Body); Assert.True(body.BaseWidth > 0); Assert.True(body.BaseHeight > 0);
        menu.Tree.Tree.Move(root, 100, 100, menu.Tree.Create.Entries[0]);
        menu.Tree.Tree.Move(html.Body, 3, 4, root); text.Text.RequestScroll(html.Body, 0);
        ScreenRect bounds = menu.Tree.Collection.Bounds(html.Body); byte[] before = screen.Pixels.ToArray();
        text.Draw(html.Body);
        // 실제 원본 글꼴이 본문 영역에 출력되고 clip 밖의 화면 픽셀은 보존된다.
        bool changed = false;
        for (int y = 0; y < screen.Height; y++)
        {
            // 전체 논리 행을 순회해 출력 영역 밖 쓰기도 확인한다.
            for (int x = 0; x < screen.Width; x++)
            {
                if (before[y * screen.Pitch + x] == screen.Pixels[y * screen.Pitch + x]) continue;
                Assert.True(x >= bounds.Left && x < bounds.Right && y >= bounds.Top && y < bounds.Bottom);
                changed = true;
            }
        }
        Assert.True(changed);
        owner.CloseAll(); Assert.Equal(initial, menu.Tree.Create.Count); Assert.Empty(text.Fragments.Fragments);
    }

    /// <summary>실제 HTML 전체 배치가 화면 중앙·같은 폭의 버튼과 본문 교체를 공통 트리에 반영한다.</summary>
    [Fact]
    public void HostHtmlFitCentersAndReflowsRealBodyAndButtons()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        var owner = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => throw new InvalidOperationException());
        var text = new HostHtmlText(menu, owner, screen, _ => default, (_, _) => { }, _ => throw new InvalidOperationException(), _ => throw new InvalidOperationException());
        text.Bind(owner); uint initial = menu.Tree.Create.Count; uint root = owner.Create(400, 0);
        owner.Window.SetBody(root, "A real window body.\n");
        owner.Window.AddButton(root, "Okay", 0x02000095, 1, 0);
        owner.Window.AddButton(root, "Longer button", 0x02000095, 2, 0);
        menu.Tree.TreeHooks.Attach!(root, 0, 0, menu.Tree.Create.Entries[0], 0);
        var window = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(root));
        var left = Assert.IsType<StoneButtonGumpNode>(menu.Tree.Node(window.Controls[0].Child));
        var right = Assert.IsType<StoneButtonGumpNode>(menu.Tree.Node(window.Controls[1].Child));
        var body = Assert.IsType<ScrollingTextGumpNode>(menu.Tree.Node(window.Body));
        Assert.Equal(-80, unchecked((int)window.Depth)); Assert.Equal(left.BaseWidth, right.BaseWidth);
        Assert.Equal((1024 - window.BaseWidth) / 2, window.X); Assert.Equal((768 - window.BaseHeight) / 2, window.Y);
        Assert.Equal(20, body.Y); Assert.True(right.X > left.X); Assert.True(body.BaseHeight > 0);
        uint previousBody = window.Body;
        owner.Window.SetBody(root, "Changed text\nSecond line\n");
        Assert.NotEqual(previousBody, window.Body); Assert.Equal((1024 - window.BaseWidth) / 2, window.X);
        menu.Tree.Lifetime.Cleanup(); Assert.Null(menu.Tree.Node(previousBody));
        Assert.Equal(2, text.Buffers.Binding(((ScrollingTextGumpNode)menu.Tree.Node(window.Body)!).Buffer).State.LineCount);
        owner.CloseAll(); Assert.Equal(initial, menu.Tree.Create.Count); Assert.Empty(text.Fragments.Fragments);
    }

    /// <summary>실제 HTML 메타의 메뉴 열이 공유 트리에서 측정·부착·자식 우선 반납되는지 확인한다.</summary>
    [Fact]
    public void HostHtmlMenuMetadataBuildsAndFitsSharedMenu()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        var owner = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { });
        var text = new HostHtmlText(menu, owner, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(owner); var menus = new HostHtmlMenus(menu, owner, text, startup, screen, (_, _) => { });
        uint initial = menu.Tree.Create.Count; uint root = owner.Create(400, 0);
        owner.Window.SetBody(root, "Choose a mission.\n");
        var strings = new ScriptStringRing(); var hooks = new HtmlWindowMetadataHooks
        {
            Node = token => menu.Tree.Node(token) as HtmlWindowGumpNode,
            Commands = new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() },
            Read = _ => 0
        };
        HtmlWindowMetadata.BindHtmlWindowMetadataDevices(hooks, owner.Window, strings, menu.Tree.Lifetime);
        menus.BindMetadata(hooks);
        byte[] buffer = new byte[8192]; System.Text.Encoding.Latin1.GetBytes("$Menu=First,Tell,First \n$Checked=Second,Tell,Second,1,1 \n").CopyTo(buffer, 0);
        Assert.Equal(1U, new HtmlWindowMetadata(hooks).Process(root, buffer));
        uint column = menus.Menu.Current(); var node = Assert.IsType<MenuGumpNode>(menu.Tree.Node(column));
        Assert.Equal(2U, node.ItemCount); Assert.True(node.BaseWidth > 0); Assert.True(node.BaseHeight > 0);
        Assert.Equal(0x02000095U, node.Items[0].Command); Assert.Equal("First", strings.Resolve(node.Items[0].Parameter));
        menu.Tree.TreeHooks.Attach!(root, 0, 0, menu.Tree.Create.Entries[0], 0);
        Assert.Equal(0U, menus.State.Index); Assert.Equal(root, node.Parent);
        owner.CloseAll(); Assert.Equal(0U, menus.State.Instances); Assert.Null(menu.Tree.Node(column));
        Assert.Equal(initial, menu.Tree.Create.Count); Assert.Empty(text.Fragments.Fragments);
        uint unfinished = menus.Widgets.BeginVertical();
        menus.Controls.AddText("Partial"u8, 0x02000095, 0, true, true, false);
        owner.CloseAll(); Assert.Equal(0U, menus.State.Index); Assert.Equal(0U, menus.State.Instances);
        Assert.Null(menu.Tree.Node(unfinished)); Assert.Equal(initial, menu.Tree.Create.Count); Assert.Empty(text.Fragments.Fragments);
    }

    /// <summary>한국어 제품 Tell의 확장 표시 문자가 실제 HTML 공장과 두 파서를 통과한다.</summary>
    [Fact]
    public void HostHtmlFactoryPreservesKoreanAboutText()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); startup.Configuration.Set("currentLanguage", "korean");
        var screen = new Screen(1024, 768); Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows); var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        using var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => { });
        var result = factory.ShowTell("About", mission: name => name == "About" ? "Original 10.78<br>\n$Button=OK,Tell,Blank\n" : null);
        Assert.True(result.Found); Assert.NotEqual(0u, result.Serial);
        byte[] patch = Netstorm.Core.Original.ExtendedText.EncodeDisplayText("패치");
        Assert.Contains(text.Fragments.Fragments.Values, fragment => fragment.Text.AsSpan().IndexOf(patch) >= 0);
        windows.CloseAll();
    }

    /// <summary>실제 Credits Tell을 전체 창 생성기로 읽어 모달과 본문을 만들고 Enter로 닫는다.</summary>
    [Fact]
    public void HostHtmlFactoryShowsActualCreditsAndClosesThroughInput()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 42, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows); var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 42, _ => 0,
            _ => throw new InvalidOperationException());
        var drawing = new HostGumpDrawing(menu, text, menus, screen); drawing.Draw(); byte[] before = screen.Pixels.ToArray();
        uint initial = menu.Tree.Create.Count; var result = factory.ShowTell("Credits");
        Assert.True(result.Found); Assert.NotEqual(0U, result.Serial);
        uint root = menu.Tree.Reference(result.Serial); var node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(root));
        Assert.Equal(root, menu.Tree.LifeState.CurrentDialog); Assert.NotEqual(0U, node.Body); Assert.True(node.ControlCount > 0);
        Assert.NotEmpty(text.Fragments.Fragments);
        drawing.Draw(); Assert.False(before.SequenceEqual(screen.Pixels.ToArray()));
        Assert.NotEqual(0U, menu.Route(new(windows.State.EnterEvent, 0, 0)));
        Assert.Equal(0U, menu.Tree.LifeState.CurrentDialog); Assert.False(queue.Empty);
        menu.Tree.Lifetime.Cleanup(); Assert.Null(menu.Tree.Node(root)); Assert.Empty(text.Fragments.Fragments);
        Assert.Equal(initial, menu.Tree.Create.Count);
        startup.Draw(screen); drawing.Draw(); Assert.Equal(before, screen.Pixels.ToArray());
        uint serial = factory.Factory.Show("Choose<br>$Menu=First,Tell,First \n$Checked=Second,Tell,Second,1,1 \n", 0, 0, 0);
        root = menu.Tree.Reference(serial); var column = Assert.Single(menu.Tree.Create.Entries
            .Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>());
        Assert.Equal(root, column.Parent); Assert.Equal("First", strings.Resolve(column.Items[0].Parameter));
        drawing.Draw(); Assert.False(before.SequenceEqual(screen.Pixels.ToArray()));
        windows.CloseAll(); Assert.Equal(initial, menu.Tree.Create.Count); Assert.Empty(text.Fragments.Fragments);
    }

    /// <summary>메인 Credits 클릭을 다음 Tick Tell과 실제 모달 클릭·큐·지연 정리까지 연결한다.</summary>
    [Fact]
    public void HostMenuInputOpensAndClosesCreditsThroughSharedQueue()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null; int changes = 0;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => changes++, HandleBase = (_, _, _, _) => 0
        }, action => router!.Post(action));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => changes++, _ => { }, _ => { });
        text.Bind(windows); var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => changes++);
        menus.BindInput(queue, _ => { }, (_, _) => changes++);
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0,
            _ => throw new InvalidOperationException());
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => changes++, action => throw new InvalidOperationException(action.ToString()));
        var driver = new HostFrameDriver(screen, queue); driver.BindInputHandler(router.Dispatch);
        var drawing = new HostGumpDrawing(menu, text, menus, screen); drawing.Draw(); byte[] before = screen.Pixels.ToArray();
        ScreenPoint point = menu.ControlPoint("Credits")!.Value;
        queue.Push(InputCode.LeftButton, point.X, point.Y); queue.Push(InputCode.LeftButton | InputCode.Release, point.X, point.Y);
        Assert.False(driver.ProcessInput()); Assert.Equal(0U, windows.State.Instances); router.FinishFrame();
        router.Tick(); uint root = menu.Tree.LifeState.CurrentDialog; Assert.NotEqual(0U, root);
        drawing.Draw(); Assert.False(before.SequenceEqual(screen.Pixels.ToArray()));
        var node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(root));
        ScreenRect button = menu.Tree.Collection.Bounds(node.Controls[0].Child); int x = (button.Left + button.Right) / 2, y = (button.Top + button.Bottom) / 2;
        router.NotifyPointer(new(InputCode.Release, x, y));
        queue.Push(InputCode.LeftButton, x, y); queue.Push(InputCode.LeftButton | InputCode.Release, x, y);
        Assert.False(driver.ProcessInput()); router.FinishFrame(); Assert.Equal(0U, windows.State.Instances);
        Assert.Equal(0U, menu.Tree.LifeState.CurrentDialog); Assert.True(changes > 0);
        startup.Draw(screen); drawing.Draw(); Assert.Equal(before, screen.Pixels.ToArray());
        uint assignment = strings.Store("HostMenuInputTest=7"); queue.PushCommand(0x0200006d, (int)assignment, (int)assignment);
        Assert.False(driver.ProcessInput()); Assert.Equal(7, startup.Configuration.GetInt("HostMenuInputTest"));
        router.Post(new("RequestQuitApp", "0")); Assert.True(driver.ProcessInput());
        windows.CloseAll();
    }

    /// <summary>실제 Credits 열의 첫 행을 공통 포인터 통지·입력·큐로 선택해 다음 Tell을 연다.</summary>
    [Fact]
    public void HostMenuInputSelectsActualCreditsRow()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null; var sounds = new List<string>();
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 },
            action => router!.Post(action));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows); var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        menus.BindInput(queue, sounds.Add, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => throw new InvalidOperationException());
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        var driver = new HostFrameDriver(screen, queue); driver.BindInputHandler(router.Dispatch);
        router.Post(new("Tell", "Credits")); router.Tick(); uint original = menu.Tree.LifeState.CurrentDialog;
        var column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>());
        Assert.True(column.ItemCount > 0); uint selectedCommand = column.Items[0].Command;
        string selectedTarget = strings.Resolve(column.Items[0].Parameter); Assert.Equal(0x02000095U, selectedCommand);
        var position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[column.Id]);
        int x = position.X + 8, y = position.Y + (int)column.Offsets[0] + 3;
        router.NotifyPointer(new(0, x, y)); Assert.Equal(0, column.Selection);
        queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput());
        Assert.NotEqual(original, menu.Tree.LifeState.CurrentDialog); Assert.Equal("openSubGump.wav", Assert.Single(sounds));
        Assert.Equal(selectedTarget, System.Text.Encoding.Latin1.GetString(startup.TellState.Current).Split('\0')[0]);
        router.FinishFrame(); Assert.Null(menu.Tree.Node(original)); windows.CloseAll();
    }

    /// <summary>실제 캠페인 파일 목록이 장기 Config로 등록되고 첫 행의 다음 Tell을 같은 트리에서 연다.</summary>
    [Fact]
    public void HostCampaignFileListOpensActualEarlyMissions()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => throw new InvalidOperationException());
        var router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        var driver = new HostFrameDriver(screen, queue); driver.BindInputHandler(router.Dispatch);
        router.Post(new("Tell", "UCampaign")); router.Tick(); uint root = menu.Tree.LifeState.CurrentDialog;
        var column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>());
        Assert.True(column.ItemCount >= 6); string target = strings.Resolve(column.Items[0].Parameter);
        Assert.Contains("overview", target, StringComparison.OrdinalIgnoreCase);
        string prefix = target[..target.IndexOf('.')]; Assert.NotNull(startup.Configuration.Registry.FindByName(prefix));
        var position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[column.Id]); int x = position.X + 8, y = position.Y + (int)column.Offsets[0] + 3;
        router.NotifyPointer(new(0, x, y)); queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput());
        Assert.NotEqual(root, menu.Tree.LifeState.CurrentDialog); router.FinishFrame(); Assert.Null(menu.Tree.Node(root));
        Assert.Equal(target, System.Text.Encoding.Latin1.GetString(startup.TellState.Current).Split('\0')[0]);
        windows.CloseAll(); Assert.NotNull(startup.Configuration.Registry.FindByName(prefix)); factory.Dispose();
        Assert.Null(startup.Configuration.Registry.FindByName(prefix));
    }

    /// <summary>Help 버튼의 팝업과 About 선택을 같은 원본 Gump·큐·Tell로 연다.</summary>
    [Fact]
    public void HostHelpPopupOpensAboutFromActualMenuRow()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, action => router!.Post(action));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        using var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => throw new InvalidOperationException());
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        int audioUpdates = 0;
        var popup = new HostPopupMenu(menu, windows, menus, screen, startup, () => { }, () => audioUpdates++, strings); // 현재 메뉴 문맥을 전환할 실제 옵션 소유자다.
        router.BindPopup(popup);
        var screenChanges = new List<uint>(); int accepts = 0;
        router.BindScreenMode(() => screen.Flags, mode => { screenChanges.Add(mode); Assert.True(screen.SetMode(mode)); }, () => accepts++);
        var driver = new HostFrameDriver(screen, queue); driver.BindInputHandler(router.Dispatch);
        var help = menu.ControlPoint("Help")!.Value;
        menu.Route(new(InputCode.LeftButton, help.X, help.Y)); menu.Route(new(InputCode.LeftButton | InputCode.Release, help.X, help.Y)); router.Tick();
        var column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>());
        // 실제 Help 팝업 4행이다. cpppj UberGump.cpp의 OpenMainMenuPopup(0.383에서 1행 자리표시를 바꿈, 2.510에서 지식 행 추가).
        Assert.Equal(4u, column.ItemCount);
        Assert.Equal(-90, unchecked((int)column.Depth));
        Assert.Equal(0x02000017U, column.Items[0].Command);
        Assert.Equal(0x020000a0U, column.Items[1].Command);
        Assert.Equal(0x02000049U, column.Items[2].Command);
        Assert.Equal(0x02000095U, column.Items[3].Command);
        Assert.Equal("About", strings.Resolve(column.Items[3].Parameter));
        var position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[column.Id]); int x = position.X + 8, y = position.Y + (int)column.Offsets[3] + 3;
        router.NotifyPointer(new(0, x, y)); queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput()); router.Tick();
        Assert.Equal("About", System.Text.Encoding.Latin1.GetString(startup.TellState.Current).Split('\0')[0]);
        windows.CloseAll();
        int oldDemo = startup.Configuration.GetInt("autoDemo");
        router.Post(new("Menu", "options")); router.Tick();
        // 부모 열(23칸)과 미리 만든 자식 열 6개가 함께 있다. 부모는 항목 수로 고른다.
        column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 23);
        // 실제 Options 팝업 23칸(행 19+구분선 4)이다. 2.289에서 최하단 구분선과 15차 Reset All 행을 더했다. FSR 수동 토글은 CP1389 결정대로 제거하고 실제 장치 행만 조건부로 둔다.
        Assert.Equal(23u, column.ItemCount);
        Assert.Equal(-90, unchecked((int)column.Depth));
        // 실제 출력기로 버튼을 함께 그린 결과와 숨긴 결과의 팝업 내부를 비교한다. 버튼이 앞에 끼면 픽셀이 달라진다.
        var drawing = new HostGumpDrawing(menu, text, menus, screen);
        startup.Draw(screen); drawing.Draw();
        byte[] withButtons = screen.Pixels.ToArray(); // 버튼과 옵션 팝업이 함께 그려진 논리 화면이다.
        drawing.IsMissionActive = () => true;
        startup.Draw(screen); drawing.Draw();
        ScreenRect popupBounds = menu.Tree.Collection.Bounds(menu.Tree.Create.Entries[column.Id]); // 테두리 안쪽의 불투명 팝업 영역이다.
        // 팝업 내부의 모든 행을 비교해 메뉴 버튼의 배경과 글자가 모두 가려졌는지 확인한다.
        for (int row = popupBounds.Top + 4; row < popupBounds.Bottom - 4; row++)
        {
            int offset = row * screen.Pitch + popupBounds.Left + 4; // 현재 팝업 내부 행의 시작 위치다.
            int length = popupBounds.Right - popupBounds.Left - 8; // 테두리를 뺀 같은 행의 폭이다.
            Assert.Equal(withButtons.AsSpan(offset, length).ToArray(), screen.Pixels.Slice(offset, length).ToArray());
        }
        position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[column.Id]); x = position.X + 8; y = position.Y + (int)column.Offsets[14] + 3;
        router.NotifyPointer(new(0, x, y)); Assert.Equal(14, column.Selection); queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput()); router.Tick();
        Assert.Equal(oldDemo == 0 ? 1 : 0, startup.Configuration.GetInt("autoDemo")); router.FinishFrame();
        // 하위 메뉴는 원문처럼 부모 행 선택에 펼친다. cpppj RawMenuControls.cpp 1042~1056행(0.384에서 중앙 팝업 방식 폐기).
        // 현재 기본 해상도7행을 펼친다. 원본3개와1280 폭의 네 화면비를 제공한다(1.229 공통 정책).
        windows.CloseAll(); router.Post(new("Menu", "options")); router.Tick();
        column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 23);
        position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[column.Id]); x = position.X + 8; y = position.Y + (int)column.Offsets[1] + 3;
        router.NotifyPointer(new(0, x, y)); queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput()); router.FinishFrame();
        var child = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 7 && node.Items[0].Command == 0x02000095U);
        // 펼친 자식은 보이게 된다.
        Assert.NotEqual(0U, ((GumpCreateNode)child).Flags & 1U);
        // 해상도 자식 행은 실제 Tell 명령(0x02000095 + SETSIZE 인자)을 직접 carry 한다.
        Assert.All(child.Items.Take(7), item => Assert.Equal(0x02000095U, item.Command));
        // 음량 자식 5행을 펼치고 Volume 2를 골라 기존 동작(설정 쓰기·음향 반영)을 확인한다.
        windows.CloseAll(); router.Post(new("Menu", "options")); router.Tick();
        column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 23);
        position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[column.Id]); x = position.X + 8; y = position.Y + (int)column.Offsets[10] + 3;
        router.NotifyPointer(new(0, x, y)); queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput()); router.FinishFrame();
        child = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 5 && node.Items[0].Command == 0x020000e6U);
        Assert.NotEqual(0U, ((GumpCreateNode)child).Flags & 1U);
        position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[child.Id]); x = position.X + 8; y = position.Y + (int)child.Offsets[1] + 3;
        // 펼침 직후 자식은 expanding 상태라 입력을 받지 않는다. 원문과 같은 두 idle 뒤에 받는다(MenuGump.cpp Idle).
        router.FinishFrame();
        router.NotifyPointer(new(0, x, y)); queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput()); router.Tick();
        Assert.Equal(2, startup.Configuration.GetInt("soundVolume")); Assert.Equal(1, audioUpdates);
        windows.CloseAll();
        router.Post(new("ScreenModeAbsChange", "10")); Assert.False(driver.ProcessInput()); Assert.Equal(10u, Assert.Single(screenChanges));
        uint before = screen.Flags; queue.PushCommand(0x02000002, 0, (int)ScreenMode.Clouds); Assert.False(driver.ProcessInput());
        Assert.Equal(before ^ ScreenMode.Clouds, screenChanges[1]);
        Assert.Equal("DirectDrawVerify", System.Text.Encoding.Latin1.GetString(startup.TellState.Current).Split('\0')[0]);
        windows.CloseAll(); queue.PushCommand(0x020000e4, 0, 1); Assert.False(driver.ProcessInput()); Assert.Equal(1, accepts);
        Assert.Equal("AdjustDirectDraw", System.Text.Encoding.Latin1.GetString(startup.TellState.Current).Split('\0')[0]); windows.CloseAll();
        Assert.True(router.TryShowTell("Patch1101.SetDifficulty(1)")); Assert.Equal(1, startup.Configuration.GetInt("difficulty"));
        popup.CanEditDifficulty = () => false; // 같은 앱이 미션 문맥으로 바뀐 뒤의 선택/직접 Tell을 검사한다.
        router.ShowTell("Patch1101.SetDifficulty(3)"); Assert.Equal(1, startup.Configuration.GetInt("difficulty"));
        router.Post(new("Menu", "options")); router.Tick();
        Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 18);
        windows.CloseAll();
    }

    /// <summary>실제 Edit 버튼은 같은 Fort 선택·파일 목록·Tell 메뉴까지 도달한다.</summary>
    [Fact]
    public void HostEditOpensRealMapListAndQueuesSelection()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, action => router!.Post(action));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        using var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => throw new InvalidOperationException());
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        using var editor = new HostEditorSelection(startup, strings, router.ShowTell, workspace: new EditorCatalogWorkspace(startup.Files, temp.Work));
        factory.BindMapCatalog(editor.Catalog, menus, strings, () => editor.CurrentName, () => editor.PendingName); router.BindEditor(editor);
        var driver = new HostFrameDriver(screen, queue); driver.BindInputHandler(router.Dispatch);
        var point = menu.ControlPoint("Edit")!.Value;
        menu.Route(new(InputCode.LeftButton, point.X, point.Y)); menu.Route(new(InputCode.LeftButton | InputCode.Release, point.X, point.Y)); Assert.False(driver.ProcessInput());
        Assert.Equal("LoadEditable", System.Text.Encoding.Latin1.GetString(startup.TellState.Current).Split('\0')[0]); Assert.Equal(2u, editor.State.Mode);
        var columns = menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>().ToArray();
        Assert.True(columns.Sum(column => (int)column.ItemCount) > 0);
        var first = columns.First(column => column.ItemCount != 0); uint parameter = first.Items[0].Parameter;
        Assert.Equal(0x020000cau, first.Items[0].Command); string target = strings.Resolve(parameter);
        var position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[first.Id]); int x = position.X + 8, y = position.Y + (int)first.Offsets[0] + 3;
        router.NotifyPointer(new(0, x, y)); queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput());
        Assert.Equal(target, editor.PendingName); Assert.Equal(1u, editor.State.Next[0]); editor.Poll(); Assert.Equal(1u, editor.State.Next[0]);
        windows.CloseAll();
    }

    /// <summary>여덟 실제 버튼의 눌림·해제를 원본 상위 명령과 인자로 전달한다.</summary>
    [Fact]
    public void MainMenuRoutesEachButtonToItsOriginalAction()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var actions = new List<MainMenuAction>(); int sounds = 0;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => sounds++,
            Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        }, actions.Add);
        // 실제 논리 화면의 각 버튼 내부에서 누른 뒤 같은 위치에서 뗀다.
        for (int index = 0; index < 8; index++)
        {
            int x = 1024 / 2 - 156 + (index % 4) * 79 + 3, y = 768 / 2 - 73 + (index / 4) * 23 + 3;
            Assert.NotEqual(0U, menu.Route(new(InputCode.LeftButton, x, y)));
            Assert.NotEqual(0U, menu.Route(new(InputCode.LeftButton | InputCode.Release, x, y)));
        }
        Assert.Equal(new MainMenuAction[] { new("Tell", "UCampaign"), new("Multiplayer", ""), new("Tell", "Demoville"),
            new("Menu", "help"), new("AskEditFort", "0"), new("Tell", "Credits"), new("Menu", "options"), new("RequestQuitApp", "0") }, actions);
        Assert.Equal(8, sounds);
        // 버튼 밖에서 떼면 캡처를 풀고 명령은 발생하지 않는다.
        Assert.NotEqual(0U, menu.Route(new(InputCode.LeftButton, 360, 315)));
        Assert.NotEqual(0U, menu.Route(new(InputCode.LeftButton | InputCode.Release, 2, 2)));
        Assert.Equal(8, actions.Count);
    }

    /// <summary>실제 Campaign·Demo·Credits 버튼 명령이 같은 시작 설정의 Tell 본문에 도달한다.</summary>
    [Fact]
    public void MenuTellActionsReadActualSections()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var bodies = new List<string>(); var names = new List<string>();
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { },
            Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        }, action =>
        {
            Assert.Equal("Tell", action.Command); names.Add(action.Argument);
            var result = startup.ShowTell(action.Argument, 0, null, (body, _, _, _) => { bodies.Add(body); return 1; });
            Assert.Equal((true, 1u), result);
        });
        // 원본 상위 Tell을 쓰는 세 버튼만 실제 좌표에서 차례로 누른다.
        foreach (string label in new[] { "Campaign", "Demo", "Credits" })
        {
            ScreenPoint point = menu.ControlPoint(label)!.Value;
            menu.Route(new(InputCode.LeftButton, point.X, point.Y));
            menu.Route(new(InputCode.LeftButton | InputCode.Release, point.X, point.Y));
        }
        Assert.Equal(new[] { "UCampaign", "Demoville", "Credits" }, names);
        Assert.All(bodies, body => Assert.NotEmpty(body));
        Assert.Equal("Demoville", startup.Configuration.SubstituteLocal("{global.priorTell}"));
    }

    /// <summary>HTML 본문의 스크롤 화살표가 돌 버튼이 아닌 현재 팔레트의 갈색·검정 색 번호를 쓴다.</summary>
    [Fact]
    public void HtmlTextSliderArrowsUsePaletteBrownAndBlack()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { },
            Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        });
        var queue = new InputQueue(); var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        // 원본 ScrollingText 생성 상당: 갈색(named 9)·검정(basic 0) 색 번호를 슬라이더에 넘긴다.
        var palette = screen.Colors();
        Assert.Equal(palette.Named[9].Index, text.SliderArrowType);
        Assert.Equal(palette.Basic[0], text.SliderArrowFrame);
        // 이전의 fortGump TYPE·프레임 1(붉은 갈색 화살표) 값과 다르면 원본 색을 쓴 것이다.
        Assert.NotEqual(menu.BackgroundType, text.SliderArrowType);
        // 실제 위젯 상태까지 같은 색 번호가 전달되는지 확인한다.
        Assert.Equal(text.SliderArrowType, text.WidgetState.SliderType);
        Assert.Equal(text.SliderArrowFrame, text.WidgetState.SliderFrame);
    }

    /// <summary>메뉴 생성 뒤 연결한 실제 Gump 경계로 스크립트 라벨 클릭이 상위 명령에 도달한다.</summary>
    [Fact]
    public void ScriptLocatorUsesLiveMenuButtons()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var queue = new InputQueue(); var actions = new List<MainMenuAction>();
        var runner = new UiScriptRunner(UiScript.Parse(["1\tclick\tCampaign", "1\tclick-if\tMissing"]), queue, screen);
        var driver = new HostFrameDriver(screen, queue, runner);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        {
            Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { },
            Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0
        }, actions.Add);
        driver.BindControlLocator(menu);
        driver.BindInputHandler(input => { menu.Route(input); return false; });
        // cpppj 는 메인 메뉴 버튼 컨트롤 영역을 {x, y, x+75, y+kButtonHeight+1}(높이 20)로 만든다(UberGump.cpp 2019행·RawButtonControls.cpp 294행).
        // 라벨 클릭 좌표는 그 영역의 중심이므로 (356+37, 311+10)=(393,321)이다. 높이 19를 가정한 옛 기대값 (393,320)은 0.380 L4a 첫 비교에서 바로잡았다.
        Assert.Equal(new ScreenPoint(393, 321), menu.ControlPoint("Campaign"));
        Assert.Null(menu.ControlPoint("campaign")); Assert.Null(menu.ControlPoint("Missing"));
        driver.BeginFrame(); Assert.False(driver.ProcessInput()); driver.EndFrame(); driver.Finish();
        Assert.Equal(new[] { new MainMenuAction("Tell", "UCampaign") }, actions);
    }

    /// <summary>모달 Tell이 열리면 메인 메뉴 돌 버튼은 그리지 않고 대화창 안의 돌 버튼은 계속 그린다.</summary>
    [Fact]
    public void ModalTellHidesMainMenuStonesButKeepsDialogButton()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 },
            action => router!.Post(action));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings,
            new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows); var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        menus.BindInput(queue, _ => { }, (_, _) => { });
        using var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => throw new InvalidOperationException());
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        var drawing = new HostGumpDrawing(menu, text, menus, screen);
        // cpppj는 Tell이 열리면 Dialog 단계로 바뀌어 메인 메뉴 버튼을 그리지 않고 Tell 창만 그린다(UberGump.cpp 2029행·2065행).
        // L4a menu-credits(0.382) 비교에서 드러난 차이다. 팝업 메뉴(Help·Options)는 모달이 아니라 계속 그린다.
        router.Post(new("Tell", "Credits")); router.Tick();
        uint root = menu.Tree.LifeState.CurrentDialog; Assert.NotEqual(0U, root);
        drawing.Draw();
        // 대화창 왼쪽(Edit 버튼 영역, 대화창 베벨 바깥)은 타이틀만 남는다. 같은 시작 화면만 그린 화면과 비교한다.
        var plain = new Screen(1024, 768);
        Assert.True(plain.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(plain);
        // 대화창 베벨(x≈384) 바깥·버튼 행 안의 각 픽셀을 순회한다.
        for (int y = 340; y < 348; y++)
            // 대화창 바깥 버튼 행의 픽셀이 버튼 없는 타이틀 화면과 같은지 확인한다.
            for (int x = 356; x < 380; x++)
                Assert.Equal(plain.Pixels[y * plain.Pitch + x], screen.Pixels[y * screen.Pitch + x]);
        // 대화창 안의 돌 버튼(Cancel)은 그대로 그린다. 같은 좌표의 타이틀 픽셀과 달라야 한다.
        var node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(root));
        ScreenRect button = menu.Tree.Collection.Bounds(node.Controls[0].Child);
        int cx = (button.Left + button.Right) / 2, cy = (button.Top + button.Bottom) / 2;
        Assert.NotEqual(plain.Pixels[cy * plain.Pitch + cx], screen.Pixels[cy * screen.Pitch + cx]);
        windows.CloseAll();
    }

    /// <summary>음량 하위 메뉴는 설정이 없으면 Volume 5에, 저장값이 있으면 그 값에 체크한다. (2.050, CP1314)</summary>
    [Theory]
    [InlineData(null, 5)]
    [InlineData(3, 3)]
    public void HostOptionsVolumeSubmenuChecksDefaultFiveAndPreservesSaved(int? saved, int expected)
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        // 저장된 값이 있으면 그대로 읽고, 없으면 원문 초기값 5를 쓴다. 파일 쓰기는 하지 않는다.
        if (saved.HasValue) { startup.Configuration.Set("soundVolume", saved.Value.ToString()); startup.Configuration.Set("musicVolume", saved.Value.ToString()); }
        HostMenuInput? router = null;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, action => router!.Post(action));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        using var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => throw new InvalidOperationException());
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        var popup = new HostPopupMenu(menu, windows, menus, screen, startup, () => { }, () => { }, strings);
        router.BindPopup(popup);
        router.BindScreenMode(() => screen.Flags, mode => Assert.True(screen.SetMode(mode)), () => { });
        var driver = new HostFrameDriver(screen, queue); driver.BindInputHandler(router.Dispatch);
        // 효과음 Volume 2행과 음악 Volume 2행을 각각 펼쳐 체크된 1행을 확인한다.
        AssertVolumeChecked(router, driver, menu, queue, windows, 10, 0x020000e6U, expected);
        AssertVolumeChecked(router, driver, menu, queue, windows, 11, 0x020000e7U, expected);
        windows.CloseAll();
    }

    /// <summary>부모 열의 자식 펼침에서 음량 5행의 체크 위치를 확인한다.</summary>
    /// <param name="router">실제 메뉴 입력 분배기.</param><param name="driver">실제 입력 큐 처리기.</param><param name="menu">같은 공통 트리의 메인 메뉴.</param><param name="queue">실제 입력 큐.</param><param name="windows">같은 트리의 HTML 소유자. 이전 펼침을 정리한다.</param><param name="parentRow">부모 열의 행 번호.</param><param name="command">자식 열의 실제 명령.</param><param name="expected">체크될 Volume 번호.</param>
    /// <remarks>2026-12-13 2.050에서 추가했다. 이전 펼침이 남으면 부모 21행이 두 개가 되어 `Assert.Single`이 깨지므로(`ClientMenuLocalSearchGameTests.OpenParent`와 같은 `windows.CloseAll` 선행) 매 펼침 전에 정리한다.</remarks>
    private static void AssertVolumeChecked(HostMenuInput router, HostFrameDriver driver, HostMainMenu menu, InputQueue queue, HostHtmlWindows windows, int parentRow, uint command, int expected)
    {
        windows.CloseAll();
        router.Post(new("Menu", "options")); router.Tick();
        var column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 23);
        var position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[column.Id]);
        int x = position.X + 8, y = position.Y + (int)column.Offsets[parentRow] + 3;
        router.NotifyPointer(new(0, x, y)); queue.Push(InputCode.LeftButton, x, y); Assert.False(driver.ProcessInput()); router.Tick(); router.FinishFrame();
        var child = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node is MenuGumpNode candidate && ((GumpCreateNode)candidate).Flags == 0 ? false : (((GumpCreateNode)node).Flags & 1U) != 0 && node.ItemCount == 5 && node.Items[0].Command == command);
        int checkedCount = 0;
        // 음량 하위 메뉴의 다섯 항목 가운데 기대한 하나만 체크됐는지 확인한다.
        for (int i = 0; i < 5; i++)
        {
            bool check = (child.Items[i].Flags & 4u) != 0;
            if (check) checkedCount++;
            Assert.Equal(i == expected - 1, check);
        }
        Assert.Equal(1, checkedCount);
    }

    /// <summary>최초 Options는 소리·음악·바람·가장자리·자동 데모·팁이 켜지고 스피커 교환·AA는 꺼진다. (2.050, CP1314·원본 setup.cfg)</summary>
    /// <remarks>2026-12-13 2.050에서 추가했다. 설치 `setup.cfg`의 `sound=1·music=1·playWind=1·edgeScroll=1·autoDemo=1·tellTips=1`을 읽어 토글 체크를 확인한다. 음량 5 기본은 위 볼륨 검사에서 닫았고 해상도 800×600·전체화면 요청은 설치 기본이며 메뉴 일치 시험의 1024×768 창 모드는 시험 조건이다.</remarks>
    [Fact]
    public void HostOptionsTogglesDefaultOnAndSwapOff()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, action => router!.Post(action));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        using var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => throw new InvalidOperationException());
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        var popup = new HostPopupMenu(menu, windows, menus, screen, startup, () => { }, () => { }, strings);
        router.BindPopup(popup);
        router.BindScreenMode(() => screen.Flags, mode => Assert.True(screen.SetMode(mode)), () => { });
        var driver = new HostFrameDriver(screen, queue); driver.BindInputHandler(router.Dispatch);
        windows.CloseAll();
        router.Post(new("Menu", "options")); router.Tick();
        var column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 23);
        // 부모 21행 중 토글 8행의 체크 상태를 원문 setup 기본과 대조한다. 6 Sound On·7 Play Music·8 Wind·13 Edge·14 Auto-Demo·15 Tips는 켜짐, 9 Swap·16 AA는 꺼짐이다.
        bool Checked(int row) => (column.Items[row].Flags & 4u) != 0;
        Assert.True(Checked(6)); Assert.True(Checked(7)); Assert.True(Checked(8)); Assert.False(Checked(9));
        Assert.True(Checked(13)); Assert.True(Checked(14)); Assert.True(Checked(15)); Assert.False(Checked(16));
        windows.CloseAll();
    }

    /// <summary>최상위 모달 HTML 창의 돌 버튼 라벨로 실제 클릭 좌표를 찾는다. (2.050, CP RawMenuControls::Point 1186~1188행)</summary>
    /// <remarks>2026-12-13 2.050에서 추가했다. 원문은 최상위 모달 HTML 부모의 `controlCount` 안에서 돌 버튼 라벨을 먼저 찾는다. DN이 메인 메뉴 여덟 버튼만 보던 탓에 Welcome2의 "Main Menu" 라벨 클릭이 `UI control not found`로 떨어지던 결함을 재현·고정한다.</remarks>
    [Fact]
    public void HostMainMenuControlPointFindsModalHtmlButtons()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        HostMenuInput? router = null;
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, action => router!.Post(action));
        // 모달이 없을 때는 메인 메뉴 라벨이 그대로 나온다.
        Assert.NotNull(menu.ControlPoint("Campaign"));
        var queue = new InputQueue(); var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, queue, () => 1, _ => throw new InvalidOperationException());
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => throw new InvalidOperationException() }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(queue, _ => { }, (_, _) => { });
        using var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => throw new InvalidOperationException());
        router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        // Credits 창의 Cancel 돌 버튼을 현재 공통 경계로 읽는다.
        router.Post(new("Tell", "Credits")); router.Tick();
        uint dialog = menu.Tree.LifeState.CurrentDialog; Assert.NotEqual(0U, dialog);
        var node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(dialog));
        Assert.True(node.ControlCount >= 1);
        ScreenRect bounds = menu.Tree.Collection.Bounds(node.Controls[0].Child);
        var expected = new ScreenPoint(unchecked((bounds.Left + bounds.Right) / 2), unchecked((bounds.Top + bounds.Bottom) / 2));
        Assert.Equal(expected, menu.ControlPoint("Cancel"));
        Assert.Null(menu.ControlPoint("cancel")); Assert.Null(menu.ControlPoint("Missing"));
        windows.CloseAll();
        // Welcome2 창의 두 돌 버튼도 같은 경로로 읽는다.
        router.Post(new("Tell", "WELCOME2")); router.Tick();
        dialog = menu.Tree.LifeState.CurrentDialog; Assert.NotEqual(0U, dialog);
        node = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(dialog));
        Assert.True(node.ControlCount >= 2);
        ScreenPoint? early = menu.ControlPoint("Play Early Missions");
        ScreenPoint? main = menu.ControlPoint("Main Menu");
        Assert.NotNull(early); Assert.NotNull(main); Assert.NotEqual(early, main);
        // Welcome2의 $config는 같은 큐에 ScriptConfig로 들어가 다음 입력 분배에서 적용된다.
        var driver = new HostFrameDriver(screen, queue); driver.BindInputHandler(router.Dispatch); driver.BindControlLocator(menu);
        Assert.False(queue.Empty);
        Assert.False(driver.ProcessInput());
        Assert.Equal(1, startup.Configuration.GetInt("welcomeGiven"));
        windows.CloseAll();
    }
}
