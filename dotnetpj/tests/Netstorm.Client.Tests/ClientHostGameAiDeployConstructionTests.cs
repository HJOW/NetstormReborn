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

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientHostGameAiDeployConstructionTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>R6-G3 배치 건설 본체의 제품 결선을 검사한다. 배치 송신 직전 PrepareConstruction 대응과 권한 갈래 판정을 고정한다.
/// 근거: cpppj RawCampaignSession.cpp 2714~2726행 PrepareConstruction·2889행 deployment request와 RawAiDeployment.cpp 62~64행 권한 분기.
/// 2026-12-13 R6-G3에서 추가했다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientHostGameAiDeployConstructionTests
{
    /// <summary>일반 전투 State7 진입으로 제품 세션과 하네스 장치를 함께 돌려준다. 같은 하네스는 ClientHostGameDaisSessionEntryGameTests의 진입부를 따른다.</summary>
    private static (EditorTempRoot Temp, ClientHostGame Game, HostSession Battle, ClientSurfaceGlobals Surface) PrepareGeneralBattleSession()
    {
        // DN-ISO-1a에서 격리를 추가했다. 실제 사용자 폴더 대신 임시 폴더에 !state.dat를 쓰게 한다.
        var temp = new EditorTempRoot(isolateUserData: true);
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; temp.Seed("d/" + fortName + ".fort", fort);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        startup.Configuration.SetInt("tracelevel", 29);
        // 다른 실행과 고정 포트를 공유하지 않되 실제 TCP 리스너는 그대로 연다.
        startup.Configuration.SetInt("gameServerPort", 0);
        using var diagnostics = new MemoryStream();
        var input = new InputQueue(); var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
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
        byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
        Array.Clear(handle); Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
        game.DispatchOwnedNativeBattleStart(source, false);
        Init("PrepareNativeFrameInput");
        HostSession battle = gameplay.RequireSession();
        Assert.True(battle.NativeLoaded);
        Assert.True(battle.CampaignTransport.Transport.SharedNetwork().Tcp.IsListening());
        Assert.NotEqual(0u, battle.CampaignTransport.Transport.SharedNetwork().Tcp.ListeningPort());
        return (temp, game, battle, surface);
    }

    /// <summary>배치 송신은 요청 본체 앞에서 현재 역할을 새로고침한다. 원문 배치 직전 PrepareConstruction 대응이다.</summary>
    [Fact]
    public void DeploySendRefreshesRequestPatternsFromLiveLinks()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            ClientSurfaceGlobals surface = prepared.Surface;
            surface.Storage.Links.BridgeType = 99u;
            surface.Storage.Links.IslandType = 100u;
            var invalid = new ConstructionConfirmRequest(9999, 0, 0, 1, 0, 0, 0, 0, 0, 0);
            var error = Assert.Throws<ArgumentOutOfRangeException>(() => battle.SendAiDeployRequest(invalid));
            Assert.Contains("건설 요청 타입/좌표", error.Message);
            uint[] live = surface.Construction.FailureWorld().PatternTypes.ToArray();
            Assert.Equal(99u, live[1]);
            Assert.Equal(100u, live[2]);
            Assert.Equal(live, battle.WorldConstructionRequestState.PatternTypes);
        }
    }

    /// <summary>제품 전투 세션은 서버 권한이므로 전개가 요청 갈래에 닿는다. R6 건설 본체 범위이며 R11 수송에는 닿지 않는다.</summary>
    [Fact]
    public void ProductBattleSessionKeepsServerAuthority()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            Assert.True(prepared.Battle.Gameplay.Authority.Server);
        }
    }
}
