using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;
using MissionScript = Netstorm.Client.Mission.MissionScript;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortProcessTests, Scene, ConnectedScene 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 미션 로그인 상태 처리를 검사하는 클래스다.
// 2026-12-08 1.926에서 추가했다. 1.928에서 단계 14 대기 2건을 이었다.
// 근거: cpppj src/o/RawLocalMissionState.cpp의 Step(8 접속 확인·9 로그인 송신·14 빈 분기 대기)이다.
// 묶은 실제 수송으로 8→9→10을 진행하고 14는 대기로 두며 13은 명시 실패로 둔다.
public sealed class HostSessionMissionFortProcessTests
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
            var shapes = TerrainDisplayShapes.Build(definitions, new ShapeDatabase(shpRaw));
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

    /// <summary>로그인·Zone 설치·수송 대여·접속 뒤 상태를 8→9→10으로 진행한다.</summary>
    [Fact]
    public void ProcessAdvancesEightToNineToTen()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        Assert.Equal(8u, session.LocalConnectionPhase);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        System.Text.Encoding.Latin1.GetBytes("Player\0").CopyTo(session.HandleBuffer, 0);
        var diagnostics = new List<(int Level, string Text)>();
        session.Templates.BindDiagnosticLog((level, text) => diagnostics.Add((level, text)));
        Assert.True(session.ProcessMissionFortLoginState());
        Assert.Equal(9u, session.LocalConnectionPhase);
        var received = new List<byte[]>();
        transport.Dispatch.RegisterDirect(0x27, (_, _, packet) => received.Add(packet.ToArray()));
        Assert.True(session.ProcessMissionFortLoginState());
        Assert.Equal(10u, session.LocalConnectionPhase);
        Assert.NotEmpty(diagnostics);
        Assert.True(session.PollMissionFortLoginState());
        byte[] sent = Assert.Single(received);
        LocalMissionTransport.LocalMissionLoginView view = LocalMissionPackets.ReadLocalMissionLogin(sent);
        Assert.Equal(1u, view.Subscriber);
        Assert.Equal("Player", view.Handle);
        Assert.True(view.FortImage.Length > 0);
        Assert.False(session.PollMissionFortLoginState());
        Assert.False(session.LocalConnectionReady());
    }

    /// <summary>수송 미연결·미시작 상태에서는 진행하지 않는다.</summary>
    [Fact]
    public void ProcessWithoutTransportOrLoginThrowsOrStays()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        Assert.False(session.ProcessMissionFortLoginState());
        session.BeginMissionFortLogin(false);
        Assert.False(session.ProcessMissionFortLoginState());
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        Assert.Throws<InvalidOperationException>(() => session.ProcessMissionFortLoginState());
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        Assert.Throws<InvalidOperationException>(() => session.ProcessMissionFortLoginState());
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

    /// <summary>단계 14는 원문 빈 분기처럼 수송 없이 대기한다.</summary>
    [Fact]
    public void ProcessPhaseFourteenWaitsWithoutTransport()
    {
        var scene = new Scene();
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 14u);
        Assert.False(session.ProcessMissionFortLoginState());
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
    }

    /// <summary>단계 13은 상태 본체가 이를 때까지 명시 실패로 둔다.</summary>
    [Fact]
    public void ProcessPhaseThirteenStaysExplicit()
    {
        var scene = new Scene();
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.ProcessMissionFortLoginState());
        Assert.Contains("미연결", error.Message);
        Assert.Equal(13u, session.LocalConnectionPhase);
    }

    /// <summary>상태 13의 호출자 공급 장치를 묶는다. 바이트·순서 검증용 고정값이다.</summary>
    private sealed class ConnectedScene
    {
        /// <summary>검증할 실제 CoreData 24바이트다.</summary>
        public readonly byte[] Core = new byte[24];
        /// <summary>검증할 실제 20바이트 주소다.</summary>
        public readonly byte[] Address = new byte[20];
        /// <summary>호출된 실제 Commander 토큰이다.</summary>
        public uint Attached;
        /// <summary>호출된 실제 Fort 갱신 owner다.</summary>
        public uint Touched = uint.MaxValue;
        /// <summary>호출된 실제 UI 모드다.</summary>
        public uint UiMode = uint.MaxValue;
        /// <summary>진행창 해제·Fort 갱신·타이머·입력 호출 여부다.</summary>
        public bool Closed, Refreshed, Timer, Input;
        /// <summary>입력 모드 인자다.</summary>
        public bool InputValue = true;

        /// <summary>고정 주소·Core 초기값을 둔다. 포트는 바이트 교환 검증용이다.</summary>
        public ConnectedScene()
        {
            // 주소族 2(IPv4)·포트 0x1234(LE)·IP 10.0.0.1을 둔다
            Address[0] = 2;
            Address[2] = 0x34; Address[3] = 0x12;
            Address[4] = 10; Address[7] = 1;
            Core[0] = 0xff;
            Core[0x16] = 5;
        }

        /// <summary>연결 열림에 따라 타이머·입력을 잇는 실제 묶음을 만든다.</summary>
        /// <param name="open">연결 열림 결과다.</param>
        public HostSessionMissionFortConnectedHooks Hooks(bool open)
        {
            return new HostSessionMissionFortConnectedHooks
            {
                CloseProgress = () => Closed = true,
                ServerConnection = () => 99u,
                AttachCommander = token => Attached = token,
                FortAvailable = _ => true,
                LoadCurrentFort = () => throw new InvalidOperationException("호출 금지"),
                FortCore = _ => Core,
                LocalAddress = () => Address,
                TouchFort = owner => Touched = owner,
                UiMode = mode => UiMode = mode,
                RefreshFort = () => Refreshed = true,
                ConnectionOpen = _ => open,
                LoginTimer = start => Timer = start,
                InputMode = value => { Input = true; InputValue = value; },
                GameSeconds = () => 9.5,
                BattleByte = () => 0x07,
            };
        }
    }

    /// <summary>상태 13은 Core 바이트를 패치하고 14로 전진한 뒤 타이머·입력을 실행한다.</summary>
    [Fact]
    public void RunConnectedPatchesCoreAndAdvancesToFourteen()
    {
        var scene = new Scene();
        scene.Game.Authority.Server = false;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        var connected = new ConnectedScene();
        uint owner = session.MissionPlayer.TemplateOwner;
        Assert.True(session.RunMissionFortConnectedState(connected.Hooks(true)));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.True(connected.Closed);
        Assert.Equal(99u, connected.Attached);
        Assert.Equal(owner, connected.Touched);
        Assert.Equal(3u, connected.UiMode);
        Assert.True(connected.Refreshed);
        Assert.True(connected.Timer);
        Assert.True(connected.Input);
        Assert.False(connected.InputValue);
        Assert.Equal(0xfb, connected.Core[0]);
        Assert.Equal(new byte[] { 10, 0, 0, 1 }, connected.Core[4..8]);
        Assert.Equal(new byte[] { 0x12, 0x34 }, connected.Core[8..10]);
        Assert.Equal(new byte[] { 9, 0, 0, 0 }, connected.Core[12..16]);
        Assert.Equal(new byte[] { 6, 0 }, connected.Core[0x16..0x18]);
        Assert.Equal(0x07, connected.Core[0x10]);
    }

    /// <summary>연결이 닫혔으면 14로만 전진하고 타이머·입력을 건너뛴다.</summary>
    [Fact]
    public void RunConnectedStaysAtFourteenWithoutTimerWhenClosed()
    {
        var scene = new Scene();
        scene.Game.Authority.Server = false;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        var connected = new ConnectedScene();
        HostSessionMissionFortConnectedHooks hooks = connected.Hooks(false);
        hooks.LoginTimer = _ => throw new InvalidOperationException("호출 금지");
        hooks.InputMode = _ => throw new InvalidOperationException("호출 금지");
        Assert.False(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.True(connected.Closed);
        Assert.True(connected.Refreshed);
        Assert.Equal(0xfb, connected.Core[0]);
    }

    /// <summary>세션 실제 장치 묶음은 Fort 존재·Core·주소·갱신·열림을 실제 세션·수송에서 읽는다.</summary>
    [Fact]
    public void FactoryRealDevicesAdvanceToFourteenWithPatchedTemplateCore()
    {
        var scene = new Scene();
        scene.Game.Authority.Server = false;
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("TheWarBegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(new HostStartupScene(data).Files);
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
        Assert.True(hooks.FortAvailable!(1u));
        ReadOnlyMemory<byte> address = hooks.LocalAddress!();
        Assert.Equal(20, address.Length);
        byte[] before = session.CurrentPlayerTemplateState(1u).ToArray();
        uint attached = uint.MaxValue;
        uint touched = uint.MaxValue;
        uint uiMode = uint.MaxValue;
        bool closed = false;
        bool refreshed = false;
        bool timer = false;
        bool input = false;
        hooks.CloseProgress = () => closed = true;
        hooks.ServerConnection = () => 99u;
        hooks.AttachCommander = token => attached = token;
        hooks.TouchFort = owner => touched = owner;
        hooks.UiMode = mode => uiMode = mode;
        hooks.RefreshFort = () => refreshed = true;
        hooks.LoginTimer = start => timer = start;
        hooks.InputMode = value => input = !value;
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.True(closed);
        Assert.Equal(99u, attached);
        Assert.Equal(1u, session.MissionPlayer.TemplateOwner);
        Assert.Equal(session.MissionPlayer.TemplateOwner, touched);
        Assert.Equal(3u, uiMode);
        Assert.True(refreshed);
        Assert.True(timer);
        Assert.True(input);
        byte[] after = session.CurrentPlayerTemplateState(1u).ToArray();
        Assert.Equal((byte)((before[0] & 0xfb) | 2), after[0]);
        Assert.Equal(address.ToArray()[4..8], after[4..8]);
        ushort port = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(address.Span.Slice(address.Span[0] == 6 && address.Span[1] == 0 ? 12 : 2, 2));
        ushort swapped = unchecked((ushort)(((port & 0xff) << 8) | (port >> 8)));
        Assert.Equal(System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(after.AsSpan(8, 2)), swapped);
        Assert.Equal(new byte[] { 9, 0, 0, 0 }, after[12..16]);
        ushort count = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(before.AsSpan(0x16, 2));
        Assert.Equal(unchecked((ushort)(count + 1)), System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(after.AsSpan(0x16, 2)));
        Assert.Equal(0x07, after[0x10]);
    }

    /// <summary>묶음의 게임 장치가 없으면 13에서 명시 실패로 둔다.</summary>
    [Fact]
    public void FactoryExplicitUiThrowsAtThirteen()
    {
        var scene = new Scene();
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => session.RunMissionFortConnectedState(hooks));
        Assert.Contains("미연결", error.Message);
        Assert.Equal(13u, session.LocalConnectionPhase);
    }

    /// <summary>묶음 있는 처리는 13을 본체로 보내 14로 전진한다.</summary>
    [Fact]
    public void ProcessWithHooksAdvancesThirteenToFourteen()
    {
        var scene = new Scene();
        scene.Game.Authority.Server = false;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        var connected = new ConnectedScene();
        Assert.True(session.ProcessMissionFortLoginState(connected.Hooks(true)));
        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.True(connected.Closed);
        Assert.True(connected.Refreshed);
        Assert.True(connected.Timer);
    }

    /// <summary>묶음 있는 처리도 닫힌 연결이면 14 대기로 거짓을 돌려준다.</summary>
    [Fact]
    public void ProcessWithHooksStaysAtFourteenWhenClosed()
    {
        var scene = new Scene();
        scene.Game.Authority.Server = false;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("TheWarBegins", storage);
        session.BeginMissionFortLogin(false);
        SetMissionFortPhase(session, 13u);
        var connected = new ConnectedScene();
        HostSessionMissionFortConnectedHooks hooks = connected.Hooks(false);
        hooks.LoginTimer = _ => throw new InvalidOperationException("호출 금지");
        hooks.InputMode = _ => throw new InvalidOperationException("호출 금지");
        Assert.False(session.ProcessMissionFortLoginState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);
    }
}
