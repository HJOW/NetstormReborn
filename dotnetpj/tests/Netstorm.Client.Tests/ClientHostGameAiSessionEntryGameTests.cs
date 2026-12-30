using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientHostGameAiSessionEntryGameTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>R6-G1 AI 세션 진입점 6종의 제품 결선을 검사한다.
/// 근거: cpppj RawCampaignSession.cpp 2886~2965행 조립·RawCampaignRitual.inc 160행·원본 00485e40 전역 보충 부모.
/// 2026-12-13 R6-G1에서 추가했다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientHostGameAiSessionEntryGameTests
{
    /// <summary>일반 전투 State7 진입으로 제품 세션을 만든다. 같은 하네스는 ClientNativeBattleWorldFrameTests의 진입부를 따른다.</summary>
    private static (EditorTempRoot Temp, ClientHostGame Game, HostSession Battle) PrepareGeneralBattleSession()
    {
        // DN-ISO-1a에서 격리를 추가했다. 실제 사용자 폴더 대신 임시 폴더에 !state.dat를 쓰게 한다.
        var temp = new EditorTempRoot(isolateUserData: true);
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        // 일반 전투 시험에 쓰는 요새 이름이다.
        const string fortName = "KQ98";
        byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; temp.Seed("d/" + fortName + ".fort", fort);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        startup.Configuration.SetInt("tracelevel", 29);
        // 다른 실행과 고정 포트를 공유하지 않되 실제 TCP 리스너는 그대로 연다.
        startup.Configuration.SetInt("gameServerPort", 0);
        using var diagnostics = new MemoryStream();
        var input = new InputQueue(); var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        game.NativeOptions.Trace.Log.Stream = diagnostics;
        startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
        game.NativeOptions.Window.LogicalWidth = 1024; game.NativeOptions.Window.LogicalHeight = 768;
        game.NativeOptions.Window.PresentWidth = 1024; game.NativeOptions.Window.PresentHeight = 768;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임의 비공개 필드에 값을 넣는다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        // 게임의 비공개 초기화 메서드를 이름으로 부른다.
        void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Init("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        Set("_mainMenu", menu); var strings = Field<ScriptStringRing>("_scriptStrings"); var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
        Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); menus.BindInput(input, _ => { }, (_, _) => { });
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
        Init("InitializeNativeWarningMessages");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var colors = game.ColorSortInput; colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
        colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
        Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
        Init("InitializeNativeChatEditing"); Init("InitializeNativeChatGeometry");
        game.BindNativeMapView(() => menu.CurrentMapView); Init("PrepareNativeRenderer"); Init("InitializeNativeGumpForms"); Init("InitializeNativeTextPictures");
        Init("InitializeNativeProductionContext"); Init("InitializeNativeChatWindows"); Init("InitializeNativeMinimap"); Init("InitializeNativeHudDock");
        Init("InitializeNativeUberRoot"); Init("InstallClientPacketDispatch"); Init("InitializeNativeObjectHints"); Init("InitializeNativeFloatingSp");
        var resources = Field<ClientStateResources>("_stateResources");
        var audio = new HostMissionAudio(startup, () => 1, resources.Music); audio.PushMute(); Set("_missionAudio", audio); Init("BindNativeSceneMusic");
        var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
        Set("_editor", editor); Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
        var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var local = Field<ClientLocalStateGlobals>("_localState");
        var state = local.State; ClientPlayerRuntime.Initialize(gameplay);
        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); listener.Bind(new IPEndPoint(IPAddress.Any, 0));
        Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");
        var transport = game.EnsureNativeMetaTransport();
        var connections = Field<ClientConnectionGlobals>("_connections");
        var source = connections.PacketSources.Resolve(transport.Udp.Connection(12)!);
        Assert.NotNull(source);
        byte[] zone = new byte[86];
        zone[14] = 1; zone[15] = 1; zone[20] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(16), 0x11223344);
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(4), 0x89abcdef);
        BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(10), 0x12345678);
        Encoding.Latin1.GetBytes(" A%.B \0").CopyTo(zone, 24); Encoding.Latin1.GetBytes("Guild\0").CopyTo(zone, 56);
        uint zoneToken = local.ZonePackets.Adopt(zone);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 7);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x84..], 0);
        local.ZonePending.Value = 1;
        byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle;
        Array.Clear(handle); Encoding.Latin1.GetBytes("Player\0").CopyTo(handle, 0);
        game.DispatchOwnedNativeBattleStart(source, false);
        Init("PrepareNativeFrameInput");
        HostSession battle = gameplay.RequireSession();
        Assert.True(battle.NativeLoaded);
        Assert.True(battle.CampaignTransport.Transport.SharedNetwork().Tcp.IsListening());
        Assert.NotEqual(0u, battle.CampaignTransport.Transport.SharedNetwork().Tcp.ListeningPort());
        return (temp, game, battle);
    }

    /// <summary>기본 TCP 포트가 점유된 상태에서도 검사 세션은 별도의 실제 리스너를 연다.</summary>
    [Fact]
    public void BattleFixtureUsesAnotherPortWhenDefaultIsOccupied()
    {
        using var blocker = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            blocker.Bind(new IPEndPoint(IPAddress.Any, 6799));
            blocker.Listen(1);
        }
        catch (SocketException error) when (error.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            // 이미 다른 소켓이 기본 포트를 차지한 경우도 같은 충돌 조건이다.
        }
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            var tcp = prepared.Battle.CampaignTransport.Transport.SharedNetwork().Tcp;
            Assert.True(tcp.IsListening());
            Assert.NotEqual(0u, tcp.ListeningPort());
            Assert.NotEqual(6799u, tcp.ListeningPort());
        }
    }

    /// <summary>정지 명령이 실제 현재 월드와 시계·음향의 깊이를 왕복한다.</summary>
    [Fact]
    public void GamePauseUsesCurrentWorldClockAndAudio()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            prepared.Battle.WorldGlobals.MissionPost = true;
            bool before = prepared.Game.NativeGamePaused;
            Assert.True(prepared.Game.DispatchNativeGameMenuPause(new InputEvent(0x020000cf, 0, 0)));
            Assert.NotEqual(before, prepared.Game.NativeGamePaused);
            Assert.True(prepared.Game.DispatchNativeGameMenuPause(new InputEvent(0x820000cf, 0, 0)));
            Assert.NotEqual(before, prepared.Game.NativeGamePaused);
            Assert.True(prepared.Game.DispatchNativeGameMenuPause(new InputEvent(0x020000cf, 0, 0)));
            Assert.Equal(before, prepared.Game.NativeGamePaused);
        }
    }

    /// <summary>고향 보기 사건이 현재 플레이어의 객체를 읽어 실제 카메라에 즉시 적용한다.</summary>
    [Fact]
    public void GameMenuViewUsesCurrentPlayerAndImmediateCamera()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            int type = Enumerable.Range(0, Math.Min(256, surface.Storage.Types.Count)).First(i => (surface.Storage.Types[i].Flags2 & 0x30000) == 0);
            // 시험에서 조작하는 객체의 SID다.
            const int sid = 1;
            Span<byte> slot = battle.Pool.PhysicalMemory.Span.Slice(sid * RawSidPool.Stride, RawSidPool.Stride);
            slot[10] = (byte)type; slot[11] = 0;
            BinaryPrimitives.WriteSingleLittleEndian(slot[14..], 120f);
            BinaryPrimitives.WriteSingleLittleEndian(slot[18..], 110f);
            battle.MissionPlayer.PlayerKnown = 1; battle.MissionPlayer.BattleOwner = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(battle.PlayerRecords.AsSpan(180 + 0x7c, 4), sid);
            battle.CameraViewport = new RawCameraCommitGlobals(0, 15, 1024, 768, new(0, 0, 1024, 768), new(0, 0, 1024, 768), new(5, 6));
            uint revision = battle.LocalState.MetaRebuild.Value;
            uint redraw = battle.CameraWorldRedraw.Value;
            Assert.True(prepared.Game.DispatchNativeGameMenuView(new InputEvent(0x020000ae, 0, 0)));
            Assert.Equal(unchecked(revision + 1), battle.LocalState.MetaRebuild.Value);
            Assert.True(battle.CameraWorldRedraw.Value > redraw);
            Assert.True(prepared.Game.DispatchNativeGameMenuView(new InputEvent(0x820000ae, 0, 0)));
            Assert.Equal(unchecked(revision + 1), battle.LocalState.MetaRebuild.Value);
        }
    }

    /// <summary>제품 Session의 미리보기 예약이 같은 Kernel에 붙고 실제 기한에 부모와 Form을 해제한다.</summary>
    [Fact]
    public void CarrierPreviewUsesActualSessionClockAndKernel()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            int ghost = surface.Storage.FactoryExecutor().Create(battle.GameAux.NuggetType, SidAllocation.Client);
            battle.Pool.PhysicalMemory.Span[ghost * RawSidPool.Stride + 40] |= 8;
            var allocate = typeof(HostSession).GetMethod("AllocateContentPreview", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var construct = typeof(HostSession).GetMethod("ConstructContentPreview", BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.True((bool)allocate.Invoke(battle, null)!);
            var timer = (ContentPreviewProcess)typeof(HostSession).GetField("_pendingContentPreview", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(battle)!;
            construct.Invoke(battle, [ghost, 0.2f]);
            int form = timer.Form(); Assert.NotEqual(0, form); Assert.Equal(ghost, timer.Parent());
            Assert.Same(timer, battle.PlayerProcesses.FromForm(form));
            battle.ProcessTime.Value = timer.Fields.Deadline; timer.RunFrame();
            Assert.NotEqual(0, battle.Pool.Slot(ghost)[11] & RawSidPool.FreeBit);
            Assert.NotEqual(0, battle.Pool.Slot(form)[11] & RawSidPool.FreeBit);
        }
    }

    /// <summary>실제 사제의 너겟 내용물에서 Carrier 정기가 표시 자산과 만료 프로세스를 생성한다.</summary>
    [Fact]
    public void CarrierRegularCreatesPreviewForActualContainedNugget()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            int priest = surface.Storage.FactoryExecutor().Create(158, SidAllocation.Server);
            Span<byte> raw = battle.Pool.PhysicalMemory.Span.Slice(priest * RawSidPool.Stride, RawSidPool.Stride);
            raw[34] = 1; BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 120f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 110f);
            battle.SetWorldLoadingDepth(1);
            try { _ = battle.WorldContentCreate.Create(priest, battle.GameAux.NuggetType, 11, 0x20, 0, 0); }
            finally { battle.SetWorldLoadingDepth(0); }
            var prior = new HashSet<ContentPreviewProcess>();
            // 현재 Kernel에 이미 있던 미리보기는 이번 호출의 생성으로 세지 않는다.
            for (uint pid = 1; pid <= battle.Kernel.Capacity(); pid++) if (battle.Kernel.Get(pid) is ContentPreviewProcess old) prior.Add(old);
            Assert.Equal(0.2f, battle.HandleCarrierResourceRegular(priest, 0x491, 1, 0.2f));
            var created = new List<ContentPreviewProcess>();
            // 원본 프로세스 종류 47로 같은 Kernel에 들어온 새 객체만 찾는다.
            for (uint pid = 1; pid <= battle.Kernel.Capacity(); pid++) if (battle.Kernel.Get(pid) is ContentPreviewProcess current && !prior.Contains(current)) created.Add(current);
            ContentPreviewProcess timer = Assert.Single(created); int ghost = timer.Parent(); int form = timer.Form();
            Assert.Equal(battle.GameAux.NuggetType, (uint)battle.Pool.Slot(ghost)[10]); Assert.NotEqual(0, battle.Pool.Slot(ghost)[40] & 8);
            battle.ProcessTime.Value = timer.Fields.Deadline; timer.RunFrame();
            Assert.NotEqual(0, battle.Pool.Slot(ghost)[11] & RawSidPool.FreeBit); Assert.NotEqual(0, battle.Pool.Slot(form)[11] & RawSidPool.FreeBit);
        }
    }

    /// <summary>직접 Carrier 가상 표가 현재 장기 표면에서 같은 Session의 정기 본체로 분배된다.</summary>
    [Fact]
    public void NativeSurfaceDispatchesDirectCarrierRegular()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            int carrier = surface.Storage.FactoryExecutor().Create(158, SidAllocation.Server);
            BinaryPrimitives.WriteUInt32LittleEndian(battle.Pool.PhysicalMemory.Span.Slice(carrier * RawSidPool.Stride), 0x503d80);
            Assert.Equal(0f, surface.Storage.HandleDefaultRegular(carrier, 0x491, 0, 0.2f));
        }
    }

    /// <summary>제품 세션이 6종 진입점을 모두 바인딩했는지 중복 거부로 확인한다.</summary>
    [Fact]
    public void ProductBattleSessionBindsAllSixAiEntryPoints()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            Assert.Throws<InvalidOperationException>(() => battle.BindAiCollectorDropSound(() => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindAiStrategyDependentNotice(() => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindPriestDependentNotice(() => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindAiMoveSendRequest((_, _) => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindAiDeploySendRequest(_ => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindAiSacrificeMusicRequest(_ => { }));
        }
    }

    /// <summary>배치 송신은 실제 건설 요청 본체에 넘어간다. 본체 앞에서 유효하지 않은 타입은 범위 오류로 거부한다.</summary>
    [Fact]
    public void DeploySendReachesConstructionBody()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            var error = Assert.Throws<ArgumentOutOfRangeException>(() => prepared.Battle.SendAiDeployRequest(new ConstructionConfirmRequest(9999, 0, 0, 1, 0, 0, 0, 0, 0, 0)));
            Assert.Contains("건설 요청 타입/좌표", error.Message);
        }
    }

    /// <summary>이동 송신은 실제 등록표로 보내고 미연결 오류 없이 끝난다. 상대가 없으면 버리고, 수송 본문 검증에 걸리면 그 오류가 난다.</summary>
    [Fact]
    public void MoveSendRoutesToRegistryWithoutUnboundError()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            try { prepared.Battle.SendAiMoveRequest(9, new byte[18]); }
            catch (Exception error) { Assert.DoesNotContain("미연결", error.Message); }
        }
    }

    /// <summary>수집자 드롭 효과음은 미연결이 아니라 실제 음향에 넘어간다.</summary>
    [Fact]
    public void DropSoundDelegatesToAudioWithoutUnboundError()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            prepared.Battle.PlayAiCollectorDropSound();
        }
    }

    /// <summary>전략·사제 종속 통지는 미연결이 아니라 실제 너겟 보충에 넘어간다.</summary>
    [Fact]
    public void DependentNoticesDelegateToReplenishWithoutUnboundError()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            try { prepared.Battle.NotifyAiStrategyDependent(); }
            catch (InvalidOperationException error) { Assert.DoesNotContain("미연결", error.Message); }
            try { prepared.Battle.NotifyPriestDependent(); }
            catch (InvalidOperationException error) { Assert.DoesNotContain("미연결", error.Message); }
        }
    }
}
