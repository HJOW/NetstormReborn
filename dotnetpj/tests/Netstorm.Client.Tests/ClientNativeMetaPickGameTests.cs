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
using Netstorm.Net;

// 실제 Game에서 메타 화면 객체 선택을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 State19 진입 뒤 메타 Pick의 후보 순서와 픽셀 판정을 확인한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaPickGameTests
{
    /// <summary>지도 밖은 검색하지 않고 0을 돌려준다.</summary>
    [Fact]
    public void PickOutsideMapViewReturnsZero()
    {
        using var scene = new Scene();
        Assert.Equal(0, scene.Game.PickNativeMetaWorldObject(-1000, -1000));
    }

    /// <summary>같은 화면의 전투 섬은 후보 순서와 픽셀 판정으로 골라진다.</summary>
    [Fact]
    public void PickFindsBattleIslandOnScreen()
    {
        using var scene = new Scene();
        int sid = scene.PlaceBattleIsland();
        var gameplay = scene.Gameplay();
        gameplay.Camera.Snapshot.Pixels[0] = 0; gameplay.Camera.Snapshot.Pixels[1] = 0;
        ScreenPoint center = RawCameraView.Project(gameplay.Camera.Snapshot, 32f, 35f);
        (int x, int y) = scene.LocatePickedIsland(sid, center.X, center.Y);
        Assert.Equal(sid, scene.Game.PickNativeMetaWorldObject(x, y));
    }

    /// <summary>메타 사건 묶음은 메뉴 없이 항해를 예약한다.</summary>
    [Fact]
    public void MetaEventModeSixQueuesSailCommand()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        var gameplay = session.Gameplay;
        _ = scene.Game.EnsureNativeUserSelection(session, scene.Surface.Storage.Types, scene.Surface.Storage);
        gameplay.Selection.Mode.Value = 6;
        MetaEventHooks probe = scene.Game.BuildMetaEventHooks();
        int mouseX = probe.View.Left + 10, mouseY = probe.View.Top + 10;
        Assert.True(ClientMetaPointerInput.IsInsideMetaView(probe.View, mouseX, mouseY));
        gameplay.Selection.MouseX.Value = mouseX; gameplay.Selection.MouseY.Value = mouseY;
        MetaEventHooks hooks = scene.Game.BuildMetaEventHooks();
        gameplay.Selection.Mode.Value = 0;
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(0x00010000u, mouseX, mouseY), hooks));
        InputEvent queued = scene.Queue.Pop(false);
        (float worldX, float worldY) = RawCameraView.ScreenToWorld(gameplay.Camera.Snapshot, mouseX, mouseY);
        Assert.Equal(0x0200006cu, queued.Code);
        Assert.Equal(0, queued.X);
        Assert.Equal(unchecked((int)ClientMetaPointerInput.PackMetaSail(worldX, worldY)), queued.Y);
    }

    /// <summary>메타 사건 묶음은 빈 곳을 일반 선택한다.</summary>
    [Fact]
    public void MetaEventPrimarySelectsEmptyArea()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        var gameplay = session.Gameplay;
        _ = scene.Game.EnsureNativeUserSelection(session, scene.Surface.Storage.Types, scene.Surface.Storage);
        gameplay.Selection.MouseX.Value = 5000; gameplay.Selection.MouseY.Value = 5000;
        MetaEventHooks hooks = scene.Game.BuildMetaEventHooks();
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(0x00010000u, -1000, -1000), hooks));
        Assert.Equal(0u, gameplay.Selection.Selected.Value);
    }

    /// <summary>메타 사건 묶음은 미인식 빈 바다를 선택 해제로 끝낸다.</summary>
    [Fact]
    public void MetaEventRightUnknownClearsSelection()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        var gameplay = session.Gameplay;
        gameplay.Player.PlayerKnown = 0;
        _ = scene.Game.EnsureNativeUserSelection(session, scene.Surface.Storage.Types, scene.Surface.Storage);
        MetaEventHooks hooks = scene.Game.BuildMetaEventHooks();
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(0x00020000u, -1000, -1000), hooks));
        Assert.Equal(0u, gameplay.Selection.Selected.Value);
    }

    /// <summary>메타 사건 묶음은 평시 빈 바다를 항해 예약한다.</summary>
    [Fact]
    public void MetaEventSailIdleQueuesWhenBattleFree()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        var gameplay = session.Gameplay;
        gameplay.Player.PlayerKnown = 1;
        _ = scene.Game.EnsureNativeUserSelection(session, scene.Surface.Storage.Types, scene.Surface.Storage);
        MetaEventHooks probe = scene.Game.BuildMetaEventHooks();
        int mouseX = probe.View.Left + 10, mouseY = probe.View.Top + 10;
        Assert.True(ClientMetaPointerInput.IsInsideMetaView(probe.View, mouseX, mouseY));
        gameplay.Selection.MouseX.Value = mouseX; gameplay.Selection.MouseY.Value = mouseY;
        MetaEventHooks hooks = scene.Game.BuildMetaEventHooks();
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(0x00010000u, 3000, 3000), hooks));
        InputEvent queued = scene.Queue.Pop(false);
        (float worldX, float worldY) = RawCameraView.ScreenToWorld(gameplay.Camera.Snapshot, 3000, 3000);
        Assert.Equal(0x0200006cu, queued.Code);
        Assert.Equal(0, queued.X);
        Assert.Equal(unchecked((int)ClientMetaPointerInput.PackMetaSail(worldX, worldY)), queued.Y);
        Assert.Equal(0u, gameplay.Selection.Selected.Value);
    }

    /// <summary>메타 사건 묶음은 전투 섬 좌석을 실제 입력 큐에 예약한다.</summary>
    [Fact]
    public void MetaEventChallengeBattleQueuesSeat()
    {
        using var scene = new Scene();
        HostSession session = scene.Session();
        var gameplay = session.Gameplay;
        _ = scene.Game.EnsureNativeUserSelection(session, scene.Surface.Storage.Types, scene.Surface.Storage);
        int sid = scene.PlaceBattleIsland();
        gameplay.Camera.Snapshot.Pixels[0] = 0; gameplay.Camera.Snapshot.Pixels[1] = 0;
        ScreenPoint center = RawCameraView.Project(gameplay.Camera.Snapshot, 32f, 35f);
        (int x, int y) = scene.LocatePickedIsland(sid, center.X, center.Y);
        MetaEventHooks hooks = scene.Game.BuildMetaEventHooks();
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(0x00010000u, x, y), hooks));
        InputEvent queued = scene.Queue.Pop(false);
        Assert.Equal(0x0200006bu, queued.Code);
    }

    /// <summary>메타 사건 묶음은 세션 없이 만들지 않는다.</summary>
    [Fact]
    public void BuildMetaEventHooksWithoutSessionThrows()
    {
        var screen = new Netstorm.Client.Display.Screen(4, 2);
        using var game = new ClientHostGame(new HostFrameDriver(screen, new InputQueue()), HostOptions.Parse([]));
        Assert.Throws<InvalidOperationException>(() => game.BuildMetaEventHooks());
    }

    /// <summary>실제 Game 조립과 State19 자연 진입을 공유하는 장면이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>같은 장기 소유자를 조회한다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 장기 표면을 조회한다.</summary>
        public ClientSurfaceGlobals Surface { get; }

        /// <summary>같은 장기 구역 기록 소유자를 조회한다.</summary>
        public ClientLocalStateGlobals Local { get; }

        /// <summary>임시 Fort·소켓·Game을 만든다.</summary>
        public Scene()
        {
            Temp = new EditorTempRoot();
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); Startup = startup;
            Screen = new Screen(1024, 768);
            Assert.True(Screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(Screen);
            // 메뉴 검색 시험에 쓰는 요새 이름이다.
            const string fortName = "BC1Menu";
            byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; Temp.Seed("d/" + fortName + ".fort", fort);
            startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
            Input = new InputQueue(); Game = new ClientHostGame(new HostFrameDriver(Screen, Input), HostOptions.Parse([]), startup);
            // 창 없는 검사에서도 현재 설정과 실제 논리·표시 크기를 일치시켜 OS 창 이동 분기를 선택하지 않는다.
            startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
            Game.NativeOptions.Window.LogicalWidth = 1024; Game.NativeOptions.Window.LogicalHeight = 768;
            Game.NativeOptions.Window.PresentWidth = 1024; Game.NativeOptions.Window.PresentHeight = 768;
            // 제품의 실제 초기화 위치를 호출한다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, Screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Set("_mainMenu", menu);
            var strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, Input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, Input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, Screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, Screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, Screen, Input, strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); menus.BindInput(Input, _ => { }, (_, _) => { });
            // 일반 피해의 Tell과 경고도 같은 실제 메뉴/HTML 장치에 연결한다.
            Set("_menuInput", new HostMenuInput(menu, windows, factory, Input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
            Init("InitializeNativeWarningMessages");
            Surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var colors = Game.ColorSortInput; colors.CaptureWithPrimary(Screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, Surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
            Set("_textEntry", new HostTextEntry(menu, windows, text, Screen, () => 1, (_, _) => { }));
            Init("InitializeNativeChatEditing"); Init("InitializeNativeChatGeometry");
            Game.BindNativeMapView(() => menu.CurrentMapView); Init("PrepareNativeRenderer"); Init("InitializeNativeGumpForms"); Init("InitializeNativeTextPictures");
        // 실제 제품과 같이 메뉴 객체 참조를 같은 실제 Form 풀에 연결한다.
        menus.BindObjectForms(Surface.Storage.GumpForms());
        Init("InitializeNativeProductionContext"); Init("InitializeNativeChatWindows"); Init("InitializeNativeMinimap"); Init("InitializeNativeHudDock"); Init("InitializeNativeUberRoot"); Init("InstallClientPacketDispatch");
            Init("InitializeNativeObjectHints"); Init("InitializeNativeFloatingSp");
            var resources = Field<ClientStateResources>("_stateResources");
            var audio = new HostMissionAudio(startup, () => 1, resources.Music); audio.PushMute(); Set("_missionAudio", audio); Init("BindNativeSceneMusic");
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(Temp.Source, []), Temp.Work);
            var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            Set("_editor", editor); Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            var state = Field<ClientLocalStateGlobals>("_localState").State; ClientPlayerRuntime.Initialize(gameplay);
            Local = Field<ClientLocalStateGlobals>("_localState");
            var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); listener.Bind(new IPEndPoint(IPAddress.Any, 0));
            Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
            Listener = listener;
            // 지도 전체를 현재 지도 영역으로 둔다(합성 없는 검사 장면).
            menu.Tree.TreeState.MapView = new ScreenRect(0, 0, 1024, 768);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
            Assert.True(Surface.Storage.OwnerMode.Challenge);
            Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        }

        /// <summary>같은 Game의 필드를 조회한다.</summary>
        private T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;

        /// <summary>같은 실제 메타 Session을 조회한다.</summary>
        public HostSession Session() => Field<HostSession>("_missionSession");

        /// <summary>같은 실제 게임 상태를 조회한다.</summary>
        public ClientGameplayGlobals Gameplay() => Field<ClientGameplayGlobals>("_gameplay");

        /// <summary>전투 섬을 패킷 이미지 없이 실제 SHP·기록만으로 그린다.</summary>
        public int PlaceBattleIsland()
        {
            var challenge = Field<ClientChallengeGlobals>("_challenge");
            int sid = Surface.Storage.CreateAsset(challenge.BattleType, 2); Assert.NotEqual(0, sid);
            Surface.Storage.PopAsset(sid, 32f, 35f, 0);
            Surface.Storage.SetAssetOwner(sid, 1);
            Memory<byte> battle = challenge.Battle(0);
            BinaryPrimitives.WriteInt32LittleEndian(battle.Span.Slice(0x18, 4), 0);
            BinaryPrimitives.WriteInt32LittleEndian(battle.Span.Slice(0x1c, 4), 100);
            battle.Span[0xf9] = 0;
            return sid;
        }

        /// <summary>섬 그림의 앵커 배치와 무관하게 같은 섬 영역 안 좌표를 찾는다.</summary>
        public (int X, int Y) LocatePickedIsland(int sid, int cx, int cy)
        {
            // 중심 주변을 8픽셀 간격으로 훑어 해당 객체가 잡히는 점을 찾는다.
            for (int dy = -160; dy <= 80; dy += 8)
                // 한 행의 x 좌표를 훑어 객체가 잡히는지 확인한다.
                for (int dx = -160; dx <= 80; dx += 8)
                    if (Game.PickNativeMetaWorldObject(cx + dx, cy + dy) == sid)
                        return (cx + dx, cy + dy);
            Assert.Fail("전투 섬 픽셀을 찾지 못했다"); return (0, 0);
        }

        /// <summary>같은 Game에 실제 장치를 설치한다.</summary>
        private void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);

        /// <summary>같은 실제 입력 큐를 조회한다.</summary>
        public InputQueue Queue => Input;

        /// <summary>임시 Fort 소유자를 보관한다.</summary>
        private EditorTempRoot Temp { get; }

        /// <summary>시작 자산 소유자를 보관한다.</summary>
        private HostStartupScene Startup { get; }

        /// <summary>실제 화면 소유자를 보관한다.</summary>
        private Screen Screen { get; }

        /// <summary>실제 입력 큐를 보관한다.</summary>
        private InputQueue Input { get; }

        /// <summary>루프백 소켓 소유자를 보관한다.</summary>
        private Socket Listener { get; }

        /// <summary>임시 Fort·소켓·Game을 반납한다.</summary>
        public void Dispose()
        {
            Listener.Dispose(); Game.Dispose(); Temp.Dispose();
        }
    }
}
