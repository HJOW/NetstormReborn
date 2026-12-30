using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortConnectTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 미션 Fort 로그인 접속을 검사하는 클래스다.
// 2026-12-08 1.919에서 추가했다.
// 근거: cpppj src/client/RawCampaignSessionLogin.inc의 Login::Connect다.
// 실제 수송 대여·Zone 설치 뒤 실제 내부 연결을 열고 단계는 8에 둔다.
public sealed class HostSessionMissionFortConnectTests
{
    /// <summary>같은 장기 Client 장치·실제 수송·세션 결선을 묶는다.</summary>
    private sealed class Scene : IDisposable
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

        /// <summary>같은 장기 Client 장치와 실제 내부 수송을 만든다.</summary>
        public Scene()
        {
            var kernel = new Kernel();
            Game = new(Subscribers);
            Local = new(Game, new AmbientSoundState());
            Connections = new(Local);
            Surface = new(Game, new(Local), kernel, () => 1000);
            Game.PlayerRecords.Initialize((_, _) => { });
        }

        /// <summary>미션 세션을 같은 장기 물리에 빌린다. 저장소는 풀 일치용으로 별도로 둔다.</summary>
        /// <param name="storage">Runtime에 빌릴 실제 저장소다. 세션 풀과 같은 풀을 공유한다.</param>
        /// <returns>Zone 설치 직전 세션이다.</returns>
        public HostSession NewSession(RawSurfaceStorage storage)
        {
            var services = new HostSessionMissionFortServices
            {
                FileSelect = _ => throw new InvalidOperationException("선택 미사용"),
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

        /// <summary>장면을 반납한다.</summary>
        public void Dispose()
        {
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

    /// <summary>Zone 설치·수송 대여 뒤 실제 내부 연결을 열고 단계 8을 유지한다.</summary>
    [Fact]
    public void ConnectAfterInstallOpensInternalConnection()
    {
        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession(storage);
        session.BeginMissionFortLogin(false);
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        Assert.Equal(8u, session.LocalConnectionPhase);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage, new object());
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        Assert.Equal(8u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
        Assert.False(session.PollMissionFortLoginState());
    }

    /// <summary>수송 대여 없는 접속을 거부한다.</summary>
    [Fact]
    public void ConnectWithoutTransportThrows()
    {
        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        HostSession session = scene.NewSession(new RawSurfaceStorage());
        session.BeginMissionFortLogin(false);
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => session.ConnectMissionFortLogin(new byte[20], 6799u));
        Assert.Contains("수송 미연결", error.Message);
        Assert.Equal(8u, session.LocalConnectionPhase);
    }

    /// <summary>Zone 설치 전 접속과 짧은 주소를 거부한다.</summary>
    [Fact]
    public void ConnectBeforeInstallAndShortAddressThrowContractError()
    {
        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession(storage);
        session.BeginMissionFortLogin(false);
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage, new object());
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        InvalidOperationException notReady = Assert.Throws<InvalidOperationException>(
            () => session.ConnectMissionFortLogin(new byte[20], 6799u));
        Assert.Contains("접속 계약", notReady.Message);
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        InvalidOperationException shortAddress = Assert.Throws<InvalidOperationException>(
            () => session.ConnectMissionFortLogin(new byte[19], 6799u));
        Assert.Contains("접속 계약", shortAddress.Message);
        Assert.Equal(8u, session.LocalConnectionPhase);
    }
}
