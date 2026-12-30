using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;
using MissionScript = Netstorm.Client.Mission.MissionScript;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortObjectsTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (d) 미션 Fort 새 설치 본체를 검사하는 클래스다.
// 2026-12-08 1.924에서 추가했다.
// 근거: cpppj 로그인 본체의 loadFortImage·readFortImage 뒤 실제 월드 설치다.
// 첫 읽기 원문의 파싱·전투 owner 칸 설치와 한 번 설치 계약을 고정한다.
public sealed class HostSessionMissionFortObjectsTests
{
    /// <summary>같은 장기 Client 장치와 Zone 설치 장치를 묶는다.</summary>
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
        /// <returns>선택·Zone 설치 직전 세션이다.</returns>
        public HostSession NewSession(string mission)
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

    /// <summary>첫 읽기·Zone 설치 뒤 새 Fort를 전투 owner 칸에 설치한다.</summary>
    [Fact]
    public void InstallAfterZonePopulatesFortObjects()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        HostSession session = scene.NewSession("TheWarBegins");
        session.BeginMissionFortLogin(false);
        MissionFortSourceImage selected = session.PrepareMissionFortImage("TheWarBegins");
        Assert.NotEmpty(selected.Image);
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        Assert.Equal(1u, session.MissionPlayer.BattleOwner);
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(new HostStartupScene(data).Files);
        uint before = 0u;
        // 설치 전 전체 생산 수량을 합산한다.
        foreach (uint count in session.TotalMade.GlobalCounts) before += count;
        session.InstallMissionFortObjects(table);
        uint after = 0u;
        // 설치 후 전체 생산 수량을 합산한다.
        foreach (uint count in session.TotalMade.GlobalCounts) after += count;
        Assert.True(after > before);
        Assert.Equal(8u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
        Assert.Throws<InvalidOperationException>(() => session.InstallMissionFortObjects(table));
    }

    /// <summary>시작·Zone·첫 읽기 없는 설치를 거부한다.</summary>
    [Fact]
    public void InstallWithoutChainThrowsContractError()
    {
        var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(new HostStartupScene(data).Files);
        HostSession session = scene.NewSession("TheWarBegins");
        Assert.Throws<InvalidOperationException>(() => session.InstallMissionFortObjects(table));
        session.BeginMissionFortLogin(false);
        Assert.Throws<InvalidOperationException>(() => session.InstallMissionFortObjects(table));
        session.PrepareMissionFortImage("TheWarBegins");
        Assert.Throws<InvalidOperationException>(() => session.InstallMissionFortObjects(table));
    }
}
