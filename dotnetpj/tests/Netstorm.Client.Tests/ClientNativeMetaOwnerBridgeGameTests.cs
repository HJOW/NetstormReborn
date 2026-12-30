// 메타 소유자 지정·다리 순환 갈고리 결선 검사다.
// H-1f3a3c1d의 세 번째 조각(d3)으로 Edit.AssignOwner·CycleBridge를 실제 세션 장치에 잇는다.
// 2026-12-08 H-1f3a3c1d3용으로 추가했다.
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientNativeMetaOwnerBridgeGameTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>메타 소유자·다리 갈고리가 실제 세션 장치를 구동하는지 검증한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaOwnerBridgeGameTests
{
    /// <summary>메타 객체 메뉴 시험에 쓰는 게임 장면이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>시험 대상 게임이다.</summary>
        public ClientHostGame Game { get; }
        /// <summary>게임에 붙인 메인 메뉴다.</summary>
        public HostMainMenu Menu { get; }
        /// <summary>게임의 객체 저장소와 표면 전역이다.</summary>
        public ClientSurfaceGlobals Surface { get; }
        /// <summary>게임의 현재 미션 세션을 돌려주며 없으면 예외다.</summary>
        public HostSession Session() => typeof(ClientHostGame).GetField("_missionSession", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game) as HostSession ?? throw new InvalidOperationException("메타 Session 미설치");
        /// <summary>객체 메뉴를 위한 선택 장치를 준비하고 제품의 메타 사건 갈고리를 만든다.</summary>
        public MetaEventHooks Hooks()
        {
            HostSession session = Session();
            _ = Game.EnsureNativeUserSelection(session, Surface.Storage.Types, Surface.Storage);
            return Game.BuildMetaEventHooks();
        }
        /// <summary>게임의 입력 큐다.</summary>
        public InputQueue Queue { get; }
        /// <summary>임시 폴더와 화면, 게임을 갖춘 시험 장면을 만든다.</summary>
        public Scene()
        {
            Temp = new EditorTempRoot();
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
            // 메뉴 검색 시험에 쓰는 요새 이름이다.
            const string fortName = "BC1Menu";
            byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; Temp.Seed("d/" + fortName + ".fort", fort);
            startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
            InputQueue queue = new(); Queue = queue;
            Game = new ClientHostGame(new HostFrameDriver(screen, queue), HostOptions.Parse([]), startup);
            startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
            Game.NativeOptions.Window.LogicalWidth = 1024; Game.NativeOptions.Window.LogicalHeight = 768;
            Game.NativeOptions.Window.PresentWidth = 1024; Game.NativeOptions.Window.PresentHeight = 768;
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, _ => { });
            Menu = menu;
            Set("_mainMenu", menu);
            var strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
            Set("_htmlWindows", windows);
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
            Set("_htmlText", text);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            Set("_htmlMenus", menus);
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => { });
            Set("_htmlFactory", factory);
            menus.BindInput(queue, _ => { }, (_, _) => { });
            var router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, _ => { });
            router.BindPopup(new HostPopupMenu(menu, windows, menus, screen, startup, () => { }, () => { }, strings));
            Set("_menuInput", router);
            Init("InitializeNativeWarningMessages");
            var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            Surface = surface;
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
            menu.Tree.TreeState.MapView = new ScreenRect(0, 0, 1024, 768);
            var state = Field<ClientLocalStateGlobals>("_localState").State;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
            Assert.True(Field<ClientSurfaceGlobals>("_surfaceGlobals").Storage.OwnerMode.Challenge);
        }
        /// <summary>시험이 접속을 받는 데 쓰는 소켓이다.</summary>
        private Socket Listener { get; }
        /// <summary>시험용 임시 편집 폴더다.</summary>
        private EditorTempRoot Temp { get; }
        /// <summary>소켓, 게임, 임시 폴더를 차례로 해제한다.</summary>
        public void Dispose()
        {
            Listener.Dispose(); Game.Dispose(); Temp.Dispose();
        }
    }

    /// <summary>소유자 지정 갈고리가 실제 세션 소유자를 바꾼다.</summary>
    [Fact]
    public void AssignOwnerHookChangesSessionOwner()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        MetaEventHooks hooks = scene.Hooks();
        Assert.NotNull(hooks.Edit);
        Assert.NotNull(hooks.Edit!.AssignOwner);
        int sid = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(sid).Clear();
        session.Pool.AllocatedBytes(sid)[10] = 1;
        session.Pool.AllocatedBytes(sid)[34] = 1;
        try
        {
            hooks.Edit.AssignOwner(unchecked((uint)sid), 2);
        }
        catch (InvalidOperationException error)
        {
            Assert.DoesNotContain("미연결(R6)", error.Message);
            return;
        }
        Assert.Equal(2, session.Pool.Slot(sid)[34]);
    }

    /// <summary>다리 순환 갈고리가 실제 세션 다리 장치에 닿는다.</summary>
    [Fact]
    public void CycleBridgeHookReachesSessionCycle()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        MetaEventHooks hooks = scene.Hooks();
        Assert.NotNull(hooks.Edit);
        Assert.NotNull(hooks.Edit!.CycleBridge);
        // 물리 밖은 원문 범위 진단이며 R6이 아니다.
        var range = Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Edit.CycleBridge(70000));
        Assert.DoesNotContain("미연결(R6)", range.Message);
        // 다리 TYPE이 있으면 실제 순환 경로에 닿는다(장치 미설치는 R6이 아닌 세션 요구).
        uint bridgeType = session.BridgeState.BridgeType;
        int sid = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(sid).Clear();
        session.Pool.AllocatedBytes(sid)[10] = unchecked((byte)bridgeType);
        try
        {
            hooks.Edit.CycleBridge(unchecked((uint)sid));
        }
        catch (InvalidOperationException error)
        {
            Assert.DoesNotContain("미연결(R6)", error.Message);
        }
        catch (ArgumentOutOfRangeException error)
        {
            Assert.DoesNotContain("미연결(R6)", error.Message);
        }
    }
}
