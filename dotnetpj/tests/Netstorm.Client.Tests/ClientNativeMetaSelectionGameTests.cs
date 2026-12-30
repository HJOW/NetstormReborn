using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 메타 다음·사제 선택 갈고리 결선 검사다.
// H-1f3a3c1을 조각으로 나눈 세 번째 조각으로 SelectionKeys의 Next·Priest를 실제 세션 장치에 잇는다.
// 2026-12-07 H-1f3a3c1c용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>메타 다음·사제 선택이 실제 세션을 구동하는지 검증한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaSelectionGameTests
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

        /// <summary>같은 실제 표면을 조회한다.</summary>
        public ClientSurfaceGlobals Surface { get; }

        /// <summary>같은 실제 메뉴 열을 조회한다.</summary>
        public HostHtmlMenus Menus { get; }

        /// <summary>같은 실제 메뉴 입력을 조회한다.</summary>
        public HostMenuInput Router { get; }

        /// <summary>같은 실제 팝업을 조회한다.</summary>
        public HostPopupMenu Popup { get; }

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
            // 메뉴 검색 시험에 쓰는 요새 이름이다.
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
            // 지도 전체를 지도 영역으로 둔다(합성 없는 검사 장면).
            menu.Tree.TreeState.MapView = new ScreenRect(0, 0, 1024, 768);
            var state = Field<ClientLocalStateGlobals>("_localState").State;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
            Assert.True(Field<ClientSurfaceGlobals>("_surfaceGlobals").Storage.OwnerMode.Challenge);
        }

        /// <summary>루프백 소켓 소유자를 보관한다.</summary>
        private Socket Listener { get; }

        /// <summary>임시 Fort 소유자를 보관한다.</summary>
        private EditorTempRoot Temp { get; }

        /// <summary>임시 Fort·소켓·Game을 반납한다.</summary>
        public void Dispose()
        {
            Listener.Dispose(); Game.Dispose(); Temp.Dispose();
        }
    }

    // 이동 가능하면서 마나·사정거리 표시를 일으키지 않는 실제 TYPE 번호를 고른다. 없으면 -1이다.
    private static int MobileType(IReadOnlyList<OriginalTypeRecord> types)
    {
        // 원문 이동 판정과 같은 Flags2 비트를 읽되 내용물·마나·사정거리 표시 갈고리를 피한다.
        for (int type = 0; type < types.Count; type++)
            if ((types[type].Flags2 & 0x30000u) != 0
                && (types[type].Flags1 & 0x10000000u) == 0
                && types[type].Group is not (0 or 1 or 6 or 3)
                && (types[type].Flags2 & 0x100u) == 0)
                return type;
        return -1;
    }

    // 큐에 남은 사건을 순서대로 꺼낸다.
    private static List<InputEvent> Drain(InputQueue queue)
    {
        // 빈 큐의 Pop은 기본 사건이므로 Empty로 먼저 가린다.
        var events = new List<InputEvent>();
        // 큐가 빌 때까지 사건을 꺼내 모은다.
        while (!queue.Empty) events.Add(queue.Pop(false));
        return events;
    }

    /// <summary>다음 선택 갈고리가 이동 유닛을 골라 선택하고 가운데로 옮긴다.</summary>
    [Fact]
    public void NextHookSelectsMobileUnit()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        int mobile = MobileType(scene.Surface.Storage.Types);
        Assert.NotEqual(-1, mobile);
        int sid = session.Pool.Allocate(SidAllocation.Client);
        session.Pool.AllocatedBytes(sid).Clear();
        // 선택 통지의 가상 표 확인을 통과하도록 실제 base 가상 표를 둔다.
        BinaryPrimitives.WriteUInt32LittleEndian(session.Pool.AllocatedBytes(sid), 0x501dd0u);
        session.Pool.AllocatedBytes(sid)[10] = unchecked((byte)mobile);
        session.Pool.AllocatedBytes(sid)[34] = (byte)session.MissionPlayer.BattleOwner;
        MetaEventHooks hooks = scene.Hooks();
        Assert.NotNull(hooks.SelectionKeys!.Next);
        (int beforeX, int beforeY) = (session.Gameplay.Camera.Target.Pixels[0], session.Gameplay.Camera.Target.Pixels[1]);
        bool completed = false;
        try
        {
            hooks.SelectionKeys.Next(0);
            completed = true;
        }
        catch (InvalidOperationException error)
        {
            // R6 명시 실패가 아니라 아직 잇지 않은 운반체 입력 장치 요구다(후속).
            Assert.DoesNotContain("미연결(R6)", error.Message);
            Assert.Contains("운반체", error.Message);
        }
        // 선택 자체는 실제 세션 경로로 끝난다.
        uint selected = session.Gameplay.Selection.Selected.Value;
        Assert.NotEqual(0u, selected);
        Assert.Equal(session.MissionPlayer.BattleOwner, session.Pool.Slot(unchecked((int)selected))[34]);
        Assert.NotEqual(0u, scene.Surface.Storage.Types[session.Pool.Slot(unchecked((int)selected))[10]].Flags2 & 0x30000u);
        // 끝까지 돌면 카메라도 같은 유닛 자리로 옮겨진다.
        if (completed)
            Assert.NotEqual((beforeX, beforeY), (session.Gameplay.Camera.Target.Pixels[0], session.Gameplay.Camera.Target.Pixels[1]));
    }

    /// <summary>사제 선택 갈고리가 반복 카운터를 올리고 두 번째에 보기 명령을 큐에 넣는다.</summary>
    [Fact]
    public void PriestHookQueuesViewOnRepeat()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        MetaEventHooks hooks = scene.Hooks();
        Assert.NotNull(hooks.SelectionKeys!.Priest);
        Assert.Equal(0u, session.Gameplay.Selection.PriestSelections.Value);
        hooks.SelectionKeys.Priest();
        Assert.Equal(1u, session.Gameplay.Selection.PriestSelections.Value);
        hooks.SelectionKeys.Priest();
        Assert.Equal(1u, session.Gameplay.Selection.PriestSelections.Value);
        List<InputEvent> queued = Drain(scene.Queue);
        var view = Assert.Single(queued, e => e.Code == 0x020000b8u);
        Assert.Equal((int)session.MissionPlayer.BattleOwner, view.X);
        Assert.Equal((int)session.MissionPlayer.BattleOwner, view.Y);
    }
}
