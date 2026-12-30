// cpppj tests/CampaignObjectStreamSessionTests.inc의 DN 이식이다.
// 창/소켓/스테이지 대기 없이 실제 캠페인 Session이 현재 원시 섹션을 읽는지 확인한다.
// DN은 정식 미션 경로(선택→시작→Zone 설치→9단계 적재→새 Fort/Template 설치→접속→상태 처리→13 조립→14)로 돌린다.
// 2026-12-10 1.959에서 R6 SL-9d3a용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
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

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 CampaignObjectStreamSessionTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>실제 세션 경로의 미션 Fort 객체 stream 적재를 검사한다.</summary>
/// <remarks>2026-12-10 1.959에서 R6 SL-9d3a용으로 추가했다.
/// 근거: cpppj <c>tests/CampaignObjectStreamSessionTests.inc</c>의 2건이다. DN은 정식 미션 경로로 돌리며,
/// 적재 9단계 본체는 호출자 공급·새 Fort/Template 설치는 제품 순서(<c>InstallMissionFortObjects</c>→
/// <c>InstallMissionFortTemplate</c>)를 따른다. 커서 장치·변환표 준비·stream cursor는 이 경로에서 잇지 않으므로
/// 해당 단언은 로그인 객체 stream 검사(<c>CampaignLoginObjectStreamTests</c>)에서 고정한다.
/// 1.916 매트릭스의 Load 8단계 하위 본체·월드 Chaff 대조 요구를 덮는다.</remarks>
public sealed class CampaignObjectStreamSessionTests
{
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

        /// <summary>같은 세션 장치 조립에 쓴 실제 TYPE 표다. 커서 장치도 같은 인스턴스로 묶는다.</summary>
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

    /// <summary>저장 Chaff 레코드마다 같은 종류·좌표의 실제 배치 객체가 있는지 센다.</summary>
    /// <param name="session">배치한 실제 세션이다.</param>
    /// <param name="chaff">저장 Chaff 섹션 해석이다.</param>
    /// <param name="islandType">건너뛸 섬 타입이다.</param>
    /// <returns>찾은 레코드 수다.</returns>
    private static int CountPlacedChaff(HostSession session, FortChunkSection chaff, uint islandType)
    {
        int matched = 0;
        // chaff의 청크를 돌며 기록이 세계에 놓였는지 센다.
        for (int chunk = 0; chunk < chaff.Chunks.Count; chunk++)
        {
            int originX = chunk % 16 * 16;
            int originY = chunk / 16 * 16;
            // 청크의 객체 기록을 돌며 섬과 빈 기록은 건너뛴다.
            foreach (Netstorm.Core.Original.FortObject record in chaff.Chunks[chunk].Objects)
            {
                if (record.Type == 0 || (uint)record.Type == islandType)
                {
                    continue;
                }

                float x = originX + record.CellX;
                float y = originY + record.CellY;
                bool found = false;
                // 같은 타입의 객체가 풀에 있는지 슬롯을 찾는다.
                for (int sid = 1; sid < session.Pool.Capacity && !found; sid++)
                {
                    ReadOnlySpan<byte> raw = session.Pool.Slot(sid);
                    if (raw[10] != (byte)record.Type)
                    {
                        continue;
                    }

                    if (BitConverter.ToSingle(raw.Slice(14, 4)) == x && BitConverter.ToSingle(raw.Slice(18, 4)) == y)
                    {
                        found = true;
                    }
                }

                if (found)
                {
                    matched++;
                }
            }
        }

        return matched;
    }

    /// <summary>아홉 모듈 호출 순서를 기록하는 적재 훅 묶음을 만든다.</summary>
    /// <param name="calls">호출 순서 기록장이다.</param>
    /// <returns>기록용 적재 훅이다.</returns>
    private static HostSessionLoadHooks RecordingHooks(List<string> calls)
    {
        return new HostSessionLoadHooks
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
        };
    }

    /// <summary>Early/Training/Campaign/Demo의 실제 파일을 정식 경로로 읽고 사본 우회가 없음을 확인한다.</summary>
    /// <remarks>cpppj <c>CampaignObjectStream_CurrentBytesWinOverClearedObjectViews</c>의 DN 상당이다.
    /// DN 정식 경로는 미션 대본의 Fort 경로로 읽고 적재 9단계 뒤 새 Fort·Template 설치를 같은 순서로 잇는다.
    /// Chaff 편의 사본은 원문처럼 비워지므로(raw 섹션은 유지) 별도 파싱본으로 배치 수를 대조한다.
    /// 전용 자산 후처리(R6) 없이 스킵된 간헐천 등은 풀 배치 수와 <c>FortPopSkips</c> 합으로 cpp Chaff 수와 대조한다.</remarks>
    [Fact]
    public void CurrentBytesWinOverClearedObjectViews()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        var table = MissionFortLoad.LoadTypeTable(assets);
        var cases = new (string Mission, int Expected)[]
        {
            ("TheWarBegins", 145),
            ("Tutorial1", 0),
            ("bc8fury76", 390),
            ("DemoStormRages", 24),
        };
        // 미션마다 기대 객체 수를 확인한다.
        foreach ((string mission, int expected) in cases)
        {
            var config = new ConfigInterface(path => assets.TryReadAllBytes(path));
            config.Configuration.Assign("DataDir=\"d\"\ncurrentLanguage=\"english\"\nmissionSpec=\"{DataDir}/{local.1}.{currentLanguage}\"\nfortSpec=\"{DataDir}/{local.1}.fort\"\n[END]\n");
            using var script = new MissionScript(config, mission);
            Assert.True(script.Loaded);
            string fortPath = script.FortPath();
            string fortName = script.FortName();
            byte[] bytes = assets.ReadAllBytes(fortPath);
            FortTemplate parsed = FortTemplate.Parse(bytes, table);
            using var scene = new Scene();
            using var transport = scene.MakeTransport();
            scene.Subscribers.MySubscriber.Value = 1u;
            var storage = new RawSurfaceStorage();
            HostSession session = scene.NewSession(fortName, storage, name =>
            {
                Assert.Equal(fortName, name);
                return new MissionFortFileSelection { FileName = fortPath, Read = () => bytes };
            });
            session.BeginMissionFortLogin(false);
            session.PrepareMissionFortImage(fortName);
            session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
            // Zone 설치가 서버 권한을 켜므로 상태 13 클라이언트 갈래 확인 전에 끈다
            scene.Game.Authority.Server = false;
            using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
            using (scene.Game.PinCurrentRuntime(session))
            {
                session.BindCampaignTransport(transport, runtime);
            }

            var calls = new List<string>();
            session.LoadMissionFortWorld(RecordingHooks(calls));
            Assert.Equal(new[] { "Building", "Motion", "RuntimeLoad", "Devastation", "CarrierDrop", "PriestPrayer", "Builder", "Placement", "Cursor" }, calls);
            Assert.True(session.NativeLoaded);
            session.InstallMissionFortObjects(table);
            session.InstallMissionFortTemplate(table);
            Assert.Equal((uint)0, session.FortObjectSettings.LoadingDepth);

            session.ConnectMissionFortLogin(new byte[20], 6799u);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(session.HandleBuffer, 0);
            Assert.True(session.ProcessMissionFortLoginState());
            Assert.Equal(9u, session.LocalConnectionPhase);
            Assert.True(session.ProcessMissionFortLoginState());
            Assert.Equal(10u, session.LocalConnectionPhase);
            Assert.False(session.LocalConnectionReady());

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

            session.MissionPlayer.PlayerKnown = 1u;
            uint owner = session.MissionPlayer.BattleOwner;
            Assert.True(owner is >= 1u and <= 8u);
            session.PlayerRecords[unchecked((int)owner) * 180 + 0x50] |= 1;
            Assert.True(session.LocalConnectionReady());
            Assert.Equal(fortPath, session.Templates.Name(1));
            int placed = CountPlacedChaff(session, parsed.Chaff, session.FortObjectSettings.IslandType);
            // 전용 자산 후처리(R6) 없이 스킵된 분량을 합해 cpp Chaff 수와 대조한다
            Assert.Equal(expected, placed + session.FortPopSkips.Count);
            Assert.All(session.FortPopSkips, skip => Assert.Contains("dedicated-r6", skip));
        }
    }

    /// <summary>편의 사본이 정상이어도 손상된 실제 바이트에서 중단하고 부분 월드/표를 보존한다.</summary>
    /// <remarks>cpppj <c>CampaignObjectStream_BadChaffKeepsTerritoryAndCurrentConversion</c>의 DN 상당이다.
    /// DN은 파싱 단계에서 거부하므로(원문 assert와 같은 위치는 아님) 적재 깊이 0·Template 미설치·객체 미배치·
    /// 준비 미완료를 고정한다. 바깥 깊이 1의 부분 적재 표시는 LoadFile 뒤 설치가 실패하는
    /// 로그인 객체 stream 검사에서 고정한다.</remarks>
    [Fact]
    public void BadChaffKeepsTerritoryAndCurrentConversion()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        byte[] initial = assets.ReadAllBytes("d/thewarbegins.fort");
        var table = MissionFortLoad.LoadTypeTable(assets);
        FortTemplate parsed = FortTemplate.Parse(initial, table);
        Assert.NotEmpty(parsed.Chaff.Chunks);
        byte[] bad = initial.ToArray();
        // 섹션 본문을 직접 손상시키기 위해 파일 전체에서 Chaff 섹션 위치를 찾는다
        int at = FindSectionPayload(bad, "Chaff");
        bad[at + 1] = 0;
        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        HostSession session = scene.NewSession("thewarbegins", storage, _ =>
            new MissionFortFileSelection { FileName = "d/thewarbegins.fort", Read = () => bad });
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("thewarbegins");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (scene.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        var calls = new List<string>();
        session.LoadMissionFortWorld(RecordingHooks(calls));
        Assert.True(session.NativeLoaded);
        InvalidDataException rejected = Assert.Throws<InvalidDataException>(() => session.InstallMissionFortObjects(table));
        Assert.Contains("99", rejected.Message);
        Assert.Equal((uint)0, session.FortObjectSettings.LoadingDepth);
        Assert.False(session.Templates.HasManager(1));
        Assert.Equal(0, session.Templates.OwnedImages);
        Assert.False(session.LocalConnectionReady());
        Assert.NotEqual(14u, session.LocalConnectionPhase);
    }

    /// <summary>파일 전체에서 이름 섹션의 실제 payload 시작 위치를 찾는다.</summary>
    /// <param name="image">파일 전체 바이트다.</param>
    /// <param name="name">찾을 섹션 이름이다.</param>
    /// <returns>payload 시작 offset이다.</returns>
    private static int FindSectionPayload(byte[] image, string name)
    {
        // 섹션 헤더(Length WORD + payload) 구조로 파일 앞에서부터 건너뛴다. 앞 2바이트는 플래그다.
        // 길이 WORD 자체를 포함한 길이를 더한다(원문 SectionStream 위치와 같은 규약).
        int at = 2;
        // 표준 구역을 순서대로 건너뛰어 찾는 구역의 위치를 구한다.
        foreach (string section in FortTemplate.SectionNames)
        {
            int length = BinaryPrimitives.ReadUInt16LittleEndian(image.AsSpan(at, 2));
            if (section == name)
            {
                return at + 2;
            }

            at += length;
        }

        throw new InvalidOperationException("파일에서 섹션을 찾지 못했다: " + name);
    }
}
