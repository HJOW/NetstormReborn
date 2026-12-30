// 논리 요새 이름과 실제 파일 경로가 로그인 지역 읽기/서버 최초 설치에서 분리되는지 실제 파일/Session으로 검사한다.
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Scripting;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;
using MissionScript = Netstorm.Client.Mission.MissionScript;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 CampaignMissionFortPathTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// R4-7c3b 미룬 세션 검사 중 미션 Fort 경로 대조다. cpppj tests/CampaignMissionFortPathTests.inc의
// CampaignMissionFortPath_ConfigMutationDuringReadCannotRenameThatImage를 옮겼다. 같은 장면의 다른 검사와
// 서버 최초 설치 검사는 세션 LoadLocalConnection 제품 작업 뒤에 잇는다. 1.003에서 추가됐다.
public sealed class CampaignMissionFortPathTests
{
    /// <summary>I/O가 다음 fortSpec을 바꿔도 이번 이미지의 이름은 읽기에 사용한 경로다.</summary>
    [Fact]
    public void ConfigMutationDuringReadCannotRenameThatImage()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        GameFileSystem assets = GameFileSystem.Open(directory!);
        using var scene = new ReloadSourceScene(assets, "stable-path-486");
        File.WriteAllBytes(Path.Combine(scene.Root, "other", "WorkingReload483.fort"), scene.Changed);
        using MissionScript mission = scene.Mission();
        Assert.True(mission.Loaded && mission.FileSource() is not null);
        MissionFortFileReader reader = mission.FortFileReader(path => scene.Absolute(path));
        Func<string, byte[]?>? source = mission.FileSource();
        MissionFortSourceImage first = reader("WorkingReload483");
        Assert.True(scene.Reads.Count > 0 && first.Image.SequenceEqual(scene.Original));
        Assert.Equal(scene.Absolute("maps/WorkingReload483.fort"), first.FileName);
        MissionFortSourceImage next = reader("WorkingReload483");
        Assert.True(next.Image.SequenceEqual(scene.Changed));
        Assert.Equal(scene.Absolute("other/WorkingReload483.fort"), next.FileName);
        bool mode = false;
        MissionScript? replacement = GuideMissionScriptLifetime.Create(scene.Config, "WorkingReload483", ref mode, source);
        try
        {
            Assert.NotNull(replacement);
            Assert.True(replacement.Loaded && replacement.FileSource() is not null);
        }
        finally
        {
            GuideMissionScriptLifetime.Release(ref replacement, ref mode, scene.Config);
        }

        var defaults = new ConfigInterface(path => assets.TryReadAllBytes(path));
        defaults.Configuration.Assign("missionSpec=\"d/{local.1}.english\"\nfortSpec=\"d/{local.1}.fort\"\n[END]\n");
        using var ordinary = new MissionScript(defaults, "TheWarBegins");
        // 기본 자산 경계는 Guide 교체에서 명시 작업 source로 오인하지 않는다.
        Assert.True(ordinary.Loaded && ordinary.FileSource() is null);
    }

    /// <summary>같은 장기 Client 장치·Zone 설치 장치와 실제 내부 수송을 묶는다.</summary>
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

        /// <summary>읽기 전용 보호 자산이다.</summary>
        public readonly GameFileSystem Assets;

        /// <summary>같은 세션 장치 조립에 쓴 실제 TYPE 표다.</summary>
        public RiftTypeTable Table = null!;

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
        /// <param name="selector">파일 선택·읽기 장치다. 호출자가 읽기 관측을 소유한다.</param>
        /// <returns>선택·Zone 설치 직전 세션이다.</returns>
        public HostSession NewSession(string mission, RawSurfaceStorage storage, MissionFortFileSelector selector)
        {
            var services = new HostSessionMissionFortServices
            {
                FileSelect = selector,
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
            Table = table;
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
            // 로그인 송신 이미지 덤프가 실제 장치를 요구하므로 명시 비출력 장치를 연결한다.
            session.Templates.BindDiagnosticLog((_, _) => { });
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

    /// <summary>원본 지형 섹션과 별개로 실제 지형 섹션 전체 바이트를 대조한다.</summary>
    /// <param name="actual">설치된 실제 Template다.</param>
    /// <param name="expected">같은 파일에서 직접 파싱한 기대 Template다.</param>
    private static void CheckReloadTerrain483(FortTemplate actual, FortTemplate expected)
    {
        // 상태·구독자를 뺀 요새 구역을 하나씩 비교한다.
        foreach (string name in FortTemplate.SectionNames)
        {
            if (name == "State" || name == "Subscriber")
            {
                continue;
            }

            Assert.True(actual.Section(name).SequenceEqual(expected.Section(name)), name);
        }
    }

    /// <summary>같은 논리 선택·같은 물리 파일의 로그인이 Template 설치·지형 일치·리더 소유권을 잇는다.</summary>
    /// <remarks>1.916 매트릭스의 <c>CampaignMissionFortPathTests</c> 잔여 1건
    /// (<c>ActualLoginKeepsLogicalSelectionAndSamePhysicalFile</c>)의 DN 상당이다.
    /// 생성자 바인딩·14단계 상당 진행·PlayerKnown 1·Template 설치·지형 일치를 실제 세션 경로에서 확인하고,
    /// 스크립트 반납 뒤에도 선택 reader가 동작하는 소유권을 고정한다.</remarks>
    [Fact]
    public void ActualLoginKeepsLogicalSelectionAndSamePhysicalFile()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        byte[] bytes = assets.ReadAllBytes("d/thewarbegins.fort");
        var table = MissionFortLoad.LoadTypeTable(assets);
        FortTemplate parsed = FortTemplate.Parse(bytes, table);
        int reads = 0;
        MissionFortFileSelector selector;
        var scriptConfig = new ConfigInterface(path => { reads++; return assets.TryReadAllBytes(path); });
        scriptConfig.Configuration.Assign("missionSpec=\"d/{local.1}.english\"\nfortSpec=\"d/{local.1}.fort\"\n[END]\n");
        using (var script = new MissionScript(scriptConfig, "thewarbegins"))
        {
            Assert.True(script.Loaded);
            MissionFortFileSelector inner = script.FortFileSelector();
            selector = name =>
            {
                Assert.Equal("thewarbegins", name);
                MissionFortFileSelection selected = inner(name);
                return new MissionFortFileSelection { FileName = selected.FileName, Read = () => selected.Read() };
            };
            reads = 0;
        }

        // 스크립트 반납 뒤에도 선택 reader가 같은 namespace에서 동작한다
        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("thewarbegins", storage, selector);
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("thewarbegins");
        Assert.Equal("thewarbegins", session.MissionFortLogical);
        string physical = session.MissionFortFileName;
        Assert.Equal(1, reads);
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        Assert.Equal(8u, session.LocalConnectionPhase);
        // Zone 설치가 서버 권한을 켜므로 상태 13 클라이언트 갈래 확인 전에 끈다
        scene.Game.Authority.Server = false;
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        var calls = new List<string>();
        session.LoadMissionFortWorld(new HostSessionLoadHooks
        {
            Building = () => calls.Add("Building"),
            Motion = () => calls.Add("Motion"),
            RuntimeLoad = () => calls.Add("RuntimeLoad"),
            Devastation = () => calls.Add("Devastation"),
            CarrierDrop = () => calls.Add("CarrierDrop"),
            PriestPrayer = () => calls.Add("PriestPrayer"),
            Builder = () => calls.Add("Builder"),
            Placement = () => calls.Add("Placement"),
            Cursor = () => calls.Add("Cursor"),
        });
        Assert.True(session.NativeLoaded);
        session.InstallMissionFortObjects(table);
        session.InstallMissionFortTemplate(table);
        CheckReloadTerrain483(session.Templates.Template(1), parsed);

        session.ConnectMissionFortLogin(new byte[20], 6799u);
        Assert.True(session.ProcessMissionFortLoginState());
        Assert.Equal(9u, session.LocalConnectionPhase);
        Assert.True(session.ProcessMissionFortLoginState());
        Assert.Equal(10u, session.LocalConnectionPhase);

        SetMissionFortPhase(session, 13u);
        HostSessionMissionFortConnectedHooks hooks = session.BuildMissionFortConnectedHooks(9.5, 0x07);
        uint attached = uint.MaxValue;
        uint touched = uint.MaxValue;
        bool timer = false;
        bool inputMode = false;
        session.BindTemplateSave(slot => touched = slot);
        hooks.CloseProgress = () => { };
        hooks.UiMode = _ => { };
        hooks.RefreshFort = () => { };
        hooks.LoadCurrentFort = () => { };
        hooks.TouchFort = owner => touched = owner;
        hooks.ServerConnection = () => 99u;
        hooks.AttachCommander = token => attached = token;
        hooks.LoginTimer = start => timer = start;
        hooks.InputMode = value => inputMode = !value;
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);

        Assert.Equal(1u, session.MissionPlayer.PlayerKnown);
        uint owner = session.MissionPlayer.BattleOwner;
        Assert.True(owner is >= 1u and <= 8u);
        session.PlayerRecords[unchecked((int)owner) * 180 + 0x50] |= 1;
        Assert.True(session.LocalConnectionReady());
        Assert.Equal(physical, session.Templates.Name(1));
        Assert.Equal("thewarbegins", session.MissionFortLogical);
        Assert.Equal(physical, session.MissionFortFileName);
    }
}
