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
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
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
        Assert.NotEqual(0u, battle.WorldProductionDeck.Get(1));
        Assert.True(surface.Storage.OwnerMode.Battle);
        Assert.False(surface.Storage.OwnerMode.Fort);
        Assert.False(surface.Storage.OwnerMode.Challenge);
        Assert.Equal(1u, gameplay.Player.PlayerKnown);
        Assert.True(gameplay.Authority.Server);
        Assert.Equal(1u, gameplay.Player.BattleOwner);
        // 실제 63h 재접속 수신: owner1 subscriber를 맞추고 현재 World의 실제 SID를 정리·환급·파괴한다.
        var records = gameplay.PlayerRecords.Records;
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
        const string fortName = "KQ98";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        using var diagnostics = new MemoryStream();
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        game.NativeOptions.Trace.Log.Stream = diagnostics;
        startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
        game.NativeOptions.Window.LogicalWidth = 1024; game.NativeOptions.Window.LogicalHeight = 768;
        game.NativeOptions.Window.PresentWidth = 1024; game.NativeOptions.Window.PresentHeight = 768;
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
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
}
