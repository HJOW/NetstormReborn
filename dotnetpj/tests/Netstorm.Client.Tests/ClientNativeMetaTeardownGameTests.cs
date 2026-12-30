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

// 실제 Game에서 메타 진입 뒤 파괴·반납을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 State19 진입 뒤 섬 Rig 부착과 전체 State 정리의 반납을 확인한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaTeardownGameTests
{
    /// <summary>메타 진입 뒤 섬 Rig 부착과 cleanup(0) 반납이 원문 순서로 실행된다.</summary>
    [Fact]
    public void TeardownReleasesRigAndSceneDevicesInOriginalOrder()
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
        // 같은 실제 표시·이름표·카메라 장치로 현재 메타 장면을 갱신한다.
        game.BuildNativeMetaScene();
        // 파괴 전 실제 참가자 섬에 Rig를 부착한다.
        var challenge = Field<ClientChallengeGlobals>("_challenge");
        int sid = surface.Storage.CreateAsset(challenge.ParticipantType, 2); Assert.NotEqual(0, sid);
        NativeIslandRig rig = game.AcquireNativeIslandRig((uint)sid, 12f, 0);
        Assert.Same(rig, surface.Processes.Host().FromForm(rig.Form()));
        // 전체 State 정리(원문 004b2df0: LeaveMetamap→ClearKernel→Gump 정리→Runtime 반납)를 실행한다.
        game.CleanupNativeWorld(0);
        // 같은 세션·Runtime·대여가 남지 않고 Rig 프로세스와 이름표 소유자가 반납된다.
        Assert.Null(typeof(ClientHostGame).GetField("_missionSession", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game));
        Assert.Null(typeof(ClientHostGame).GetField("_missionRuntime", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game));
        Assert.False(gameplay.Borrowed()); Assert.False(surface.Storage.Borrowed());
        Assert.Empty(Enumerable.Range(0, checked((int)surface.Kernel.Capacity() + 1)).Select(index => surface.Kernel.Get((uint)index)).OfType<NativeIslandRig>());
        Assert.Null(typeof(ClientHostGame).GetField("_nativeMetaSceneLabels", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game));
    }
}
