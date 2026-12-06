using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Net;

namespace Netstorm.Client.Tests;

// 세션별 수송 바인딩의 원본 분기를 실제 Game 경로로 고정한다.
[Collection("ErrorLogSerial")]
public sealed class ClientSessionTransportBindingGameTests
{
    /// <summary>메타 World 세션은 캠페인 수송을 바인딩하지 않고 게임 메타 전송을 공유한다.</summary>
    /// <remarks>2026-12-07 1.814 H-1f3a2(b5 나머지) 검증용으로 추가했다. 원본은 전투(LAN·미션) 세션에만 BindConnectionTransport를 호출하고 메타·Editor 세션에는 호출하지 않는다(cpppj UberLan.inc:116·UberGump.cpp:1230). 메뉴→19→34→35 자연 진입으로 만든 메타 세션에 수송이 없음을 고정해 잘못된 1.611 호출자 추가를 막는다.</remarks>
    [Fact]
    public void MetaWorldSessionHasNoCampaignTransportAndSharesGameMetaTransport()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        startup.Configuration.SetInt("SCREENW", 1024);
        startup.Configuration.SetInt("SCREENH", 768);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        const string fortName = "BC1Menu";
        temp.Seed("d/" + fortName + ".fort", startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!);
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
            // 실제 메뉴 클릭→Tick→예약→프레임 Poll로 메타 World까지 자연 진입한다.
            ScreenPoint center = menu.ControlPoint("Multiplayer")!.Value;
            Assert.NotEqual(0u, menu.Route(new(InputCode.LeftButton, center.X, center.Y)));
            Assert.NotEqual(0u, menu.Route(new(InputCode.LeftButton | InputCode.Release, center.X, center.Y)));
            menuInput.Tick();
            Init("PrepareNativeFrameInput");
            Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
            HostSession session = gameplay.RequireSession();
            Assert.True(ReferenceEquals(session, Field<HostMissionRuntime>("_missionRuntime").Session));
            // 메타 세션은 캠페인 수송을 바인딩하지 않는다(원본에 호출자가 없다).
            Assert.False(session.HasCampaignTransport);
            // 대신 같은 Game의 메타 전송이 살아 있어 메타 패킷의 실제 차량이 된다.
            var meta = (MetaConnectionTransport?)typeof(ClientHostGame).GetField("_nativeMetaTransport", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
            Assert.NotNull(meta);
            Assert.False(meta.Released);
        }
        finally
        {
            game.Dispose();
        }
    }
}
