// 메타 객체 메뉴 열기 갈고리 결선 검사다.
// H-1f3a3c1e의 첫 조각(e1)으로 Open을 실제 객체 메뉴 본체에 잇고 DN-CP1456-1b 이름을 연결한다.
// 2026-12-08 H-1f3a3c1e1용으로 추가했다.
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

namespace Netstorm.Client.Tests;

/// <summary>메타 객체 메뉴 열기가 실제 세션 이름·메뉴 장치를 구동하는지 검증한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaObjectMenuGameTests
{
    private sealed class Scene : IDisposable
    {
        public ClientHostGame Game { get; }
        public HostMainMenu Menu { get; }
        public ClientSurfaceGlobals Surface { get; }
        public HostSession Session() => typeof(ClientHostGame).GetField("_missionSession", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game) as HostSession ?? throw new InvalidOperationException("메타 Session 미설치");
        public MetaEventHooks Hooks()
        {
            HostSession session = Session();
            _ = Game.EnsureNativeUserSelection(session, Surface.Storage.Types, Surface.Storage);
            return Game.BuildMetaEventHooks();
        }
        public InputQueue Queue { get; }
        public ClientLocalStateGlobals Local => typeof(ClientHostGame).GetField("_localState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game) as ClientLocalStateGlobals ?? throw new InvalidOperationException("로컬 상태 미설치");
        public bool MenuDirty => (bool)typeof(ClientHostGame).GetField("_menuDirty", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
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
            startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
            Game.NativeOptions.Window.LogicalWidth = 1024; Game.NativeOptions.Window.LogicalHeight = 768;
            Game.NativeOptions.Window.PresentWidth = 1024; Game.NativeOptions.Window.PresentHeight = 768;
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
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
        private Socket Listener { get; }
        private EditorTempRoot Temp { get; }
        public void Dispose()
        {
            Listener.Dispose(); Game.Dispose(); Temp.Dispose();
        }
    }

    private static int BattleSid(HostSession session, uint battleType, ushort index)
    {
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(0, 4), 0x0050c9f0u);
        raw[10] = unchecked((byte)battleType);
        BinaryPrimitives.WriteUInt16LittleEndian(raw.Slice(0x0c, 2), index);
        return sid;
    }

    /// <summary>전투 섬 우클릭이 실제 메뉴를 열고 메뉴 더티를 세운다.</summary>
    [Fact]
    public void OpenHookOpensBattleMenu()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        // 도움말 NULL이면 원문 진단 뒤 실패하므로 실제 문구를 둔다.
        Assert.True(scene.Local.HelpWord.Interpret("Help"));
        MetaEventHooks hooks = scene.Hooks();
        Assert.NotNull(hooks.Open);
        int sid = BattleSid(session, 109u, 1);
        var evt = new InputEvent(InputCode.RightButton, 11, 12);
        hooks.Open(unchecked((uint)sid), evt);
        Assert.True(scene.MenuDirty);
    }

    /// <summary>전투가 아닌 TYPE은 참가자 메뉴 경로로 가며 R6이 아니다.</summary>
    [Fact]
    public void OpenHookRoutesNonBattleToParticipant()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        Assert.True(scene.Local.HelpWord.Interpret("Help"));
        MetaEventHooks hooks = scene.Hooks();
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(0, 4), 0x0050c9f0u);
        raw[10] = 108;
        BinaryPrimitives.WriteUInt16LittleEndian(raw.Slice(0x0c, 2), 2);
        // 전투 섬이 아니면 같은 참가자 메뉴에 현재 좌표를 전달한다(제품 참가자 메뉴는 R5에서 잇는다).
        var error = Assert.Throws<InvalidOperationException>(() => hooks.Open(unchecked((uint)sid), new(InputCode.RightButton, 11, 12)));
        Assert.DoesNotContain("미연결(R6)", error.Message);
        Assert.Contains("참가자", error.Message);
    }

    /// <summary>물리 밖·미등록 VT는 원문 범위 진단으로 거부되며 R6이 아니다.</summary>
    [Fact]
    public void OpenHookRejectsRangeAndVtable()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        MetaEventHooks hooks = scene.Hooks();
        var range = Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Open(70000, new(InputCode.RightButton, 0, 0)));
        Assert.DoesNotContain("미연결(R6)", range.Message);
        int sid = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> raw = session.Pool.AllocatedBytes(sid);
        raw.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(0, 4), 0x12345678u);
        var vtable = Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Open(unchecked((uint)sid), new(InputCode.RightButton, 0, 0)));
        Assert.DoesNotContain("미연결(R6)", vtable.Message);
    }
}
