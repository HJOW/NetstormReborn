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

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientMenuLocalSearchGameTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 메뉴 입력에서 로컬 검색 진입과 버전 거부 State12를 실제 분배로 검증한다.
[Collection("ErrorLogSerial")]
public sealed class ClientMenuLocalSearchGameTests
{
    /// <summary>실제 메뉴 클릭이 원본 로컬 서버 선택 예약을 다음 State에 쓰고 실제 Poll이 19·34·35로 잇는다.</summary>
    /// <remarks>2026-12-07 1.813 H-1f3a3b5(b5) 검증용으로 추가했다. 탐침 직접 호출 없이 실제 Gump 클릭·입력 Tick·프레임 Poll만으로 진입·전환한다.</remarks>
    [Fact]
    public void MenuMultiplayerClickEntersLocalSearchThroughRealDispatch()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 메뉴 검색 시험에 쓰는 요새 이름이다.
        const string fortName = "BC1Menu";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);
        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        try
        {
            game.NativeOptions.Window.LogicalWidth = 1024;
            game.NativeOptions.Window.LogicalHeight = 768;
            game.NativeOptions.Window.PresentWidth = 1024;
            game.NativeOptions.Window.PresentHeight = 768;
            // 게임의 비공개 필드를 리플렉션으로 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
            Init("PrepareNativeAssetTables");
            HostMenuInput? holder = null;
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 },
                action => holder!.Post(action));
            Set("_mainMenu", menu);
            var strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(input, _ => { }, (_, _) => { });
            var menuInput = new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => game.DispatchNativeMainMenuCommand(action));
            holder = menuInput;
            Set("_menuInput", menuInput);
            Init("InitializeNativeWarningMessages");
            var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var colors = game.ColorSortInput;
            colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new());
            colors.Rebuild(0);
            Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
            Init("InitializeNativeChatEditing");
            Init("InitializeNativeChatGeometry");
            game.BindNativeMapView(() => menu.CurrentMapView);
            Init("PrepareNativeRenderer");
            Init("InitializeNativeGumpForms");
            menus.BindObjectForms(surface.Storage.GumpForms());
            Init("InitializeNativeTextPictures");
            Init("InitializeNativeProductionContext");
            Init("InitializeNativeChatWindows");
            Init("InitializeNativeMinimap");
            Init("InitializeNativeHudDock");
            Init("InitializeNativeBackgroundGifs");
            Init("InitializeNativeUberRoot");
            Init("InstallClientPacketDispatch");
            Init("InitializeNativeObjectHints");
            Init("InitializeNativeFloatingSp");
            var resources = Field<ClientStateResources>("_stateResources");
            var audio = new HostMissionAudio(startup, () => 1, resources.Music);
            audio.PushMute();
            Set("_missionAudio", audio);
            Init("BindNativeSceneMusic");
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
            var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            Set("_editor", editor);
            Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            var local = Field<ClientLocalStateGlobals>("_localState");
            var state = local.State;
            ClientPlayerRuntime.Initialize(gameplay);
            using var discovery = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            discovery.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            discovery.Bind(new IPEndPoint(IPAddress.Any, 0));
            Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)discovery.LocalEndPoint!).Port;
            // Multiplayer Options의 Connect가 부르는 원본 로컬 서버 선택 예약만 다음 State에 쓴다(2026-12-20 2.334에서 메뉴 버튼과 분리).
            game.RequestNativeLocalServerSelection();
            Assert.Equal(19u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x40..]));
            Assert.Equal(uint.MaxValue, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x44..]));
            // 같은 프레임 Poll이 실제 분배로 19·34·35를 잇는다.
            Init("PrepareNativeFrameInput");
            Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
            Assert.True(surface.Storage.OwnerMode.Challenge);
            Assert.True(local.LocalServerSearchEnd.Value > 0);
            Assert.False(game.EnsureNativeMetaTransport().Released);
            // 실행 중 월드(메타 세션)가 있으면 옵션 창 밖의 검색 예약을 거부한다.
            Assert.Throws<InvalidOperationException>(() => game.RequestNativeLocalServerSelection());
            // CPP1548(CP-UDPREUSE-4) 대조: 34가 띄운 `Searching for local TCP/IP server.` 진행창은 팔레트 교체(chalPal) 뒤에도 남고,
            // 35의 재송신·만료 대기 프레임 동안 닫히지 않는다. DN은 팔레트 교체 때 컨트롤을 다시 합성하지 않아 CPP의 즉시 반납 경로가 없다.
            // (2026-12-24 2.406, DN-CP1548-1)
            var loading = Field<HostMissionLoading>("_nativeMissionLoading");
            Assert.True(loading.IsOpen);
            // 프레임을 여러 번 진행해도 적재 안내가 유지되는지 확인한다.
            for (int frame = 0; frame < 5; frame++)
            {
                Init("PrepareNativeFrameInput");
                Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
                Assert.True(loading.IsOpen);
            }
        }
        finally
        {
            game.Dispose();
        }
    }

    /// <summary>다음 예약이 남아 있으면 메뉴 검색이 덮어쓰지 않고 명시 실패한다.</summary>
    /// <remarks>2026-12-07 1.813 H-1f3a3b5(b5) 검증용으로 추가했다. 실제 Post·Tick 경로로 두 번 예약하면 두 번째가 거부되고 첫 예약이 보존된다.</remarks>
    [Fact]
    public void MenuMultiplayerReservationRefusesToClobberPendingNext()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 메뉴 검색 시험에 쓰는 요새 이름이다.
        const string fortName = "BC1Menu";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);
        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        try
        {
            game.NativeOptions.Window.LogicalWidth = 1024;
            game.NativeOptions.Window.LogicalHeight = 768;
            game.NativeOptions.Window.PresentWidth = 1024;
            game.NativeOptions.Window.PresentHeight = 768;
            // 게임의 비공개 필드를 리플렉션으로 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
            Init("PrepareNativeAssetTables");
            HostMenuInput? holder = null;
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 },
                action => holder!.Post(action));
            Set("_mainMenu", menu);
            var strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(input, _ => { }, (_, _) => { });
            var menuInput = new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => game.DispatchNativeMainMenuCommand(action));
            holder = menuInput;
            Set("_menuInput", menuInput);
            Init("InitializeNativeWarningMessages");
            var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var colors = game.ColorSortInput;
            colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new());
            colors.Rebuild(0);
            Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
            Init("InitializeNativeChatEditing");
            Init("InitializeNativeChatGeometry");
            game.BindNativeMapView(() => menu.CurrentMapView);
            Init("PrepareNativeRenderer");
            Init("InitializeNativeGumpForms");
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
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
            var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            Set("_editor", editor);
            Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            var local = Field<ClientLocalStateGlobals>("_localState");
            var state = local.State;
            ClientPlayerRuntime.Initialize(gameplay);
            // 실제 Post·Tick으로 한 번 예약한 뒤 다시 예약하면 거부되고 첫 예약이 보존된다.
            menuInput.Post(new MainMenuAction("Multiplayer", ""));
            menuInput.Tick();
            // 메뉴 버튼은 마지막 온라인 Fort를 읽는 State6을 예약한다.
            Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            menuInput.Post(new MainMenuAction("Multiplayer", ""));
            Assert.Throws<InvalidOperationException>(() => menuInput.Tick());
            Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            // 모르는 상위 명령은 기존처럼 명시 실패한다.
            menuInput.Post(new MainMenuAction("UnknownCommand", ""));
            var unknown = Assert.Throws<InvalidOperationException>(() => menuInput.Tick());
            Assert.Contains("메뉴 상위 명령 미연결", unknown.Message);
        }
        finally
        {
            game.Dispose();
        }
    }

    /// <summary>버전 거부 1d 패킷이 실제 수송·분배를 거쳐 State12로 공통 확정한다.</summary>
    /// <remarks>2026-12-07 1.813 H-1f3a3b5(b5) 검증용으로 추가했다. 실제 루프백 TCP와 Pump만으로 수신하며 패킷 바이트는 검사 입력이다.</remarks>
    [Fact]
    public void RealChallengeLoginRejectionConfirmsState12ViaDispatch() => SdlGameTestThread.Run(async () =>
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);
        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        try
        {
            game.NativeOptions.Window.LogicalWidth = 1024;
            game.NativeOptions.Window.LogicalHeight = 768;
            game.NativeOptions.Window.PresentWidth = 1024;
            game.NativeOptions.Window.PresentHeight = 768;
            // 게임의 비공개 필드를 리플렉션으로 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Set("_mainMenu", menu);
            var strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(input, _ => { }, (_, _) => { });
            Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => game.DispatchNativeMainMenuCommand(action)));
            Init("InitializeNativeWarningMessages");
            var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var colors = game.ColorSortInput;
            colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new());
            colors.Rebuild(0);
            Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
            Init("InitializeNativeChatEditing");
            Init("InitializeNativeChatGeometry");
            game.BindNativeMapView(() => menu.CurrentMapView);
            Init("PrepareNativeRenderer");
            Init("InitializeNativeGumpForms");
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
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            var local = Field<ClientLocalStateGlobals>("_localState");
            ClientPlayerRuntime.Initialize(gameplay);
            var metaTransport = game.EnsureNativeMetaTransport();
            _ = game.BindOwnedNativeMetaConnectionHooks();
            using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            listener.Listen(1);
            // 실제 루프백 TCP 11번으로 버전 거부 1d를 보내 실제 Pump·분배·Run으로 State12를 확정한다.
            Assert.True(metaTransport.Tcp.Connect("127.0.0.1", (uint)((IPEndPoint)listener.LocalEndPoint!).Port, 11));
            using var peer = await listener.AcceptAsync(TestContext.Current.CancellationToken);
            byte[] reply = new byte[13];
            reply[0] = 1; reply[1] = 0x1d; reply[2] = 13;
            BinaryPrimitives.WriteUInt16LittleEndian(reply.AsSpan(4), 9);
            BinaryPrimitives.WriteUInt16LittleEndian(reply.AsSpan(6), 0);
            BinaryPrimitives.WriteUInt32LittleEndian(reply.AsSpan(8), 0x1234);
            reply[12] = 1;
            Assert.Equal(reply.Length, peer.Send(reply));
            var frame = typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.True(SpinWait.SpinUntil(() =>
            {
                frame.Invoke(game, null);
                return BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span) == 12;
            }, TimeSpan.FromSeconds(5)));
            Assert.Equal(12u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
            Assert.Equal(0x1234u, gameplay.Subscribers!.MySubscriber.Value);
        }
        finally
        {
            game.Dispose();
        }
    });

    /// <summary>별도 호스트 팝업이 원본 순서로 열리고 닫힌다.</summary>
    /// <remarks>2026-12-07 1.857 H-1f3a4b 검증용으로 추가했다. 실제 메뉴 트리·HTML 장치에서 Help·Options 팝업을 열고 닫는다.</remarks>
    [Fact]
    public void HostPopupMenuOpensHelpAndOptionsInOrder()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        try
        {
            // 게임의 비공개 필드를 리플렉션으로 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 },
                action => throw new InvalidOperationException(action.ToString()));
            var strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
            menus.BindInput(input, _ => { }, (_, _) => { });
            var appliedAudio = new List<string>();
            var popup = new HostPopupMenu(menu, windows, menus, screen, startup, () => { }, () => appliedAudio.Add("apply"), strings) { LanguageChanged = () => appliedAudio.Add("language") };
            // 언어가 실제로 바뀔 때만 알리고, 같은 언어를 다시 고르면 아무것도 하지 않는다. 2026-12-25 DN 2.471
            string language = startup.Configuration.Configuration.Get("currentLanguage") ?? "";
            startup.Configuration.Set("currentLanguage", RootLanguageNumbers.Name(0));
            Assert.True(popup.TrySetLanguage(0)); Assert.Empty(appliedAudio);
            Assert.True(popup.TrySetLanguage(7)); Assert.Equal(["language"], appliedAudio);
            Assert.Equal(RootLanguageNumbers.Name(7), startup.Configuration.Configuration.Get("currentLanguage"));
            startup.Configuration.Set("currentLanguage", language); appliedAudio.Clear();
            Assert.True(popup.Open("help"));
            Assert.True(popup.Open("options"));
            Assert.False(popup.Open("bogus"));
            var toggles = new List<MainMenuAction>();
            // 선택 번호를 1부터 늘려 범위를 벗어날 때까지 행동을 확인한다.
            for (uint index = 1; ; index++)
            {
                MainMenuAction candidate;
                try { candidate = popup.Select(index); }
                catch (ArgumentOutOfRangeException) { break; }
                if (candidate.Command == "Toggle" && candidate.Argument == "edgeScroll") toggles.Add(candidate);
            }
            Assert.Single(toggles);
            int before = startup.Configuration.GetInt("edgeScroll");
            Assert.True(popup.Execute(toggles[0]));
            Assert.Equal(before == 0 ? 1 : 0, startup.Configuration.GetInt("edgeScroll"));
            Assert.Empty(appliedAudio);
            Assert.True(popup.Execute(toggles[0]));
            Assert.Equal(before, startup.Configuration.GetInt("edgeScroll"));
            int configured = startup.Configuration.GetInt("soundVolume");
            Assert.True(popup.Execute(new MainMenuAction("Volume", "soundVolume=3")));
            Assert.Equal(3, startup.Configuration.GetInt("soundVolume"));
            Assert.Equal(["apply"], appliedAudio);
            Assert.False(popup.Execute(new MainMenuAction("Nope", "x")));
            startup.Configuration.SetInt("soundVolume", configured);
            Assert.Throws<ArgumentOutOfRangeException>(() => popup.Select(0));
        }
        finally
        {
            game.Dispose();
        }
    }

    /// <summary>하위 메뉴 펼침 뒤 자식 선택이 원문 순서로 실행·닫힘까지 돈다.</summary>
    /// <remarks>2026-12-07 1.859 H-1f3a4b1 검증용으로 추가했다. 실제 GUI 클릭·입력 Tick·프레임 Poll만으로 펼침→자식 명령→실행·닫힘을 확인하며 탐침 직접 호출을 쓰지 않는다.
    /// 해상도 Tell·언어·출력 프레임·난이도·음량 자식을 순서대로 고르고 명시 실패 없이 설정·Tell·음향 반영을 고정한다.</remarks>
    [Fact]
    public void HostPopupSubmenuExpandsAndSelectsChildrenInOrder()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var queue = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, queue), HostOptions.Parse([]), startup);
        try
        {
            // 게임의 비공개 필드를 리플렉션으로 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
            Init("PrepareNativeAssetTables");
            HostMenuInput? holder = null;
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 },
                action => holder!.Post(action));
            var strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, queue, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, queue, strings, () => 1, _ => 0, _ => { });
            menus.BindInput(queue, _ => { }, (_, _) => { });
            var appliedAudio = new List<string>();
            var popup = new HostPopupMenu(menu, windows, menus, screen, startup, () => { }, () => appliedAudio.Add("apply"), strings);
            var router = new HostMenuInput(menu, windows, factory, queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
            holder = router;
            router.BindPopup(popup);
            var driver = new HostFrameDriver(screen, queue);
            driver.BindInputHandler(router.Dispatch);
            // 부모 열을 열고 지정 부모 행을 펼쳐 보이는 자식을 돌려준다.
            MenuGumpNode OpenParent(int parentIndex)
            {
                windows.CloseAll();
                router.Post(new("Menu", "options"));
                router.Tick();
                var column = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node.ItemCount == 23);
                var position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[column.Id]);
                int x = position.X + 8, y = position.Y + (int)column.Offsets[parentIndex] + 3;
                router.NotifyPointer(new(0, x, y));
                queue.Push(InputCode.LeftButton, x, y);
                Assert.False(driver.ProcessInput());
                router.FinishFrame();
                var child = Assert.Single(menu.Tree.Create.Entries.Select(token => menu.Tree.Node(token)).OfType<MenuGumpNode>(), node => node is MenuGumpNode candidate && ((GumpCreateNode)candidate).Flags == 0 ? false : (((GumpCreateNode)node).Flags & 1U) != 0 && node.ItemCount != 23);
                Assert.NotEqual(0U, ((GumpCreateNode)child).Flags & 1U);
                return child;
            }
            // 보이는 자식의 지정 행을 골라 실제 명령을 분배한다.
            void SelectChild(MenuGumpNode child, int childIndex)
            {
                var position = menu.Tree.Collection.Position(menu.Tree.Create.Entries[child.Id]);
                int x = position.X + 8, y = position.Y + (int)child.Offsets[childIndex] + 3;
                router.FinishFrame();
                router.NotifyPointer(new(0, x, y));
                queue.Push(InputCode.LeftButton, x, y);
                Assert.False(driver.ProcessInput());
                router.Tick();
                router.FinishFrame();
            }
            // 해상도 자식은 실제 Tell(0x02000095 + SETSIZE)이며 7행이다.
            var resolutions = OpenParent(1);
            Assert.Equal(7u, resolutions.ItemCount);
            Assert.All(resolutions.Items.Take(7), item => Assert.Equal(0x02000095U, item.Command));
            // 자동 입력 행 조회: "#row:N"은 펼친 사슬 끝(해상도 자식)의 N행 중심이고, 같은 행 라벨로도 같은 점을 찾는다(2026-12-23 2.404, elecpj 교차 E2983).
            ScreenRect resolutionBounds = menu.Tree.Collection.Bounds(menu.Tree.Create.Entries[resolutions.Id]);
            ScreenPoint expectedRow = new(resolutionBounds.Left + 8, resolutionBounds.Top + (int)(resolutions.Offsets[1] + resolutions.Heights[1] / 2));
            Assert.Equal(expectedRow, menu.ControlPoint("#row:1"));
            // 라벨 조회는 그 메뉴에서 같은 평문 라벨을 가진 첫 행을 고른다.
            string PlainLabel(int row) => Encoding.Latin1.GetString(resolutions.Items[row].Label).Split('\0')[0].Replace("~", string.Empty).TrimEnd(' ', '>', '\n');
            int firstSame = Enumerable.Range(0, 7).First(row => PlainLabel(row) == PlainLabel(1));
            ScreenPoint expectedLabel = new(resolutionBounds.Left + 8, resolutionBounds.Top + (int)(resolutions.Offsets[firstSame] + resolutions.Heights[firstSame] / 2));
            Assert.Equal(expectedLabel, menu.ControlPoint(PlainLabel(1)));
            Assert.Null(menu.ControlPoint("#row:99"));
            SelectChild(resolutions, 1);
            Assert.Equal("SETSIZE", Encoding.Latin1.GetString(startup.TellState.Current).Split('\0')[0]);
            // 언어 자식은 실제 언어 명령(0x020000a5)이며 여섯 언어의 6행이다(2026-12-19 2.316에서 3행에서 늘렸다).
            var languages = OpenParent(2);
            Assert.Equal(6u, languages.ItemCount);
            Assert.All(languages.Items.Take(6), item => Assert.Equal(0x020000a5U, item.Command));
            SelectChild(languages, 1);
            Assert.Equal("korean", startup.Configuration.Configuration.Get("currentLanguage"));
            startup.Configuration.Set("currentLanguage", "english");
            // 출력 프레임 자식(기본/향상)은 Tell로 설정에 반영된다(2026-12-19 2.317).
            var frames = OpenParent(3);
            Assert.Equal(2u, frames.ItemCount);
            Assert.All(frames.Items.Take(2), item => Assert.Equal(0x02000095U, item.Command));
            SelectChild(frames, 1);
            Assert.Equal("1", startup.Configuration.Configuration.Get("frameQuality"));
            SelectChild(OpenParent(3), 0);
            Assert.Equal("0", startup.Configuration.Configuration.Get("frameQuality"));
            // 난이도 자식은 Tell(Patch1101.SetDifficulty)이며 설정에 반영된다.
            var difficulty = OpenParent(4);
            Assert.Equal(3u, difficulty.ItemCount);
            Assert.All(difficulty.Items.Take(3), item => Assert.Equal(0x02000095U, item.Command));
            SelectChild(difficulty, 0);
            Assert.Equal(1, startup.Configuration.GetInt("difficulty"));
            SelectChild(OpenParent(4), 1);
            Assert.Equal(2, startup.Configuration.GetInt("difficulty"));
            // 음량 자식은 실제 음량 명령(0x020000e6·0x020000e7)이며 설정·음향에 반영된다.
            var soundVolume = OpenParent(10);
            Assert.Equal(5u, soundVolume.ItemCount);
            Assert.All(soundVolume.Items.Take(5), item => Assert.Equal(0x020000e6U, item.Command));
            SelectChild(soundVolume, 1);
            Assert.Equal(2, startup.Configuration.GetInt("soundVolume"));
            Assert.Equal(1, appliedAudio.Count);
            var musicVolume = OpenParent(11);
            Assert.Equal(5u, musicVolume.ItemCount);
            Assert.All(musicVolume.Items.Take(5), item => Assert.Equal(0x020000e7U, item.Command));
            SelectChild(musicVolume, 3);
            Assert.Equal(4, startup.Configuration.GetInt("musicVolume"));
            Assert.Equal(2, appliedAudio.Count);
            windows.CloseAll();
        }
        finally
        {
            game.Dispose();
        }
    }
}
