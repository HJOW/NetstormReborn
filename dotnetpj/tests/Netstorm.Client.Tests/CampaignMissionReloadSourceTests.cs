// cpppj tests/CampaignMissionReloadSourceTests.inc의 DN 이식이다.
// 실제 로컬 로그인의 지역 송신용 읽기와 서버 최초 설치가 미션 작업 source와 현재 fortSpec을 쓰고
// 그 수명을 세션이 소유하는지 실제 세션 경로로 확인한다. 창/소켓은 실행하지 않는다.
// DN은 제품 세션 경로(선택→첫 읽기→시작→Zone 설치→9단계 적재→접속→상태 처리→13 조립→14)로 돌린다.
// 2026-12-10 1.960에서 R6 SL-9d3b1용으로 추가했다.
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

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 CampaignMissionReloadSourceTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>실제 세션 경로의 미션 Fort 재적재 source 결선을 검사한다.</summary>
/// <remarks>2026-12-10 1.960에서 R6 SL-9d3b1용으로 추가했다.
/// 근거: cpppj <c>tests/CampaignMissionReloadSourceTests.inc</c>의 3건이다. DN은 같은 실제 세션 경로
/// (미션 선택→첫 읽기→시작→Zone 설치→9단계 적재→접속→상태 처리→13 조립→14)로 돌리며,
/// 재작성된 작업본의 두 번 읽기·현재 fortSpec 결선·reader 소유권·선택 실패의 전역 미공개를 고정한다.
/// DN 작업 장면은 <c>ReloadSourceScene</c>(1.003, R4-7c3b)을 빌리되 자동 fortSpec 전환 대신
/// 검사별 명시 source를 쓰므로 같은/전환 경로를 각각 확정한다.
/// 1.916 매트릭스의 재적재 source 요구를 덮는다.</remarks>
public sealed class CampaignMissionReloadSourceTests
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

    /// <summary>접속부터 상태 13 조립까지 같은 제품 묶음으로 14까지 전진시킨다.</summary>
    /// <param name="session">로그인 적재를 마친 실제 세션이다.</param>
    /// <param name="scene">같은 장기 물리의 장면이다.</param>
    /// <param name="transport">묶은 실제 수송이다.</param>
    private static void CompleteLoginToFourteen(HostSession session, Scene scene, CompositeMissionTransport transport)
    {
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
        session.BindTemplateSave(slot => touched = slot);
        hooks.CloseProgress = () => { };
        hooks.UiMode = _ => { };
        hooks.RefreshFort = () => { };
        hooks.LoadCurrentFort = () => { };
        hooks.TouchFort = owner => touched = owner;
        hooks.ServerConnection = () => 99u;
        hooks.AttachCommander = token => attached = token;
        hooks.LoginTimer = _ => { };
        hooks.InputMode = _ => { };
        Assert.True(session.RunMissionFortConnectedState(hooks));
        Assert.Equal(14u, session.LocalConnectionPhase);

        session.MissionPlayer.PlayerKnown = 1u;
        uint owner = session.MissionPlayer.BattleOwner;
        Assert.True(owner is >= 1u and <= 8u);
        session.PlayerRecords[unchecked((int)owner) * 180 + 0x50] |= 1;
        Assert.True(session.LocalConnectionReady());
    }

    /// <summary>선행 manager 없이 로그인 송신과 서버 설치가 현재 작업본을 각각 읽어 실제 월드에 설치한다.</summary>
    /// <remarks>cpppj <c>CampaignMissionReloadSource_ActualLoginRereadsWorkingFortAndCurrentSpec</c>의 DN 상당이다.
    /// DN도 첫 읽기·LoadFile이 현재 fortSpec의 같은 작업본을 각각 읽으므로(송신은 메모리 재사용) 두 읽기가 모두
    /// 선택 경로와 같음을 고정한다. 재작성 전 바이트가 아닌 로그인 직전 바이트로 월드가 설치됨을 지형 대조로 확인한다.
    /// 보호 원본은 바뀌지 않으며 작업본 이름은 보호 reader로 열 수 없다.</remarks>
    [Fact]
    public void ActualLoginRereadsWorkingFortAndCurrentSpec()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        var table = MissionFortLoad.LoadTypeTable(assets);

        // 설정을 다른 경로로 돌리는 경우와 그대로인 경우를 시험한다.
        foreach (bool redirect in new[] { false, true })
        {
            using var scene = new ReloadSourceScene(assets, redirect ? "redirect" : "same");
            var fortReads = new List<string>();
            var config = new ConfigInterface(path =>
            {
                if (path.EndsWith(".fort", StringComparison.OrdinalIgnoreCase))
                {
                    fortReads.Add(path);
                }

                string absolute = scene.Absolute(path);
                if (File.Exists(absolute))
                {
                    return File.ReadAllBytes(absolute);
                }

                return assets.TryReadAllBytes(path);
            });
            config.Configuration.Assign("DataDir=\"d\"\nmissionSpec=\"d/{local.1}.english\"\nfortSpec=\"maps/{local.1}.fort\"\n[END]\n");
            using var mission = new MissionScript(config, "WorkingReload483");
            Assert.True(mission.Loaded);
            string selected = redirect ? "other/WorkingReload483.fort" : "maps/WorkingReload483.fort";
            File.WriteAllBytes(scene.Absolute(selected), scene.Changed);
            if (redirect)
            {
                config.Set("fortSpec", "other/{local.1}.fort");
            }

            MissionFortFileSelector selector = mission.FortFileSelector(path => scene.Absolute(path));
            using var login = new Scene();
            using var transport = login.MakeTransport();
            login.Subscribers.MySubscriber.Value = 1u;
            var storage = new RawSurfaceStorage();
            var fileNames = new List<string>();
            HostSession session = login.NewSession("WorkingReload483", storage, name =>
            {
                Assert.Equal("WorkingReload483", name);
                MissionFortFileSelection selected2 = selector(name);
                fileNames.Add(selected2.FileName);
                return selected2;
            });
            session.BeginMissionFortLogin(false);
            session.PrepareMissionFortImage("WorkingReload483");
            Assert.Equal(scene.Absolute(selected), session.MissionFortFileName);
            session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
            login.Game.Authority.Server = false;
            using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
            using (login.Game.PinCurrentRuntime(session))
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
                    // 서버 설치도 현재 fortSpec을 다시 선택해 같은 작업본을 읽는다
                    MissionFortFileSelection fresh = selector("WorkingReload483");
                    fileNames.Add(fresh.FileName);
                    session.Templates.LoadFile(1, new FortTemplate(), session.MissionFortFileName, new TemplateFileLoadHooks
                    {
                        Read = _ => fresh.Read(),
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
                Cursor = () => { calls.Add("Cursor"); session.BuildCursorDevices(login.Table.Types); },
            });
            Assert.Equal(new[] { "Building", "Motion", "RuntimeLoad", "Devastation", "CarrierDrop", "PriestPrayer", "Builder", "Placement", "Cursor" }, calls);
            CompleteLoginToFourteen(session, login, transport);

            Assert.Equal(14u, session.LocalConnectionPhase);
            Assert.Equal(1u, session.MissionPlayer.PlayerKnown);
            Assert.Equal(2, fortReads.Count);
            Assert.Equal(selected, fortReads[0]);
            Assert.Equal(selected, fortReads[1]);
            Assert.Equal(new[] { scene.Absolute(selected), scene.Absolute(selected) }, fileNames);
            Assert.Equal(1, session.Templates.OwnedImages);
            CheckReloadTerrain483(session.Templates.Template(1), FortTemplate.Parse(scene.Changed, table));
            Assert.True(assets.ReadAllBytes("d/thewarbegins.fort").SequenceEqual(scene.Original));
            Assert.Null(assets.TryReadAllBytes("d/WorkingReload483.fort"));
        }
    }

    /// <summary>Guide·외부 소유자가 사라져도 현재 Session의 선택·읽기 장치는 같은 namespace다.</summary>
    /// <remarks>cpppj <c>CampaignMissionReloadSource_SessionOwnsReaderAfterScriptAndEditorOwnersRelease</c>의 DN 상당이다.
    /// DN 작업 장면은 참조 계산 작업 공간을 두지 않으므로(파일·장부는 장면 수명) 대본 반납 뒤 선택자 소유권을 고정한다.
    /// 선택자 폐쇄가 설정·원본·임시 파일을 붙잡고 있어 대본 없이도 같은 fortSpec으로 두 번 읽고 14까지 간다.
    /// 작업 공간 잠금 반납(원문 weak 만료 갈래)은 DN에 대응 표면이 없어 검사하지 않는다.</remarks>
    [Fact]
    public void SessionOwnsReaderAfterScriptAndEditorOwnersRelease()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);
        var table = MissionFortLoad.LoadTypeTable(assets);
        using var scene = new ReloadSourceScene(assets, "owner");
        var fortReads = new List<string>();
        var config = new ConfigInterface(path =>
        {
            if (path.EndsWith(".fort", StringComparison.OrdinalIgnoreCase))
            {
                fortReads.Add(path);
            }

            string absolute = scene.Absolute(path);
            if (File.Exists(absolute))
            {
                return File.ReadAllBytes(absolute);
            }

            return assets.TryReadAllBytes(path);
        });
        config.Configuration.Assign("DataDir=\"d\"\nmissionSpec=\"d/{local.1}.english\"\nfortSpec=\"maps/{local.1}.fort\"\n[END]\n");
        MissionFortFileSelector selector;
        using (var mission = new MissionScript(config, "WorkingReload483"))
        {
            Assert.True(mission.Loaded);
            selector = mission.FortFileSelector(path => scene.Absolute(path));
        }

        // 대본 반납 뒤에도 선택자는 같은 설정·원본·임시 파일을 붙잡는다
        File.WriteAllBytes(scene.Absolute("maps/WorkingReload483.fort"), scene.Changed);
        using var login = new Scene();
        using var transport = login.MakeTransport();
        login.Subscribers.MySubscriber.Value = 1u;
        var storage = new RawSurfaceStorage();
        var fileNames = new List<string>();
        HostSession session = login.NewSession("WorkingReload483", storage, name =>
        {
            Assert.Equal("WorkingReload483", name);
            MissionFortFileSelection selected = selector(name);
            fileNames.Add(selected.FileName);
            return selected;
        });
        session.BeginMissionFortLogin(false);
        session.PrepareMissionFortImage("WorkingReload483");
        session.InstallMissionFortLoginZone(ZoneHooks(transport), 6799u, OwnedRequest());
        login.Game.Authority.Server = false;
        using HostMissionRuntime runtime = HostMissionRuntime.Create(session, storage);
        using (login.Game.PinCurrentRuntime(session))
        {
            session.BindCampaignTransport(transport, runtime);
        }

        session.LoadMissionFortWorld(new HostSessionLoadHooks
        {
            Building = () => { },
            Motion = () => { },
            RuntimeLoad = () => { },
            Devastation = () => { },
            CarrierDrop = () => { },
            PriestPrayer = () => { },
            Builder = () => { },
            Placement = () =>
            {
                MissionFortFileSelection fresh = selector("WorkingReload483");
                fileNames.Add(fresh.FileName);
                session.Templates.LoadFile(1, new FortTemplate(), session.MissionFortFileName, new TemplateFileLoadHooks
                {
                    Read = _ => fresh.Read(),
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
            Cursor = () => session.BuildCursorDevices(login.Table.Types),
        });
        CompleteLoginToFourteen(session, login, transport);

        Assert.Equal(14u, session.LocalConnectionPhase);
        Assert.Equal(1u, session.MissionPlayer.PlayerKnown);
        Assert.Equal(2, fortReads.Count);
        Assert.Equal(new[] { scene.Absolute("maps/WorkingReload483.fort"), scene.Absolute("maps/WorkingReload483.fort") }, fileNames);
        CheckReloadTerrain483(session.Templates.Template(1), FortTemplate.Parse(scene.Changed, table));
    }

    /// <summary>지역 송신용 읽기 실패를 원본 fallback이나 전역 manager 공개로 바꾸지 않는다.</summary>
    /// <remarks>cpppj <c>CampaignMissionReloadSource_SelectedMissingEmptyAndThrowKeepGlobalManagerAbsent</c>의 DN 상당이다.
    /// DN도 부재·빈 파일·외부 I/O 예외를 모두 선택 source에서 그대로 전파하며 Template 저장소·세션 상태를 바꾸지 않는다.
    /// 부재는 읽기 경계가 파일 없음 진단(<c>InvalidOperationException</c>)으로, 빈 파일은 선택 실패 진단
    /// (<c>InvalidDataException</c>)으로, 외부 예외는 그대로 전파됨을 고정한다.
    /// 전역 manager·헤더가 비어 있음과 단계 미전진을 고정한다.</remarks>
    [Fact]
    public void SelectedMissingEmptyAndThrowKeepGlobalManagerAbsent()
    {
        string? directory = GameDataLocator.FindDataDirectory();
        Assert.NotNull(directory);
        var assets = GameFileSystem.Open(directory!);

        // 파일 없음, 빈 파일, 예외의 세 경우를 차례로 시험한다.
        for (uint mode = 0; mode < 3; mode++)
        {
            int calls = 0;
            var config = new ConfigInterface(path =>
            {
                if (path.EndsWith(".english", StringComparison.OrdinalIgnoreCase))
                {
                    return assets.TryReadAllBytes(path);
                }

                calls++;
                if (mode == 0)
                {
                    return null;
                }

                if (mode == 1)
                {
                    return Array.Empty<byte>();
                }

                throw new InvalidOperationException("선택 재적재 실패");
            });
            config.Configuration.Assign("missionSpec=\"d/{local.1}.english\"\nfortSpec=\"d/{local.1}.fort\"\n[END]\n");
            using var mission = new MissionScript(config, "thewarbegins");
            Assert.True(mission.Loaded);
            MissionFortFileSelector selector = mission.FortFileSelector();
            using var login = new Scene();
            var storage = new RawSurfaceStorage();
            HostSession session = login.NewSession("thewarbegins", storage, selector);
            session.BeginMissionFortLogin(false);
            if (mode == 0)
            {
                Assert.StartsWith("게임 파일을 찾을 수 없다", Assert.Throws<InvalidOperationException>(() => session.PrepareMissionFortImage("thewarbegins")).Message);
            }
            else if (mode == 1)
            {
                Assert.StartsWith("미션 Fort 선택 읽기 실패", Assert.Throws<InvalidDataException>(() => session.PrepareMissionFortImage("thewarbegins")).Message);
            }
            else
            {
                Assert.Equal("선택 재적재 실패", Assert.Throws<InvalidOperationException>(() => session.PrepareMissionFortImage("thewarbegins")).Message);
            }

            Assert.Equal(1, calls);
            Assert.NotEqual(14u, session.LocalConnectionPhase);
            Assert.False(session.NativeLoaded);
            Assert.False(session.Templates.HasManager(1));
            Assert.Equal(0, session.Templates.OwnedImages);
        }
    }
}
