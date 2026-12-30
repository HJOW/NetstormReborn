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

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientNativeMetaObjectMenuGameTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>메타 객체 메뉴 열기가 실제 세션 이름·메뉴 장치를 구동하는지 검증한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaObjectMenuGameTests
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
            // 제품(ClientHostGame 465행)처럼 메뉴 객체 부착 Form을 Session 준비 뒤 연결한다. 객체 부착(AttachObjectCurrent)이 Form을 만든다. 2026-12-24 DN 2.416에서 추가했다.
            ((HostHtmlMenus)typeof(ClientHostGame).GetField("_htmlMenus", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!).BindObjectForms(Surface.Storage.GumpForms());
            return Game.BuildMetaEventHooks();
        }
        /// <summary>게임의 입력 큐다.</summary>
        public InputQueue Queue { get; }
        /// <summary>게임의 로컬 상태 전역을 돌려준다.</summary>
        public ClientLocalStateGlobals Local => typeof(ClientHostGame).GetField("_localState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game) as ClientLocalStateGlobals ?? throw new InvalidOperationException("로컬 상태 미설치");
        /// <summary>같은 게임의 실제 메뉴 장치다. 2026-12-24 DN 2.416 시험에서 추가했다.</summary>
        public HostHtmlMenus Menus => typeof(ClientHostGame).GetField("_htmlMenus", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game) as HostHtmlMenus ?? throw new InvalidOperationException("메뉴 장치 없음");
        public bool MenuDirty => (bool)typeof(ClientHostGame).GetField("_menuDirty", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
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

    /// <summary>지정한 타입과 번호의 전투 객체를 풀에 만들고 SID를 돌려준다.</summary>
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
        // cpppj hooks.reference처럼 객체 부착으로 controlled 스택을 반납하고 팝업으로 기록한다(2.416).
        HostHtmlMenus menus = scene.Menus;
        Assert.Equal(0u, menus.State.Index);
        Assert.NotEqual(0u, menus.Popup);
    }

    /// <summary>메타 빈 바다 항해 메뉴는 cpppj OpenMetaSailMenu처럼 controlled 스택을 반납하고 팝업으로 남아, 이어서 다른 메뉴(ESC의 게임 메뉴)를 열 수 있다.</summary>
    /// <remarks>2026-12-24 DN 2.416: 그전에는 Widgets.Attach만 해 스택이 남아, 메뉴가 열린 채 ESC를 누르면 게임 메뉴 열기가 "객체 메뉴 controlled 스택이 비어 있지 않다"로 종료했다(DN·elecpj 메타 교차 실행에서 발견).</remarks>
    [Fact]
    public void SailMenuReleasesControlledStackAndRecordsPopup()
    {
        using var scene = new Scene();
        _ = scene.Hooks();
        HostHtmlMenus menus = scene.Menus;
        scene.Game.OpenNativeMetaSail(0x12345678u, new InputEvent(InputCode.RightButton, 400, 300));
        Assert.True(scene.MenuDirty);
        Assert.Equal(0u, menus.State.Index);
        uint popup = menus.Popup;
        Assert.NotEqual(0u, popup);
        // ESC의 게임 메뉴가 쓰는 OpenAttached 관문을 같은 상태에서 통과한다(기존 팝업은 닫힌다).
        menus.OpenAttached(() => 0u, () => { });
        Assert.Equal(0u, menus.State.Index);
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
        // 전투 섬이 아니면 같은 참가자 메뉴에 현재 좌표를 전달한다. 2.416부터 NSInfo 참가자 메뉴 장치(OpenNativeMetaParticipantMenu)로 이어지며,
        // 이 장면의 참가자 기록은 비어 있어 그 안의 Gump 작성 단계에서 명시 실패한다(미연결 예외가 아님).
        var error = Assert.Throws<InvalidOperationException>(() => hooks.Open(unchecked((uint)sid), new(InputCode.RightButton, 11, 12)));
        Assert.DoesNotContain("미연결", error.Message);
        Assert.Contains("OpenNativeMetaParticipantMenu", error.StackTrace);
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
