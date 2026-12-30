using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Net;

// State19의 메타 World가 현재 Client 물리를 인계받는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/UberMeta.inc의 메타 World 준비와 실제 수송 경계다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaWorldGameTests
{
    /// <summary>현재 Player·Core·표면을 유지해 실제 메타 전투를 만들고 Session을 반납한다.</summary>
    // 루프백 I/O 뒤에도 SDL 창을 생성한 스레드에서 조회·반납한다.
    [Fact]
    public void PreparedWorldAdoptsCurrentOwnersAndReceivesBattle() => SdlGameTestThread.Run(async () =>
    {
        using var temp = new EditorTempRoot(); Directory.CreateDirectory(temp.Source);
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var input = new InputQueue(); var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        // 같은 Game의 실제 장기 소유자와 초기화 위치만 선택한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임의 비공개 초기화 메서드를 이름으로 부른다.
        void Initialize(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        try
        {
            Initialize("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            typeof(ClientHostGame).GetField("_mainMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, menu);
            var strings = Field<ScriptStringRing>("_scriptStrings"); var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { }); menus.BindInput(input, _ => { }, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
            // 게임의 비공개 필드에 값을 넣는다.
            void SetField(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
            SetField("_htmlWindows", windows); SetField("_htmlText", text); SetField("_htmlMenus", menus); SetField("_htmlFactory", factory);
            game.BindNativeMapView(() => menu.CurrentMapView); Initialize("PrepareNativeRenderer");
            var resources = Field<ClientStateResources>("_stateResources");
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
            var editor = new HostEditorSelection(startup, Field<ScriptStringRing>("_scriptStrings"), _ => { }, workspace: workspace,
                sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            typeof(ClientHostGame).GetField("_editor", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, editor);
            var gameplay = Field<ClientGameplayGlobals>("_gameplay"); var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var local = Field<ClientLocalStateGlobals>("_localState"); var challenge = Field<ClientChallengeGlobals>("_challenge");
            ClientPlayerRuntime.Initialize(gameplay); surface.Storage.OwnerMode.Challenge = true; Assert.True(challenge.Prepare());
            gameplay.CoreData.Select(gameplay.Player, 1, 1, 1); gameplay.Authority.Server = false;
            BinaryPrimitives.WriteUInt32LittleEndian(local.State.Current.Span, 19);
            gameplay.World.MissionPost = false; gameplay.World.Editor = 0;
            resources.Templates.Install(1, new FortTemplate(), "meta.fort"); var stream = resources.Templates.CreateSection(1, "CoreData");
            byte[] fortCore = [0xe8, 3, 33, 0, 7, 5, 0x21, 0x43, 0x65, 0x87]; resources.Templates.WriteSection(stream, fortCore);
            // 검사 전용 색표를 같은 실제 Game 소유자에 준비한다.
            var colors = game.ColorSortInput; colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
            byte[] players = gameplay.PlayerRecords.Records.ToArray(); Memory<byte> core = gameplay.CoreData.Current;
            game.BindNativeMetaStateHooks().LoadCore!(1, 0); var session = gameplay.RequireSession();
            var runtime = Field<HostMissionRuntime>("_missionRuntime"); Assert.Equal(fortCore, gameplay.CoreData.Cached());
            Assert.Same(session, gameplay.RequireSession()); Assert.Same(surface.Storage.Pool, session.Pool);
            Assert.Same(resources.Templates, session.Templates); Assert.True(core.Equals(gameplay.CoreData.Current));
            Assert.Equal(players, gameplay.PlayerRecords.Records.ToArray()); Assert.False(session.NativeLoaded);
            Assert.Same(session.Sp.TrackingOffsetCurrent, session.GameMenuTrackingOffset());
            uint offsetBefore = session.Sp.Offset; session.PrepareGameMenus();
            Assert.NotEqual(offsetBefore, session.Sp.Offset); Assert.False(session.NativeLoaded);
            var gameMenus = new GameMenuGameHooks(); session.BindGameMenuSession(gameMenus);
            Assert.Equal(1u, gameMenus.Global!(0x594fc8)); Assert.Equal(180, gameMenus.Player!(1).Length);
            local.HelpWord.Interpret("NetStorm Help");
            // 실제 상위 메뉴 예약이 다음 Tick에 현재 메타 세션의 가로 메뉴를 연다.
            var menuInput = new HostMenuInput(menu, windows, factory, input, strings, () => { }, game.DispatchNativeMainMenuCommand);
            menuInput.Post(new MainMenuAction("Menu", "GaMe")); Assert.False(game.NativeGameMenuOpen());
            menuInput.Tick(); Assert.True(game.NativeGameMenuOpen());
            uint gameMenu = menu.Tree.Create.Entries.Single(token => menu.Tree.Node(token)?.Serial == game.NativeGameMenuSerial);
            var gameMenuNode = Assert.IsType<MenuGumpNode>(menu.Tree.Node(gameMenu));
            Assert.Equal(menu.Tree.Create.Entries[0], gameMenuNode.Parent); Assert.Equal(gameMenuNode.Serial, game.NativeGameMenuSerial);
            Assert.False(session.NativeLoaded); menu.Tree.Lifetime.Kill(gameMenu); menu.Tree.Lifetime.Cleanup();
            Assert.True(game.DispatchNativeGameMenuEscape(new InputEvent(0x1b, 0, 0))); Assert.True(game.NativeGameMenuOpen());
            Assert.True(game.DispatchNativeGameMenuEscape(new InputEvent(0x1b, 0, 0))); Assert.False(game.NativeGameMenuOpen());
            menus.OpenAttached(() =>
            {
                menus.Widgets.BeginVertical(); menus.Controls.AddText("Other"u8, 0x02000095);
                uint popup = menus.Menu.TakeCurrent(); menus.Widgets.Attach(popup, 0, 0, menus.MenuRoot, 0); return popup;
            }, () => { }, false);
            Assert.True(game.DispatchNativeGameMenuEscape(new InputEvent(0x1b, 0, 0))); Assert.True(game.NativeGameMenuOpen());
            Assert.True(game.DispatchNativeGameMenuEscape(new InputEvent(0x1b, 0, 0))); Assert.False(game.NativeGameMenuOpen());
            // State28도 부르는 현재 메타 카메라 초기화가 같은 Renderer에 즉시 반영된다.
            gameplay.Camera.Target.Limits[0] = 2048; gameplay.Camera.Target.Limits[1] = 1024;
            gameplay.Camera.Target.Zoom = 32768; game.ResetNativeMetaCamera();
            Assert.Equal(gameplay.Camera.Target.Pixels, gameplay.Camera.RendererView.Pixels);
            Assert.Equal(32768u, gameplay.Camera.RendererView.Zoom);
            // 같은 메타 Session의 즉시 카메라가 실제 현재 Renderer와 화면을 사용한다.
            typeof(ClientHostGame).GetMethod("ConfigureMissionCameraViewport", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, [session]);
            gameplay.Camera.Target.Pixels[0] = 16; session.CommitCameraNow();
            Assert.Equal(16, gameplay.Camera.RendererView.Pixels[0]);
            // 같은 현재 메타 모드와 Game의 실제 표면에 카메라를 전달한다.
            game.PublishNativeMetaCameraWorldView(session);
            // 제품 프레임의 기존 카메라 진입점도 메타 표면을 선택하며 미션 연소를 요구하지 않는다.
            typeof(ClientHostGame).GetMethod("PublishNativeCameraWorldView", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, [session]);
            Assert.Equal(gameplay.Camera.Snapshot.Pixels[0], surface.Storage.CurrentDisplayView().CameraX);
            surface.Storage.OwnerMode.Challenge = false;
            Assert.Throws<InvalidOperationException>(() => game.PublishNativeMetaCameraWorldView(session));
            surface.Storage.OwnerMode.Challenge = true;
            // State19 Core 장치가 같은 Session에 실제 표시기를 준비했다.
            Assert.NotNull(Field<object>("_worldSprites"));
            // 실제 제품 월드 프레임도 미션 전용 연소 장치 없이 같은 메타 Session을 진행한다.
            typeof(ClientHostGame).GetMethod("RunNativeWorldFrame", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, [session]);
            _ = session.CollectWorldDrawing(new ScreenRect(0, 0, 640, 480));
            // 준비된 현재 메타 World에서 로그인 성공과 즉시 State29를 실제 프레임으로 실행한다.
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
            { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
            typeof(ClientHostGame).GetMethod("InstallClientPacketDefaults", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, [dispatch]);
            BinaryPrimitives.WriteUInt32LittleEndian(local.State.Current.Span, 0);
            BinaryPrimitives.WriteUInt32LittleEndian(local.State.Phase.Span[0x34..], 7);
            gameplay.GameServerPort.Value = 0; gameplay.Player.PlayerKnown = 1;
            // 운영체제가 할당한 TCP 포트의 실제 응답이 같은 Game의 State28에서 29로 진행한다.
            using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(new IPEndPoint(IPAddress.Loopback, 0)); listener.Listen(1);
            var metaTransport = game.EnsureNativeMetaTransport(); _ = game.BindOwnedNativeMetaConnectionHooks();
            Assert.True(metaTransport.Tcp.Connect("127.0.0.1", (uint)((IPEndPoint)listener.LocalEndPoint!).Port, 11));
            using var peer = await listener.AcceptAsync().WaitAsync(TimeSpan.FromSeconds(5));
            byte[] loginReply = new byte[13]; loginReply[0] = 1; loginReply[1] = 0x1d; loginReply[2] = 13;
            BinaryPrimitives.WriteUInt16LittleEndian(loginReply.AsSpan(4), 10); BinaryPrimitives.WriteUInt16LittleEndian(loginReply.AsSpan(6), 78);
            BinaryPrimitives.WriteUInt32LittleEndian(loginReply.AsSpan(8), 0x1234); loginReply[12] = 1;
            Assert.Equal(loginReply.Length, peer.Send(loginReply));
            var frame = typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.True(SpinWait.SpinUntil(() => { frame.Invoke(game, null); return BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span) == 29; }, TimeSpan.FromSeconds(5)));
            Assert.Equal(0x1234u, gameplay.Subscribers!.MySubscriber.Value);
            Assert.Same(session, gameplay.RequireSession());
            Assert.Equal(28u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Old.Span));
            Assert.Equal(29u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span));
            Assert.Equal(33u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
            Assert.Equal(7u, Field<ClientNsInfoGlobals>("_nsInfoGlobals").Zone.Value);
            Assert.Equal(1u, local.MetaConnected.Value);
            Assert.True(game.EnsureNativeMetaTransport().Tcp.IsListening());
            // 같은 세션의 로그인 거부는 실제 Tell 창과 즉시 State32 대기를 선택한다.
            BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 28);
            BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span[0x38..], 3);
            typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
            Assert.Same(session, gameplay.RequireSession());
            Assert.Equal(28u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Old.Span));
            Assert.Equal(32u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span));
            Assert.Equal(32u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
            uint dialog = menu.Tree.LifeState.CurrentDialog; Assert.NotEqual(0u, dialog);
            Assert.Equal(menu.Tree.Node(dialog)!.Serial, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span[0x3c..]));
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeMetaWorldDrawing(session));
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeMetaWorld());
            var transport = game.BindNativeCampaignTransport(session, runtime); gameplay.Authority.Server = true;
            transport.InternalTransport.RegisterLogin((_, _, _) => { }); transport.Serve(6799); transport.Connect(new byte[20], 6799);
            Assert.Equal(0, transport.Poll()); transport.Assign(-1, 1); gameplay.Authority.Server = false;
            byte[] packet = new byte[20]; packet[0] = 1; packet[1] = 0x23; packet[2] = 20; packet[4] = 2; packet[5] = 2;
            Assert.True(transport.Send(9, packet)); transport.Flush(); Assert.Equal(1, transport.Poll());
            uint sid = BinaryPrimitives.ReadUInt32LittleEndian(challenge.Battle(2).Span[0x20..]); Assert.NotEqual(0u, sid);
            Assert.Equal(challenge.BattleType, session.Pool.Slot((int)sid)[10]);
            // 같은 실제 전투 객체를 받은 뒤 제품의 현재 화면 수집·그리기 경로를 실행한다.
            game.NativeRenderer.InvalidateAll();
            typeof(ClientHostGame).GetMethod("RenderMissionWorldFrame", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
            session.DestroyWorldObject((int)sid, 0);
            transport.CloseRoom(); session.ReleasePlayerRecordViews();
            Assert.Throws<ObjectDisposedException>(session.GameMenuTrackingOffset); transport.Dispose();
        }
        finally { game.Dispose(); }
    });
}
