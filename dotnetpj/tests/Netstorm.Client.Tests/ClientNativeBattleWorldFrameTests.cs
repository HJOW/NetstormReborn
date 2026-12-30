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
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientNativeBattleWorldFrameTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>예약된 State7을 실제 제품 프레임이 소비해 새 전투 Session/Zone/즉시8로 잇는지 검사한다.</summary>
/// <remarks>2026-12-05 1.801에서 b3f 자연 State7→8 소비자와 H-2c 부모를 검증하려고 추가했다.</remarks>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeBattleWorldFrameTests
{
    /// <summary>메타 World 뒤 next7 예약을 실제 프레임이 소비하고 State8 접속까지 진행한다.</summary>
    [Fact]
    public void FrameConsumesPendingState7IntoNewBattleSessionAndImmediate8()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; temp.Seed("d/" + fortName + ".fort", fort);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        startup.Configuration.SetInt("tracelevel", 29);
        using var diagnostics = new MemoryStream();
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        game.NativeOptions.Trace.Log.Stream = diagnostics;
        startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
        game.NativeOptions.Window.LogicalWidth = 1024; game.NativeOptions.Window.LogicalHeight = 768;
        game.NativeOptions.Window.PresentWidth = 1024; game.NativeOptions.Window.PresentHeight = 768;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임의 비공개 필드에 값을 넣는다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        // 게임의 비공개 초기화 메서드를 이름으로 부른다.
        void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Init("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        Set("_mainMenu", menu); var strings = Field<ScriptStringRing>("_scriptStrings"); var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
        Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); menus.BindInput(input, _ => { }, (_, _) => { });
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
        Init("InitializeNativeWarningMessages");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var colors = game.ColorSortInput; colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
        colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
        Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
        Init("InitializeNativeChatEditing"); Init("InitializeNativeChatGeometry");
        game.BindNativeMapView(() => menu.CurrentMapView); Init("PrepareNativeRenderer"); Init("InitializeNativeGumpForms"); Init("InitializeNativeTextPictures");
        Init("InitializeNativeProductionContext"); Init("InitializeNativeChatWindows"); Init("InitializeNativeMinimap"); Init("InitializeNativeHudDock");
        Init("InitializeNativeUberRoot"); Init("InstallClientPacketDispatch"); Init("InitializeNativeObjectHints"); Init("InitializeNativeFloatingSp");
        var resources = Field<ClientStateResources>("_stateResources");
        var audio = new HostMissionAudio(startup, () => 1, resources.Music); audio.PushMute(); Set("_missionAudio", audio); Init("BindNativeSceneMusic");
        var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
        Set("_editor", editor); Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
        var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var local = Field<ClientLocalStateGlobals>("_localState");
        var state = local.State; ClientPlayerRuntime.Initialize(gameplay);
        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); listener.Bind(new IPEndPoint(IPAddress.Any, 0));
        Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");
        Assert.True(surface.Storage.OwnerMode.Challenge);
        Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        // 실제 배송 Source를 잠근 뒤 원문 next7/Zone 예약을 만든다.
        var transport = game.EnsureNativeMetaTransport();
        var connections = Field<ClientConnectionGlobals>("_connections");
        var source = connections.PacketSources.Resolve(transport.Udp.Connection(12)!);
        Assert.NotNull(source);
        byte[] zone = new byte[86];
        zone[14] = 1; zone[15] = 1; zone[20] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(16), 0x11223344);
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(4), 0x89abcdef);
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(10), 0x12345678);
        Encoding.Latin1.GetBytes(" A%.B \0").CopyTo(zone, 24); Encoding.Latin1.GetBytes("Guild\0").CopyTo(zone, 56);
        uint zoneToken = local.ZonePackets.Adopt(zone);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
        local.ZonePending.Value = 1;
        // 원래 Subscriber 이름은 정리 뒤 요청에 캡처되며 빈 이름은 원문대로 거부된다.
        byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
        Array.Clear(handle); Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
        game.DispatchOwnedNativeBattleStart(source, false);
        Assert.True(game.NativeBattleStartPending());
        // 실제 제품 프레임 입력 앞 단계가 예약 Source를 소비한다.
        Init("PrepareNativeFrameInput");
        Assert.False(game.NativeBattleStartPending());
        Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
        HostSession battle = gameplay.RequireSession();
        Assert.True(battle.NativeLoaded);
        Assert.True(battle.HasGeneralBattleLogin);
        Assert.Equal(CompositeTransportRole.LanHost, battle.CampaignTransport.Transport.Role);
        Assert.Same(surface.Storage.Pool, battle.Pool);
        Assert.NotNull(battle.TerrainBinding);
        game.LoadNativeGeneralBattleLocalFort(battle, 1);
        Assert.NotEqual(0u, battle.WorldProductionDeck.Get(1));
        Assert.True(surface.Storage.OwnerMode.Battle);
        Assert.False(surface.Storage.OwnerMode.Fort);
        Assert.False(surface.Storage.OwnerMode.Challenge);
        Assert.Equal(1u, gameplay.Player.PlayerKnown);
        Assert.True(gameplay.Authority.Server);
        Assert.Equal(1u, gameplay.Player.BattleOwner);
        // 실제 63h 재접속 수신: owner1 subscriber를 맞추고 현재 World의 실제 SID를 정리·환급·파괴한다.
        var records = gameplay.PlayerRecords.Records;
        // 재접속 시험의 1번 소유자 구독자 값이다.
        const uint subscriber = 0x11223344;
        BinaryPrimitives.WriteUInt32LittleEndian(records.Span.Slice(180 + 0x2c, 4), subscriber);
        int candidate = battle.Pool.Allocate(SidAllocation.Client);
        Assert.InRange(candidate, 5, 14999);
        Span<byte> planted = battle.Pool.AllocatedBytes(candidate);
        planted.Clear();
        BinaryPrimitives.WriteUInt32LittleEndian(planted, 0x005040c0);
        planted[10] = 111; planted[11] = 0; planted[34] = 1; planted[40] = 1;
        uint freeBefore = battle.Pool.FreeCount;
        byte[] reconnect = new byte[8];
        reconnect[1] = 0x63; BinaryPrimitives.WriteUInt16LittleEndian(reconnect.AsSpan(2, 2), 8);
        BinaryPrimitives.WriteUInt32LittleEndian(reconnect.AsSpan(4, 4), subscriber);
        uint spBefore = battle.Sp.Get(1);
        battle.ReceiveFixedLoginPacket(0x004a7510, 1, null, reconnect);
        Assert.True(battle.Pool.FreeCount > freeBefore, "63h 재접속 정리가 실제 World SID를 파괴하지 않음");
        Assert.True(battle.Sp.Get(1) >= spBefore, "63h 재접속 정리가 현재 SP를 줄임");
    }

    /// <summary>LanClient 예약도 실제 프레임에서 새 Session·즉시8 접속을 시작한다.</summary>
    /// <remarks>2026-12-05 1.802에서 b3f의 LanClient 역할 경계를 고정하려고 추가했다.</remarks>
    [Fact]
    public void FrameConsumesPendingState7AsLanClientAndConnects()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        using var diagnostics = new MemoryStream();
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        game.NativeOptions.Trace.Log.Stream = diagnostics;
        startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
        game.NativeOptions.Window.LogicalWidth = 1024; game.NativeOptions.Window.LogicalHeight = 768;
        game.NativeOptions.Window.PresentWidth = 1024; game.NativeOptions.Window.PresentHeight = 768;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임의 비공개 필드에 값을 넣는다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        // 게임의 비공개 초기화 메서드를 이름으로 부른다.
        void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Init("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        Set("_mainMenu", menu); var strings = Field<ScriptStringRing>("_scriptStrings"); var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
        Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); menus.BindInput(input, _ => { }, (_, _) => { });
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
        Init("InitializeNativeWarningMessages");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var colors = game.ColorSortInput; colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
        colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
        Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
        Init("InitializeNativeChatEditing"); Init("InitializeNativeChatGeometry");
        game.BindNativeMapView(() => menu.CurrentMapView); Init("PrepareNativeRenderer"); Init("InitializeNativeGumpForms"); Init("InitializeNativeTextPictures");
        Init("InitializeNativeProductionContext"); Init("InitializeNativeChatWindows"); Init("InitializeNativeMinimap"); Init("InitializeNativeHudDock");
        Init("InitializeNativeUberRoot"); Init("InstallClientPacketDispatch"); Init("InitializeNativeObjectHints"); Init("InitializeNativeFloatingSp");
        var resources = Field<ClientStateResources>("_stateResources");
        var audio = new HostMissionAudio(startup, () => 1, resources.Music); audio.PushMute(); Set("_missionAudio", audio); Init("BindNativeSceneMusic");
        var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
        Set("_editor", editor); Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
        var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var local = Field<ClientLocalStateGlobals>("_localState");
        var state = local.State; ClientPlayerRuntime.Initialize(gameplay);
        using var discovery = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        discovery.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); discovery.Bind(new IPEndPoint(IPAddress.Any, 0));
        Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)discovery.LocalEndPoint!).Port;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");
        Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        var transport = game.EnsureNativeMetaTransport();
        var connections = Field<ClientConnectionGlobals>("_connections");
        var source = connections.PacketSources.Resolve(transport.Udp.Connection(12)!);
        Assert.NotNull(source);
        // 클라이언트는 저장 Zone이 없으므로 Zone/로컬 Fort를 설치하지 않고 실제 TCP 접속만 시작한다.
        using var server = new TcpListener(IPAddress.Loopback, 0); server.Start();
        int port = ((IPEndPoint)server.LocalEndpoint).Port;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
        state.Next.Span.Slice(0x54, 20).Clear();
        var address = state.Next.Span.Slice(0x54, 20);
        BinaryPrimitives.WriteUInt16LittleEndian(address, 2);
        address[2] = (byte)(port >> 8); address[3] = (byte)port;
        IPAddress.Loopback.GetAddressBytes().CopyTo(address.Slice(4, 4));
        address[16] = 0x10;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x7c..], unchecked((uint)port));
        local.ZonePending.Value = 0;
        byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
        Array.Clear(handle); Encoding.Latin1.GetBytes("Client\0").CopyTo(handle, 0);
        game.DispatchOwnedNativeBattleStart(source, false);
        Assert.True(game.NativeBattleStartPending());
        Init("PrepareNativeFrameInput");
        Assert.False(game.NativeBattleStartPending());
        Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        HostSession battle = gameplay.RequireSession();
        Assert.True(battle.NativeLoaded); Assert.True(battle.HasGeneralBattleLogin);
        Assert.Equal(CompositeTransportRole.LanClient, battle.CampaignTransport.Transport.Role);
        Assert.False(surface.Storage.OwnerMode.Fort); Assert.False(surface.Storage.OwnerMode.Challenge);
        Assert.False(gameplay.Authority.Server);
        var tcp = battle.CampaignTransport.Transport.SharedNetwork().Tcp;
        Assert.True(SpinWait.SpinUntil(() => server.Pending() || tcp.HasConnection(9), TimeSpan.FromSeconds(5)), "LanClient 즉시8 실제 TCP 접속 없음");
        if (server.Pending()) { using var accepted = server.AcceptTcpClient(); Assert.True(accepted.Connected); }
        // 실제 로그인 분배기 State15가 같은 수송을 host로 승격하고 서버 인수/즉시16을 실행한다.
        var gamePortProbe = new TcpListener(IPAddress.Loopback, 0); gamePortProbe.Start();
        int gamePort = ((IPEndPoint)gamePortProbe.LocalEndpoint).Port; gamePortProbe.Stop();
        startup.Configuration.SetInt("gameServerPort", gamePort);
        uint revisionBefore = gameplay.MapRevision.Value, ticksBefore = local.GameTicks.Value;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 15);
        game.PollNativeGeneralBattleLoginFrame();
        Assert.Equal(CompositeTransportRole.LanHost, battle.CampaignTransport.Transport.Role);
        Assert.True(gameplay.Authority.Server); Assert.True(gameplay.Authority.Boss);
        Assert.True(local.SavedGame.Value); Assert.Equal(ticksBefore, local.GameTicks.Value);
        Assert.Equal(revisionBefore + 1, gameplay.MapRevision.Value);
        Assert.True(local.LoginEnd.Value > 0);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
    }

    /// <summary>자연 프레임에서 실제 27h·29h·67h·2bh·2ah·28h·81h·84h·6eh와 타이머 완료로 로그인9→14와 파일/창 수명을 마친다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 실제 Game 장치의 전체 일반 전투 로그인 정상 완주를 고정하려고 추가했다.</remarks>
    [Fact]
    public void FrameCompletesFullGeneralBattleLoginThrough27h67h2b28hAndLoginTimer()
    {
        using var temp = new EditorTempRoot();
        string userRoot = Path.Combine(temp.Root, "user-root");
        string? previousUserRoot = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
        Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, userRoot);
        try
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            // 일반 전투 시험에 쓰는 요새 이름이다.
            const string fortName = "KQ98";
            byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!;
            temp.Seed("d/" + fortName + ".fort", fort);
            startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
            startup.Configuration.SetInt("tracelevel", 29);
            startup.Configuration.SetInt("intro", 1);
            startup.Configuration.SetInt("WelcomeGiven", 1);
            using var portProbe = new TcpListener(IPAddress.Loopback, 0);
            portProbe.Start();
            int gamePort = ((IPEndPoint)portProbe.LocalEndpoint).Port;
            portProbe.Stop();
            startup.Configuration.SetInt("gameServerPort", gamePort);
            startup.Configuration.SetInt("loginTimeout", 45);
            startup.Configuration.SetInt("SCREENW", 1024);
            startup.Configuration.SetInt("SCREENH", 768);

            using var diagnostics = new MemoryStream();
            var input = new InputQueue();
            using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
            game.NativeOptions.Trace.Log.Stream = diagnostics;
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
            Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
            game.BindNativeBattleInputCommands();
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
            using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            listener.Bind(new IPEndPoint(IPAddress.Any, 0));
            Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");

            var transport = game.EnsureNativeMetaTransport();
            var connections = Field<ClientConnectionGlobals>("_connections");
            var source = connections.PacketSources.Resolve(transport.Udp.Connection(12)!);
            Assert.NotNull(source);
            byte[] zone = new byte[86];
            zone[14] = 1;
            zone[15] = 0;
            zone[20] = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(16), 0x11223344);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(4), 0x89abcdef);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(10), 0x12345678);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(zone, 24);
            Encoding.Latin1.GetBytes("Guild\0").CopyTo(zone, 56);
            uint zoneToken = local.ZonePackets.Adopt(zone);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
            local.ZonePending.Value = 1;
            gameplay.Subscribers!.MySubscriber.Value = 0x11223344;
            byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(handle);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
            game.DispatchOwnedNativeBattleStart(source, false);

            // 프레임 1: State7 소비 → State8 연결 → Next9 예약.
            Init("PrepareNativeFrameInput");
            Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            HostSession battle = gameplay.RequireSession();

            // 프레임 2: State9 27h 송신 → Flush/Poll → 서버 29h/67h/2bh/2ah/28h/81h/84h/6eh 자연 수신 → RunState(13→14).
            Init("PrepareNativeFrameInput");
            Assert.Equal(14u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
            Assert.True(local.LoginEnd.Value > 0);
            Assert.True(battle.LocalConnectionReady());
            Assert.NotEqual(0u, battle.WorldProductionDeck.Get(1));

            // 진행 창 갱신 후 로그인 타이머 완료가 Begin·일반 초기화·간헐천·사제·저장·진행 창 닫기를 실행한다.
            battle.RunGeneralBattleLoginTimer();
            Assert.Equal(0.0, local.LoginEnd.Value);
            Assert.Equal(0u, local.ScriptBreak.Value);
            Assert.Equal(0u, local.Begin.Value);
            Assert.Equal(0u, local.LoginProgressSerial.Value);
            Assert.True(battle.LocalConnectionReady());
            Assert.False(battle.BattleFinished());
            string savedFile = Path.Combine(userRoot, UserDataRoot.SavesFolder, "!state.dat");
            Assert.True(File.Exists(savedFile), "로그인 완료 후 !state.dat 저장 파일이 생성되지 않음");
            Assert.Equal(SavedStateFormat.Signature, BinaryPrimitives.ReadUInt32LittleEndian(File.ReadAllBytes(savedFile)));
        }
        finally
        {
            Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, previousUserRoot);
        }
    }

    /// <summary>로그인 진행 중 LeaveBattle,3 중단이 현재 상태·저장 파일 삭제·진행 창 닫기·State6 BattleOver3 복귀를 보존한다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 진행 창 Abort 버튼의 전체 수명을 검증하려고 추가했다.</remarks>
    [Fact]
    public void FramePreservesStateAndDeletesSavedOnLoginAbortLeaveBattle()
    {
        using var temp = new EditorTempRoot();
        string userRoot = Path.Combine(temp.Root, "user-abort");
        string? previousUserRoot = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
        Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, userRoot);
        try
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            // 일반 전투 시험에 쓰는 요새 이름이다.
            const string fortName = "KQ98";
            temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
            startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
            startup.Configuration.SetInt("intro", 1);
            startup.Configuration.SetInt("WelcomeGiven", 1);
            using var portProbe = new TcpListener(IPAddress.Loopback, 0);
            portProbe.Start();
            int gamePort = ((IPEndPoint)portProbe.LocalEndpoint).Port;
            portProbe.Stop();
            startup.Configuration.SetInt("gameServerPort", gamePort);
            startup.Configuration.SetInt("SCREENW", 1024);
            startup.Configuration.SetInt("SCREENH", 768);

            var input = new InputQueue();
            using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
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
            var menuInput = new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
            Set("_menuInput", menuInput);
            game.BindNativeBattleInputCommands();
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
            using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            listener.Bind(new IPEndPoint(IPAddress.Any, 0));
            Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");

            var transport = game.EnsureNativeMetaTransport();
            var connections = Field<ClientConnectionGlobals>("_connections");
            var source = connections.PacketSources.Resolve(transport.Udp.Connection(12)!);
            Assert.NotNull(source);
            byte[] zone = new byte[157];
            zone[14] = 2; // 참가자 2명 → 1명만 접속한 상태에서는 LoginTimer가 대기 창을 열고 기다린다.
            zone[15] = 0;
            zone[20] = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(16), 0x11223344);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(4), 0x89abcdef);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(10), 0x12345678);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(zone, 24);
            zone[86] = 1;
            zone[91] = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(87), 0x22334455);
            Encoding.Latin1.GetBytes("Peer\0").CopyTo(zone, 95);
            uint zoneToken = local.ZonePackets.Adopt(zone);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
            local.ZonePending.Value = 1;
            gameplay.Subscribers!.MySubscriber.Value = 0x11223344;
            byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(handle);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
            game.DispatchOwnedNativeBattleStart(source, false);

            Init("PrepareNativeFrameInput");
            Init("PrepareNativeFrameInput");
            Init("PrepareNativeFrameInput");
            HostSession battle = gameplay.RequireSession();
            Assert.Equal(14u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            // 아직 상대가 접속하지 않아 LoginTimer는 대기 진행 창을 표시한다.
            battle.RunGeneralBattleLoginTimer();
            Assert.NotEqual(0u, local.LoginProgressSerial.Value);
            string savedFile = Path.Combine(userRoot, UserDataRoot.SavesFolder, "!state.dat");
            // 11.01의 의도적 차이(cpppj 1526, DN 2.378): 복구 파일은 전투 시작을 마친 뒤에만 쓴다. 상대가 접속하지 않은 지금은 없다.
            Assert.False(File.Exists(savedFile), "시작 완료 전에는 !state.dat를 쓰지 않아야 함");
            // 중단 때의 삭제를 검사하려고 앞선 전투의 복구 파일을 흉내 내 둔다.
            Directory.CreateDirectory(Path.GetDirectoryName(savedFile)!);
            File.WriteAllBytes(savedFile, [1]);

            // 진행 창 Abort 버튼(LeaveBattle,3) 입력을 큐에 넣고 처리한다(종료 명령이 아니므로 반환값은 false다).
            Assert.False(menuInput.Dispatch(new InputEvent(RawBattleLeave.LeaveBattleCommand, 3, 3)));
            Assert.Equal(1u, local.ScriptBreak.Value);
            Assert.Equal(1u, local.AbortPending.Value);
            Assert.Equal(3u, resources.Music.ResultState);
            Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            Assert.False(File.Exists(savedFile), "LeaveBattle,3 중단 후 !state.dat가 삭제되어야 함");

            // 다음 프레임이 State6 일반 복귀를 소비해 이전 세션을 정리하고 BattleOver3 안내와 새 Fort를 연다.
            Init("PrepareNativeFrameInput");
            Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.Equal(0u, resources.Music.ResultState);
            HostSession returned = gameplay.RequireSession();
            Assert.NotSame(battle, returned);
            Assert.True(returned.NativeLoaded);
            Assert.True(surface.Storage.OwnerMode.Fort);
            Assert.False(surface.Storage.OwnerMode.Battle);
            Assert.True(menu.Tree.LifeState.DialogCount > 0, "State6 BattleOver3 안내 모달이 열리지 않음");
        }
        finally
        {
            Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, previousUserRoot);
        }
    }

    /// <summary>28h 버전 거부(12)·재접속 거절(18→3)·State9 접속 만료(3) 실패 경로와 State3 뒤 재진입을 검증한다.</summary>
    /// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 실패 후 상태/출처/세션 정리를 확인하려고 추가했다.</remarks>
    [Fact]
    public void FramePreservesStateOnVersionRejectAndReconnectDenialAndTimeoutAndReentry()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        startup.Configuration.SetInt("tracelevel", 29);
        startup.Configuration.SetInt("intro", 1);
        startup.Configuration.SetInt("WelcomeGiven", 1);
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);

        using var diagnostics = new MemoryStream();
        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        game.NativeOptions.Trace.Log.Stream = diagnostics;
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
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
        game.BindNativeBattleInputCommands();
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
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");

        var transport = game.EnsureNativeMetaTransport();
        var connections = Field<ClientConnectionGlobals>("_connections");
        var source = connections.PacketSources.Resolve(transport.Udp.Connection(12)!);
        Assert.NotNull(source);

        // 수신이 없는 TCP listener를 열어 LanClient가 State9 연결 타임아웃과 28h 거절/버전 불일치를 자연 진행하게 둔다.
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        int port = ((IPEndPoint)server.LocalEndpoint).Port;

        // LAN 클라이언트 시작 상태를 다음 상태 블록에 예약한다.
        void QueueLanClientStart()
        {
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], 0);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
            state.Next.Span.Slice(0x54, 20).Clear();
            Span<byte> addr = state.Next.Span.Slice(0x54, 20);
            BinaryPrimitives.WriteUInt16LittleEndian(addr, 2);
            addr[2] = (byte)(port >> 8);
            addr[3] = (byte)port;
            IPAddress.Loopback.GetAddressBytes().CopyTo(addr.Slice(4, 4));
            addr[16] = 0x10;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x7c..], unchecked((uint)port));
            local.ZonePending.Value = 0;
            byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(handle);
            Encoding.Latin1.GetBytes("Client\0").CopyTo(handle, 0);
            game.DispatchOwnedNativeBattleStart(source, false);
        }

        QueueLanClientStart();
        Init("PrepareNativeFrameInput");
        HostSession firstBattle = gameplay.RequireSession();

        // 1) State9 만료: ConnectEnd를 현재보다 과거로 두면 Phase=9 커밋 없이 SourceType=0·Next=3으로 반환한다.
        local.SourceType.Value = 5;
        local.ConnectEnd.Value = surface.WallSeconds() - 1.0;
        Init("PrepareNativeFrameInput");
        Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.Equal(0u, local.SourceType.Value);
        Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));

        // 다음 프레임이 State3을 소비해 전투 세션을 반납한다.
        Init("PrepareNativeFrameInput");
        Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.Equal(4u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.False(gameplay.Borrowed(), "State3 정리 뒤 이전 전투 Session이 남지 않아야 함");
        Assert.True(firstBattle.PlayerRecordViewsReleased);

        // 2) 재진입: 메인 메뉴 정리로 비운 Fort 이름을 다시 고르고 메타 월드(State19)를 거쳐 새 LanClient 전투를 시작할 수 있어야 한다.
        Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");
        var secondSource = connections.PacketSources.Resolve(game.EnsureNativeMetaTransport().Udp.Connection(12)!);
        Assert.NotNull(secondSource);
        source = secondSource;
        QueueLanClientStart();
        Init("PrepareNativeFrameInput");
        HostSession secondBattle = gameplay.RequireSession();
        Assert.NotSame(firstBattle, secondBattle);

        // 28h 버전 거부는 State12를 확정하고, 28h 재접속 거절은 State18·Next=3·State3 정리를 수행한다.
        byte[] oldVer = new byte[18];
        oldVer[0] = 1; oldVer[1] = 0x28; oldVer[2] = 18;
        BinaryPrimitives.WriteUInt16LittleEndian(oldVer.AsSpan(4), 9);
        BinaryPrimitives.WriteUInt16LittleEndian(oldVer.AsSpan(6), 0);
        oldVer[8] = 1; oldVer[9] = 1;
        secondBattle.ReceiveFixedLoginPacket(0x004b8940u, 9, null, oldVer);
        Assert.Equal(12u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));

        BinaryPrimitives.WriteUInt32LittleEndian(state.Phase.Span, 16);
        local.SourceType.Value = 7;
        byte[] denied = new byte[18];
        denied[0] = 1; denied[1] = 0x28; denied[2] = 18;
        BinaryPrimitives.WriteUInt16LittleEndian(denied.AsSpan(4), 10);
        BinaryPrimitives.WriteUInt16LittleEndian(denied.AsSpan(6), 0x4e);
        denied[8] = 1; denied[9] = 0;
        secondBattle.ReceiveFixedLoginPacket(0x004b8940u, 9, null, denied);
        Assert.Equal(18u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.Equal(0u, local.SourceType.Value);
        Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Contains("Reconnection denied", Encoding.Latin1.GetString(diagnostics.ToArray()));

        Init("PrepareNativeFrameInput");
        Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.False(gameplay.Borrowed());
    }

    /// <summary>선택된 로딩 UI와 로그인 진행 창이 State9 만료·State3·로그인 완료 관문에서 자연 반납되고 재진입 후 반납 뒤 재호출이 거부된다.</summary>
    /// <remarks>2026-12-06 1.809 H-1f3c·H-1f3a3b3d2 검증용으로 추가했다.</remarks>
    [Fact]
    public void FrameClosesNativeLoadingUiNaturallyOnState9TimeoutToMenuAndOnNormalCompletion()
    {
        using var temp = new EditorTempRoot();
        string userRoot = Path.Combine(temp.Root, "loading-user");
        string? previousUserRoot = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
        Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, userRoot);
        try
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            // 일반 전투 시험에 쓰는 요새 이름이다.
            const string fortName = "KQ98";
            temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
            startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
            startup.Configuration.SetInt("intro", 1);
            startup.Configuration.SetInt("WelcomeGiven", 1);
            using var portProbe = new TcpListener(IPAddress.Loopback, 0);
            portProbe.Start();
            int gamePort = ((IPEndPoint)portProbe.LocalEndpoint).Port;
            portProbe.Stop();
            startup.Configuration.SetInt("gameServerPort", gamePort);
            startup.Configuration.SetInt("SCREENW", 1024);
            startup.Configuration.SetInt("SCREENH", 768);

            var input = new InputQueue();
            using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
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
            Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
            game.BindNativeBattleInputCommands();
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

            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            var local = Field<ClientLocalStateGlobals>("_localState");
            var state = local.State;
            ClientPlayerRuntime.Initialize(gameplay);
            using var discovery = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            discovery.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            discovery.Bind(new IPEndPoint(IPAddress.Any, 0));
            Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)discovery.LocalEndPoint!).Port;
            using var silentTcp = new TcpListener(IPAddress.Loopback, 0);
            silentTcp.Start();
            int silentPort = ((IPEndPoint)silentTcp.LocalEndpoint).Port;

            // 1) LanClient 연결 대기 중 State9 만료→Next3→State3 복귀가 열린 로딩 창과 로딩 구간을 자연 반납한다.
            Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
            var connections = Field<ClientConnectionGlobals>("_connections");
            var clientSource = connections.PacketSources.Resolve(game.EnsureNativeMetaTransport().Udp.Connection(12)!);
            Assert.NotNull(clientSource);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], 0);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
            Span<byte> addr = state.Next.Span.Slice(0x54, 20);
            addr.Clear();
            BinaryPrimitives.WriteUInt16LittleEndian(addr, 2);
            addr[2] = (byte)(silentPort >> 8);
            addr[3] = (byte)silentPort;
            IPAddress.Loopback.GetAddressBytes().CopyTo(addr.Slice(4, 4));
            addr[16] = 0x10;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x7c..], unchecked((uint)silentPort));
            local.ZonePending.Value = 0;
            byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(handle);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
            game.DispatchOwnedNativeBattleStart(clientSource, false);

            Init("PrepareNativeFrameInput");
            Assert.True(game.NativeLoadingActive);
            Assert.True(game.NativeMissionLoadingOpen());
            uint firstSerial = windows.State.TransientSerial;
            Assert.NotEqual(0u, firstSerial);
            var firstNode = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(menu.Tree.Reference(firstSerial)));

            local.ConnectEnd.Value = surface.WallSeconds() - 1.0;
            Init("PrepareNativeFrameInput");
            Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            Init("PrepareNativeFrameInput");
            Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.False(game.NativeLoadingActive);
            Assert.False(game.NativeMissionLoadingOpen());
            Assert.Equal(0u, windows.State.TransientSerial);
            Assert.Equal(0u, menu.Tree.Reference(firstSerial));

            game.Dispose();

            // 2) 새 LanHost 전체 로그인(9→14→LoginTimer)에서 State13과 LoginTimer 완료가 각각 창을 자연 반납하고 반납 뒤 재호출을 거부한다.
            using var hostPortProbe = new TcpListener(IPAddress.Loopback, 0);
            hostPortProbe.Start();
            int hostGamePort = ((IPEndPoint)hostPortProbe.LocalEndpoint).Port;
            hostPortProbe.Stop();
            startup.Configuration.SetInt("gameServerPort", hostGamePort);
            using var hostGame = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
            hostGame.NativeOptions.Window.LogicalWidth = 1024;
            hostGame.NativeOptions.Window.LogicalHeight = 768;
            hostGame.NativeOptions.Window.PresentWidth = 1024;
            hostGame.NativeOptions.Window.PresentHeight = 768;

            // 호스트 게임의 비공개 필드를 읽는다.
            THost HostField<THost>(string name) where THost : class => (THost)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(hostGame)!;
            // 호스트 게임의 비공개 필드에 값을 넣는다.
            void HostSet(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(hostGame, value);
            // 호스트 게임의 비공개 초기화 메서드를 부른다.
            void HostInit(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(hostGame, null);

            HostInit("PrepareNativeAssetTables");
            var hostMenu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            HostSet("_mainMenu", hostMenu);
            var hostStrings = HostField<ScriptStringRing>("_scriptStrings");
            var hostWindows = new HostHtmlWindows(hostMenu, input, () => 1, _ => { });
            hostWindows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, hostStrings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var hostText = new HostHtmlText(hostMenu, hostWindows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            hostText.Bind(hostWindows);
            var hostMenus = new HostHtmlMenus(hostMenu, hostWindows, hostText, startup, screen, (_, _) => { });
            var hostFactory = new HostHtmlFactory(hostMenu, hostWindows, hostMenus, startup, screen, input, hostStrings, () => 1, _ => 0, _ => { });
            HostSet("_htmlWindows", hostWindows);
            HostSet("_htmlText", hostText);
            HostSet("_htmlMenus", hostMenus);
            HostSet("_htmlFactory", hostFactory);
            hostMenus.BindInput(input, _ => { }, (_, _) => { });
            HostSet("_menuInput", new HostMenuInput(hostMenu, hostWindows, hostFactory, input, hostStrings, () => { }, action => throw new InvalidOperationException(action.ToString())));
            hostGame.BindNativeBattleInputCommands();
            HostInit("InitializeNativeWarningMessages");
            var hostSurface = HostField<ClientSurfaceGlobals>("_surfaceGlobals");
            var hostColors = hostGame.ColorSortInput;
            hostColors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            hostColors.OwnerTables.Initialize(hostColors.Primary, hostSurface.Storage.Types.Count, 82, new());
            hostColors.Rebuild(0);
            HostSet("_textEntry", new HostTextEntry(hostMenu, hostWindows, hostText, screen, () => 1, (_, _) => { }));
            HostInit("InitializeNativeChatEditing");
            HostInit("InitializeNativeChatGeometry");
            hostGame.BindNativeMapView(() => hostMenu.CurrentMapView);
            HostInit("PrepareNativeRenderer");
            HostInit("InitializeNativeGumpForms");
            hostMenus.BindObjectForms(hostSurface.Storage.GumpForms());
            HostInit("InitializeNativeTextPictures");
            HostInit("InitializeNativeProductionContext");
            HostInit("InitializeNativeChatWindows");
            HostInit("InitializeNativeMinimap");
            HostInit("InitializeNativeHudDock");
            HostInit("InitializeNativeBackgroundGifs");
            HostInit("InitializeNativeUberRoot");
            HostInit("InstallClientPacketDispatch");
            HostInit("InitializeNativeObjectHints");
            HostInit("InitializeNativeFloatingSp");
            var hostResources = HostField<ClientStateResources>("_stateResources");
            var hostAudio = new HostMissionAudio(startup, () => 1, hostResources.Music);
            hostAudio.PushMute();
            HostSet("_missionAudio", hostAudio);
            HostInit("BindNativeSceneMusic");
            var hostEditor = new HostEditorSelection(startup, hostStrings, _ => { }, workspace: workspace, sharedTemplates: hostResources.Templates, fortNames: hostResources.FortNames);
            HostSet("_editor", hostEditor);
            Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(hostResources.FortNames.CurrentBytes());

            var hostGameplay = HostField<ClientGameplayGlobals>("_gameplay");
            var hostLocal = HostField<ClientLocalStateGlobals>("_localState");
            var hostState = hostLocal.State;
            ClientPlayerRuntime.Initialize(hostGameplay);
            HostField<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)discovery.LocalEndPoint!).Port;
            BinaryPrimitives.WriteUInt32LittleEndian(hostState.Next.Span, 19);
            BinaryPrimitives.WriteUInt32LittleEndian(hostState.Next.Span[0x44..], uint.MaxValue);
            HostInit("PrepareNativeFrameInput");

            var hostSource = HostField<ClientConnectionGlobals>("_connections").PacketSources.Resolve(hostGame.EnsureNativeMetaTransport().Udp.Connection(12)!);
            Assert.NotNull(hostSource);
            byte[] zone = new byte[86];
            zone[14] = 1;
            zone[15] = 0;
            zone[20] = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(16), 0x11223344);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(4), 0x89abcdef);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(10), 0x12345678);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(zone, 24);
            uint zoneToken = hostLocal.ZonePackets.Adopt(zone);
            BinaryPrimitives.WriteUInt32LittleEndian(hostState.Next.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(hostState.Next.Span[0x80..], zoneToken);
            BinaryPrimitives.WriteUInt32LittleEndian(hostState.Next.Span[0x84..], 0);
            hostLocal.ZonePending.Value = 1;
            hostGameplay.Subscribers!.MySubscriber.Value = 0x11223344;
            byte[] hostHandle = HostField<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(hostHandle);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(hostHandle, 0);
            hostGame.DispatchOwnedNativeBattleStart(hostSource, false);

            HostInit("PrepareNativeFrameInput");
            Assert.True(hostGame.NativeLoadingActive);
            Assert.True(hostGame.NativeMissionLoadingOpen());
            uint state7Serial = hostWindows.State.TransientSerial;
            var state7Node = Assert.IsType<HtmlWindowGumpNode>(hostMenu.Tree.Node(hostMenu.Tree.Reference(state7Serial)));

            // 프레임 2: State13 Connected()가 State7 진행 창을 닫고 State14로 확정한다.
            HostInit("PrepareNativeFrameInput");
            Assert.Equal(14u, BinaryPrimitives.ReadUInt32LittleEndian(hostState.Phase.Span));
            Assert.NotEqual(0u, state7Node.Flags & 0x10000);
            Assert.False(hostGame.NativeMissionLoadingOpen());

            // 대기 창 갱신 뒤 LoginTimer 완료가 대기 창을 닫고 로딩 구간도 종료한다.
            HostSession battle = hostGameplay.RequireSession();
            hostGame.UpdateNativeGeneralBattleLoginProgress(battle);
            Assert.NotEqual(0u, hostLocal.LoginProgressSerial.Value);
            Assert.True(hostGame.NativeMissionLoadingOpen());
            uint timerSerial = hostLocal.LoginProgressSerial.Value;
            var timerNode = Assert.IsType<HtmlWindowGumpNode>(hostMenu.Tree.Node(hostMenu.Tree.Reference(timerSerial)));

            battle.RunGeneralBattleLoginTimer();
            Assert.Equal(0u, hostLocal.LoginProgressSerial.Value);
            Assert.NotEqual(0u, timerNode.Flags & 0x10000);
            Assert.False(hostGame.NativeLoadingActive);
            Assert.False(hostGame.NativeMissionLoadingOpen());

            // 3) 선택된 로딩 UI 반납 뒤 Show/Close/BeginLoading/Retire 재호출을 모두 거부한다.
            hostGame.RetireNativeMissionLoading();
            Assert.True(hostGame.NativeMissionLoadingRetired);
            Assert.Throws<InvalidOperationException>(() => hostGame.ShowNativeLoginWaiting("After"));
            Assert.Throws<InvalidOperationException>(() => hostGame.CloseNativeMissionLoading());
            Assert.Throws<InvalidOperationException>(() => hostGame.BeginNativeLoading());
            Assert.Throws<InvalidOperationException>(() => hostGame.RetireNativeMissionLoading());
        }
        finally
        {
            Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, previousUserRoot);
        }
    }

    /// <summary>State7 앞·중간 실패 시 로딩 창이 남지 않는 실패 접두와 반납 뒤 재호출 거부를 검증한다.</summary>
    /// <remarks>2026-12-06 1.809 H-1f3c에서 실패 시 Cleanup/전투 모드 미오염과 반납 후 거부를 고정하려고 추가했다.</remarks>
    [Fact]
    public void FrameRetiresSelectedLoadingUiWithFailurePrefixAndRefusesRecalls()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        startup.Configuration.Set("battlePal", "d/does_not_exist_palette.pal");
        startup.Configuration.SetInt("intro", 1);
        startup.Configuration.SetInt("WelcomeGiven", 1);
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);

        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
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
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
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
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");

        var connections = Field<ClientConnectionGlobals>("_connections");
        var source = connections.PacketSources.Resolve(game.EnsureNativeMetaTransport().Udp.Connection(12)!);
        Assert.NotNull(source);

        // 1) State7 후반(palette) 실패 시 먼저 띄운 진행 창과 로딩 구간을 닫고 원래 예외를 보존한다.
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
        state.Next.Span.Slice(0x54, 20).Clear();
        local.ZonePending.Value = 0;
        byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
        Array.Clear(handle);
        Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
        game.DispatchOwnedNativeBattleStart(source, false);

        _ = Assert.ThrowsAny<Exception>(() => Init("PrepareNativeFrameInput"));
        Assert.False(game.NativeLoadingActive);
        Assert.False(game.NativeMissionLoadingOpen());
        Assert.Equal(0u, windows.State.TransientSerial);

        // 2) 메타 월드(State19)에서 secondSource를 잠근 뒤 로딩 UI를 반납하면, Next=7 재진입이 Cleanup/전투모드 변경 전 실패 접두로 거부된다.
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");
        var secondSource = connections.PacketSources.Resolve(game.EnsureNativeMetaTransport().Udp.Connection(12)!);
        Assert.NotNull(secondSource);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
        game.DispatchOwnedNativeBattleStart(secondSource, false);
        game.RetireNativeMissionLoading();

        var error = Assert.Throws<TargetInvocationException>(() => Init("PrepareNativeFrameInput"));
        Assert.IsType<InvalidOperationException>(error.InnerException);
        Assert.False(surface.Storage.OwnerMode.Battle);
        Assert.True(surface.Storage.OwnerMode.Challenge);
        Assert.False(game.NativeLoadingActive);
    }

    /// <summary>b3f1: 자연 State7→8의 Zone·Connect 실패와 State9 진행 중 사용자 중단에서 부분 실패 접두·반납을 지키고 7/8을 합성하지 않는다.</summary>
    /// <remarks>2026-12-06 1.811 H-1f3a3b3f1 검증용으로 추가했다.</remarks>
    [Fact]
    public void FrameNaturalState7To8PreservesFailurePrefixAndReturnsWorldOnZoneConnectAndAbort()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        startup.Configuration.SetInt("intro", 1);
        startup.Configuration.SetInt("WelcomeGiven", 1);
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);

        var input = new InputQueue();
        using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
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
        var menuInput = new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString()));
        Set("_menuInput", menuInput);
        game.BindNativeBattleInputCommands();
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
        var connections = Field<ClientConnectionGlobals>("_connections");

        // 요새 이름을 정하고 메타 상태로 들어가도록 예약한다.
        void EnterMeta()
        {
            Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
        }

        // 1) Host Zone 설치 실패(잘못된 포트 70000): 부분 실패 접두·미반납 Zone 보존·반제품 Runtime 회수·7/8 미합성을 검증한다.
        EnterMeta();
        NativeBattleSource hostSource = connections.PacketSources.Resolve(game.EnsureNativeMetaTransport().Udp.Connection(12)!)!;
        byte[] zone = new byte[86];
        zone[14] = 1;
        zone[20] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(16), 0x11223344);
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(4), 0x89abcdef);
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(10), 0x12345678);
        Encoding.Latin1.GetBytes("Player\0").CopyTo(zone, 24);
        uint zoneToken = local.ZonePackets.Adopt(zone);
        startup.Configuration.SetInt("gameServerPort", 70000);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
        local.ZonePending.Value = 1;
        gameplay.Subscribers!.MySubscriber.Value = 0x11223344;
        byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
        Array.Clear(handle);
        Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
        game.DispatchOwnedNativeBattleStart(hostSource, false);

        var zoneFailure = Assert.Throws<TargetInvocationException>(() => Init("PrepareNativeFrameInput"));
        Assert.IsType<ArgumentOutOfRangeException>(zoneFailure.InnerException);
        Assert.False(game.NativeLoadingActive);
        Assert.False(game.NativeMissionLoadingOpen());
        Assert.Equal(0u, windows.State.TransientSerial);
        Assert.True(surface.Storage.OwnerMode.Battle);
        Assert.True(surface.Storage.Links.Battle);
        Assert.False(gameplay.Borrowed());
        Assert.False(surface.Storage.Borrowed());
        Assert.False(game.NativeBattleStartPending());
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span));
        Assert.Same(zone, local.ZonePackets.Acquire(zoneToken));
        local.ZonePackets.Release(zoneToken);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x80..], 0);

        // 후속 프레임이 남은 7/8 예약을 합성하지 않고 무해하게 통과한다.
        Init("PrepareNativeFrameInput");
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.False(gameplay.Borrowed());

        // 2) LanClient 즉시 State8 접속 실패(공인 IP 8.8.8.8 거부): 즉시8·반제품 Runtime·Source가 남지 않는다.
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        int port = ((IPEndPoint)server.LocalEndpoint).Port;
        startup.Configuration.SetInt("gameServerPort", OperatingSystem.IsWindows() ? port : FreePort()); // Linux는 루프백에 묶인 포트를 전체 주소로 다시 열 수 없다.
        EnterMeta();
        NativeBattleSource connectFailSource = connections.PacketSources.Resolve(game.EnsureNativeMetaTransport().Udp.Connection(12)!)!;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
        Span<byte> badAddr = state.Next.Span.Slice(0x54, 20);
        badAddr.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(badAddr, 2);
        badAddr[2] = 0x1a; badAddr[3] = 0x8f;
        badAddr[4] = 8; badAddr[5] = 8; badAddr[6] = 8; badAddr[7] = 8;
        badAddr[16] = 0x10;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x7c..], 6799);
        local.ZonePending.Value = 0;
        game.DispatchOwnedNativeBattleStart(connectFailSource, false);

        var connectFailure = Assert.Throws<TargetInvocationException>(() => Init("PrepareNativeFrameInput"));
        Assert.True(connectFailure.InnerException is ArgumentException, connectFailure.InnerException?.ToString());
        Assert.False(game.NativeLoadingActive);
        Assert.False(game.NativeMissionLoadingOpen());
        Assert.False(gameplay.Borrowed());
        Assert.False(surface.Storage.Borrowed());
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span));

        // 3) State9 연결 대기 중 사용자 중단(LeaveBattle,3): State6 복귀 뒤 Fort 세션으로 안전 전환한다.
        EnterMeta();
        NativeBattleSource abortSource = connections.PacketSources.Resolve(game.EnsureNativeMetaTransport().Udp.Connection(12)!)!;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
        Span<byte> goodAddr = state.Next.Span.Slice(0x54, 20);
        goodAddr.Clear();
        BinaryPrimitives.WriteUInt16LittleEndian(goodAddr, 2);
        goodAddr[2] = (byte)(port >> 8); goodAddr[3] = (byte)port;
        IPAddress.Loopback.GetAddressBytes().CopyTo(goodAddr.Slice(4, 4));
        goodAddr[16] = 0x10;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x7c..], unchecked((uint)port));
        game.DispatchOwnedNativeBattleStart(abortSource, false);

        Init("PrepareNativeFrameInput");
        Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.True(game.NativeLoadingActive);
        HostSession abortSession = gameplay.RequireSession();

        Assert.False(menuInput.Dispatch(new InputEvent(RawBattleLeave.LeaveBattleCommand, 3, 3)));
        Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Init("PrepareNativeFrameInput");
        Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.False(game.NativeLoadingActive);
        Assert.NotSame(abortSession, gameplay.RequireSession());
        Assert.True(abortSession.PlayerRecordViewsReleased);
    }

    /// <summary>b3f2: 같은 Game에서 실패/만료/중단 뒤 State7→8을 여러 번 재진입해도 이전 Session·수송·Source 대여가 남지 않는다.</summary>
    /// <remarks>2026-12-06 1.811 H-1f3a3b3f2 검증용으로 추가했다.</remarks>
    [Fact]
    public void FrameReentersNaturalState7To8MultipleTimesWithoutSessionOrSourceLeaks()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        startup.Configuration.SetInt("intro", 1);
        startup.Configuration.SetInt("WelcomeGiven", 1);
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);

        var input = new InputQueue();
        var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        ClientConnectionGlobals connections;
        MetaConnectionTransport metaTransport;
        CompositeMissionTransport firstTransport;
        CompositeMissionTransport secondTransport;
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
            Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
            game.BindNativeBattleInputCommands();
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

            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            var local = Field<ClientLocalStateGlobals>("_localState");
            var state = local.State;
            ClientPlayerRuntime.Initialize(gameplay);
            using var discovery = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            discovery.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            discovery.Bind(new IPEndPoint(IPAddress.Any, 0));
            Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)discovery.LocalEndPoint!).Port;
            connections = Field<ClientConnectionGlobals>("_connections");

            // 요새 이름을 정하고 메타 상태로 들어가도록 예약한다.
            void EnterMeta()
            {
                Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
                BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
                BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
                Init("PrepareNativeFrameInput");
            }

            // 1차 진입: State9 만료 → State3 메뉴 복귀 뒤 이전 Session과 수송 대여를 반납한다.
            using var deadServer = new TcpListener(IPAddress.Loopback, 0);
            deadServer.Start();
            int deadPort = ((IPEndPoint)deadServer.LocalEndpoint).Port;
            EnterMeta();
            metaTransport = game.EnsureNativeMetaTransport();
            NativeBattleSource firstSource = connections.PacketSources.Resolve(metaTransport.Udp.Connection(12)!)!;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], 0);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
            Span<byte> addr = state.Next.Span.Slice(0x54, 20);
            addr.Clear();
            BinaryPrimitives.WriteUInt16LittleEndian(addr, 2);
            addr[2] = (byte)(deadPort >> 8); addr[3] = (byte)deadPort;
            IPAddress.Loopback.GetAddressBytes().CopyTo(addr.Slice(4, 4));
            addr[16] = 0x10;
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x7c..], unchecked((uint)deadPort));
            local.ZonePending.Value = 0;
            gameplay.Subscribers!.MySubscriber.Value = 0x11223344;
            byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(handle);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
            game.DispatchOwnedNativeBattleStart(firstSource, false);

            Init("PrepareNativeFrameInput");
            HostSession firstSession = gameplay.RequireSession();
            firstTransport = firstSession.CampaignTransport.Transport;
            local.ConnectEnd.Value = surface.WallSeconds() - 1.0;
            Init("PrepareNativeFrameInput");
            Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            Init("PrepareNativeFrameInput");
            Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.False(gameplay.Borrowed());
            Assert.True(firstSession.PlayerRecordViewsReleased);
            Assert.True(firstTransport.Released);

            // 2차 진입: 같은 Game/메타에서 호스트 Zone(동적 포트 0)으로 재진입해 State14까지 도달한다.
            startup.Configuration.SetInt("gameServerPort", 0);
            EnterMeta();
            NativeBattleSource secondSource = connections.PacketSources.Resolve(metaTransport.Udp.Connection(12)!)!;
            byte[] zone = new byte[86];
            zone[14] = 1; zone[20] = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(16), 0x11223344);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(4), 0x89abcdef);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(10), 0x12345678);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(zone, 24);
            uint zoneToken = local.ZonePackets.Adopt(zone);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
            local.ZonePending.Value = 1;
            game.DispatchOwnedNativeBattleStart(secondSource, false);

            Init("PrepareNativeFrameInput");
            HostSession secondSession = gameplay.RequireSession();
            Assert.NotSame(firstSession, secondSession);
            secondTransport = secondSession.CampaignTransport.Transport;
            Assert.NotSame(firstTransport, secondTransport);
            Assert.Equal(CompositeTransportRole.LanHost, secondTransport.Role);

            Init("PrepareNativeFrameInput");
            Assert.Equal(14u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.True(secondSession.LocalConnectionReady());
        }
        finally
        {
            game.Dispose();
        }

        Assert.True(firstTransport.Released);
        Assert.True(secondTransport.Released);
        Assert.True(metaTransport.Released);
        Assert.All(connections.Registry.Cleanup().Transceivers, token => Assert.Equal(0u, token));
        Assert.All(connections.Registry.Cleanup().Pending, token => Assert.Equal(0u, token));
    }

    /// <summary>1b 현재7 동기 진입이 실제 LanClient 월드와 즉시8 TCP 접속을 시작한다.</summary>
    /// <remarks>2026-12-07 1.812 H-1f3a3b4(b4) 검증용으로 추가했다. ReceivePeer가 쓴 현재 블록 그대로 Dispatch(true)하면 같은 설치 본체가 Phase8·Next9·LanClient·PlayerKnown·Server거짓을 만든다.</remarks>
    [Fact]
    public void DirectPeerState7InstallsLanClientWorldAndConnects()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        int port = ((IPEndPoint)server.LocalEndpoint).Port;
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
            Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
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
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
            var connections = Field<ClientConnectionGlobals>("_connections");
            var transport = game.EnsureNativeMetaTransport();
            NativeBattleSource source = connections.PacketSources.Resolve(transport.Udp.Connection(12)!)!;
            // 1b가 쓴 현재 블록 그대로 텍스트 주소(40바이트 문자열)로 동기 진입한다.
            Span<byte> currentText = state.Current.Span.Slice(0x54, 40);
            currentText.Clear();
            Encoding.Latin1.GetBytes("127.0.0.1\0").CopyTo(currentText);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x7c..], unchecked((uint)port));
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x80..], 0);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x84..], 0);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 0);
            local.ZonePending.Value = 0;
            byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(handle);
            Encoding.Latin1.GetBytes("Direct\0").CopyTo(handle, 0);
            game.DispatchOwnedNativeBattleStart(source, true);
            Assert.False(game.NativeBattleStartPending());
            Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
            HostSession battle = gameplay.RequireSession();
            Assert.True(battle.NativeLoaded);
            Assert.True(battle.HasGeneralBattleLogin);
            Assert.Equal(CompositeTransportRole.LanClient, battle.CampaignTransport.Transport.Role);
            Assert.False(gameplay.Authority.Server);
            // 빌린 배송 참조는 설치 뒤 반납되며 같은 전송 대여가 남지 않는다.
            Assert.Throws<ObjectDisposedException>(() => { _ = source.Device; });
            var tcp = battle.CampaignTransport.Transport.SharedNetwork().Tcp;
            Assert.True(tcp is not null && (server.Pending() || tcp.HasConnection(9)), "1b 동기 진입의 실제 TCP9 접속 없음");
            if (server.Pending()) { using var accepted = server.AcceptTcpClient(); Assert.True(accepted.Connected); }
        }
        finally
        {
            game.Dispose();
        }
    }

    /// <summary>1b 동기 진입 실패가 같은 반납(진행 창·로딩 구간·미완성 대여 회수)과 Source 반납을 지킨다.</summary>
    /// <remarks>2026-12-07 1.812 H-1f3a3b4(b4) 검증용으로 추가했다. 빈 사용자 이름으로 세션 조립을 실패시키고 1.733의 Source 반납과 1.811의 반제품 회수를 확인한다.</remarks>
    [Fact]
    public void DirectPeerState7FailureReleasesSourceAndRetiresWorld()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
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
            Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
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
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
            var connections = Field<ClientConnectionGlobals>("_connections");
            var transport = game.EnsureNativeMetaTransport();
            NativeBattleSource source = connections.PacketSources.Resolve(transport.Udp.Connection(12)!)!;
            Span<byte> currentText = state.Current.Span.Slice(0x54, 40);
            currentText.Clear();
            Encoding.Latin1.GetBytes("127.0.0.1\0").CopyTo(currentText);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 7);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x7c..], 6799);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x80..], 0);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x84..], 0);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 0);
            local.ZonePending.Value = 0;
            // 빈 사용자 이름으로 세션 조립을 실패시킨다.
            byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(handle);
            var failure = Assert.Throws<InvalidOperationException>(() => game.DispatchOwnedNativeBattleStart(source, true));
            Assert.Contains("사용자 이름", failure.Message);
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span));
            Assert.Throws<ObjectDisposedException>(() => { _ = source.Device; });
            Assert.False(game.NativeLoadingActive);
        }
        finally
        {
            game.Dispose();
        }
    }

    /// <summary>실제 1b 패킷 수신이 같은 Game에서 동기 월드 진입까지 잇는다.</summary>
    /// <remarks>2026-12-07 1.812 H-1f3a3b4(b4) 검증용으로 추가했다. 실제 TCP 연결의 Source로 받은 38바이트 상대 패킷이 ReceivePeer→Run→동기 설치로 Phase8·Next9를 만든다.</remarks>
    [Fact]
    public void RealPacket1bViaDispatchInstallsWorldSynchronously()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        int port = ((IPEndPoint)server.LocalEndpoint).Port;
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
            Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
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
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19);
            BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
            Init("PrepareNativeFrameInput");
            var connections = Field<ClientConnectionGlobals>("_connections");
            var transport = game.EnsureNativeMetaTransport();
            var udpConnection = transport.Udp.Connection(12)!;
            byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
            Array.Clear(handle);
            Encoding.Latin1.GetBytes("Packet\0").CopyTo(handle, 0);
            byte[] packet = new byte[38];
            packet[1] = 0x1b;
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), 0x11223344);
            Encoding.Latin1.GetBytes("127.0.0.1\0").CopyTo(packet.AsSpan(8));
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x7c..], 0);
            // 게임 포트는 로그인 tail이 아닌 패킷 이전 값으로 State8에 쓴다.
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x7c..], unchecked((uint)port));
            // 패킷 분배기가 실제 연결의 Source로 동기 설치까지 잇는다.
            game.PacketDispatch.InvokeDirect(0x1b, 9, udpConnection, packet);
            Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            Assert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
            HostSession battle = gameplay.RequireSession();
            Assert.Equal(CompositeTransportRole.LanClient, battle.CampaignTransport.Transport.Role);
            if (server.Pending()) { using var accepted = server.AcceptTcpClient(); Assert.True(accepted.Connected); }
        }
        finally
        {
            game.Dispose();
        }
    }

    /// <summary>지금 비어 있는 로컬 TCP 포트 번호를 고른다.</summary>
    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0); probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}
