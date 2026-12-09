using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Scripting;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;
using MissionScript = Netstorm.Client.Mission.MissionScript;

// 미션 Fort 로그인 상태 13의 제품 UI 결선을 검사하는 클래스다.
// 2026-12-08 1.949에서 R6 SL-9 (d) 상태 13 제품 결선용으로 추가했다.
// 근거: cpppj src/client/RawCampaignSessionLogin.inc 173~180행의 StateHooks다.
// 세션 묶음의 진행창·UI 모드·Fort 갱신을 제품 장치로 채우고 13에서 14로 전진한다.
namespace Netstorm.Client.Tests;

/// <summary>미션 Fort 상태 13 묶음에 제품 UI 3종을 채우는 결선을 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientHostGameMissionFortConnectedTests
{
    /// <summary>같은 장기 Client 장치·실제 수송·세션 결선을 묶는다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 두 구독자 DWORD다.</summary>
        public readonly ClientSubscriberGlobals Subscribers = new();

        /// <summary>같은 실제 Player/권한 소유자다.</summary>
        public readonly ClientGameplayGlobals Game;

        /// <summary>같은 실제 State 장기 주소다.</summary>
        public readonly ClientLocalStateGlobals Local;

        /// <summary>같은 실제 연결 장부다.</summary>
        public readonly ClientConnectionGlobals Connections;

        /// <summary>같은 실제 표면이다.</summary>
        public readonly ClientSurfaceGlobals Surface;

        /// <summary>창이 없어도 존재하는 실제 UI 슬롯이다.</summary>
        public readonly ClientChatWindowGlobals Chat = new();

        /// <summary>읽기 전용 보호 자산이다.</summary>
        public readonly GameFileSystem Assets;

        /// <summary>같은 장기 Client 장치와 실제 내부 수송을 만든다.</summary>
        public Scene()
        {
            var kernel = new Kernel();
            Game = new(Subscribers);
            Local = new(Game, new AmbientSoundState());
            Connections = new(Local);
            Surface = new(Game, new(Local), kernel, () => 1000);
            Game.PlayerRecords.Initialize((_, _) => { });
            string? data = GameDataLocator.FindDataDirectory();
            Assert.NotNull(data);
            Assets = GameFileSystem.Open(data);
        }

        /// <summary>실제 미션 선택자로 미션 세션을 같은 장기 물리에 빌린다.</summary>
        /// <param name="mission">고를 미션 이름이다.</param>
        /// <param name="storage">Runtime에 빌릴 실제 저장소다. 세션 풀과 같은 풀을 공유한다.</param>
        /// <returns>선택·Zone 설치 직전 세션이다.</returns>
        public HostSession NewSession(string mission, RawSurfaceStorage storage)
        {
            var defaults = new ConfigInterface(path => Assets.TryReadAllBytes(path));
            defaults.Configuration.Assign("missionSpec=\"d/{local.1}.english\"\nfortSpec=\"d/{local.1}.fort\"\n[END]\n");
            var script = new MissionScript(defaults, mission, string.Empty, path => Assets.TryReadAllBytes(path));
            var services = new HostSessionMissionFortServices
            {
                FileSelect = script.FortFileSelector(),
                FileLoad = new TemplateFileLoadHooks(),
            };
            string? data = GameDataLocator.FindDataDirectory();
            Assert.NotNull(data);
            var startup = new HostStartupScene(data);
            var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom(),
                pool: storage.Pool, sharedGameplay: Game, sharedConnections: Connections,
                missionFortServices: services);
            IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
            session.FillWorldFrames(definitions);
            RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
            byte[] shpRaw = startup.Files.ReadAllBytes("d/_shapes.shp");
            var shapes = TerrainDisplayShapes.Build(definitions, new Netstorm.Assets.ShapeDatabase(shpRaw));
            session.BuildTerrainPopDevices(table.Types, shapes);
            session.BuildFortObjectDevices(table.Types, session.WorldFrames);
            session.BuildIslandPostPopDevices(table.Types, session.WorldFrames);
            session.BuildPlayerWorldHooks();
            session.BuildTerrainBinding(table.Types, session.TerrainDiagnostics,
                new() { SetResidenceOwner = (_, _) => { }, Assertion = _ => { } });
            session.BindSpReseed(() => 0x12345678u);
            session.Sp.BindTrackingOffset(new IntBox());
            return session;
        }

        /// <summary>실제 내부 수송을 만든다.</summary>
        /// <returns>같은 Registry를 공유하는 실제 수송이다.</returns>
        public CompositeMissionTransport MakeTransport()
        {
            return ClientCampaignTransport.Make(Game, Connections, Surface, Chat, _ => { }, (_, _, _) => { },
                new() { WallSeconds = () => 100.0, FrameNumber = () => 100, Server = () => Game.Authority.Server, EraseStatus = (_, _) => { } },
                new ClientChallengeGlobals(), CompositeTransportRole.InternalMission, new OriginalGameClock(0), () => 100u, (_, _, _, _) => { }, null);
        }
    }

    /// <summary>제품 Game의 진행·메뉴·HTML 결선을 묶는다. 로딩 검사의 같은 소유자 구성을 쓴다.</summary>
    /// <param name="startup">실제 시작 파일 장치다.</param>
    /// <param name="screen">실제 후면 버퍼 화면이다.</param>
    /// <param name="input">실제 입력 큐다.</param>
    /// <returns>소유자를 주입한 제품 Game이다. 호출자가 반납한다.</returns>
    private static ClientHostGame NewGame(HostStartupScene startup, Screen screen, InputQueue input)
    {
        var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var strings = new ScriptStringRing();
        var windows = new HostHtmlWindows(menu, input, () => 42, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
        text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 42, _ => 0, _ => { });
        // 제품 Game과 공통 창 트리가 같은 소유자를 사용한다
        void Field(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        Field("_mainMenu", menu);
        Field("_htmlWindows", windows);
        Field("_htmlText", text);
        Field("_htmlMenus", menus);
        Field("_htmlFactory", factory);
        game.BindNativeMapView(() => menu.CurrentMapView);
        return game;
    }

    /// <summary>같은 세션의 로그인 단계를 지정한 값으로 둔다. 원문 단계 합성 없이 현재 값만 바꾼다.</summary>
    /// <param name="session">단계를 바꿀 실제 세션이다.</param>
    /// <param name="phase">지정할 실제 단계다.</param>
    private static void SetMissionFortPhase(HostSession session, uint phase)
    {
        // 내부 로그인 상태는 제품 시작 뒤에만 존재한다
        var login = (HostSessionMissionFortLogin?)typeof(HostSession).GetField("_missionFortLogin", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session);
        Assert.NotNull(login);
        login.Phase = phase;
    }

    /// <summary>실제 Zone 설치 훅 묶음을 만든다. Serve는 실제 내부 수송을 쓴다.</summary>
    /// <param name="transport">Serve할 실제 수송이다.</param>
    /// <returns>실제 설치 훅이다.</returns>
    private static LocalMissionZoneHooks ZoneHooks(CompositeMissionTransport transport)
    {
        return new LocalMissionZoneHooks
        {
            LoginTimeout = () => 30,
            Seconds = () => 100.0,
            StoreName = (_, _) => { },
            Serve = port => transport.Serve(port),
            Assertion = _ => { },
        };
    }

    /// <summary>미션 요청이 소유한 Zone 이미지를 만든다. 실제 캡처 경로를 쓴다.</summary>
    /// <returns>소유 Zone을 가진 미션 요청이다.</returns>
    private static MissionFortLoadRequest OwnedRequest()
    {
        var request = new MissionFortLoadRequest { Fort = "WorkingReload483" };
        Assert.Equal(1u, MissionFortRequest.CaptureZone(request, MissionFortRequest.MakeLocalMissionZone()));
        return request;
    }

    /// <summary>제품 UI 3종을 채우면 13에서 Core 패치·14 전진까지 실제 장치로 돈다.</summary>
    [Fact]
    public void FillUiHooksRunsThirteenToFourteenWithProductDevices()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        session.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        scene.Game.Authority.Server = false;
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        // 채우기 전 제품 UI 3종은 명시 실패로 둔다
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(() => hooks.CloseProgress!()).Message);
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(() => hooks.UiMode!(3u)).Message);
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(hooks.RefreshFort!).Message);

        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        game.FillNativeMissionFortConnectedUiHooks(hooks);

        uint attached = uint.MaxValue;
        uint touched = uint.MaxValue;
        bool timer = false;
        bool inputMode = false;
        hooks.ServerConnection = () => 99u;
        hooks.AttachCommander = token => attached = token;
        hooks.TouchFort = owner => touched = owner;
        hooks.LoginTimer = start => timer = start;
        hooks.InputMode = value => inputMode = !value;
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.Equal(99u, attached);
        Assert.Equal(session.MissionPlayer.TemplateOwner, touched);
        Assert.True(timer);
        Assert.True(inputMode);
        Assert.False(game.NativeMissionLoadingOpen());
    }

    /// <summary>묶음 없이 채우지 않고 세션 실제 장치는 그대로 둔다.</summary>
    [Fact]
    public void FillRequiresHooksAndKeepsSessionDevices()
    {
        var scene = new Scene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedUiHooks(null!));

        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        // 세션 실제 장치는 채움 뒤에도 같은 세션에서 읽고 게임 장치는 제품으로 바뀐다
        Assert.False(hooks.FortAvailable!(1u));
        Assert.Equal(9.5, hooks.GameSeconds!());
        Assert.Equal(0x07, hooks.BattleByte!());
        Assert.Throws<InvalidOperationException>(() => hooks.ServerConnection!());
        Assert.Throws<InvalidOperationException>(() => hooks.TouchFort!(1u));
    }

    /// <summary>제품 서버 연결을 채우면 13에서 실제 9번 송수신기로 14까지 전진한다.</summary>
    [Fact]
    public void FillServerHookRunsThirteenToFourteenWithRealTransceiver()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        session.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        // 채우기 전 서버 연결은 명시 실패로 둔다
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(() => hooks.ServerConnection!()).Message);

        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);

        // 제품 서버 연결은 같은 수송 Registry 정리의 9번 송수신기를 읽는다
        uint expected = session.CampaignTransport.Registry.Cleanup().Transceivers[9];
        Assert.Equal(expected, hooks.ServerConnection!());

        uint touched = uint.MaxValue;
        bool timer = false;
        bool inputMode = false;
        hooks.TouchFort = owner => touched = owner;
        hooks.LoginTimer = start => timer = start;
        hooks.InputMode = value => inputMode = !value;
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.Equal(session.MissionPlayer.TemplateOwner, touched);
        Assert.True(timer);
        Assert.True(inputMode);
        Assert.False(game.NativeMissionLoadingOpen());
    }

    /// <summary>세션·묶음 없이 서버 결선을 채우지 않고 미대여 수송은 제품 경계로 거부한다.</summary>
    [Fact]
    public void FillServerRequiresSessionAndBoundTransport()
    {
        var scene = new Scene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);

        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedServerHooks(null!, hooks));
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedServerHooks(session, null!));

        // 같은 묶음에 채운 뒤에도 수송 미대여 세션의 서버 연결은 제품 수송 경계로 거부한다
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.ServerConnection!());
        Assert.Contains("수송 미연결", error.Message);
    }

    /// <summary>Zone 꼬리 시계 보정 뒤 Commander를 채우면 13에서 실제 부착으로 14까지 전진한다.</summary>
    [Fact]
    public void FillCommanderHookAttachesWithZoneTailSync()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        session.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        scene.Game.Authority.Server = false;
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        // 채우기 전 Commander는 명시 실패로 둔다
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(() => hooks.AttachCommander!(99u)).Message);

        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        // Zone 꼬리 설치 없이 채운 Commander 호출은 시계 보정 경계로 거부한다
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        Assert.Contains("시계 보정 미설치", Assert.Throws<InvalidOperationException>(() => hooks.AttachCommander!(99u)).Message);

        // 세션 Zone 설치 뒤 Zone 꼬리 시계 보정을 설치하면 같은 owner를 보관한다
        game.InstallNativeMissionFortLoginClockSync(session);
        object? sync = typeof(ClientHostGame).GetField("_nativeMissionFortClockSynchronization", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.NotNull(sync);

        uint expected = hooks.ServerConnection!();
        // 제품 Commander 호출은 Zone 꼬리 시계 보정에 실제 부착한다
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        hooks.AttachCommander!(expected);

        uint attached = uint.MaxValue;
        uint touched = uint.MaxValue;
        bool timer = false;
        bool inputMode = false;
        var productAttach = hooks.AttachCommander!;
        hooks.AttachCommander = token => { attached = token; productAttach(token); };
        hooks.TouchFort = owner => touched = owner;
        hooks.LoginTimer = start => timer = start;
        hooks.InputMode = value => inputMode = !value;
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.Equal(expected, attached);
        Assert.Equal(session.MissionPlayer.TemplateOwner, touched);
        Assert.True(timer);
        Assert.True(inputMode);
        Assert.False(game.NativeMissionLoadingOpen());
    }

    /// <summary>세션·묶음·수송 없이 Commander 결선을 잇지 않는다.</summary>
    [Fact]
    public void FillCommanderRequiresSyncAndBoundTransport()
    {
        var scene = new Scene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);

        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        Assert.Throws<ArgumentNullException>(() => game.InstallNativeMissionFortLoginClockSync(null!));
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedCommanderHooks(null!, hooks));
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedCommanderHooks(session, null!));

        // 수송 미대여 세션의 Zone 꼬리 설치는 제품 수송 경계로 거부한다
        InvalidOperationException installError = Assert.Throws<InvalidOperationException>(() => game.InstallNativeMissionFortLoginClockSync(session));
        Assert.Contains("수송 미연결", installError.Message);

        // Zone 꼬리 설치 없이 채운 Commander 호출은 시계 보정 경계로 거부한다
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        InvalidOperationException attachError = Assert.Throws<InvalidOperationException>(() => hooks.AttachCommander!(99u));
        Assert.Contains("시계 보정 미설치", attachError.Message);
    }

    /// <summary>제품 Fort 읽기를 채우면 같은 선택기 다시 선택으로 다시 읽고 13이 14로 전진한다.</summary>
    [Fact]
    public void FillFortHookReloadsWithProductDevices()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        session.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        scene.Game.Authority.Server = false;
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        // 채우기 전 미설치 Fort 읽기는 명시 실패로 둔다
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(hooks.LoadCurrentFort!).Message);

        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);

        // 같은 논리 요새·TYPE 개수를 제품 장치로 다시 읽는다
        Assert.Equal("TheWarBegins", session.MissionFortLogical);
        Assert.True(session.MissionFortTypeCount() > 0);
        Assert.True(hooks.FortAvailable!(session.MissionPlayer.TemplateOwner));
        hooks.LoadCurrentFort!();
        Assert.True(hooks.FortAvailable!(session.MissionPlayer.TemplateOwner));

        uint attached = uint.MaxValue;
        var productAttach = hooks.AttachCommander!;
        hooks.AttachCommander = token => { attached = token; productAttach(token); };
        uint touched = uint.MaxValue;
        bool timer = false;
        bool inputMode = false;
        hooks.TouchFort = owner => touched = owner;
        hooks.LoginTimer = start => timer = start;
        hooks.InputMode = value => inputMode = !value;
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.Equal(hooks.ServerConnection!(), attached);
        Assert.Equal(session.MissionPlayer.TemplateOwner, touched);
        Assert.True(timer);
        Assert.True(inputMode);
        Assert.False(game.NativeMissionLoadingOpen());
    }

    /// <summary>세션·묶음 없이 Fort 읽기 결선을 잇지 않고 반납 뒤 Commander는 거부된다.</summary>
    [Fact]
    public void FillFortRequiresSessionAndReleaseClearsSync()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);

        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedFortHooks(null!, hooks));
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedFortHooks(session, null!));

        // 첫 읽기 전 다시 선택은 제품 경계로 거부된다
        Assert.Throws<InvalidOperationException>(session.MissionFortReloadSelection);
        // 지형 Pop 장치는 NewSession에서 이미 연결돼 TYPE 개수를 읽는다
        Assert.True(session.MissionFortTypeCount() > 0);

        // Zone 꼬리 설치·반납 뒤 Commander 호출은 시계 보정 경계로 거부된다
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);
        // 제품 Fort 읽기는 첫 읽기와 같은 선택기로 다시 읽는다
        Assert.Equal("TheWarBegins", session.MissionFortLogical);
        Assert.Equal(session.MissionFortFileName, session.MissionFortReloadSelection().FileName);
        game.ReleaseNativeMissionFortLoginClockSync();
        Assert.Contains("시계 보정 미설치", Assert.Throws<InvalidOperationException>(() => hooks.AttachCommander!(99u)).Message);
        // 반납 뒤 다시 설치하면 같은 owner를 보관한다
        game.InstallNativeMissionFortLoginClockSync(session);
        object? sync = typeof(ClientHostGame).GetField("_nativeMissionFortClockSynchronization", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.NotNull(sync);
    }

    /// <summary>제품 미션 갱신을 채우면 같은 세션 미션 전용 저장으로 13이 14로 전진한다.</summary>
    [Fact]
    public void FillTouchHookNotifiesTemplateState()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        session.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        scene.Game.Authority.Server = false;
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        // 채우기 전 미션 갱신은 명시 실패로 둔다
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(() => hooks.TouchFort!(1u)).Message);

        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        typeof(ClientHostGame).GetMethod("PrepareNativeRenderer", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);
        game.FillNativeMissionFortConnectedTouchHooks(session, hooks);

        // 같은 세션의 미션 전용 저장에 위임하며 저장 부모가 없으면 제품 경계로 거부된다
        InvalidOperationException saveError = Assert.Throws<InvalidOperationException>(() => hooks.TouchFort!(session.MissionPlayer.TemplateOwner));
        Assert.Contains("저장부모", saveError.Message);

        // 실제 파일 저장 부모를 묶으면 같은 owner를 저장한다
        uint saved = uint.MaxValue;
        session.BindTemplateSave(slot => saved = slot);
        hooks.TouchFort!(session.MissionPlayer.TemplateOwner);
        Assert.Equal(session.MissionPlayer.TemplateOwner, saved);

        // 제품 갱신·입력과 함께 13 실행이 14로 전진한다
        game.FillNativeMissionFortConnectedInputHooks(hooks);
        uint attached = uint.MaxValue;
        var productAttach = hooks.AttachCommander!;
        hooks.AttachCommander = token => { attached = token; productAttach(token); };
        bool timer = false;
        hooks.LoginTimer = start => timer = start;
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.Equal(hooks.ServerConnection!(), attached);
        Assert.Equal(session.MissionPlayer.TemplateOwner, saved);
        Assert.True(timer);
        Assert.False(game.NativeMissionLoadingOpen());
    }

    /// <summary>제품 입력을 채우면 실제 HUD 갱신으로 13이 14로 전진한다.</summary>
    [Fact]
    public void FillInputHookRefreshesLogin()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        session.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        scene.Game.Authority.Server = false;
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        // 채우기 전 입력 모드는 명시 실패로 둔다
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(() => hooks.InputMode!(false)).Message);

        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        typeof(ClientHostGame).GetMethod("PrepareNativeRenderer", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);
        uint savedTouch = uint.MaxValue;
        session.BindTemplateSave(slot => savedTouch = slot);
        game.FillNativeMissionFortConnectedTouchHooks(session, hooks);
        game.FillNativeMissionFortConnectedInputHooks(hooks);

        // 묶음 없이 채우지 않는다
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedTouchHooks(null!, hooks));
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedTouchHooks(session, null!));
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedInputHooks(null!));

        // 제품 입력은 원문처럼 인자를 저장하지 않고 같은 HUD 다시 그리기로 돈다
        hooks.InputMode!(false);
        hooks.InputMode!(true);

        uint attached = uint.MaxValue;
        var productAttach = hooks.AttachCommander!;
        hooks.AttachCommander = token => { attached = token; productAttach(token); };
        bool timer = false;
        hooks.LoginTimer = start => timer = start;
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.Equal(hooks.ServerConnection!(), attached);
        Assert.Equal(session.MissionPlayer.TemplateOwner, savedTouch);
        Assert.True(timer);
        Assert.False(game.NativeMissionLoadingOpen());
    }

    /// <summary>제품 로그인 타이머를 채우면 같은 세션 타이머 시작으로 13이 14로 전진한다.</summary>
    [Fact]
    public void FillTimerHookStartsProductTimer()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        session.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        scene.Game.Authority.Server = false;
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        // 채우기 전 로그인 타이머는 명시 실패로 둔다
        Assert.Contains("미연결", Assert.Throws<InvalidOperationException>(() => hooks.LoginTimer!(true)).Message);
        Assert.False(session.HasMissionFortLoginTimer);

        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        typeof(ClientHostGame).GetMethod("PrepareNativeRenderer", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);
        uint savedTouch = uint.MaxValue;
        session.BindTemplateSave(slot => savedTouch = slot);
        game.FillNativeMissionFortConnectedTouchHooks(session, hooks);
        game.FillNativeMissionFortConnectedInputHooks(hooks);
        game.FillNativeMissionFortConnectedTimerHooks(session, hooks);

        // 제품 타이머가 같은 세션에 준비되고 시작 예약으로 끝 시각을 잡는다
        Assert.True(session.HasMissionFortLoginTimer);
        Assert.NotNull(session.MissionFortLoginTimer);
        double before = session.LocalState.LoginEnd.Value;
        hooks.LoginTimer!(true);
        Assert.NotEqual(before, session.LocalState.LoginEnd.Value);

        uint attached = uint.MaxValue;
        var productAttach = hooks.AttachCommander!;
        hooks.AttachCommander = token => { attached = token; productAttach(token); };
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.Equal(hooks.ServerConnection!(), attached);
        Assert.Equal(session.MissionPlayer.TemplateOwner, savedTouch);
        Assert.False(game.NativeMissionLoadingOpen());

        // 미션 세션 반납과 함께 타이머 대여를 끊는다
        game.ReleaseNativeMissionFortLoginTimer(session);
        Assert.False(session.HasMissionFortLoginTimer);
        Assert.Throws<InvalidOperationException>(() => session.RunMissionFortLoginTimer(true));
    }

    /// <summary>세션·묶음 없이 타이머 결선을 잇지 않고 중복 준비를 거부한다.</summary>
    [Fact]
    public void FillTimerRequiresSessionAndRejectsDuplicate()
    {
        var scene = new Scene();
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);

        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedTimerHooks(null!, hooks));
        Assert.Throws<ArgumentNullException>(() => game.FillNativeMissionFortConnectedTimerHooks(session, null!));
        Assert.Throws<ArgumentNullException>(() => game.ReleaseNativeMissionFortLoginTimer(null!));

        // 시작 없는 세션의 제품 타이머 준비는 실제 계약 오류로 거부된다
        Assert.Throws<InvalidOperationException>(() => game.FillNativeMissionFortConnectedTimerHooks(session, hooks));

        // 묶음·수송을 갖춘 세션에 두 번 채우면 중복 준비로 거부된다
        using var transport = scene.MakeTransport();
        var storage2 = new RawSurfaceStorage();
        HostSession ready = scene.NewSession("TheWarBegins", storage2);
        ready.BeginMissionFortLogin(false);
        ready.PrepareMissionFortImage("TheWarBegins");
        ready.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        ready.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(ready, storage2);
        using (scene.Game.PinCurrentRuntime(ready))
        {
            ready.BindCampaignTransport(transport, runtime);
        }

        SetMissionFortPhase(ready, 13u);
        HostSessionMissionFortConnectedHooks readyHooks = ready.BuildMissionFortConnectedHooks(9.5, 0x07);
        game.FillNativeMissionFortConnectedTimerHooks(ready, readyHooks);
        Assert.Throws<InvalidOperationException>(() => game.FillNativeMissionFortConnectedTimerHooks(ready, readyHooks));
    }

    /// <summary>프레임 타이머가 시작 전에는 조용히 건너뛰고 시작 뒤에는 진행 창을 갱신한다.</summary>
    [Fact]
    public void FrameTimerSkipsBeforeStartAndUpdatesProgressAfterStart()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        session.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        scene.Game.Authority.Server = false;
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);

        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        typeof(ClientHostGame).GetMethod("PrepareNativeRenderer", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        game.FillNativeMissionFortConnectedUiHooks(hooks);
        game.FillNativeMissionFortConnectedServerHooks(session, hooks);
        game.InstallNativeMissionFortLoginClockSync(session);
        game.FillNativeMissionFortConnectedCommanderHooks(session, hooks);
        game.FillNativeMissionFortConnectedFortHooks(session, hooks);
        uint savedTouch = uint.MaxValue;
        session.BindTemplateSave(slot => savedTouch = slot);
        game.FillNativeMissionFortConnectedTouchHooks(session, hooks);
        game.FillNativeMissionFortConnectedInputHooks(hooks);
        game.FillNativeMissionFortConnectedTimerHooks(session, hooks);

        // 시작 전 프레임 타이머는 LoginEnd 0 관문으로 조용히 건너뛴다
        Assert.True(session.HasMissionFortLoginTimer);
        Assert.Equal(0.0, session.LocalState.LoginEnd.Value);
        var local = (ClientLocalStateGlobals)typeof(ClientHostGame).GetField("_localState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        uint beforeSerial = local.LoginProgressSerial.Value;
        session.RunMissionFortLoginFrameTimer();
        Assert.Equal(beforeSerial, local.LoginProgressSerial.Value);
        Assert.True(session.HasMissionFortLoginTimer);

        // 시작 예약 뒤 프레임 타이머는 진행 창 갱신 갈래를 실행한다
        // (격리 세션에는 사제 Native 저장소가 없어 완성 갈래가 아닌 진행 갈래로 고정한다.
        // 완성·시간 초과 분기는 Core 1984 fixture와 일반 전투 제품 경로에서 이미 대조한다.)
        hooks.LoginTimer!(true);
        Assert.NotEqual(0.0, session.LocalState.LoginEnd.Value);
        session.WorldGlobals.MissionPost = false;
        session.RunMissionFortLoginFrameTimer();
        Assert.NotEqual(0u, local.LoginProgressSerial.Value);
        Assert.True(session.HasMissionFortLoginTimer);
        Assert.Equal(13u, session.LocalConnectionPhase);

        // 게임 프레임 헬퍼도 같은 세션 타이머를 전진시킨다
        typeof(ClientHostGame).GetField("_missionSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, session);
        game.RunNativeMissionFortLoginFrameTimer();
        Assert.NotEqual(0u, local.LoginProgressSerial.Value);

        // 미션 세션 반납 뒤에는 게임 프레임 헬퍼가 아무 것도 하지 않는다
        typeof(ClientHostGame).GetField("_missionSession", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, null);
        game.RunNativeMissionFortLoginFrameTimer();
        game.ReleaseNativeMissionFortLoginTimer(session);
        Assert.False(session.HasMissionFortLoginTimer);
    }

    /// <summary>프레임 타이머는 미준비·반납 뒤에도 예외 없이 건너뛴다.</summary>
    [Fact]
    public void FrameTimerIsSafeWithoutTimerAndAfterRelease()
    {
        var scene = new Scene();
        var storage = new RawSurfaceStorage();
        HostSession fresh = scene.NewSession("TheWarBegins", storage);

        // 타이머 미준비 세션의 프레임 호출은 아무 것도 하지 않는다
        Assert.False(fresh.HasMissionFortLoginTimer);
        fresh.RunMissionFortLoginFrameTimer();
        Assert.False(fresh.HasMissionFortLoginTimer);

        // 게임 헬퍼도 세션이 없으면 아무 것도 하지 않는다
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
        var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        startup.Draw(screen);
        var input = new InputQueue();
        using ClientHostGame game = NewGame(startup, screen, input);
        game.RunNativeMissionFortLoginFrameTimer();

        // 준비 뒤 반납해도 프레임 호출은 예외 없이 건너뛴다
        using var transport = scene.MakeTransport();
        var storage2 = new RawSurfaceStorage();
        HostSession ready = scene.NewSession("TheWarBegins", storage2);
        ready.BeginMissionFortLogin(false);
        ready.PrepareMissionFortImage("TheWarBegins");
        ready.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(startup.Files);
        ready.InstallMissionFortTemplate(table);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(ready, storage2);
        using (scene.Game.PinCurrentRuntime(ready))
        {
            ready.BindCampaignTransport(transport, runtime);
        }

        SetMissionFortPhase(ready, 13u);
        HostSessionMissionFortConnectedHooks hooks = ready.BuildMissionFortConnectedHooks(9.5, 0x07);
        game.FillNativeMissionFortConnectedTimerHooks(ready, hooks);
        Assert.True(ready.HasMissionFortLoginTimer);
        game.ReleaseNativeMissionFortLoginTimer(ready);
        Assert.False(ready.HasMissionFortLoginTimer);
        ready.RunMissionFortLoginFrameTimer();
        Assert.False(ready.HasMissionFortLoginTimer);
    }
}
