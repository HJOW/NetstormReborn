// H-1f4a Fort namespace/적재 선행 부모: 실제 Fort 진입이 이름 선택·파일·월드를 원문 순서로 거치는지 검증한다.
// 탐침의 명시 호출 없이(Install* 직접 호출 없음) 자연 예약(next1→PrepareNativeFrameInput)만으로 진입한다.
// 2026-12-07 1.868에서 H-1f4a용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostFortEntryParentTests, EntryScene 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 Game의 Fort 진입이 namespace 선택·파일 적재·월드 적재를 원문 순서로 잇는지 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostFortEntryParentTests
{
    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 Fort 진입을 묶는다.</summary>
    private sealed class EntryScene : IDisposable
    {
        /// <summary>검사 중인 실제 Game이다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 Game의 실제 메뉴 입력 분배기다.</summary>
        public HostMenuInput MenuInput { get; }

        /// <summary>실제 입력 큐다.</summary>
        public InputQueue Input { get; } = new();

        /// <summary>실제 문자열 고리다.</summary>
        public ScriptStringRing Strings { get; }

        /// <summary>격리 작업본이다. Fort 파일 시드로 namespace를 구성한다.</summary>
        public EditorTempRoot Temp { get; } = new();

        /// <summary>실제 데이터와 자산으로 Game을 조립한다. Fort 파일은 시드로 둔다.</summary>
        public EntryScene()
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            Game = new ClientHostGame(new HostFrameDriver(screen, Input), HostOptions.Parse([]), startup);
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Set("_mainMenu", menu);
            Strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, Input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, Input, Strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, Input, Strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(Input, _ => { }, (_, _) => { });
            MenuInput = new HostMenuInput(menu, windows, factory, Input, Strings, () => { }, _ => { });
            Set("_menuInput", MenuInput);
            Init("InitializeNativeWarningMessages");
            var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var colors = Game.ColorSortInput;
            colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new());
            colors.Rebuild(0);
            Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
            Init("InitializeNativeChatEditing");
            Init("InitializeNativeChatGeometry");
            Game.BindNativeMapView(() => menu.CurrentMapView);
            Init("PrepareNativeRenderer");
            Init("InitializeNativeGumpForms");
            Init("InitializeNativeTextPictures");
            Init("InitializeNativeProductionContext");
            Init("InitializeNativeChatWindows");
            Init("InitializeNativeMinimap");
            Init("InitializeNativeHudDock");
            Init("InitializeNativeUberRoot");
            Init("InstallClientPacketDispatch");
            Init("InitializeNativeObjectHints");
            Init("InitializeNativeFloatingSp");
            var resources = Field<ClientStateResources>("_stateResources");
            var audio = new HostMissionAudio(startup, () => 1, resources.Music);
            audio.PushMute();
            Set("_missionAudio", audio);
            Init("BindNativeSceneMusic");
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(Temp.Source, []), Temp.Work);
            var editor = new HostEditorSelection(startup, Strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            Set("_editor", editor);
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            ClientPlayerRuntime.Initialize(gameplay);
            gameplay.Player.BattleOwner = 1;
            gameplay.Player.TemplateOwner = 1;
            gameplay.Player.PlayerKnown = 1;
        }

        /// <summary>실제 Fort 파일을 작업본에 시드한다.</summary>
        public void SeedFort(string fortName)
        {
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var startup = Field<HostStartupScene>("_startup");
            Temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        }

        /// <summary>실제 Fort 대기·현재 이름을 둔다.</summary>
        public void NameFort(string current, string pending)
        {
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var resources = Field<ClientStateResources>("_stateResources");
            Encoding.ASCII.GetBytes(current + "\0").CopyTo(resources.FortNames.CurrentBytes());
            Encoding.ASCII.GetBytes(pending + "\0").CopyTo(resources.FortNames.PendingBytes());
        }

        /// <summary>제품의 실제 프레임 입력 위치만 호출한다.</summary>
        public void Frame()
        {
            typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose()
        {
            Game.Dispose();
            Temp.Dispose();
        }
    }

    /// <summary>대기 이름으로 진입하면 namespace 선택 뒤 새 파일을 만들고 월드를 적재한다.</summary>
    /// <remarks>
    /// 사용법은 자연 예약 뒤 제품의 실제 프레임 입력 위치만 호출한다. 원문 checkpoint 순서
    /// (이름 선택→파일→월드)에 따라 대기 이름 선택이 파일 생성보다 먼저 돌고, 만든 파일로
    /// 월드를 적재한 뒤 같은 Session을 확정·공개한다.
    /// </remarks>
    [Fact]
    public void RealFortEntrySelectsPendingNameCreatesFileThenLoadsWorld()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new EntryScene();
        scene.SeedFort("BC1Menu");
        scene.NameFort("BC1Menu", "NoSuchFort");
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var local = Field<ClientLocalStateGlobals>("_localState");
        BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 1);
        scene.Frame();
        // namespace 선택이 파일을 만들었고 만든 파일로 월드를 적재했다.
        var resources = Field<ClientStateResources>("_stateResources");
        Assert.Equal("NoSuchFort", resources.FortNames.Current());
        string[] created = System.IO.Directory.GetFiles(scene.Temp.Work, "*NoSuchFort*", System.IO.SearchOption.AllDirectories);
        Assert.NotEmpty(created);
        HostSession session = Field<ClientGameplayGlobals>("_gameplay").RequireSession();
        Assert.True(session.EditorWorldLoaded);
        Assert.True(session.EditorUiTailReady);
        Assert.True(session.NativeLoaded);
        Assert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
    }

    /// <summary>실제 Fort 상태 전환에서 UberRoot 교체가 자동으로 도는지 확인한다.</summary>
    /// <remarks>
    /// 사용법은 Fort 진입 뒤 실제 Game 장치만 쓴다. PrepareNativeFortState의 CleanupNativeWorld(0)가
    /// 원문 순서대로 ReplaceUber 효과를 내고 제품 갈고리가 NativeUberRoot.Replace로 잇는다.
    /// 탐침의 명시 호출 없이(Replace 직접 호출 없음) 자연 State 전환만으로 교체된다.
    /// 2026-12-07 R5-4d1용으로 추가했다.
    /// </remarks>
    [Fact]
    public void RealFortTransitionReplacesUberRootAutomatically()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new EntryScene();
        scene.SeedFort("BC1Menu");
        scene.NameFort("BC1Menu", "NoSuchFort");
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var local = Field<ClientLocalStateGlobals>("_localState");
        var menu = Field<HostMainMenu>("_mainMenu");
        uint before = menu.Tree.Create.Entries[0];
        BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 1);
        scene.Frame();
        uint after = menu.Tree.Create.Entries[0];
        Assert.NotEqual(before, after);
        Assert.IsType<UberRootNode>(menu.Tree.Node(after));
        Assert.True(game.NativeUberRoot.Current());
    }
}
