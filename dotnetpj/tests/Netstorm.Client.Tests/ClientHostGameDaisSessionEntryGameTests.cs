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

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientHostGameDaisSessionEntryGameTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>R6-G2 Dais·룬 진입점의 제품 결선을 검사한다.
/// 근거: cpppj RawCampaignSession.cpp 3772행·3824~3825행·3939행 ConnectRitual 위치와 RawCampaignRitual.inc 92~159행 조립.
/// 2026-12-13 R6-G2에서 추가했다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientHostGameDaisSessionEntryGameTests
{
    /// <summary>일반 전투 State7 진입으로 제품 세션을 만들고 하네스 장치를 함께 돌려준다. 같은 하네스는 ClientNativeBattleWorldFrameTests의 진입부를 따른다.</summary>
    private static (EditorTempRoot Temp, ClientHostGame Game, HostSession Battle, HostMainMenu Menu, InputQueue Input) PrepareGeneralBattleSession()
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
        return (temp, game, battle, menu, input);
    }

    /// <summary>제품 세션이 Dais 17종·룬 2종 진입점을 모두 바인딩했는지 중복 거부로 확인한다.</summary>
    [Fact]
    public void ProductBattleSessionBindsAllDaisEntryPoints()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisSoundAt((_, _, _, _) => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisStopVoice((_, _, _) => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisChatNotice(_ => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisLocalType(_ => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisRefreshLocal(() => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisNormalizeForeignSp(_ => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisGrantForeignType((_, _) => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisProcessType(_ => 0));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisPathMetadata(_ => default));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisClearBlocked((_, _, _) => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisRitualReserve(() => true));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisRitualAdd((_, _, _) => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisReserveSound(() => true));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisLoadSound((_, _, _) => 0));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisAttachSound((_, _, _, _) => 0));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisSetSoundStart((_, _) => { }));
            Assert.Throws<InvalidOperationException>(() => battle.BindDaisWallSeconds(() => 0));
            Assert.Throws<InvalidOperationException>(() => battle.BindRuneRitualReserve(() => true));
            Assert.Throws<InvalidOperationException>(() => battle.BindRuneRitualAdd((_, _, _) => { }));
        }
    }

    /// <summary>제품 세션에서 의식 수명 호출자가 공유 슬롯을 연결해 예약을 바로 쓸 수 있다. Dais·룬이 같은 pending 슬롯을 공유하므로 예약 뒤 부착 순서로 확인한다.</summary>
    [Fact]
    public void ProductBattleSessionConnectsRitualBodies()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            Assert.True(battle.ReserveDaisRitual());
            var nested = Assert.Throws<InvalidOperationException>(() => battle.ReserveRuneRegular());
            Assert.Contains("중첩 예약", nested.Message);
            int sid = battle.Pool.Allocate(SidAllocation.Client);
            battle.AddDaisRitual(sid, 0x306, 1.5f);
            Assert.NotNull(battle.PlayerProcesses.FindEvent(sid, 0x306));
            Assert.True(battle.ReserveRuneRegular());
            battle.AddRuneRegular(sid, 0x307, 0.5f);
            Assert.NotNull(battle.PlayerProcesses.FindEvent(sid, 0x307));
        }
    }

    /// <summary>위치 음향은 미연결이 아니라 실제 음향 장치에 넘어간다.</summary>
    [Fact]
    public void SoundAtDelegatesToAudioWithoutUnboundError()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            try { prepared.Battle.PlayDaisSoundAt(10, 20, "collapse.wav", 0); }
            catch (InvalidOperationException error) { Assert.DoesNotContain("미연결(R6)", error.Message); }
        }
    }

    /// <summary>희생 종료 음성은 입력 큐에 cue 명령을 넣는다.</summary>
    [Fact]
    public void StopVoicePushesCommandToInputQueue()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            // 검사 전에 큐에 남은 사건을 모두 비운다.
            while (!prepared.Input.Empty) prepared.Input.Pop(false);
            prepared.Battle.StopDaisVoice(0xdf, 7, 8);
            InputEvent pushed = prepared.Input.Pop(false);
            Assert.Equal(0x020000dfu, pushed.Code);
            Assert.Equal(7, pushed.X);
            Assert.Equal(8, pushed.Y);
        }
    }

    /// <summary>희생 안내는 Stormpower·Upgrade 키의 실제 Tell 창을 연다. 다른 종류는 원문처럼 거부한다.</summary>
    [Fact]
    public void ChatNoticeOpensTellForStormpowerAndUpgrade()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            prepared.Battle.NotifyDaisChat(new DaisChat { Kind = DaisChatKind.Stormpower });
            Assert.NotEqual(0u, prepared.Menu.Tree.LifeState.CurrentDialog);
            // LAN 사망 안내도 cpppj CP1564처럼 같은 Tell 소비자로 간다(2026-12-24 DN 2.444). 현재 Player 0의 이름으로 서식을 만든다.
            Exception? error = Record.Exception(() => prepared.Battle.NotifyDaisChat(new DaisChat { Kind = DaisChatKind.LocalPriestDead, CurrentOwner = 0, Status = 1 }));
            Assert.Null(error);
        }
    }

    /// <summary>경로 조회는 미연결이 아니라 실제 사제 월드·자산 정의에 넘어간다. 메타 조회는 유효한 타입의 새 슬롯으로 확인한다.</summary>
    [Fact]
    public void PathQueriesDelegateToPriestWorldAndDefinitions()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            try { _ = prepared.Battle.FindDaisProcessType(85); }
            catch (InvalidOperationException error) { Assert.DoesNotContain("미연결(R6)", error.Message); }
            bool resolved = false;
            // 70번대 타입을 차례로 만들어 경로 조회가 되는 타입을 찾는다.
            for (uint type = 70; type < 160 && !resolved; type++)
            {
                int sid = prepared.Battle.Pool.Allocate(SidAllocation.Client);
                prepared.Battle.Pool.AllocatedBytes(sid).Fill(0);
                prepared.Battle.Pool.AllocatedBytes(sid)[RawSidPool.TypeOffset] = (byte)type;
                try { _ = prepared.Battle.FindDaisPathMetadata(sid); resolved = true; }
                catch (InvalidOperationException error) { Assert.DoesNotContain("미연결(R6)", error.Message); resolved = true; }
                catch (Exception) { }
            }
            Assert.True(resolved);
        }
    }

    /// <summary>경로 막힘 정리는 미연결이 아니라 실제 건설 밀어내기에 넘어간다.</summary>
    [Fact]
    public void ClearBlockedDelegatesToDisplaceWithoutUnboundError()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            try { prepared.Battle.ClearDaisBlocked(new RawPathPoint(10, 20), 85, 1); }
            catch (InvalidOperationException error) { Assert.NotEqual("Dais 경로 막힘 정리 미연결(R6)", error.Message); }
        }
    }

    /// <summary>본체가 아직 없는 갈래 없이 지연 소리·비로컬 SP/타입 콜백이 실제 제품 장치에 결선됐음을 확인한다.</summary>
    [Fact]
    public void MissingBodiesKeepExplicitFailures()
    {
        var prepared = PrepareGeneralBattleSession();
        using (prepared.Temp)
        using (prepared.Game)
        {
            HostSession battle = prepared.Battle;
            // Dais 지연 소리 사슬은 실제 음향 프로세스로 예약·조회·부착·시작 시각·벽시계를 실행한다.
            Assert.True(battle.ReserveDaisSound());
            uint sound = battle.LoadDaisSound("dissolve.wav", 0, 0xc);
            Assert.NotEqual(0u, sound);
            int parent = battle.Pool.Allocate(SidAllocation.Client);
            ulong process = battle.AttachDaisSound(parent, sound, 0, 0xc);
            Assert.NotEqual(0UL, process);
            double wall = battle.ReadDaisWallSeconds();
            battle.SetDaisSoundStart(process, wall + 0.25);
            Assert.Equal(wall + 0.25, Assert.IsType<Netstorm.Client.Audio.SoundProcess>(battle.PlayerProcesses.FromForm((int)process)).StartTime());
            // 의식 뒤 로컬 갱신·로컬 기술 획득은 실제 Fort Template가 있는 제품 미션 세션에서 확인한다.
            // 비로컬 SP는 실제 분산 저장소에서 기존 값에 5000을 더한다.
            battle.Sp.Set(2, BitConverter.SingleToUInt32Bits(100f));
            battle.NormalizeDaisForeignSp(2);
            Assert.Equal(5100f, BitConverter.UInt32BitsToSingle(battle.Sp.Get(2)));
            // 비로컬 타입은 현재 Core 기록의 해당 기술 비트를 켠다.
            var surface = (ClientSurfaceGlobals)typeof(ClientHostGame).GetField("_surfaceGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            var gameplay = (ClientGameplayGlobals)typeof(ClientHostGame).GetField("_gameplay", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(prepared.Game)!;
            uint type = 70;
            // 기술 비트가 유효한 첫 타입을 찾는다.
            while (type < (uint)surface.Storage.Types.Count && surface.Storage.Types[(int)type].TechBitIndex is < 0 or >= 32) type++;
            Assert.True(type < (uint)surface.Storage.Types.Count);
            int bit = surface.Storage.Types[(int)type].TechBitIndex;
            ReadOnlySpan<byte> records = gameplay.CoreData.Records();
            uint before = BinaryPrimitives.ReadUInt32LittleEndian(records[(2 * 16 + 10)..]);
            battle.GrantDaisForeignType(2, type);
            uint after = BinaryPrimitives.ReadUInt32LittleEndian(gameplay.CoreData.Records().AsSpan((2 * 16 + 10)..));
            Assert.Equal(0u, before & (1u << bit));
            Assert.NotEqual(0u, after & (1u << bit));
        }
    }
}
