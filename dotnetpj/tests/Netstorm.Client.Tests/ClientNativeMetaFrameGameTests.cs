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

// 실제 Game 프레임에서 메타 표시 출력기를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 State19 진입 뒤 자연 프레임이 섬 Rig를 진행하고 메타 월드를 그리는지 확인한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaFrameGameTests
{
    /// <summary>자연 프레임 호출이 부착된 Rig를 진행하고 메타 수집·제출·그리기를 실행한다.</summary>
    [Fact]
    public void NaturalFrameTicksAttachedRigAndRendersMetaWorld()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        // 메뉴 검색 시험에 쓰는 요새 이름이다.
        const string fortName = "BC1Menu";
        byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; temp.Seed("d/" + fortName + ".fort", fort);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        // 창 없는 검사에서도 현재 설정과 실제 논리·표시 크기를 일치시켜 OS 창 이동 분기를 선택하지 않는다.
        startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
        game.NativeOptions.Window.LogicalWidth = 1024; game.NativeOptions.Window.LogicalHeight = 768;
        game.NativeOptions.Window.PresentWidth = 1024; game.NativeOptions.Window.PresentHeight = 768;
        // 현재 Game의 같은 장기 소유자를 조회한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 시험에서 준비한 실제 장치를 Game 소유자에 설치한다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        // 제품의 실제 초기화 위치를 호출한다.
        void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Init("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        Set("_mainMenu", menu); var strings = Field<ScriptStringRing>("_scriptStrings"); var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
        Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); menus.BindInput(input, _ => { }, (_, _) => { });
        // 일반 피해의 Tell과 경고도 같은 실제 메뉴/HTML 장치에 연결한다.
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
        Init("InitializeNativeWarningMessages");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var colors = game.ColorSortInput; colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
        colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
        Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
        Init("InitializeNativeChatEditing"); Init("InitializeNativeChatGeometry");
        game.BindNativeMapView(() => menu.CurrentMapView); Init("PrepareNativeRenderer"); Init("InitializeNativeGumpForms"); Init("InitializeNativeTextPictures"); Init("InitializeNativeProductionContext"); Init("InitializeNativeChatWindows"); Init("InitializeNativeMinimap"); Init("InitializeNativeHudDock"); Init("InitializeNativeUberRoot"); Init("InstallClientPacketDispatch");
        Init("InitializeNativeObjectHints"); Init("InitializeNativeFloatingSp");
        var resources = Field<ClientStateResources>("_stateResources");
        var audio = new HostMissionAudio(startup, () => 1, resources.Music); audio.PushMute(); Set("_missionAudio", audio); Init("BindNativeSceneMusic");
        var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
        Set("_editor", editor); Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
        var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var state = Field<ClientLocalStateGlobals>("_localState").State; ClientPlayerRuntime.Initialize(gameplay);
        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); listener.Bind(new IPEndPoint(IPAddress.Any, 0));
        Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");
        Assert.True(surface.Storage.OwnerMode.Challenge); Assert.Same(gameplay.RequireSession(), Field<HostMissionRuntime>("_missionRuntime").Session);
        Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        // 파괴 전 실제 참가자 섬에 Rig를 부착한다.
        var challenge = Field<ClientChallengeGlobals>("_challenge");
        int sid = surface.Storage.CreateAsset(challenge.ParticipantType, 2); Assert.NotEqual(0, sid);
        NativeIslandRig rig = game.AcquireNativeIslandRig((uint)sid, 12f, 0);
        Assert.Same(rig, surface.Processes.Host().FromForm(rig.Form()));
        // 원본 전투 입장(같은 실제 Rig의 목표·지연·유지)과 같이 입장시킨다.
        NativeIslandRigFactory.EnterBattle(rig, 0);
        // 같은 실제 프레임의 진행 표시를 지우고 자연 입력을 먼저 폴링한다.
        surface.Storage.Pool.AllocatedBytes(sid)[0x23] = 0;
        Init("PrepareNativeFrameInput");
        // 제품의 실제 자연 프레임(카메라·연소·Kernel·적용·수집·제출)을 실행한다.
        HostSession session = gameplay.RequireSession();
        typeof(ClientHostGame).GetMethod("RunNativeWorldFrame", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, [session]);
        // 같은 공유 Kernel의 진행이 Rig를 움직이고 월드가 같은 세션에 남는다.
        Assert.Equal(30, surface.Storage.Pool.AllocatedBytes(sid)[0x23]);
        Assert.Same(rig, surface.Processes.Host().FromForm(rig.Form()));
        Assert.Same(session, gameplay.RequireSession());
        Assert.True(surface.Storage.OwnerMode.Challenge);
    }

    /// <summary>자연 프레임의 카메라 게시가 같은 표면 표시에 현재 값을 전달한다.</summary>
    [Fact]
    public void NaturalFramePublishesMovedCameraToMetaSurface()
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        // 메뉴 검색 시험에 쓰는 요새 이름이다.
        const string fortName = "BC1Menu";
        byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; temp.Seed("d/" + fortName + ".fort", fort);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        // 창 없는 검사에서도 현재 설정과 실제 논리·표시 크기를 일치시켜 OS 창 이동 분기를 선택하지 않는다.
        startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
        game.NativeOptions.Window.LogicalWidth = 1024; game.NativeOptions.Window.LogicalHeight = 768;
        game.NativeOptions.Window.PresentWidth = 1024; game.NativeOptions.Window.PresentHeight = 768;
        // 현재 Game의 같은 장기 소유자를 조회한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 시험에서 준비한 실제 장치를 Game 소유자에 설치한다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        // 제품의 실제 초기화 위치를 호출한다.
        void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Init("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        Set("_mainMenu", menu); var strings = Field<ScriptStringRing>("_scriptStrings"); var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
        Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); menus.BindInput(input, _ => { }, (_, _) => { });
        // 일반 피해의 Tell과 경고도 같은 실제 메뉴/HTML 장치에 연결한다.
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
        Init("InitializeNativeWarningMessages");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var colors = game.ColorSortInput; colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
        colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
        Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
        Init("InitializeNativeChatEditing"); Init("InitializeNativeChatGeometry");
        game.BindNativeMapView(() => menu.CurrentMapView); Init("PrepareNativeRenderer"); Init("InitializeNativeGumpForms"); Init("InitializeNativeTextPictures"); Init("InitializeNativeProductionContext"); Init("InitializeNativeChatWindows"); Init("InitializeNativeMinimap"); Init("InitializeNativeHudDock"); Init("InitializeNativeUberRoot"); Init("InstallClientPacketDispatch");
        Init("InitializeNativeObjectHints"); Init("InitializeNativeFloatingSp");
        var resources = Field<ClientStateResources>("_stateResources");
        var audio = new HostMissionAudio(startup, () => 1, resources.Music); audio.PushMute(); Set("_missionAudio", audio); Init("BindNativeSceneMusic");
        var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
        Set("_editor", editor); Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
        var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var state = Field<ClientLocalStateGlobals>("_localState").State; ClientPlayerRuntime.Initialize(gameplay);
        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); listener.Bind(new IPEndPoint(IPAddress.Any, 0));
        Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");
        Assert.True(surface.Storage.OwnerMode.Challenge);
        // 이동한 카메라를 같은 메타 표시 장치에 게시하면 현재 표면 뷰가 바뀐다.
        // 원문 커밋의 커서 잠금 관문은 거치지 않는다(같은 장치의 자연 호출 위치와 같다).
        gameplay.Camera.Snapshot.Pixels[0] = 111;
        gameplay.Camera.Snapshot.Pixels[1] = 222;
        HostSession session = gameplay.RequireSession();
        game.PublishNativeMetaCameraWorldView(session);
        var configured = surface.Storage.CurrentDisplayView();
        Assert.Equal(111, configured.CameraX);
        Assert.Equal(222, configured.CameraY);
    }
}
