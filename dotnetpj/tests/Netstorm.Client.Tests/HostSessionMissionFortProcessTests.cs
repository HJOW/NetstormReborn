using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;
using MissionScript = Netstorm.Client.Mission.MissionScript;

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
}
