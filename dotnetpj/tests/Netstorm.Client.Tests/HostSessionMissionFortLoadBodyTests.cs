using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortLoadBodyTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 미션 로그인 뒤 게임 모듈 적재 본체 묶음을 검사하는 클래스다.
// 2026-12-08 1.923에서 추가했다.
// 근거: cpppj src/client/RawCampaignSession.cpp의 RawCampaignSession::Load 순서다.
// 런타임 조립 확인의 실제 통과와 나머지 여덟 본체의 명시 실패를 고정한다.
public sealed class HostSessionMissionFortLoadBodyTests
{
    /// <summary>같은 장기 Client 장치와 Zone 설치 장치를 묶는다.</summary>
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

        /// <summary>미션 세션을 같은 장기 물리에 빌린다.</summary>
        /// <returns>Zone 설치 직전 세션이다.</returns>
        public HostSession NewSession()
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
                sharedGameplay: Game, sharedConnections: Connections,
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

    /// <summary>아홉 훅이 모두 있으며 런타임 조립 확인은 통과하고 Building에서 명시 실패한다.</summary>
    [Fact]
    public void FactoryChecksRuntimeAndNamesBuildingNext()
    {
        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        HostSession session = scene.NewSession();
        session.BeginMissionFortLogin(false);
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        Assert.Equal(8u, session.LocalConnectionPhase);
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        Assert.NotNull(hooks.Building);
        Assert.NotNull(hooks.Motion);
        Assert.NotNull(hooks.RuntimeLoad);
        Assert.NotNull(hooks.Devastation);
        Assert.NotNull(hooks.CarrierDrop);
        Assert.NotNull(hooks.PriestPrayer);
        Assert.NotNull(hooks.Builder);
        Assert.NotNull(hooks.Placement);
        Assert.NotNull(hooks.Cursor);
        hooks.RuntimeLoad!();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.Building!());
        Assert.Contains("Building", error.Message);
        Assert.False(session.NativeLoaded);
    }

    /// <summary>런타임 미조립 세션의 확인은 거부한다.</summary>
    [Fact]
    public void RuntimeCheckWithoutAssemblyThrows()
    {
        var services = new HostSessionMissionFortServices
        {
            FileSelect = _ => throw new InvalidOperationException("선택 미사용"),
            FileLoad = new TemplateFileLoadHooks(),
        };
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom(), missionFortServices: services);
        HostSessionLoadHooks hooks = session.BuildMissionFortLoadHooks();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => hooks.RuntimeLoad!());
        Assert.Contains("미조립", error.Message);
    }

    /// <summary>적재 진입은 아홉 본체를 원문 순서로 실행하고 Building에서 명시 실패한다.</summary>
    [Fact]
    public void LoadMissionFortWorldRunsNineStepsInOrder()
    {
        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        HostSession session = scene.NewSession();
        session.BeginMissionFortLogin(false);
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        var calls = new List<string>();
        HostSessionLoadHooks factory = session.BuildMissionFortLoadHooks();
        HostSessionLoadHooks hooks = new()
        {
            Building = () => { calls.Add("Building"); factory.Building!(); },
            Motion = () => { calls.Add("Motion"); factory.Motion!(); },
            RuntimeLoad = () => { calls.Add("RuntimeLoad"); factory.RuntimeLoad!(); },
            Devastation = () => { calls.Add("Devastation"); factory.Devastation!(); },
            CarrierDrop = () => { calls.Add("CarrierDrop"); factory.CarrierDrop!(); },
            PriestPrayer = () => { calls.Add("PriestPrayer"); factory.PriestPrayer!(); },
            Builder = () => { calls.Add("Builder"); factory.Builder!(); },
            Placement = () => { calls.Add("Placement"); factory.Placement!(); },
            Cursor = () => { calls.Add("Cursor"); factory.Cursor!(); },
        };
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => session.LoadMissionFortWorld(hooks));
        Assert.Contains("Building", error.Message);
        Assert.Equal(new[] { "Building" }, calls);
        Assert.False(session.NativeLoaded);
        Assert.Equal(8u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
    }
}
