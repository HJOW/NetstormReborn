using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostSessionMissionFortZoneTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// R6 SL-9 (c) 미션 Fort 로그인 Zone 설치를 검사하는 클래스다.
// 2026-12-08 1.919에서 추가했다.
// 근거: cpppj src/client/RawCampaignSessionLogin.inc의 Login::InstallZone과 요청 소비다.
// 실제 수송 Serve·실제 Zone 설치·실제 요청 소비를 같은 제품 장치로 잇는다.
public sealed class HostSessionMissionFortZoneTests
{
    /// <summary>같은 장기 Client 장치와 실제 수송·Zone 설치 장치를 묶는다.</summary>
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

        /// <summary>같은 Client 수명으로 유지하는 실제 CS 슬롯이다.</summary>
        public readonly ClientChallengeGlobals Challenge = new();

        /// <summary>원점 상태를 복제하지 않는 실제 Client 시계다.</summary>
        public readonly OriginalGameClock Clock = new(0);

        /// <summary>실제 Zone 설치에 쓸 내부 수송이다.</summary>
        public readonly CompositeMissionTransport Transport;

        /// <summary>실제 장기 Client 장치와 내부 수송을 만든다.</summary>
        public Scene()
        {
            Game = new(Subscribers);
            Local = new(Game, new AmbientSoundState());
            Connections = new(Local);
            Surface = new(Game, new(Local), new Kernel(), () => 1000);
            Game.PlayerRecords.Initialize((_, _) => { });
            Transport = ClientCampaignTransport.Make(Game, Connections, Surface, Chat, _ => { }, (_, _, _) => { },
                new() { WallSeconds = () => 100.0, FrameNumber = () => 100, Server = () => Game.Authority.Server, EraseStatus = (_, _) => { } },
                Challenge, CompositeTransportRole.InternalMission, Clock, () => 100u, (_, _, _, _) => { }, null);
        }

        /// <summary>실제 수송을 반납한다.</summary>
        public void Dispose() => Transport.Dispose();
    }

    /// <summary>자료·장치를 갖춘 미션 세션을 만든다. 로그인은 시작하지 않는다.</summary>
    /// <param name="scene">공유할 실제 장기 장치다.</param>
    /// <returns>Zone 설치 직전 세션이다.</returns>
    private static HostSession NewSession(Scene scene)
    {
        var services = new HostSessionMissionFortServices
        {
            FileSelect = _ => throw new InvalidOperationException("선택 미사용"),
            FileLoad = new TemplateFileLoadHooks(),
        };
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom(),
            sharedGameplay: scene.Game, missionFortServices: services);
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        var startup = new HostStartupScene(data);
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

    /// <summary>실제 Zone 설치 훅 묶음을 만든다. Serve는 실제 내부 수송을 쓴다.</summary>
    /// <param name="scene">Serve할 실제 수송 장면이다.</param>
    /// <returns>실제 설치 훅이다.</returns>
    private static LocalMissionZoneHooks ZoneHooks(Scene scene)
    {
        return new LocalMissionZoneHooks
        {
            LoginTimeout = () => 30,
            Seconds = () => 100.0,
            StoreName = (_, _) => { },
            Serve = port => scene.Transport.Serve(port),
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

    /// <summary>요청 Zone 설치는 Player·알려진 owner·구독자 표식을 세우고 요청을 소비한다.</summary>
    [Fact]
    public void InstallConsumesRequestAndFillsPlayers()
    {
        using var scene = new Scene();
        scene.Subscribers.MySubscriber.Value = 1u;
        HostSession session = NewSession(scene);
        session.BeginMissionFortLogin(false);
        MissionFortLoadRequest request = OwnedRequest();
        session.InstallMissionFortLoginZone(ZoneHooks(scene), 6799u, request);
        Assert.True(request.Consumed);
        Assert.Empty(request.Zone);
        Assert.Equal(1u, session.MissionPlayer.PlayerKnown);
        Assert.Equal(1u, session.MissionPlayer.BattleOwner);
        Assert.NotEqual(0, session.PlayerRecords[1 * 180 + 0x50] & 0x08);
        Assert.True(session.Gameplay.Authority.Server);
        Assert.True(session.Gameplay.Authority.Boss);
        Assert.Equal(8u, session.LocalConnectionPhase);
        Assert.False(session.LocalConnectionReady());
        Assert.Throws<InvalidOperationException>(() => session.PollMissionFortLoginState());
    }

    /// <summary>요청이 없으면 독립 Zone을 설치한다.</summary>
    [Fact]
    public void InstallWithoutRequestUsesStandaloneZone()
    {
        using var scene = new Scene();
        scene.Subscribers.MySubscriber.Value = 1u;
        HostSession session = NewSession(scene);
        session.BeginMissionFortLogin(false);
        session.InstallMissionFortLoginZone(ZoneHooks(scene), 6799u, null);
        Assert.Equal(1u, session.MissionPlayer.PlayerKnown);
        Assert.Equal(1u, session.MissionPlayer.BattleOwner);
        Assert.Equal(8u, session.LocalConnectionPhase);
    }

    /// <summary>시작 없는 Zone 설치를 거부한다.</summary>
    [Fact]
    public void InstallWithoutBeginThrowsContractError()
    {
        using var scene = new Scene();
        HostSession session = NewSession(scene);
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => session.InstallMissionFortLoginZone(ZoneHooks(scene), 6799u, OwnedRequest()));
        Assert.Contains("묶음/시작 계약", error.Message);
    }

    /// <summary>중복 설치와 소비된 요청을 거부한다.</summary>
    [Fact]
    public void DuplicateInstallAndConsumedRequestThrow()
    {
        using var scene = new Scene();
        scene.Subscribers.MySubscriber.Value = 1u;
        HostSession session = NewSession(scene);
        session.BeginMissionFortLogin(false);
        MissionFortLoadRequest request = OwnedRequest();
        session.InstallMissionFortLoginZone(ZoneHooks(scene), 6799u, request);
        Assert.Throws<InvalidOperationException>(
            () => session.InstallMissionFortLoginZone(ZoneHooks(scene), 6799u, OwnedRequest()));
        HostSession second = NewSession(scene);
        second.BeginMissionFortLogin(false);
        Assert.Throws<InvalidOperationException>(
            () => second.InstallMissionFortLoginZone(ZoneHooks(scene), 6799u, request));
    }
}
