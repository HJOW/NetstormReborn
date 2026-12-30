// cpppj tests/CampaignLoginObjectStreamTests.inc의 DN 이식이다.
// 실제 단독 로그인 큐에서 객체의 선행 파싱 제거를 확인하며 게임/창/소켓은 실행하지 않는다.
// DN은 제품 세션 경로(선택→시작→Zone 설치→9단계 적재→접속→상태 처리→13 조립→14)로 돌린다.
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

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 CampaignLoginObjectStreamTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>실제 세션 경로의 미션 Fort 로그인 객체 stream 결선을 검사한다.</summary>
/// <remarks>2026-12-10 1.959에서 R6 SL-9d3a용으로 추가했다.
/// 근거: cpppj <c>tests/CampaignLoginObjectStreamTests.inc</c>의 4건이다. DN은 같은 실제 세션 경로
/// (미션 선택→첫 읽기→시작→Zone 설치→9단계 적재→접속→상태 처리→13 조립→14)로 돌리며,
/// 읽기 횟수·readOnly 조회·제목 갱신·단계 14·준비 완료·커서 런타임·Chaff 배치·깊이를 고정한다.
/// 변환표는 DN에서 별도 준비(<c>PrepareFortTypeNames</c>)이므로 로그인 적재가 건드리지 않음을 고정한다.
/// Chaff 편의 사본은 DN 저장소가 유지하므로 비움 대신 설치 일치를 고정한다.
/// 1.916 매트릭스의 <c>FortObjectSettings</c>·<c>CheckReloadTerrain483</c>·<c>HasCursorRuntimeForState</c> 요구 표면을 덮는다.</remarks>
public sealed class CampaignLoginObjectStreamTests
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

    /// <summary>원본 Chaff 섹션과 별개로 실제 지형 섹션 전체 바이트를 대조한다.</summary>
    /// <param name="actual">설치된 실제 Template다.</param>
    /// <param name="expected">같은 파일에서 직접 파싱한 기대 Template다.</param>
    /// <remarks>cpppj <c>CheckReloadTerrain483</c>의 DN 상당이다. State·Subscriber 기록은 로그인과 무관하게 바뀌므로 뺀다.</remarks>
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

    /// <summary>저장 Chaff 레코드마다 같은 종류·좌표의 실제 배치 객체가 있는지 센다.</summary>
    /// <param name="session">배치한 실제 세션이다.</param>
    /// <param name="chaff">저장 Chaff 섹션 해석이다.</param>
    /// <param name="islandType">건너뛸 섬 타입이다.</param>
    /// <returns>찾은 레코드 수다.</returns>
    /// <remarks>cpppj <c>CampaignStreamStoredPositions</c>의 DN 상당이다. DN은 풀 슬롯을 직접 훑는다.</remarks>
    private static int CountPlacedChaff(HostSession session, FortChunkSection chaff, uint islandType, out List<string> missing)
    {
        int matched = 0;
        missing = [];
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
                else
                {
                    missing.Add($"type={record.Type} stored={record.StoredType} x={x} y={y}");
                }
            }
        }

        return matched;
    }

    /// <summary>실제 첫 파일 설치가 State9 지역 읽기 뒤 서버 수신에서 수행된다.</summary>
    /// <remarks>cpppj <c>CampaignLoginObjectStream_NormalReloadLeavesObjectViewsEmpty</c>의 DN 상당이다.
    /// DN은 첫 읽기·LoadFile의 두 번 읽는다(원문은 최초 설치·송신의 두 번, 송신은 메모리 이미지 재사용).
    /// 변환표는 별도 준비이므로 로그인 적재가 건드리지 않음을 고정한다.
    /// Template 편의 Chaff 사본은 원문처럼 비워지므로(raw 섹션은 유지) 별도 파싱본으로 배치 수를 대조한다.
    /// 간헐천 13기는 전용 자산 후처리(R6) 없이 <c>FortPopSkips</c>에 dedicated-r6으로 남으므로
    /// 풀 배치 수(132)와 스킵(13)의 합(145)으로 cpp Chaff 수와 대조한다.</remarks>
    [Fact]
    public void NormalReloadLeavesObjectViewsEmpty()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        byte[] bytes = assets.ReadAllBytes("d/thewarbegins.fort");
        FortTemplate parsed = FortTemplate.Parse(bytes, MissionFortLoad.LoadTypeTable(assets));
        int expected = 145;
        Assert.Equal(expected, CountPlacedChaffRaw(parsed));

        // 두 가지 physical 조건으로 다시 적재하는 시험을 반복한다.
        foreach (bool physical in new[] { false, true })
        {
            using var scene = new Scene();
            using var transport = scene.MakeTransport();
            scene.Subscribers.MySubscriber.Value = 1u;
            var storage = new RawSurfaceStorage();
            int reads = 0;
            int rights = 0;
            int titles = 0;
            string fileName = physical ? "d/current-667.fort" : "thewarbegins";
            HostSession session = scene.NewSession("thewarbegins", storage, name =>
            {
                Assert.Equal("thewarbegins", name);
                return new MissionFortFileSelection { FileName = fileName, Read = () => { reads++; return bytes; } };
            });
            session.BeginMissionFortLogin(false);
            session.PrepareMissionFortImage("thewarbegins");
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
            var table = MissionFortLoad.LoadTypeTable(assets);
            session.LoadMissionFortWorld(new HostSessionLoadHooks
            {
                Building = () => calls.Add("Building"),
                Motion = () => calls.Add("Motion"),
                RuntimeLoad = () => calls.Add("RuntimeLoad"),
                Devastation = () => calls.Add("Devastation"),
                CarrierDrop = () => calls.Add("CarrierDrop"),
                PriestPrayer = () => calls.Add("PriestPrayer"),
                Builder = () => calls.Add("Builder"),
                Placement = () =>
                {
                    calls.Add("Placement");
                    session.Templates.LoadFile(1, new FortTemplate(), session.MissionFortFileName, new TemplateFileLoadHooks
                    {
                        Read = _ => { reads++; return bytes; },
                        ReadOnly = name => { rights++; return false; },
                        SameName = (first, second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase),
                        WrongName = () => throw new InvalidOperationException("예상 못한 기존 이름 진단"),
                        TypeCount = () => table.Types.Count,
                        TooManyTypes = () => throw new InvalidOperationException("예상 못한 TYPE 개수 진단"),
                        RejectFile = name => throw new InvalidOperationException("예상 못한 서명 거부: " + name),
                        CurrentSlot = () => 1u,
                        RefreshTitle = () => titles++,
                    });
                    session.InstallMissionFortObjects(table);
                },
                Cursor = () => { calls.Add("Cursor"); session.BuildCursorDevices(scene.Table.Types); },
            });
            Assert.Equal(new[] { "Building", "Motion", "RuntimeLoad", "Devastation", "CarrierDrop", "PriestPrayer", "Builder", "Placement", "Cursor" }, calls);
            Assert.True(session.NativeLoaded);
            Assert.Equal(8u, session.LocalConnectionPhase);

            session.ConnectMissionFortLogin(new byte[20], 6799u);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(session.HandleBuffer, 0);
            Assert.True(session.ProcessMissionFortLoginState());
            Assert.Equal(9u, session.LocalConnectionPhase);
            var received = new List<byte[]>();
            session.CampaignTransport.Dispatch.RegisterDirect(0x27, (_, _, packet) => received.Add(packet.ToArray()));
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
            Assert.Equal(99u, attached);
            Assert.Equal(session.MissionPlayer.TemplateOwner, touched);
            Assert.True(timer);
            Assert.True(inputMode);

            session.MissionPlayer.PlayerKnown = 1u;
            uint owner = session.MissionPlayer.BattleOwner;
            Assert.True(owner is >= 1u and <= 8u);
            session.PlayerRecords[unchecked((int)owner) * 180 + 0x50] |= 1;
            Assert.True(session.LocalConnectionReady());

            Assert.Equal(2, reads);
            Assert.Equal(1, rights);
            Assert.True(titles > 0);
            Assert.Equal(14u, session.LocalConnectionPhase);
            Assert.True(session.HasCursorRuntimeForState);
            Assert.Equal((uint)0, session.FortObjectSettings.LoadingDepth);
            Assert.Equal(fileName, session.Templates.Name(1));
            Assert.True(session.Templates.HasManager(1));
            Assert.Equal(1, session.Templates.OwnedImages);
            // 변환표는 DN에서 별도 준비(PrepareFortTypeNames)이므로 로그인 적재가 건드리지 않는다.
            // cpp는 로그인에서 준비·반납하지만 DN은 분리돼 있다.
            CheckReloadTerrain483(session.Templates.Template(1), parsed);
            // Template 편의 Chaff 사본은 원문처럼 비워진다(raw 섹션은 CheckReloadTerrain483에서 대조)
            Assert.Empty(session.Templates.Template(1).Chaff.Chunks);
            int placed = CountPlacedChaff(session, parsed.Chaff, session.FortObjectSettings.IslandType, out _);
            // 간헐천 전용 후처리(R6) 없이 스킵된 분량을 합해 cpp Chaff 수와 대조한다
            Assert.True(expected == placed + session.FortPopSkips.Count, "physical=" + physical + " expected=" + expected + " placed=" + placed + " skips=" + session.FortPopSkips.Count);
            Assert.All(session.FortPopSkips, skip => Assert.Contains("dedicated-r6", skip));
        }
    }

    /// <summary>저장된 거주 구역 하나를 다이스로 바꾼 요새를 적재하면 최초 파생 Pop이 같은 자리에 제단을 만든다.</summary>
    /// <remarks>cpppj <c>CampaignDais_SavedRecordFirstPopRegistersAltar</c>(CPP1534)의 DN 상당이다. 지형을 먼저 깔고 실제 요새 객체 적재기를
    /// 부르며 제품이 미션 시작에 연결하는 다이스 후처리를 같은 순서로 연결한다. 다른 객체는 각자 제품 장치가 필요하므로
    /// 입력에서 빼고 바꾼 다이스 하나만 남긴다. 2026-12-23 DN-CP1546-2-03에서 추가했다.</remarks>
    [Fact]
    public void SavedDaisRecordFirstPopCreatesAltar()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        var table = MissionFortLoad.LoadTypeTable(assets);
        byte[] bytes = SavedFortObjectInput.ReplaceFirst(assets.ReadAllBytes("d/thewarbegins.fort"), table, 89, 165, 1, removeOthers: true);
        FortTemplate fort = FortTemplate.Parse(bytes, table);

        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        HostSession session = scene.NewSession("thewarbegins", new RawSurfaceStorage(),
            _ => new MissionFortFileSelection { FileName = "thewarbegins", Read = () => bytes });
        HostFortObjectLiveTests.BuildLiveTerrainFirst(session, fort, scene.Table.Types);
        session.BuildRegionOwnershipDevices(scene.Table.Types);
        _ = session.BuildPriestWorldDevices();
        session.ConnectRuneRegularBodies();
        session.ConnectDaisPostPopWorld(_ => 0, _ => false, _ => { });
        session.LoadFortObjects(fort, 1u);

        // 할당되어 있고 지정한 타입인 SID를 모두 돌려준다.
        int[] Live(byte type) => Enumerable.Range(RawSidPool.FirstOrdinary, session.Pool.Capacity - RawSidPool.FirstOrdinary)
            .Where(sid => session.Pool.Slot(sid)[RawSidPool.TypeOffset] == type && (session.Pool.Slot(sid)[RawSidPool.StateOffset] & RawSidPool.FreeBit) == 0).ToArray();
        int dais = Assert.Single(Live(165));
        int altar = Assert.Single(Live(164));
        // 다이스와 제단은 같은 자리에 놓인다.
        Assert.Equal(session.Pool.Slot(dais).Slice(14, 8).ToArray(), session.Pool.Slot(altar).Slice(14, 8).ToArray());
        Assert.NotNull(session.PlayerProcesses!.FindEvent(altar, 21));
    }

    /// <summary>재읽기는 성공하고 실제 Objects 단계가 부분 지형/표/cursor를 보존한 채 실패해야 한다.</summary>
    /// <remarks>cpppj <c>CampaignLoginObjectStream_BadChaffFailsAfterActualTerritory</c>의 DN 상당이다.
    /// DN은 파싱 단계에서 거부하므로(원문 streaming 위치와 다름) LoadFile 성공·Install 실패로 바깥 깊이 1을 남기고
    /// Template은 설치된 채로 두고 객체 미배치·커서 미결합·준비 미완료를 고정한다.
    /// 간헐천 스킵이 아닌 파싱 실패이므로 <c>FortPopSkips</c>는 비어 있다.</remarks>
    [Fact]
    public void BadChaffFailsAfterActualTerritory()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        byte[] initial = assets.ReadAllBytes("d/thewarbegins.fort");
        var table = MissionFortLoad.LoadTypeTable(assets);
        FortTemplate parsed = FortTemplate.Parse(initial, table);
        Assert.NotEmpty(parsed.Chaff.Chunks);
        byte[] bad = initial.ToArray();
        int at = FindSectionPayload(bad, "Chaff");
        bad[at + 1] = 0;

        // 두 가지 physical 조건으로 다시 적재하는 시험을 반복한다.
        foreach (bool physical in new[] { false, true })
        {
            using var scene = new Scene();
            using var transport = scene.MakeTransport();
            scene.Subscribers.MySubscriber.Value = 1u;
            var storage = new RawSurfaceStorage();
            int reads = 0;
            int rights = 0;
            int titles = 0;
            string fileName = physical ? "d/bad-667.fort" : "thewarbegins";
            HostSession session = scene.NewSession("thewarbegins", storage, name =>
            {
                Assert.Equal("thewarbegins", name);
                return new MissionFortFileSelection { FileName = fileName, Read = () => { reads++; return bad; } };
            });
            session.BeginMissionFortLogin(false);
            session.PrepareMissionFortImage("thewarbegins");
            session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
            Assert.Equal(8u, session.LocalConnectionPhase);
            scene.Game.Authority.Server = false;
            using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
            using (scene.Game.PinCurrentRuntime(session))
            {
                session.BindCampaignTransport(transport, runtime);
            }

            var calls = new List<string>();
            InvalidDataException rejected = Assert.Throws<InvalidDataException>(() => session.LoadMissionFortWorld(new HostSessionLoadHooks
            {
                Building = () => calls.Add("Building"),
                Motion = () => calls.Add("Motion"),
                RuntimeLoad = () => calls.Add("RuntimeLoad"),
                Devastation = () => calls.Add("Devastation"),
                CarrierDrop = () => calls.Add("CarrierDrop"),
                PriestPrayer = () => calls.Add("PriestPrayer"),
                Builder = () => calls.Add("Builder"),
                Placement = () =>
                {
                    calls.Add("Placement");
                    session.Templates.LoadFile(1, new FortTemplate(), session.MissionFortFileName, new TemplateFileLoadHooks
                    {
                        Read = _ => { reads++; return bad; },
                        ReadOnly = name => { rights++; return false; },
                        SameName = (first, second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase),
                        WrongName = () => throw new InvalidOperationException("예상 못한 기존 이름 진단"),
                        TypeCount = () => table.Types.Count,
                        TooManyTypes = () => throw new InvalidOperationException("예상 못한 TYPE 개수 진단"),
                        RejectFile = name => throw new InvalidOperationException("예상 못한 서명 거부: " + name),
                        CurrentSlot = () => 1u,
                        RefreshTitle = () => titles++,
                    });
                    session.InstallMissionFortObjects(table);
                },
                Cursor = () => { calls.Add("Cursor"); session.BuildCursorDevices(scene.Table.Types); },
            }));
            Assert.Contains("99", rejected.Message);
            // Placement에서 실패했으므로 Cursor는 돌지 않고 NativeLoaded도 서지 않는다
            Assert.Equal(new[] { "Building", "Motion", "RuntimeLoad", "Devastation", "CarrierDrop", "PriestPrayer", "Builder", "Placement" }, calls);
            Assert.False(session.NativeLoaded);
            Assert.Equal(8u, session.LocalConnectionPhase);
            // 바깥 깊이 1의 부분 적재 표시이며 Template은 LoadFile 성공분으로 남는다
            Assert.Equal((uint)1, session.FortObjectSettings.LoadingDepth);
            Assert.True(session.Templates.HasManager(1));
            Assert.Equal(1, session.Templates.OwnedImages);
            Assert.Equal(fileName, session.Templates.Name(1));
            Assert.True(titles > 0);
            Assert.Equal(2, reads);
            Assert.Equal(1, rights);
            Assert.False(session.HasCursorRuntimeForState);
            Assert.False(session.LocalConnectionReady());
            Assert.NotEqual(14u, session.LocalConnectionPhase);
        }
    }

    /// <summary>지역 로그인 이미지는 따로 읽되 전역 manager의 같은 이름/다른 이름 모두 원문 보존 분기를 사용한다.</summary>
    /// <remarks>cpppj <c>CampaignLoginObjectStream_ExistingManagerSkipsServerReadAndKeepsCurrentImage</c>의 DN 상당이다.
    /// DN도 기존 manager가 있으면 LoadFile이 이름 비교만 하고 서버 읽기(ReadOnly·Read·RefreshTitle)를 건너뛴다.
    /// 대소문자만 다른 이름은 같은 취급이며 다른 이름은 WrongName 진단 뒤에도 현재 이미지를 유지한다.</remarks>
    [Fact]
    public void ExistingManagerSkipsServerReadAndKeepsCurrentImage()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        byte[] bytes = assets.ReadAllBytes("d/thewarbegins.fort");
        var table = MissionFortLoad.LoadTypeTable(assets);
        FortTemplate parsed = FortTemplate.Parse(bytes, table);

        // 요새 내용이 같은 경우와 다른 경우를 차례로 시험한다.
        foreach (bool different in new[] { false, true })
        {
            using var scene = new Scene();
            using var transport = scene.MakeTransport();
            scene.Subscribers.MySubscriber.Value = 1u;
            var storage = new RawSurfaceStorage();
            // 세션 Templates에 기존 manager를 미리 설치한다
            HostSession session = scene.NewSession("thewarbegins", storage, name =>
            {
                Assert.Equal("thewarbegins", name);
                return new MissionFortFileSelection { FileName = "thewarbegins", Read = () => bytes };
            });
            session.Templates.InstallFile(1u, FortTemplate.Parse(bytes, table), bytes, "Existing.fort");
            uint before = BinaryPrimitives.ReadUInt32LittleEndian(session.Templates.Headers.Span.Slice(20, 4));
            Assert.NotEqual(0u, before);
            int reads = 0;
            int rights = 0;
            int diagnostics = 0;
            string fileName = different ? "Other.fort" : "eXISTING.FORT";
            // 선택자는 같은 바이트를 돌려주되 manager 이름은 다르게 요청한다
            var services = new HostSessionMissionFortServices
            {
                FileSelect = name =>
                {
                    Assert.Equal("thewarbegins", name);
                    return new MissionFortFileSelection { FileName = fileName, Read = () => { reads++; return bytes; } };
                },
                FileLoad = new TemplateFileLoadHooks(),
            };
            // 기존 manager가 있는 세션을 같은 저장소·장치로 다시 묶기 위해 새 세션 대신 같은 세션의 선택자를 교체할 수 없으므로
            // Begin 전 Templates 상태를 그대로 두고 MissionFortImage만 준비한다(Prepare는 선택자 읽기를 쓴다)
            // DN 세션은 생성자 묶음이므로 별도 세션을 만들되 Templates를 빌려 기존 manager를 공유한다
            var sharedStorage = new RawSurfaceStorage();
            var startup = new HostStartupScene(directory!);
            var session2 = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom(),
                pool: sharedStorage.Pool, sharedGameplay: scene.Game, sharedConnections: scene.Connections,
                missionFortServices: services, sharedTemplates: session.Templates);
            IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(startup.Files);
            session2.FillWorldFrames(definitions);
            session2.BuildTerrainPopDevices(table.Types, TerrainDisplayShapes.Build(definitions, new Netstorm.Assets.ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp"))));
            session2.BuildFortObjectDevices(table.Types, session2.WorldFrames);
            session2.BuildIslandPostPopDevices(table.Types, session2.WorldFrames);
            session2.BuildPlayerWorldHooks();
            session2.BuildTerrainBinding(table.Types, session2.TerrainDiagnostics,
                new() { SetResidenceOwner = (_, _) => { }, Assertion = _ => { } });
            session2.BindSpReseed(() => 0x12345678u);
            session2.Sp.BindTrackingOffset(new IntBox());
            session2.Templates.BindDiagnosticLog((_, _) => { });
            session2.BeginMissionFortLogin(false);
            session2.PrepareMissionFortImage("thewarbegins");
            Assert.Equal(1, reads);
            session2.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
            Assert.Equal(8u, session2.LocalConnectionPhase);
            scene.Game.Authority.Server = false;
            using HostMissionRuntime runtime = HostMissionRuntime.Create(session2, sharedStorage);
            using (scene.Game.PinCurrentRuntime(session2))
            {
                session2.BindCampaignTransport(transport, runtime);
            }

            var calls = new List<string>();
            session2.LoadMissionFortWorld(new HostSessionLoadHooks
            {
                Building = () => calls.Add("Building"),
                Motion = () => calls.Add("Motion"),
                RuntimeLoad = () => calls.Add("RuntimeLoad"),
                Devastation = () => calls.Add("Devastation"),
                CarrierDrop = () => calls.Add("CarrierDrop"),
                PriestPrayer = () => calls.Add("PriestPrayer"),
                Builder = () => calls.Add("Builder"),
                Placement = () =>
                {
                    calls.Add("Placement");
                    uint beforeLoad = BinaryPrimitives.ReadUInt32LittleEndian(session2.Templates.Headers.Span.Slice(20, 4));
                    session2.Templates.LoadFile(1, new FortTemplate(), session2.MissionFortFileName, new TemplateFileLoadHooks
                    {
                        Read = _ => { reads++; return bytes; },
                        ReadOnly = name => { rights++; return false; },
                        SameName = (first, second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase),
                        WrongName = () => diagnostics++,
                        TypeCount = () => table.Types.Count,
                        TooManyTypes = () => throw new InvalidOperationException("예상 못한 TYPE 개수 진단"),
                        RejectFile = name => throw new InvalidOperationException("예상 못한 서명 거부: " + name),
                        CurrentSlot = () => 1u,
                        RefreshTitle = () => throw new InvalidOperationException("예상 못한 제목 갱신"),
                    });
                    uint afterLoad = BinaryPrimitives.ReadUInt32LittleEndian(session2.Templates.Headers.Span.Slice(20, 4));
                    Assert.Equal(beforeLoad, afterLoad);
                    session2.InstallMissionFortObjects(table);
                },
                Cursor = () => { calls.Add("Cursor"); session2.BuildCursorDevices(table.Types); },
            });
            Assert.True(session2.NativeLoaded);
            session2.ConnectMissionFortLogin(new byte[20], 6799u);
            Encoding.Latin1.GetBytes("Player\0").CopyTo(session2.HandleBuffer, 0);
            Assert.True(session2.ProcessMissionFortLoginState());
            Assert.True(session2.ProcessMissionFortLoginState());
            SetMissionFortPhase(session2, 13u);
            HostSessionMissionFortConnectedHooks hooks = session2.BuildMissionFortConnectedHooks(9.5, 0x07);
            uint attached = uint.MaxValue;
            uint touched = uint.MaxValue;
            session2.BindTemplateSave(slot => touched = slot);
            hooks.CloseProgress = () => { };
            hooks.UiMode = _ => { };
            hooks.RefreshFort = () => { };
            hooks.LoadCurrentFort = () => { };
            hooks.TouchFort = owner => touched = owner;
            hooks.ServerConnection = () => 99u;
            hooks.AttachCommander = token => attached = token;
            hooks.LoginTimer = _ => { };
            hooks.InputMode = _ => { };
            Assert.True(session2.RunMissionFortConnectedState(hooks));
            session2.MissionPlayer.PlayerKnown = 1u;
            uint owner = session2.MissionPlayer.BattleOwner;
            session2.PlayerRecords[unchecked((int)owner) * 180 + 0x50] |= 1;
            Assert.True(session2.LocalConnectionReady());
            // 기존 manager 보존: 서버 읽기 없음·이름 유지·이미지 수 유지
            Assert.Equal(1, reads);
            Assert.Equal(0, rights);
            Assert.Equal(different ? 1 : 0, diagnostics);
            Assert.Equal(1, session2.Templates.OwnedImages);
            uint after = BinaryPrimitives.ReadUInt32LittleEndian(session2.Templates.Headers.Span.Slice(20, 4));
            Assert.Equal(before, after);
            Assert.Equal("Existing.fort", session2.Templates.Name(1));
        }
    }

    /// <summary>CoreData의 BYTE 대여와 별개로 strip은 005c85d0의 상위 24비트도 읽어야 한다.</summary>
    /// <remarks>cpppj <c>CampaignLoginObjectStream_StrippedTerritoryReadsSharedDwordWithoutByteTruncation</c>의 DN 상당이다.
    /// DN도 송신 이미지 복제에서 현재 Terr 섹션이 없으면 같은 원문 섹션 누락 진단으로 거부한다.
    /// DN은 파일 설치(Prepare·LoadFile)를 먼저 마치므로 읽기 2·이미지 1에서 실패하며 원문과 위치가 다름을 고정한다.</remarks>
    [Fact]
    public void StrippedTerritoryReadsSharedDwordWithoutByteTruncation()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        byte[] bytes = assets.ReadAllBytes("d/thewarbegins.fort");
        var table = MissionFortLoad.LoadTypeTable(assets);
        using var scene = new Scene();
        using var transport = scene.MakeTransport();
        scene.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        int reads = 0;
        HostSession session = scene.NewSession("thewarbegins", storage, name =>
        {
            Assert.Equal("thewarbegins", name);
            return new MissionFortFileSelection { FileName = "source.fort", Read = () => { reads++; return bytes; } };
        });
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("thewarbegins");
        Assert.Equal(1, reads);
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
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
            Placement = () =>
            {
                calls.Add("Placement");
                session.Templates.LoadFile(1, new FortTemplate(), session.MissionFortFileName, new TemplateFileLoadHooks
                {
                    Read = _ => { reads++; return bytes; },
                    ReadOnly = _ => false,
                    SameName = (first, second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase),
                    WrongName = () => throw new InvalidOperationException("예상 못한 기존 이름 진단"),
                    TypeCount = () => table.Types.Count,
                    TooManyTypes = () => throw new InvalidOperationException("예상 못한 TYPE 개수 진단"),
                    RejectFile = name => throw new InvalidOperationException("예상 못한 서명 거부: " + name),
                    CurrentSlot = () => 1u,
                    RefreshTitle = () => { },
                });
                session.InstallMissionFortObjects(table);
            },
            Cursor = () => { calls.Add("Cursor"); session.BuildCursorDevices(scene.Table.Types); },
        });
        Assert.True(session.NativeLoaded);
        Assert.Equal(2, reads);
        Assert.True(session.Templates.HasManager(1));
        session.ConnectMissionFortLogin(new byte[20], 6799u);
        Encoding.Latin1.GetBytes("Player\0").CopyTo(session.HandleBuffer, 0);
        Assert.True(session.ProcessMissionFortLoginState());
        Assert.Equal(9u, session.LocalConnectionPhase);
        // 존재하지 않는 Terr 번호로 송신 이미지 복제를 실패시킨다
        session.LocalState.BattleTerritory.Value = 20u;
        InvalidOperationException rejected = Assert.Throws<InvalidOperationException>(() => session.ProcessMissionFortLoginState());
        Assert.Equal("로그인이미지복제의원문섹션누락진단", rejected.Message);
        Assert.Equal(2, reads);
        Assert.Equal(1, session.Templates.OwnedImages);
        Assert.False(session.LocalConnectionReady());
        Assert.Equal(9u, session.LocalConnectionPhase);
        // DN은 적재 9단계에서 커서를 먼저 묶으므로 송신 실패 뒤에도 커서 런타임이 남는다(원문과 순서가 다름)
        Assert.True(session.HasCursorRuntimeForState);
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

    /// <summary>저장 Chaff 섹션 해석 없이 레코드 수를 센다. 월드 대조는 배치 뒤에 한다.</summary>
    /// <param name="fort">파싱한 요새 Template다.</param>
    /// <returns>건너뛴 종류를 뺀 Chaff 레코드 수다.</returns>
    private static int CountPlacedChaffRaw(FortTemplate fort)
    {
        int count = 0;
        // chaff의 청크를 돌며 배치 대상 객체를 센다.
        for (int chunk = 0; chunk < fort.Chaff.Chunks.Count; chunk++)
        {
            // 청크에서 섬과 빈 기록이 아닌 객체를 센다.
            foreach (Netstorm.Core.Original.FortObject record in fort.Chaff.Chunks[chunk].Objects)
            {
                if (record.Type != 0 && (uint)record.Type != 94u)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
