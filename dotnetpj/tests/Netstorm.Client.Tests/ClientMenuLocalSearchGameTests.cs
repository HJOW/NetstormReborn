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
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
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
            // 실제 메뉴 버튼 클릭이 상위 Multiplayer 명령을 입력 Tick까지 전달한다.
            ScreenPoint center = menu.ControlPoint("Multiplayer")!.Value;
            Assert.NotEqual(0u, menu.Route(new(InputCode.LeftButton, center.X, center.Y)));
            Assert.NotEqual(0u, menu.Route(new(InputCode.LeftButton | InputCode.Release, center.X, center.Y)));
            menuInput.Tick();
            // 탐침 직접 호출 없이 원본 로컬 서버 선택 예약만 다음 State에 쓴다.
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
            // 실행 중 월드(메타 세션)가 있으면 메뉴 검색 예약을 거부한다(버튼은 메타 진입 때 해제되므로 같은 상위 명령을 직접 보낸다).
            menuInput.Post(new MainMenuAction("Multiplayer", ""));
            Assert.Throws<InvalidOperationException>(() => menuInput.Tick());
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
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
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
            Assert.Equal(19u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            menuInput.Post(new MainMenuAction("Multiplayer", ""));
            Assert.Throws<InvalidOperationException>(() => menuInput.Tick());
            Assert.Equal(19u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x40..]));
            Assert.Equal(uint.MaxValue, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x44..]));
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
    public async Task RealChallengeLoginRejectionConfirmsState12ViaDispatch()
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
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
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
    }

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
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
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
            var popup = new HostPopupMenu(menu, windows, menus, screen, startup, () => { }, () => appliedAudio.Add("apply"), strings);
            Assert.True(popup.Open("help"));
            Assert.True(popup.Open("options"));
            Assert.False(popup.Open("bogus"));
            var toggles = new List<MainMenuAction>();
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
}
