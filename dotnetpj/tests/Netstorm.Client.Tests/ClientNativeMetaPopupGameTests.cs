using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using System.Net;
using System.Net.Sockets;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 메타 팝업 닫기 갈고리 결선 검사다.
// H-1f3a3c1을 조각으로 나눈 첫 조각으로 BuildMetaEventHooks의 ClosePopups만 실제 메뉴에 잇는다.
// 2026-12-07 H-1f3a3c1a용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>메타 팝업 닫기가 실제 메뉴를 닫는지 검증한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaPopupGameTests
{
    /// <summary>실제 Game 조립과 State19 자연 진입을 공유하는 장면이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>같은 장기 소유자를 조회한다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 실제 입력 큐를 조회한다.</summary>
        public InputQueue Queue { get; }

        /// <summary>같은 실제 메뉴를 조회한다.</summary>
        public HostMainMenu Menu { get; }

        /// <summary>같은 실제 메뉴 창을 조회한다.</summary>
        public HostHtmlWindows Windows { get; }

        /// <summary>같은 실제 메뉴 열을 조회한다.</summary>
        public HostHtmlMenus Menus { get; }

        /// <summary>같은 실제 메뉴 입력을 조회한다.</summary>
        public HostMenuInput Router { get; }

        /// <summary>같은 실제 팝업을 조회한다.</summary>
        public HostPopupMenu Popup { get; }

        /// <summary>임시 Fort 소유자를 보관한다.</summary>
        private EditorTempRoot Temp { get; }

        /// <summary>같은 실제 표면을 조회한다.</summary>
        public ClientSurfaceGlobals Surface { get; }

        /// <summary>같은 실제 메타 Session을 조회한다.</summary>
        public HostSession Session() => typeof(ClientHostGame).GetField("_missionSession", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game) as HostSession ?? throw new InvalidOperationException("메타 Session 미설치");

        /// <summary>실제 선택 객체를 설치한 메타 사건 묶음을 만든다.</summary>
        public MetaEventHooks Hooks()
        {
            HostSession session = Session();
            _ = Game.EnsureNativeUserSelection(session, Surface.Storage.Types, Surface.Storage);
            return Game.BuildMetaEventHooks();
        }

        /// <summary>임시 Fort·소켓·Game을 만든다.</summary>
        public Scene()
        {
            Temp = new EditorTempRoot();
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
            const string fortName = "BC1Menu";
            byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; Temp.Seed("d/" + fortName + ".fort", fort);
            startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
            InputQueue queue = new(); Queue = queue;
            Game = new ClientHostGame(new HostFrameDriver(screen, queue), HostOptions.Parse([]), startup);
            // 창 없는 검사에서도 현재 설정과 실제 논리·표시 크기를 일치시켜 OS 창 이동 분기를 선택하지 않는다.
            startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
            Game.NativeOptions.Window.LogicalWidth = 1024; Game.NativeOptions.Window.LogicalHeight = 768;
            Game.NativeOptions.Window.PresentWidth = 1024; Game.NativeOptions.Window.PresentHeight = 768;
            // 제품의 실제 초기화 위치를 호출한다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, _ => { });
            Menu = menu;
            Set("_mainMenu", menu);
            var strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { }); Windows = windows;
            Set("_htmlWindows", windows);
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
            Set("_htmlText", text);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); Menus = menus;
            Set("_htmlMenus", menus);
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => { });
            Set("_htmlFactory", factory);
            menus.BindInput(queue, _ => { }, (_, _) => { });
            var router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, _ => { }); Router = router;
            var popup = new HostPopupMenu(menu, windows, menus, screen, startup, () => { }, () => { }, strings); Popup = popup;
            router.BindPopup(popup);
            Set("_menuInput", router);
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
            var audio = new HostMissionAudio(startup, () => 1, resources.Music); audio.PushMute(); Set("_missionAudio", audio); Init("BindNativeSceneMusic");
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(Temp.Source, []), Temp.Work);
            var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            Set("_editor", editor);
            Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            ClientPlayerRuntime.Initialize(gameplay);
            gameplay.Player.BattleOwner = 1;
            gameplay.Player.TemplateOwner = 1;
            gameplay.Player.PlayerKnown = 1;
            var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); listener.Bind(new IPEndPoint(IPAddress.Any, 0));
            Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
            Listener = listener;
            // 지도 전체를 지도 영역으로 둔다(합성 없는 검사 장면).
            menu.Tree.TreeState.MapView = new ScreenRect(0, 0, 1024, 768);
            var state = Field<ClientLocalStateGlobals>("_localState").State;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
            Assert.True(Field<ClientSurfaceGlobals>("_surfaceGlobals").Storage.OwnerMode.Challenge);
            Surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        }

        /// <summary>루프백 소켓 소유자를 보관한다.</summary>
        private Socket Listener { get; }

        /// <summary>임시 Fort·소켓·Game을 반납한다.</summary>
        public void Dispose()
        {
            Listener.Dispose(); Game.Dispose(); Temp.Dispose();
        }
    }

    /// <summary>팝업 닫기 갈고리가 실제 메뉴를 닫는다.</summary>
    [Fact]
    public void ClosePopupsHookClosesRealPopup()
    {
        using var scene = new Scene();
        MetaEventHooks hooks = scene.Hooks();
        Assert.NotNull(hooks.ClosePopups);
        // 루트 직계 팝업 열을 직접 부착한다. 루트 부착은 팝업 표시를 단다.
        var tree = scene.Menu.Tree;
        scene.Menus.Widgets.BeginVertical();
        scene.Menus.Controls.AddText(Encoding.ASCII.GetBytes("x"), 0x02000095U, 0);
        uint current = scene.Menus.Menu.TakeCurrent();
        scene.Menus.Widgets.Attach(current, 100, 100, tree.Create.Entries[0], 0);
        Assert.NotEqual(0U, tree.Node(current)!.Flags & 0x4000U);
        ScreenPoint inside = new(tree.Collection.Bounds(current).Left + 2, tree.Collection.Bounds(current).Top + 2);
        Assert.Equal(current, tree.Events.Pick(inside, 0));
        hooks.ClosePopups();
        tree.Lifetime.Cleanup();
        Assert.NotEqual(current, tree.Events.Pick(inside, 0));
        // 이미 닫혔어도 다시 닫기는 명시 실패 없이 조용하다.
        hooks.ClosePopups();
        tree.Lifetime.Cleanup();
        Assert.NotEqual(current, tree.Events.Pick(inside, 0));
    }

    /// <summary>아직 잇지 않은 갈고리는 R6 명시 실패로 남는다.</summary>
    [Fact]
    public void UnconnectedHooksStillReportR6()
    {
        using var scene = new Scene();
        MetaEventHooks hooks = scene.Hooks();
        Assert.Contains("미연결(R6)", Assert.Throws<InvalidOperationException>(() => hooks.Open(0, default)).Message);
        Assert.Contains("미연결(R6)", Assert.Throws<InvalidOperationException>(() => hooks.OpenSail(0, default)).Message);
        Assert.Contains("미연결(R6)", Assert.Throws<InvalidOperationException>(() => hooks.Take(0, 0)).Message);
        Assert.Contains("미연결(R6)", Assert.Throws<InvalidOperationException>(() => hooks.SelectionKeys!.Next!(0)).Message);
        Assert.Contains("미연결(R6)", Assert.Throws<InvalidOperationException>(() => hooks.SelectionKeys!.Priest!()).Message);
        Assert.Contains("미연결(R6)", Assert.Throws<InvalidOperationException>(() => hooks.Follow(0)).Message);
    }
}
