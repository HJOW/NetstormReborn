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
using Netstorm.Net;

// 실제 Game 프레임에서 메타 진입을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 현재 상태와 실제 Fort·World를 통해 메타 검색을 시작한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientNativeMetaEnterGameTests
{
    /// <summary>예약된 State19가 공통 분배와 실제 소유자를 지나 검색으로 이어진다.</summary>
    [Theory]
    [InlineData(false, false, 0)]
    [InlineData(true, false, 0)]
    [InlineData(false, true, 0)]
    [InlineData(false, false, 1)]
    [InlineData(false, false, 2)]
    [InlineData(false, false, 3)]
    [InlineData(false, false, 4)]
    [InlineData(false, false, 5)]
    [InlineData(false, false, 6)]
    [InlineData(false, false, 7)]
    [InlineData(false, false, 8)]
    [InlineData(false, false, 9)]
    [InlineData(false, false, 10)]
    [InlineData(false, false, 11)]
    [InlineData(false, false, 12)]
    [InlineData(false, false, 13)]
    public void FrameEntersMetaWorldAndSearches(bool reconnect, bool failModules, int zoneCase)
    {
        using var temp = new EditorTempRoot();
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        string fortName = zoneCase is 8 or 9 or 10 or 11 or 12 or 13 ? "KQ98" : "BC1Menu";
        byte[] fort = startup.Files.TryReadAllBytes("d/" + fortName + ".fort")!; temp.Seed("d/" + fortName + ".fort", fort);
        startup.Configuration.Set("fortSpec", "d/{local.1}.fort");
        if (zoneCase is 12 or 13) startup.Configuration.SetInt("tracelevel", 29);
        using var diagnostics = new MemoryStream();
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        if (zoneCase is 12 or 13) game.NativeOptions.Trace.Log.Stream = diagnostics;
        // 창 없는 검사에서도 현재 설정과 실제 논리·표시 크기를 일치시켜 OS 창 이동 분기를 선택하지 않는다.
        startup.Configuration.SetInt("SCREENW", 1024); startup.Configuration.SetInt("SCREENH", 768);
        game.NativeOptions.Window.LogicalWidth = 1024; game.NativeOptions.Window.LogicalHeight = 768;
        game.NativeOptions.Window.PresentWidth = 1024; game.NativeOptions.Window.PresentHeight = 768;
        // 현재 Game의 같은 장기 소유자를 조회한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 시험에서 준비한 실제 장치를 Game 소유자에 설치한다.
        void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, value);
        // 제품의 실제 초기화 위치를 호출한다.
        void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Init("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        Set("_mainMenu", menu); var strings = Field<ScriptStringRing>("_scriptStrings"); var windows = new HostHtmlWindows(menu, input, () => 1, _ => { });
        windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, input, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, input, strings, () => 1, _ => 0, _ => { });
        Set("_htmlWindows", windows); Set("_htmlText", text); Set("_htmlMenus", menus); Set("_htmlFactory", factory); menus.BindInput(input, _ => { }, (_, _) => { });
        // 일반 피해의 Tell과 경고도 같은 실제 메뉴/HTML 장치에 연결한다.
        Set("_menuInput", new HostMenuInput(menu, windows, factory, input, strings, () => { }, action => throw new InvalidOperationException(action.ToString())));
        Init("InitializeNativeWarningMessages");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
        var colors = game.ColorSortInput; colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
        colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new()); colors.Rebuild(0);
        Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
        Init("InitializeNativeChatEditing"); Init("InitializeNativeChatGeometry");
        game.BindNativeMapView(() => menu.CurrentMapView); Init("PrepareNativeRenderer"); Init("InitializeNativeGumpForms"); Init("InitializeNativeTextPictures"); Init("InitializeNativeProductionContext"); Init("InitializeNativeChatWindows"); Init("InitializeNativeMinimap"); Init("InitializeNativeHudDock"); Init("InitializeNativeUberRoot"); Init("InstallClientPacketDispatch");
        Init("InitializeNativeObjectHints"); Init("InitializeNativeFloatingSp");
        var resources = Field<ClientStateResources>("_stateResources");
        var audio = new HostMissionAudio(startup, () => 1, resources.Music); audio.PushMute(); Set("_missionAudio", audio); Init("BindNativeSceneMusic");
        var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var editor = new HostEditorSelection(startup, strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
        Set("_editor", editor); Encoding.ASCII.GetBytes(fortName + "\0").CopyTo(resources.FortNames.CurrentBytes());
        var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var state = Field<ClientLocalStateGlobals>("_localState").State; ClientPlayerRuntime.Initialize(gameplay);
        using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); listener.Bind(new IPEndPoint(IPAddress.Any, 0));
        Field<ClientNsInfoGlobals>("_nsInfoGlobals").RootServerBroadcastPort.Value = ((IPEndPoint)listener.LocalEndPoint!).Port;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 19); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x44..], uint.MaxValue);
        Init("PrepareNativeFrameInput");
        Assert.True(surface.Storage.OwnerMode.Challenge); Assert.Same(gameplay.RequireSession(), Field<HostMissionRuntime>("_missionRuntime").Session);
        Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Phase.Span));
        Assert.Equal(35u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        // 같은 실제 메타 World를 정리하면서 전투 시작의 현재 상자를 캡처한다.
        var local = Field<ClientLocalStateGlobals>("_localState"); var source = game.EnsureNativeMetaTransport();
        var connections = Field<ClientConnectionGlobals>("_connections");
        using var pin = connections.PacketSources.Resolve(source.Udp.Connection(12)!);
        Assert.NotNull(pin); Assert.Same(source, pin.Device);
        uint deckToken = gameplay.RequireSession().WorldProductionDeck.Get(1);
        Assert.NotEqual(0u, deckToken);
        byte[] zone = new byte[zoneCase == 0 ? 15 : 86];
        if (zoneCase != 0)
        {
            zone[14] = 1; zone[15] = 1; zone[20] = 1;
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(16), 0x11223344);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(4), 0x89abcdef);
            BinaryPrimitives.WriteUInt32LittleEndian(zone.AsSpan(10), 0x12345678);
            Encoding.Latin1.GetBytes(" A%.B \0").CopyTo(zone, 24); Encoding.Latin1.GetBytes("Guild\0").CopyTo(zone, 56);
        }
        uint zoneToken = local.ZonePackets.Adopt(zone);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 7); BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x80..], zoneToken);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x84..], reconnect ? 1u : 0);
        local.ZonePending.Value = 1; var request = new ClientNativeBattleStartingRequest { Reconnect = reconnect }; bool loading = false;
        var globals = game.BindNativeBattleStartingGlobals(); Assert.Same(local.State, globals.State); Assert.Same(local.ZonePending, globals.ZonePending);
        game.PrepareOwnedNativeBattleStarting(request, () => loading = true);
        Assert.True(loading); Assert.True(request.StoredZone); Assert.Equal(zoneToken, request.ZoneToken);
        Assert.True(surface.Storage.OwnerMode.Battle); Assert.True(surface.Storage.Links.Battle); Assert.False(surface.Storage.OwnerMode.Challenge);
        Assert.False(gameplay.Borrowed()); Assert.False(surface.Storage.Borrowed()); Assert.False(source.Released);
        Assert.Same(source.Tcp, pin.Network.Tcp); Assert.Same(source.Udp, pin.Network.Udp);
        Assert.Throws<ArgumentOutOfRangeException>(() => gameplay.ProductionDeckStorage.Bytes(deckToken));
        // 정리 뒤 현재 이름을 읽어 기존 Source와 Fort 파일 장치를 다음 World에 인계한다.
        byte[] handle = Field<ClientSubscriberGlobals>("_subscriberGlobals").Handle; Array.Clear(handle); handle[0] = (byte)'H'; handle[1] = 0x80;
        // 같은 Registry의 실제 Editor 복합 장치를 만들고 Source 장부에 공개한다.
        CompositeMissionTransport CreateEditor()
        {
            var hooks = new PacketDispatchHooks { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } };
            var editorTransport = new CompositeMissionTransport(CompositeTransportRole.Editor, gameplay.PlayerRecords.Records, () => false, hooks, connections.Registry, game);
            connections.PacketSources.Publish(editorTransport); editorTransport.Serve((uint)((IPEndPoint)listener.LocalEndPoint!).Port); return editorTransport;
        }
        var unrelated = CreateEditor(); Set("_nativeEditorTransport", unrelated);
        game.PrepareOwnedNativeBattleWorldHandoff(request, pin);
        Assert.Equal("H\u0080", request.Handle); Assert.Same(source.Tcp, pin.Network.Tcp);
        Assert.False(unrelated.EditorTransport.ClientAlive); Assert.False(unrelated.EditorTransport.ListenerAlive); Assert.True(unrelated.Released); Assert.True(unrelated.EditorTransport.Released);
        // 인계할 같은 Editor Source는 외부 참조만 반납하고 실제 연결은 유지한다.
        var same = CreateEditor(); using var editorPin = connections.PacketSources.Resolve(same.EditorTransport.Client);
        Assert.NotNull(editorPin); Set("_nativeEditorTransport", same);
        game.PrepareOwnedNativeBattleWorldHandoff(request, editorPin);
        Assert.True(same.EditorTransport.ClientAlive); Assert.True(same.EditorTransport.ListenerAlive); Assert.False(same.Released);
        same.CloseRoom(); editorPin.Dispose(); Assert.True(same.Released); Assert.True(same.EditorTransport.Released);
        Array.Fill(handle, (byte)0xff);
        Assert.Throws<ArgumentOutOfRangeException>(() => game.PrepareOwnedNativeBattleWorldHandoff(request, pin));
        Assert.Equal("H\u0080", request.Handle);
        // 실제 모드 관문은 새 World를 빌리기 전에 검사하며 State8이나 PlayerKnown을 합성하지 않는다.
        var players = gameplay.PlayerRecords.Records; byte[] playerSnapshot = players.ToArray();
        var core = gameplay.CoreData.Current;
        var random = Field<GameRandom>("_gameRandom"); var crt = Field<CrtRandom>("_crtRandom");
        uint randomState = random.State(), crtState = crt.State();
        var sp = Field<ClientSpGlobals>("_spGlobals").Store; bool spReady = sp.Initialized; uint spOffset = sp.Offset;
        gameplay.World.MissionPost = true;
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleSession(request));
        gameplay.World.MissionPost = false;
        // 생성자 중간의 이름 실패도 앞선 모드 쓰기는 유지하고 이번 실제 대여만 반납한다.
        surface.IslandModes.ChaffMode = true; surface.IslandModes.Special = true; surface.IslandModes.Fort = true;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x84..], reconnect ? 0u : 1);
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleSession(request));
        Assert.False(gameplay.Borrowed()); Assert.False(surface.Storage.Borrowed());
        Assert.False(surface.IslandModes.Special); Assert.False(surface.IslandModes.Fort); Assert.False(surface.IslandModes.ChaffMode);
        Assert.Equal(playerSnapshot, players.ToArray()); Assert.Equal(core, gameplay.CoreData.Current);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x84..], reconnect ? 1u : 0);
        request.CaptureCurrentHandle([0]);
        if (!reconnect)
        {
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleSession(request));
            Assert.False(gameplay.Borrowed()); Assert.False(surface.Storage.Borrowed());
            request.CaptureCurrentHandle([(byte)'H', 0x80, 0]);
        }
        HostSession battle = game.PrepareNativeGeneralBattleSession(request);
        Assert.Same(battle, gameplay.RequireSession()); Assert.Same(battle, Field<HostMissionRuntime>("_missionRuntime").Session);
        Assert.Equal(core, gameplay.CoreData.Current); Assert.Equal(playerSnapshot, players.ToArray());
        Assert.Same(surface.Storage.Pool, battle.Pool); Assert.Same(surface.IslandModes, battle.IslandModes);
        Assert.Same(surface.Storage.PriestOwnerState, battle.PriestState.Priests.GetOwnerState());
        Assert.Same(random, battle.Game); Assert.Same(crt, battle.Crt); Assert.Same(sp, battle.Sp);
        Assert.Equal(randomState, random.State()); Assert.Equal(crtState, crt.State());
        Assert.Equal(spReady, sp.Initialized); Assert.Equal(spOffset, sp.Offset);
        Assert.False(battle.PriestState.Regen.ModeBlocked); Assert.False(battle.NativeLoaded);
        // Login을 준비하기 전 원문439ae3 자연 타이머 호출자는 아무 것도 하지 않는다.
        Assert.False(battle.HasGeneralBattleLogin); battle.RunGeneralBattleLoginTimer();
        var objectState = (FortObjectLoadState)typeof(HostSession).GetField("_fortState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(battle)!;
        Assert.False(objectState.Mission); Assert.False(objectState.Fort); Assert.False(objectState.Special); Assert.False(objectState.ChaffMode);
        uint scope = resources.Templates.SerializationGlobals.Scope;
        objectState.Scope = scope ^ 1; Assert.Equal(scope ^ 1, resources.Templates.SerializationGlobals.Scope); objectState.Scope = scope;
        Assert.Equal(reconnect ? new byte[] { 0, 0xff, 0xff, 0xff } : new byte[] { (byte)'H', 0x80, 0, 0xff }, handle[..4]);
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
        Assert.Same(source.Tcp, pin.Network.Tcp); Assert.False(source.Released);
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleSession(request));
        // 같은 실제 일반 전투 Session이 기존 메타 TCP/UDP와 표를 인계하며 새 내부 연결을 만들지 않는다.
        var burning = Field<HostMissionBurning>("_missionBurning"); Assert.False(burning.ConstructionPrepared);
        Assert.Throws<InvalidOperationException>(() => battle.PathStarter);
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleModules(battle));
        Assert.Throws<InvalidOperationException>(() => game.InstallNativeGeneralBattleZone(battle));
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleOptions(battle));
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleTerrain(battle));
        Assert.Throws<InvalidOperationException>(() => battle.GeneralBattleOptions);
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleIslands(battle));
        Assert.False(burning.ConstructionPrepared); Assert.False(battle.NativeLoaded);
        Assert.Throws<InvalidOperationException>(() => game.PrepareNativeDevastationWorld());
        Assert.Throws<InvalidOperationException>(() => battle.Load(new()));
        Assert.Throws<InvalidOperationException>(() => battle.WithEditorPrefixUi(() => Assert.Fail("일반 전투에서 Editor prefix를 호출하면 안 된다")));
        bool zoneHost = zoneCase is 1 or 3 or 4 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13;
        using var transport = game.BindNativeCampaignTransport(battle, Field<HostMissionRuntime>("_missionRuntime"), pin.Network, zoneHost ? CompositeTransportRole.LanHost : CompositeTransportRole.LanClient);
        Assert.Same(source.Tcp, transport.SharedNetwork().Tcp); Assert.Same(source.Udp, transport.SharedNetwork().Udp);
        Assert.Same(source, transport.SharedNetwork().Lifetime); Assert.Same(transport, battle.CampaignTransport.Transport);
        if (zoneHost) Assert.NotNull(transport.InternalTransport);
        else Assert.Throws<InvalidOperationException>(() => transport.InternalTransport);
        using var handed = connections.PacketSources.Resolve(source.Udp.Connection(12)!);
        Assert.NotNull(handed); Assert.Same(transport, handed.Device); Assert.Same(source.Udp, handed.Network.Udp);
        // 마지막 Cursor의 실제 표시 장치 누락은 앞선 건설·이동·Devastation을 보존하고 동기 범위만 닫는다.
        if (failModules)
        {
            object renderer = Field<object>("_nativeRendererDevices"); Set("_nativeRendererDevices", null!);
            try { Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleModules(battle)); }
            finally { Set("_nativeRendererDevices", renderer); }
            Assert.True(burning.ConstructionPrepared); Assert.False(battle.NativeLoaded); Assert.False(battle.GeneralBattleModulesPreparing);
            Assert.NotNull(battle.PathStarter); Assert.Throws<InvalidOperationException>(battle.EnsureDevastationNotConnected);
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleModules(battle));
        }
        else
        {
            uint known = gameplay.Player.PlayerKnown;
            game.PrepareNativeGeneralBattleModules(battle);
            Assert.True(burning.ConstructionPrepared); Assert.NotNull(battle.PathStarter); Assert.True(battle.NativeLoaded);
            Assert.False(battle.GeneralBattleModulesPreparing); Assert.Equal(known, gameplay.Player.PlayerKnown);
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleModules(battle));
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeCursorWorld());
            // Login 옵션 생성은 같은 현재 TYPE/범위/사용표만 빌리며 생성 시 현재 값과 난수를 보존한다.
            byte[] optionBytes = gameplay.BattleOptions.ToArray(); gameplay.GameAux.TypeUse.AsSpan().Fill(0x73);
            var optionRandom = battle.Game.State(); float radius = gameplay.ManaRadius, radiusSquared = gameplay.Energy.RadiusSquared;
            uint selected = gameplay.GameAux.GeyserType; float cost = surface.Storage.Types[(int)selected].Cost;
            RawMissionBattleOptions options = game.PrepareNativeGeneralBattleOptions(battle); Assert.Same(options, battle.GeneralBattleOptions);
            Assert.Equal(optionBytes, gameplay.BattleOptions); Assert.All(gameplay.GameAux.TypeUse, value => Assert.Equal(0x73, value));
            Assert.Equal(radius, gameplay.ManaRadius); Assert.Equal(radiusSquared, gameplay.Energy.RadiusSquared);
            Assert.Equal(cost, surface.Storage.Types[(int)selected].Cost); Assert.Equal(optionRandom, battle.Game.State());
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleOptions(battle));
            gameplay.ManaRanges[0] = 12.5f; gameplay.BattleOptions[4] = 0; gameplay.BattleOptions[0x10] = 0; gameplay.BattleOptions[0xf] = 4;
            options.ApplyDerived(); Assert.Equal(12.5f, gameplay.ManaRadius); Assert.Equal(156.25f, gameplay.ManaRadiusSquared);
            Assert.Equal(156.25f, gameplay.Energy.RadiusSquared); Assert.Equal(1000f, surface.Storage.Types[(int)selected].Cost); Assert.Equal(100u, gameplay.GameAux.RefundPercent);
            gameplay.GameAux.GeyserType = selected + 1; options.SetSelectedTypeCost(321.5f);
            Assert.Equal(321.5f, surface.Storage.Types.Memory.Span[(int)selected + 1].Cost); Assert.Equal(1000f, surface.Storage.Types[(int)selected].Cost);
            options.ClearTypes(); Assert.All(gameplay.GameAux.TypeUse, value => Assert.Equal(0, value)); Assert.Equal(optionRandom, battle.Game.State());
            gameplay.Energy.RadiusSquared = 625; Assert.Equal(625f, gameplay.ManaRadiusSquared);
            gameplay.ManaRadiusSquared = 156.25f; Assert.Equal(156.25f, gameplay.Energy.RadiusSquared);
            gameplay.GameAux.GeyserType = selected;
            if (!reconnect && zoneCase is 0 or 4)
            {
                // 실제 Native 중앙섬은 같은 범위/군도 전역·공간 해시와 Graph를 사용하며 준비 자체는 지형/난수를 만들지 않는다.
                if (zoneCase == 4) { gameplay.Authority.Server = true; gameplay.Authority.Boss = true; gameplay.GameAux.TerrainEnabled = 0; }
                Assert.Throws<InvalidOperationException>(() => battle.BuildGeneralBattleCentralIsland(new byte[] { 3, 1, 0, 0, 0, 0 }));
                uint islandCount = battle.TerrainBinding!.Islands.Count(); var beforeTerrainRandom = battle.Game.State();
                game.PrepareNativeGeneralBattleTerrain(battle);
                Assert.Equal(islandCount, battle.TerrainBinding.Islands.Count()); Assert.Equal(beforeTerrainRandom, battle.Game.State());
                Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleTerrain(battle));
                byte[] central = [3, 1, 0, 0, 0, 0]; ChunkRect bounds = surface.Construction.PlayerBounds().OriginPlacement(central);
                battle.BuildGeneralBattleCentralIsland(central);
                Assert.True(battle.TerrainBinding.Islands.Count() > 0); Assert.Contains(surface.Storage.Hash.BorrowEntries(0), sid => sid != 0);
                Assert.Equal((float)(bounds.Left + bounds.Right) * 8, gameplay.GameAux.CentralPosition[0]);
                Assert.Equal((float)(bounds.Top + bounds.Bottom) * 8, gameplay.GameAux.CentralPosition[1]);
                Assert.Equal(zoneCase == 4 ? 0u : 1u, gameplay.GameAux.Archipelago);
                if (zoneCase == 4) Assert.True(battle.IslandResidences.Count > 0);
                if (zoneCase == 4)
                {
                    // 같은 실제 청크/옵션을 빌리고 공유00542654를 즉시 쓰며 현재 World 수명을 유지한다.
                    byte oldSize = battle.BattleOptions[6]; int oldMargin = gameplay.GameAux.WorldGeyserMargin;
                    battle.BattleOptions[6] = 3; FortRandomRectangle whole = battle.WorldGeyserWholeBounds(); Assert.Equal(4, gameplay.GameAux.WorldGeyserMargin);
                    FortRandomRectangle firstCell = battle.WorldGeyserPartitionBounds(1, 3), lastCell = battle.WorldGeyserPartitionBounds(9, 3);
                    Assert.Equal(whole.Left, firstCell.Left); Assert.Equal(whole.Top, firstCell.Top); Assert.Equal(whole.Right, lastCell.Right); Assert.Equal(whole.Bottom, lastCell.Bottom);
                    gameplay.GameAux.WorldGeyserMargin = 17; Assert.Throws<ArgumentOutOfRangeException>(() => battle.WorldGeyserPartitionBounds(0, 0)); Assert.Equal(17, gameplay.GameAux.WorldGeyserMargin);
                    battle.BattleOptions[6] = oldSize; gameplay.GameAux.WorldGeyserMargin = oldMargin;
                    uint[] presence = Enumerable.Range(0, 9).Select(owner => BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(owner * 180 + 0x2c, 4))).ToArray(); byte[] hidden = battle.HiddenPlayers.ToArray();
                    // 원문 예산의 현재+2c와 숨김BYTE만 입력하고 다음 실제 Login을 위해 원래 필드를 돌려놓는다.
                    for (int owner = 0; owner < 9; owner++) BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(owner * 180 + 0x2c, 4), owner is 0 or 1 or 2 ? 0x80000000u : 0u);
                    // 숨김9BYTE 뷰의0번은 owner0/옵션62이며 참가자1~8은1~8번/옵션63~70이다.
                    battle.HiddenPlayers.Span[1..].Clear(); Assert.Equal(20, battle.WorldGeyserBudget()); battle.HiddenPlayers.Span[1] = 0x80; Assert.Equal(11, battle.WorldGeyserBudget());
                    // 나머지 Player 필드와 실제 옵션은 이 검사에서 변경하지 않는다.
                    for (int owner = 0; owner < 9; owner++) BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(owner * 180 + 0x2c, 4), presence[owner]);
                    hidden.CopyTo(battle.HiddenPlayers.Span);
                }
            }
        }
        if (zoneCase is 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13)
        {
            // 실제 Game 초기화의 분산 SP만 준비하며 known·로그인 완료·다음 State는 합성하지 않는다.
            if (!sp.Initialized) sp.Initialize();
            gameplay.Authority.Server = zoneHost; gameplay.Authority.Boss = zoneHost;
            Assert.Throws<InvalidOperationException>(() => battle.BuildGeneralBattleIsland(2));
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleIslands(battle));
            if (zoneCase is 8 or 12 or 13)
            {
                // 원문 LocalFort는 실제 객체 부모 확인보다 Reload를 먼저 실행하며 실패 접두를 보존한다.
                bool reloaded = false;
                Assert.Throws<InvalidOperationException>(() => battle.LoadGeneralBattleLocalFort(1, resources.FortBadges, resources.FortTypeConversion,
                    resources.FortCoreSeed, _ => reloaded = true, () => Assert.Fail("배지 전 SP 갱신"), () => Assert.Fail("배지 전 랭크 갱신")));
                Assert.True(reloaded);
            }
            game.PrepareNativeGeneralBattleTerrain(battle);
            uint beforeIslands = battle.TerrainBinding!.Islands.Count(), beforeFree = battle.Pool.FreeCount;
            uint beforeRandom = battle.Game.State(); byte[] beforeHeaders = resources.Templates.Headers.ToArray();
            game.PrepareNativeGeneralBattleIslands(battle);
            Assert.Equal(beforeIslands, battle.TerrainBinding.Islands.Count()); Assert.Equal(beforeFree, battle.Pool.FreeCount);
            Assert.Equal(beforeRandom, battle.Game.State()); Assert.Equal(beforeHeaders, resources.Templates.Headers.ToArray());
            Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattleIslands(battle));
            HostGeneralBattlePacketWriters? writers = null; HostGeneralBattleLogin? login = null; int allianceNotices = 0;
            if (zoneCase is 10 or 11 or 12 or 13)
            {
                // 실제 writer 준비는 현재 Player·설정·난수·중앙섬·전역 Template를 바꾸지 않는다.
                byte[] beforePlayers = players.ToArray(); uint[] beforeSettings = gameplay.GameAux.MissionSettings.ToArray();
                uint beforeCentral = local.CentralCreated.Value;
                writers = game.PrepareNativeGeneralBattlePacketWriters(battle);
                Assert.Same(writers, battle.GeneralBattlePacketWriters); Assert.Equal(players, writers.Metadata.Players);
                Assert.Equal(beforePlayers, players.ToArray()); Assert.Equal(beforeSettings, gameplay.GameAux.MissionSettings);
                Assert.Equal(beforeCentral, local.CentralCreated.Value); Assert.Equal(beforeRandom, battle.Game.State());
                Assert.Equal(beforeHeaders, resources.Templates.Headers.ToArray());
                Assert.Throws<InvalidOperationException>(() => game.PrepareNativeGeneralBattlePacketWriters(battle));
                if (zoneCase == 13)
                {
                    // 같은 실제 모듈의 생성은 Player/상태/옵션/시드/난수와 장기 고정 F를 변경하지 않는다.
                    RawPlayerParticipation party = battle.GeneralBattleParticipation;
                    byte[] blocks = new[] { state.Old, state.Phase, state.Immediate, state.Current, state.Next }.SelectMany(value => value.ToArray()).ToArray();
                    byte[] optionsBeforeLogin = gameplay.BattleOptions.ToArray(), playersBeforeLogin = players.ToArray();
                    Memory<byte> currentCore = gameplay.CoreData.Current; int resourceBits = gameplay.GameAux.ResourcePool;
                    var canonical = transport.Dispatch.SnapshotReceiver(0x6e); uint resultBeforeLogin = resources.Music.ResultState;
                    int configQueries = 0, wallQueries = 0;
                    startup.Configuration.SetInt("loginTimeout", 47);
                    game.PrepareNativeBattleLoginState(battle); var clientEffects = game.CreateNativeGeneralBattleLoginClientEffects(battle);
                    // 로그인 안내는 cpppj·웹/elecpj처럼 기록만 하고 화면 안내를 만들지 않는다(2.411, DN-MP-03-01). 접속함(3,·,1)·응답 없음·끊김 모두 같다.
                    int noticesBefore = game.NativeWarnings.Serials.ToArray().Count(value => game.NativeWarnings.Lookup(value) is not null);
                    clientEffects.PlayerNotice!(3, 1, 1); clientEffects.PlayerNotice!(2, 1, 1); clientEffects.PlayerNotice!(5, 1, 1); clientEffects.PlayerNotice!(2, 1, 0);
                    Assert.Equal(noticesBefore, game.NativeWarnings.Serials.ToArray().Count(value => game.NativeWarnings.Lookup(value) is not null));
                    var services = new HostGeneralBattleLoginServices
                    {
                        Participation = party, RequestPhase = resources.Music.ResultStateBox, Outpost = () => Field<ClientChallengeGlobals>("_challengeGlobals").Current,
                        Clock = WindowsCrtClock.Read, WallSeconds = () => { wallQueries++; return surface.WallSeconds(); },
                        ConfigInt = (key, fallback) => { configQueries++; startup.Configuration.ReadInt(key, ref fallback); return fallback; },
                        Server = game.CreateNativeGeneralBattleLoginServerEffects(battle),
                        Status = (kind, owner, parameter) =>
                        {
                            Assert.Equal(7u, kind); Assert.Equal(1u, owner); Assert.Equal(2u, parameter); allianceNotices++;
                            game.NativeWarnings.BattleStatus((int)kind, (int)owner, (int)parameter);
                        },
                        Client = clientEffects with { PlayerNotice = (_, _, _) => throw new IOException("동맹이 일반 참가자 알림 슬롯을 사용함") },
                        Timer = game.CreateNativeGeneralBattleLoginTimerEffects(battle),
                    };
                    // 같은 배열을 가진 다른 효과 부모는 준비 래치/전역을 쓰기 전에 거부한다.
                    var differentParty = new RawPlayerParticipation(OriginalEdition.Patch1078, players, battle.Alliances, battle.HiddenPlayers, new(), new());
                    Assert.Throws<ArgumentException>(() => battle.PrepareGeneralBattleLogin(services with { Participation = differentParty }));
                    Assert.Throws<ArgumentException>(() => battle.BindFixedAlliancePackets(differentParty, new()));
                    login = battle.PrepareGeneralBattleLogin(services); Assert.Same(login, battle.GeneralBattleLogin);
                    Assert.True(battle.HasGeneralBattleLogin);
                    // 원문 UberGump의 AI/간헐천 세 명령이 같은 메뉴 입력에서 현재 Session으로 전달된다.
                    game.BindNativeAiUtilityCommand(); var nativeMenuInput = Field<HostMenuInput>("_menuInput");
                    Assert.True(nativeMenuInput.AiUtilityCommand!(new InputEvent(AiUtilityCommandInput.BrainCrankMoneyCommand, 0, 0)));
                    Assert.False(nativeMenuInput.AiUtilityCommand!(new InputEvent(0x00012345, 0, 0)));
                    Assert.Equal(0, configQueries); Assert.Equal(0, wallQueries); Assert.Equal(0u, login.BeginSeed.Value); Assert.Equal(0, login.Timeout.Value);
                    Assert.Equal(blocks, new[] { state.Old, state.Phase, state.Immediate, state.Current, state.Next }.SelectMany(value => value.ToArray()).ToArray());
                    Assert.Equal(optionsBeforeLogin, gameplay.BattleOptions); Assert.Equal(playersBeforeLogin, players.ToArray());
                    Assert.Equal(currentCore, gameplay.CoreData.Current); Assert.Equal(resourceBits, gameplay.GameAux.ResourcePool); Assert.Equal(resultBeforeLogin, resources.Music.ResultState);
                    Assert.Same(canonical, transport.Dispatch.SnapshotReceiver(0x6e));
                    Assert.Throws<InvalidOperationException>(() => battle.PrepareGeneralBattleLogin(services));
                    double beforeStart = surface.WallSeconds(); login.Timer.Run(true); double afterStart = surface.WallSeconds();
                    Assert.Equal(47, login.Timeout.Value); Assert.InRange(local.LoginEnd.Value, beforeStart + 47, afterStart + 47);
                    Assert.Equal(1, configQueries); Assert.Equal(1, wallQueries); Assert.Equal(resultBeforeLogin, resources.Music.ResultState);
                    // 28h 응답이 같은 RunState를 거쳐 로그인 상태18/17을 원문 순서로 확정한다.
                    byte[] phaseBlob = local.State.Phase.ToArray(), currentBlob = local.State.Current.ToArray(), nextBlob = local.State.Next.ToArray();
                    uint sourceBeforeState = local.SourceType.Value;
                    try
                    {
                        byte[] reply = new byte[18]; reply[0] = 1; reply[1] = 0x28; reply[2] = 18;
                        BinaryPrimitives.WriteUInt16LittleEndian(reply.AsSpan(4), 10); BinaryPrimitives.WriteUInt16LittleEndian(reply.AsSpan(6), 0x4e);
                        reply[8] = 1; reply[9] = 0; BinaryPrimitives.WriteUInt32LittleEndian(local.State.Phase.Span, 16);
                        battle.ReceiveFixedLoginPacket(0x004b8940u, 1, null, reply);
                        Assert.Equal(18u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span)); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
                        Assert.Equal(0u, local.SourceType.Value); Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
                        Assert.Contains("Reconnection denied", Encoding.Latin1.GetString(diagnostics.ToArray()));
                        // 수락 응답은 즉시14를 같은 Run에서 확정한다.
                        currentBlob.CopyTo(local.State.Current.Span); nextBlob.CopyTo(local.State.Next.Span); BinaryPrimitives.WriteUInt32LittleEndian(local.State.Phase.Span, 16);
                        reply[9] = 1; battle.ReceiveFixedLoginPacket(0x004b8940u, 1, null, reply);
                        Assert.Equal(14u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span));
                        Assert.Contains("Reconnection accepted", Encoding.Latin1.GetString(diagnostics.ToArray()));
                        // 연결 중 프레임은 예약된 로그인 상태14를 실제 공통 Poll로 소비하고 다른 예약은 건드리지 않는다.
                        currentBlob.CopyTo(local.State.Current.Span); nextBlob.CopyTo(local.State.Next.Span); phaseBlob.CopyTo(local.State.Phase.Span);
                        BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 14); game.PollNativeGeneralBattleLoginFrame();
                        Assert.Equal(14u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span));
                        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span)); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
                        // 로그인 범위 밖(메뉴3) 예약은 이 프레임 소비자가 가져가지 않는다.
                        BinaryPrimitives.WriteUInt32LittleEndian(local.State.Next.Span, 3); game.PollNativeGeneralBattleLoginFrame();
                        Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
                        // 버전 불일치 28h는 실제 Tell 경로를 거쳐 상태12를 공통 확정한다.
                        currentBlob.CopyTo(local.State.Current.Span); nextBlob.CopyTo(local.State.Next.Span); phaseBlob.CopyTo(local.State.Phase.Span);
                        byte[] oldVersion = new byte[18]; oldVersion[0] = 1; oldVersion[1] = 0x28; oldVersion[2] = 18;
                        BinaryPrimitives.WriteUInt16LittleEndian(oldVersion.AsSpan(4), 9); BinaryPrimitives.WriteUInt16LittleEndian(oldVersion.AsSpan(6), 0);
                        oldVersion[8] = 1; oldVersion[9] = 1;
                        battle.ReceiveFixedLoginPacket(0x004b8940u, 1, null, oldVersion);
                        Assert.Equal(12u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Phase.Span)); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
                    }
                    finally { phaseBlob.CopyTo(local.State.Phase.Span); currentBlob.CopyTo(local.State.Current.Span); nextBlob.CopyTo(local.State.Next.Span); local.SourceType.Value = sourceBeforeState; }
                }
            }
            if (zoneCase is 6 or 8 or 9 or 10 or 11 or 12 or 13)
            {
                // 방장 객체 적재는 실제 Zone을 설치해 로컬 Player 번호/권한을 받은 뒤 실행한다.
                source.Tcp.Listen(0, "127.0.0.1"); startup.Configuration.SetInt("gameServerPort", (int)source.Tcp.ListeningPort());
                game.InstallNativeGeneralBattleZone(battle);
                Assert.True(gameplay.Authority.Server); Assert.Equal(1u, gameplay.Player.BattleOwner);
            }
            if (zoneCase is 8 or 12 or 13)
            {
                // 실제 자기 Fort 후처리가 빈 슬롯에 manager와 Player/Core/Technology/Deck을 만든다.
                Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(resources.Templates.Headers.Span[20..]));
                Assert.Throws<ArgumentOutOfRangeException>(() => game.ReloadNativeGeneralBattleFort(battle, 9));
                game.LoadNativeGeneralBattleLocalFort(battle, 1);
                uint currentManager = BinaryPrimitives.ReadUInt32LittleEndian(resources.Templates.Headers.Span[20..]);
                Assert.NotEqual(0u, currentManager);
                game.ReloadNativeGeneralBattleFort(battle, 1);
                Assert.Equal(currentManager, BinaryPrimitives.ReadUInt32LittleEndian(resources.Templates.Headers.Span[20..]));
                Assert.Equal(1u, gameplay.Player.BattleOwner); Assert.Equal(1u, gameplay.Player.PlayerKnown);
                Assert.NotEqual(0u, battle.WorldProductionDeck.Get(1));
                Assert.Equal(0u, resources.FortTypeConversion.Current());
                Assert.Equal(0u, resources.Templates.SerializationGlobals.LoadingDepth);
                // 원문 State9의 지역 readonly Fort 이미지 27h 패킷이 현재 이름과 정확한 선언 길이를 쓴다.
                byte[] loginPacket = game.CreateNativeGeneralBattleLoginPacket(battle);
                Assert.Equal(1, loginPacket[0]); Assert.Equal(0x27, loginPacket[1]);
                Assert.Equal(loginPacket.Length, BinaryPrimitives.ReadUInt16LittleEndian(loginPacket.AsSpan(2)));
                Assert.Contains("H\u0080", Encoding.Latin1.GetString(loginPacket));
                Assert.Contains("Connecting to Game Server", ClientHostGame.FormatNativeLoginProgressText("Connecting to Game Server %s", 0));
                Assert.Equal("Connecting to Game Server  - Countdown 17.", ClientHostGame.FormatNativeLoginProgressText("Connecting to Game Server %s - Countdown %d.", 17));
                Assert.Equal("Starting Mission...", ClientHostGame.FormatNativeLoginProgressText("Starting Mission...", 3));
                if (zoneCase == 12)
                {
                    // 실제 LocalFort가 선택한 Core와 같은 Player/옵션에 도착·미도착 입력을 제공한다.
                    Assert.Equal(players.Slice(180 + 0x6c, 10), gameplay.CoreData.Current);
                    ushort beforeCore = BinaryPrimitives.ReadUInt16LittleEndian(gameplay.CoreData.Current.Span);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(180 + 0x2c, 4), 11);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(180 + 0x50, 4), 1);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(180 + 0x60, 4), 1);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x2c, 4), 22);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x60, 4), 1);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x50, 4), 1);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(3 * 180 + 0x2c, 4), 33);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(3 * 180 + 0x60, 4), 0);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(3 * 180 + 0x50, 4), 1);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(180 + 0x54, 4), 1u << 1);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x54, 4), 1u << 2);
                    gameplay.BattleOptions[8] = 1; gameplay.BattleOptions[0x3f] = 0; gameplay.BattleOptions[0x40] = 0;
                    gameplay.BattleOptions[0x47] = 4; gameplay.BattleOptions[0x48] = 4;
                    battle.CampaignTransport.Connect(new byte[20], source.Tcp.ListeningPort()); Assert.Equal(0, battle.CampaignTransport.Poll());
                    battle.CampaignTransport.Assign(-1, 1);
                    int missingPlayerPackets = 0; var row = transport.Dispatch.Registration(0x2b); var original = row.PacketObserver; var direction = row.Observer;
                    transport.Dispatch.ObservePacket(0x2b, (packet, sending) =>
                    {
                        if (original is not null) original(packet, sending); else direction?.Invoke(sending);
                        if (sending != 0 && packet.Span[0x32] == 3) missingPlayerPackets++;
                    });
                    game.InitializeNativeGeneralBattleStart(battle);
                    ushort expectedCore = (ushort)Math.Min((uint)beforeCore + 1, 32700u);
                    Assert.Equal(expectedCore, BinaryPrimitives.ReadUInt16LittleEndian(gameplay.CoreData.Current.Span));
                    Assert.Equal(expectedCore, BinaryPrimitives.ReadUInt16LittleEndian(resources.Templates.Template(1).Section("CoreData")));
                    Assert.Contains(1u, battle.PlayerTemplateMarks); Assert.True(missingPlayerPackets > 0);
                    Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(3 * 180 + 0x2c, 4)));
                    Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(3 * 180 + 0x50, 4)));
                    Assert.Equal(5u, gameplay.GameAux.SavedGeyserCount); Assert.Equal(battle.PlayerProcessClock.Now + 180, gameplay.GameAux.SpellDeadline);
                    var queued = new List<InputEvent>();
                    // 실제 큐의 기존 UI 명령과 새 동맹 명령을 함께 읽고 직접 동맹 적용으로 대신하지 않는다.
                    while (!input.Empty) queued.Add(input.Pop(false));
                    Assert.Single(queued, value => value == new InputEvent(0x02000122, 0x10002, 0x10002));
                    Assert.Equal(1u << 1, BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(180 + 0x54, 4)));
                    Assert.Contains("MAKEING 5 Spells", Encoding.UTF8.GetString(diagnostics.ToArray()));
                }
                if (zoneCase == 13)
                {
                    // 실제 내부 양끝과 고정6eh F가 같은 현재 Login을 선택해 Ready 입력을 적용한다.
                    battle.CampaignTransport.Connect(new byte[20], source.Tcp.ListeningPort()); Assert.Equal(0, battle.CampaignTransport.Poll());
                    battle.CampaignTransport.Assign(-1, 2);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x50, 4), 0x41);
                    login!.Server.SendReady(9);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x50, 4), 1);
                    gameplay.Authority.Boss = false;
                    battle.CampaignTransport.Flush(); Assert.Equal(1, battle.CampaignTransport.Poll());
                    Assert.Equal(0x40u, BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x50, 4)) & 0x40u);
                    Assert.Equal(0x40u, BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(180 + 0x50, 4)) & 0x40u);
                    // 78h의 실제 MessageBoard 슬롯은 일반 참가자 알림 슬롯과 독립적으로 선택된다.
                    Assert.True(battle.CampaignTransport.Send(9, new byte[] { 1, 0x78, 6, 0, 1, 2 }));
                    battle.CampaignTransport.Flush(); Assert.True(battle.CampaignTransport.Poll() >= 1); Assert.Equal(1, allianceNotices);
                    Assert.Same(login, battle.GeneralBattleLogin); Assert.Equal(0x004a7050u, transport.Dispatch.SnapshotReceiver(0x6e)!.NativeEntry);
                    Assert.Contains("login status timer start", Encoding.Latin1.GetString(diagnostics.ToArray()));
                    // 실제 3dh 요청이 내부 양끝/고정 F를 지나 같은 참여/Chat 상태에 적용된다.
                    RawPlayerParticipation party = battle.GeneralBattleParticipation; var chat = Field<ClientChatGlobals>("_chatGlobals").Channels;
                    const uint remoteSubscriber = 0xf002; // 같은 실제 Chat의 자기 구독자와 구별하는 상대 입력이다.
                    Assert.NotEqual(remoteSubscriber, gameplay.Subscribers!.MySubscriber.Value);
                    BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x2c, 4), remoteSubscriber);
                    Encoding.Latin1.GetBytes("Peer2\0").CopyTo(players.Span.Slice(2 * 180 + 12, 32));
                    party.SetAlliance(1, 0); party.SetAlliance(2, 1u << 1);
                    // 실제100개 채널의 현재 비트만 관측하며 고정 F/원문 빈 observer를 검사 장치로 교체하지 않는다.
                    bool HasPeerAllyChannel() => Enumerable.Range(0, 100).Any(index => BinaryPrimitives.ReadUInt32LittleEndian(chat.Records.AsSpan(index * 48 + 0x2c, 4)) == remoteSubscriber && (chat.Records[index * 48 + 0x28] & 0x40) != 0);
                    var allianceReceiver = transport.Dispatch.SnapshotReceiver(0x3d); Assert.NotNull(allianceReceiver); Assert.Equal(0x00491220u, allianceReceiver.NativeEntry);
                    Assert.False(HasPeerAllyChannel()); party.AddAlly(1, 2); Assert.False(HasPeerAllyChannel());
                    battle.CampaignTransport.Flush(); int alliancePackets = battle.CampaignTransport.Poll();
                    Assert.True(alliancePackets >= 1, "실제 내부 동맹 수신 없음"); Assert.True(HasPeerAllyChannel(), "실제 고정 동맹 수신 뒤 채널 반영 없음");
                    Assert.Same(allianceReceiver, transport.Dispatch.SnapshotReceiver(0x3d));
                    Assert.Same(party, battle.GeneralBattleParticipation); Assert.Equal(1u, battle.Alliances[1 * 9 + 2]);
                    int chatIndex = Enumerable.Range(0, 100).Single(index => BinaryPrimitives.ReadUInt32LittleEndian(chat.Records.AsSpan(index * 48 + 0x2c, 4)) == remoteSubscriber);
                    Assert.Equal(0x40, chat.Records[chatIndex * 48 + 0x28] & 0x40);
                    // 고정64h는 같은 실제 프레임/벽시각을 기록하고 현재 WarningMessages의 같은 키를 지연 제거한다.
                    var activity = Field<ClientConnectionGlobals>("_connections").Activity; Assert.Same(activity, battle.Connections.Activity);
                    RawConnectionActivity activityBody = activity.Native; var activityReceiver = transport.Dispatch.SnapshotReceiver(0x64); Assert.NotNull(activityReceiver); Assert.Equal(0x004b6180u, activityReceiver.NativeEntry);
                    uint expectedFrame = unchecked((uint)Field<ClientClockGlobals>("_clientClock").Frame.Value.Number);
                    game.NativeWarnings.BattleStatus(2, 2, 0);
                    MessageBoardRecord warning = game.NativeWarnings.Serials.ToArray().Select(messageSerial => game.NativeWarnings.Lookup(messageSerial)).Single(record => record is { Kind: 2, Player: 2 })!.Value;
                    activity.Frames[2] = 0xabcdef; activity.WallSeconds[2] = uint.MaxValue;
                    activityReceiver.Invoke(2, null, ReadOnlyMemory<byte>.Empty); Assert.Equal(expectedFrame, activity.Frames[2]); Assert.NotEqual(uint.MaxValue, activity.WallSeconds[2]); Assert.Null(game.NativeWarnings.Lookup(warning.Serial));
                    game.NativeWarnings.BattleStatus(2, 2, 0);
                    MessageBoardRecord retained = game.NativeWarnings.Serials.ToArray().Select(messageSerial => game.NativeWarnings.Lookup(messageSerial)).Single(record => record is { Kind: 2, Player: 2 })!.Value;
                    gameplay.World.MissionPost = true;
                    try { activityReceiver.Invoke(2, null, ReadOnlyMemory<byte>.Empty); Assert.NotNull(game.NativeWarnings.Lookup(retained.Serial)); }
                    finally { gameplay.World.MissionPost = false; }
                    game.NativeWarnings.Remove(2, 2, 0);
                    // 실제 client 대기 타이머는 같은 본체/표와 UI 제거 뒤 현재 Frame.wall의 진행 창을 갱신한다.
                    double oldEnd = local.LoginEnd.Value; uint oldBegin = local.Begin.Value; bool oldServer = gameplay.Authority.Server;
                    var clientClock = Field<ClientClockGlobals>("_clientClock"); double oldFrameWall = clientClock.Frame.Value.Wall;
                    local.LoginEnd.Value = surface.WallSeconds() + 60; local.Begin.Value = 0; gameplay.Authority.Server = false;
                    clientClock.Frame.Value.Wall = local.LoginEnd.Value - 12.75;
                    try
                    {
                        Assert.False(battle.PlayerProcessClock.Server); Assert.True(battle.CampaignTransport.Exists(9));
                        game.NativeWarnings.BattleStatus(1, 0, 0);
                        MessageBoardRecord connecting = game.NativeWarnings.Serials.ToArray().Select(messageSerial => game.NativeWarnings.Lookup(messageSerial)).Single(record => record is { Kind: 1, Player: 0 })!.Value;
                        activity.Frames[9] = 0xabcdef; activity.WallSeconds[9] = uint.MaxValue;
                        battle.RunGeneralBattleLoginTimer();
                        Assert.Same(activityBody, activity.Native); Assert.Equal(expectedFrame, activity.Frames[9]); Assert.NotEqual(uint.MaxValue, activity.WallSeconds[9]); Assert.Null(game.NativeWarnings.Lookup(connecting.Serial));
                        Assert.NotEqual(0, local.LoginEnd.Value); Assert.Equal(0u, local.Begin.Value);
                        uint serial = local.LoginProgressSerial.Value; Assert.NotEqual(0u, serial); Assert.Equal(serial, windows.State.TransientSerial);
                        uint progressToken = menu.Tree.Reference(serial); var progressNode = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(progressToken)); Assert.Equal(0u, progressNode.UpdateDepth); uint firstBody = progressNode.Body; Assert.NotEqual(0u, firstBody);
                        clientClock.Frame.Value.Wall = local.LoginEnd.Value - 7.75; battle.RunGeneralBattleLoginTimer();
                        Assert.Equal(serial, local.LoginProgressSerial.Value); Assert.Same(progressNode, menu.Tree.Node(progressToken)); Assert.NotEqual(firstBody, progressNode.Body); Assert.Equal(0u, progressNode.UpdateDepth);
                        var timerEffects = game.CreateNativeGeneralBattleLoginTimerEffects(battle); Set("_menuDirty", false); timerEffects.CloseProgress!();
                        Assert.Equal(0u, local.LoginProgressSerial.Value); Assert.Equal(serial, windows.State.TransientSerial); Assert.NotEqual(0u, progressNode.Flags & 0x10000); Assert.True((bool)typeof(ClientHostGame).GetField("_menuDirty", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!);
                        battle.RunGeneralBattleLoginTimer(); Assert.NotEqual(0u, local.LoginProgressSerial.Value); Assert.NotEqual(serial, local.LoginProgressSerial.Value);
                        uint known = battle.MissionPlayer.PlayerKnown; battle.MissionPlayer.PlayerKnown = 0;
                        try { timerEffects.SaveReconnect!(); Assert.Equal(0u, battle.MissionPlayer.PlayerKnown); }
                        finally { battle.MissionPlayer.PlayerKnown = known; }
                        timerEffects.CloseProgress!(); Assert.Equal(0u, local.LoginProgressSerial.Value);
                    }
                    finally { local.LoginEnd.Value = oldEnd; local.Begin.Value = oldBegin; gameplay.Authority.Server = oldServer; clientClock.Frame.Value.Wall = oldFrameWall; }
                    // 실제 일반 시작/세계 생성/사제 갱신/사용자 저장/창 닫기와 같은 화면의 즉시 카메라 적용을 실행한다.
                    string? previousUserRoot = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
                    string timerUserRoot = Path.Combine(temp.Root, "timer-completion-user"); bool savedBossForCompletion = gameplay.Authority.Boss;
                    var readyObserver = transport.Dispatch.Registration(0x6e).Observer; Assert.NotNull(readyObserver); int beginBroadcasts = 0;
                    transport.Dispatch.Observe(0x6e, sending => { readyObserver!(sending); if (sending != 0) beginBroadcasts++; });
                    Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, timerUserRoot);
                    // 저장소는 처음 쓴 사용자 폴더를 기억한다. 게임은 폴더를 도중에 바꾸지 않지만 이 시험은 바꾸므로 새로 만들게 한다. 2026-12-25 DN 2.460
                    Set("_lanRecoveryStore", null!); Set("_lanRecoveryLease", null!);
                    try
                    {
                        gameplay.Authority.Server = true; gameplay.Authority.Boss = true;
                        // 처음 수락한 실제 상대2 연결을 그대로 사용해 자기1을 제외하는 Native 방송도 실제 송신한다.
                        Assert.True(battle.CampaignTransport.Exists(2));
                        var actualServerEffects = game.CreateNativeGeneralBattleLoginServerEffects(battle);
                        // 실제 SP 지정은 비로컬에서 표시를 건너뛰고 확정된 로컬에서만 원문 전체 Refresh를 실행한다.
                        Set("_menuDirty", false); actualServerEffects.SetSp!(2, 42); Assert.Equal(BitConverter.SingleToUInt32Bits(42f), sp.Get(2)); Assert.False((bool)typeof(ClientHostGame).GetField("_menuDirty", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!);
                        actualServerEffects.SetSp!(1, 777); Assert.Equal(BitConverter.SingleToUInt32Bits(777f), sp.Get(1)); Assert.True((bool)typeof(ClientHostGame).GetField("_menuDirty", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!);
                        // 현재 표준 오류 장치의 원문 진단을 관측하고 이전 전역 출력 장치는 반드시 복원한다.
                        TextWriter previousLoginError = Console.Error; using var actualLoginError = new StringWriter();
                        try { Console.SetError(actualLoginError); actualServerEffects.Assertion!("server"); game.CreateNativeGeneralBattleLoginTimerEffects(battle).ServerAssertion!(); Assert.Equal("AI 원본 진단: server" + Environment.NewLine + "AI 원본 진단: server" + Environment.NewLine, actualLoginError.ToString()); }
                        finally { Console.SetError(previousLoginError); }
                        login!.Server.SendReady(0); Assert.True(beginBroadcasts > 0); beginBroadcasts = 0;
                        // 이미 실제6eh가 쓴 Ready 비트를 유지한 채 두 참가자의 구독자/로그인 완료 입력만 준비한다.
                        gameplay.Subscribers!.MySubscriber.Value = 0xf001; BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(180 + 0x2c, 4), gameplay.Subscribers.MySubscriber.Value);
                        BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(180 + 0x50, 4), BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(180 + 0x50, 4)) | 3);
                        BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x50, 4), BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x50, 4)) | 3);
                        // 타이머 직전 두 Fort 도착 입력도 준비해 실제 일반 시작의 미도착 정리가 참가자를 제거하지 않게 한다.
                        BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(180 + 0x60, 4), 1); BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x60, 4), 1);
                        var completionCounts = new MissionLoginPlayerCounts(battle.Pool.Edition, players); Assert.Equal(2u, completionCounts.Subscribers()); Assert.Equal(2u, completionCounts.Ready());
                        battle.BuildGeneralBattleCentralIsland(new byte[] { 3, 1, 0, 0, 0, 0 }); battle.BuildGeneralBattleIsland(1);
                        Assert.NotEqual(0u, battle.FindPriestParticipation(1));
                        startup.Configuration.SetInt("predictableGeysers", 1); gameplay.GameAux.ResourcePool = 100000;
                        gameplay.GameAux.FirstLocalGeyserQuantityBox.Value = 0; gameplay.GameAux.LastLocalGeyserQuantityBox.Value = 0;
                        gameplay.BattleOptions[9] = 0; gameplay.BattleOptions[17] = 1; gameplay.BattleOptions[6] = 1; gameplay.BattleOptions[18] = 1;
                        gameplay.BattleOptions.AsSpan(63, 8).Clear(); gameplay.BattleOptions[8] = 1; gameplay.BattleOptions[0x47] = 4; gameplay.BattleOptions[0x48] = 4;
                        int beforeInitialGeysers = battle.SidLists.Geysers.Items().Length;
                        local.Begin.Value = 0; local.ScriptBreak.Value = 77; login!.Timer.Run(true); game.UpdateNativeGeneralBattleLoginProgress(battle);
                        uint completingSerial = local.LoginProgressSerial.Value; var completingNode = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(menu.Tree.Reference(completingSerial)));
                        uint beforeCompletionCameraRevision = local.MetaRebuild.Value, beforeCompletionLoadingDepth = surface.Storage.LoadingDepthBox.Value;
                        login.Timer.Run(false);
                        Assert.Equal(unchecked(beforeCompletionCameraRevision + 1), local.MetaRebuild.Value); Assert.Equal(beforeCompletionLoadingDepth, surface.Storage.LoadingDepthBox.Value);
                        var completionCamera = gameplay.Camera; Assert.Equal(completionCamera.Target.Pixels, completionCamera.RendererView.Pixels); Assert.Equal(completionCamera.RendererView.Pixels, completionCamera.Snapshot.Pixels);
                        var completionView = surface.Storage.CurrentDisplayView(); Assert.Equal(completionCamera.RendererView.Pixels[0], completionView.CameraX); Assert.Equal(completionCamera.RendererView.Pixels[1], completionView.CameraY);
                        Assert.True(beginBroadcasts > 0); Assert.Equal(0u, local.Begin.Value); Assert.Equal(0u, local.ScriptBreak.Value); Assert.Equal(0, local.LoginEnd.Value);
                        Assert.Equal(5u, gameplay.GameAux.SavedGeyserCount); Assert.Equal(battle.PlayerProcessClock.Now + 180, gameplay.GameAux.SpellDeadline);
                        Assert.True(battle.SidLists.Geysers.Items().Length > beforeInitialGeysers); Assert.Equal(0u, surface.Storage.PriestOwnerState[1]); Assert.Equal(2u, surface.Storage.PriestOwnerState[2]);
                        Assert.Equal(0u, local.LoginProgressSerial.Value); Assert.Equal(completingSerial, windows.State.TransientSerial); Assert.NotEqual(0u, completingNode.Flags & 0x10000);
                        string written = Path.Combine(timerUserRoot, UserDataRoot.SavesFolder, "!state.dat"); byte[] savedBytes = File.ReadAllBytes(written); Assert.Equal(SavedStateFormat.Signature, BinaryPrimitives.ReadUInt32LittleEndian(savedBytes));
                        Assert.Equal(1u, local.RestoreOwner.Value); using (File.Open(written, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                        // 현재 사용자 파일을 닫은 뒤 실제 타이머 중단이 같은 상태/파일/선택 창을 원문 순서로 정리한다.
                        login.Timer.Run(true); game.UpdateNativeGeneralBattleLoginProgress(battle);
                        uint abortSerial = local.LoginProgressSerial.Value; var abortNode = Assert.IsType<HtmlWindowGumpNode>(menu.Tree.Node(menu.Tree.Reference(abortSerial)));
                        login.Timer.Abort(); Assert.Equal(0u, local.Begin.Value); Assert.Equal(0, local.LoginEnd.Value); Assert.Equal(1u, local.ScriptBreak.Value);
                        Assert.Equal(1u, local.AbortPending.Value); Assert.Equal(4u, resources.Music.ResultState); Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
                        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[132..])); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span[132..])); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span[132..]));
                        Assert.False(File.Exists(written)); Assert.Equal(0u, local.LoginProgressSerial.Value); Assert.Equal(abortSerial, windows.State.TransientSerial); Assert.NotEqual(0u, abortNode.Flags & 0x10000);
                        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span));
                    }
                    finally
                    {
                        Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, previousUserRoot); gameplay.Authority.Boss = savedBossForCompletion;
                        transport.Dispatch.Observe(0x6e, readyObserver);
                    }
                }
            }
            else if (zoneCase is 10 or 11)
            {
                // 같은 LAN host의 실제 내부 양끝을 연결해 설정 수신은 장기32h F, 가변 writer는 원문 observer/gate를 통과한다.
                battle.CampaignTransport.Connect(new byte[20], source.Tcp.ListeningPort()); Assert.Equal(0, battle.CampaignTransport.Poll());
                battle.CampaignTransport.Assign(-1, 1);
                uint[] expectedSettings = [11, 12, 13, 14, 15, 16, 17]; expectedSettings.CopyTo(gameplay.GameAux.MissionSettings, 0);
                writers!.Settings.Send(9); Array.Clear(gameplay.GameAux.MissionSettings); battle.CampaignTransport.Flush();
                Assert.Equal(1, battle.CampaignTransport.Poll()); Assert.Equal(expectedSettings, gameplay.GameAux.MissionSettings);
                var observed = new Dictionary<byte, byte[]>();
                // 기존 실제 observer를 먼저 실행하고 전체 예약을 관측하며 성공 수신기를 대신 설치하지 않는다.
                void Observe(byte kind)
                {
                    var row = transport.Dispatch.Registration(kind); var original = row.PacketObserver; var direction = row.Observer;
                    transport.Dispatch.ObservePacket(kind, (packet, sending) =>
                    {
                        if (original is not null) original(packet, sending); else direction?.Invoke(sending);
                        if (sending != 0) observed[kind] = packet.ToArray();
                    });
                }
                Observe(0x72); Observe(0x2b); Observe(0x2a);
                local.CentralCreated.Value = 0; gameplay.BattleOptions[5] = zoneCase == 11 ? (byte)2 : (byte)0;
                gameplay.GameAux.ArchipelagoPercent = 23; byte[] headersBeforeMetadata = resources.Templates.Headers.ToArray();
                byte[] nameBeforeMetadata = resources.FortNames.CurrentBytes().ToArray();
                writers.Metadata.SendMetadata(9);
                Assert.Equal(zoneCase == 11 ? 0u : 1u, local.CentralCreated.Value);
                Assert.Equal(headersBeforeMetadata, resources.Templates.Headers.ToArray()); Assert.Equal(nameBeforeMetadata, resources.FortNames.CurrentBytes().ToArray());
                Assert.Equal((byte)23, observed[0x72][5]); Assert.Equal(18, BinaryPrimitives.ReadUInt16LittleEndian(observed[0x72].AsSpan(2)));
                game.ReloadNativeGeneralBattleFort(battle, 1);
                writers.Metadata.SendPlayer(1, 9); Assert.Equal((byte)1, observed[0x2b][0x32]);
                Assert.True(BinaryPrimitives.ReadUInt16LittleEndian(observed[0x2b].AsSpan(2)) > 4);
                Assert.True(writers.Forts.SendFort(1, 9, 0x12345678));
                byte[] sentFort = observed[0x2a]; int declared = BinaryPrimitives.ReadUInt16LittleEndian(sentFort.AsSpan(2));
                Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(sentFort.AsSpan(8)));
                Assert.Equal(sentFort.Length - 3, declared); Assert.Equal((byte)'F', sentFort[17]);
                Assert.Equal(new byte[] { 255, 255, 255 }, sentFort.AsSpan(declared).ToArray());
            }
            else if (zoneCase == 9)
            {
                // 실제 원격 준비는 작업 파일만 지우고 +16 저장 억제를 켜며 원본·현재 이름·State7을 보존한다.
                startup.Configuration.Set("BattleFortSpec", "d/{local.1}.{local.2}.battle.fort");
                // 원격 준비 시험에 쓰는 전투 요새 파일 경로다.
                const string remote = "d/KQ98.2.battle.fort";
                temp.Seed(remote, [0x62]); string path = workspace.Files.PreparePath(remote, [0x73]);
                byte[] namesBefore = resources.FortNames.CurrentBytes().ToArray();
                string specBefore = resources.FortNames.SelectedFileSpec();
                game.OpenNativeGeneralBattleRemoteFort(battle, 2);
                Assert.False(File.Exists(path)); Assert.Equal(new byte[] { 0x62 }, File.ReadAllBytes(Path.Combine(temp.Source, remote)));
                uint manager = BinaryPrimitives.ReadUInt32LittleEndian(resources.Templates.Headers.Span[40..]); Assert.NotEqual(0u, manager);
                Assert.Equal(path, resources.Templates.Name(2)); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(resources.Templates.Headers.Span[56..]));
                game.ReadNativeGeneralBattleRemoteFort(battle, 2, fort);
                Assert.Equal(manager, BinaryPrimitives.ReadUInt32LittleEndian(resources.Templates.Headers.Span[40..]));
                Assert.Equal(FortTemplate.ReadSections(fort).Section("Territory").ToArray(), resources.Templates.Template(2).Section("Territory").ToArray());
                Assert.Contains(2u, battle.PlayerTemplateMarks); Assert.False(File.Exists(path));
                Assert.Equal(namesBefore, resources.FortNames.CurrentBytes().ToArray()); Assert.Equal(specBefore, resources.FortNames.SelectedFileSpec());
            }
            else if (zoneCase == 7)
            {
                // 지역 manager는 현재 전역 Template 선택을 바꾸지 않고 같은 Client 직렬화/이름표를 공유한다.
                var temporary = new CampaignTemplateStorage(resources.Templates.SerializationGlobals, resources.Templates.SectionNamesOwner);
                try
                {
                    temporary.InstallFile(0, new FortTemplate(), startup.Files.TryReadAllBytes("d/surrounded.fort")!, @"\D\SURROUNDED.FORT");
                    FortTerritoryStream selectedTerritory = temporary.SelectTerritory(0);
                    battle.BuildGeneralBattleSurroundedCentral(temporary, surface);
                    Assert.Equal(120u, selectedTerritory.Position);
                    Assert.Equal(beforeHeaders, resources.Templates.Headers.ToArray());
                    Assert.Equal(1, temporary.OwnedImages);
                }
                finally { temporary.Clear(0); }
                Assert.Equal(0, temporary.OwnedImages);
            }
            else
            {
                // 일반 지형은 원문 metadata의 중앙섬 생성 뒤 참가자 섬을 적재하는 순서를 따른다.
                battle.BuildGeneralBattleCentralIsland(new byte[] { 3, 1, 0, 0, 0, 0 });
                resources.Templates.InstallFile(2, new FortTemplate(), startup.Files.TryReadAllBytes("d/KQ98.fort")!, "d/KQ98.fort");
                FortTerritoryStream selectedTerritory = resources.Templates.SelectTerritory(2);
                battle.BuildGeneralBattleIsland(2);
                Assert.Equal(120u, selectedTerritory.Position);
                uint region = BinaryPrimitives.ReadUInt32LittleEndian(players.Span.Slice(2 * 180 + 0x78, 4));
                Assert.True(region < battle.TerrainBinding.Islands.Count());
                Assert.Equal(2u, battle.TerrainBinding.Islands.Owner(unchecked((int)region)));
                if (zoneCase == 6)
                {
                    Assert.Contains(battle.SidLists.Temples.Items().ToArray(), sid => battle.Pool.Slot(checked((int)sid))[34] == 2);
                    // 실제 기존 사제를 조회하고 같은 장기9DWORD만 갱신하며 독립 fallback/예약0은 보존한다.
                    uint priest = battle.FindPriestParticipation(2); Assert.NotEqual(0u, priest); Assert.Equal(gameplay.GameAux.PriestTypeBox.Value, (uint)battle.Pool.Slot((int)priest)[10]);
                    uint[] participationStates = surface.Storage.PriestOwnerState; uint[] fallbackStates = battle.PriestState.Priests.OwnerState.ToArray();
                    participationStates[0] = 0x7788; participationStates[1] = 77; participationStates[2] = 77;
                    battle.RefreshPriestParticipation(2); Assert.Equal(0u, participationStates[2]); Assert.Equal(0u, battle.FindPriestParticipation(1));
                    battle.RefreshPriestParticipation(1); Assert.Equal(2u, participationStates[1]); battle.RefreshPriestParticipation(0); Assert.Equal(0x7788u, participationStates[0]);
                    Assert.Equal(fallbackStates, battle.PriestState.Priests.OwnerState);
                    // 실제 내부 양끝의 Player1 대상 송신은 같은 Native writer/Registry의 전체 예약을 사용한다.
                    battle.CampaignTransport.Connect(new byte[20], source.Tcp.ListeningPort()); Assert.Equal(0, battle.CampaignTransport.Poll());
                    battle.CampaignTransport.Assign(-1, 1); players.Span[180 + 0x50] |= 1;
                    var sync = gameplay.GameAux.SquidTransmission; int sent = 0; bool failSend = false;
                    var registrations = new uint[] { 0x2c, 0x7a }.Select(type => transport.Dispatch.Registration(type)).ToArray();
                    var observers = registrations.Select(row => (row.PacketObserver, row.Observer)).ToArray();
                    // 두 실제 기본/압축 패킷 observer를 빌리고 기존 관찰 효과도 보존한다.
                    for (int index = 0; index < registrations.Length; index++)
                    {
                        int selected = index;
                        transport.Dispatch.ObservePacket(index == 0 ? 0x2cu : 0x7au, (packet, sending) =>
                        {
                            if (observers[selected].PacketObserver is { } previous) previous(packet, sending); else observers[selected].Observer?.Invoke(sending);
                            if (sending == 0) return;
                            Assert.Equal(2048, packet.Length); sent++; if (failSend) throw new IOException("실제 세계 동기화 송신 실패");
                        });
                    }
                    try
                    {
                        int[] walkers = Enumerable.Range(5, battle.Pool.Capacity - 5).Where(sid => (battle.Pool.Slot(sid)[11] & 1) == 0 && (surface.Storage.Types[battle.Pool.Slot(sid)[10]].Flags2 & 0x10000) != 0).ToArray();
                        Assert.NotEmpty(walkers); byte[][] positions = walkers.Select(sid => battle.Pool.Slot(sid).Slice(14, 8).ToArray()).ToArray();
                        battle.SynchronizeGeneralBattlePeer(1); Assert.True(sent > 0); Assert.Empty(battle.WorldPackets);
                        Assert.Equal(0u, sync.ClientSidAllowed); Assert.Equal(0u, sync.SameOwnerEnabled); Assert.Equal(1u, sync.SyncTarget);
                        // 같은 실제 walker 좌표와 살아 있는 슬롯을 공간 재등록 뒤 확인한다.
                        for (int index = 0; index < walkers.Length; index++) { Assert.Equal(positions[index], battle.Pool.Slot(walkers[index]).Slice(14, 8).ToArray()); Assert.Equal(0, battle.Pool.Slot(walkers[index])[11] & 1); }
                        failSend = true; int beforeFailure = sent;
                        Assert.Equal("실제 세계 동기화 송신 실패", Assert.Throws<IOException>(() => battle.SynchronizeGeneralBattlePeer(1)).Message);
                        Assert.Equal(beforeFailure + 1, sent); Assert.Equal(1u, sync.ClientSidAllowed); Assert.Equal(1u, sync.SameOwnerEnabled); Assert.Equal(1u, sync.SyncTarget);
                    }
                    finally
                    {
                        // 현재 검사 observer만 반납하고 실패 접두의 실제 전역은 정상화하지 않는다.
                        for (int index = 0; index < registrations.Length; index++) { registrations[index].PacketObserver = observers[index].PacketObserver; registrations[index].Observer = observers[index].Observer; }
                    }
                }
            }
            if (zoneCase is not (8 or 9 or 12 or 13)) Assert.True(battle.TerrainBinding.Islands.Count() > beforeIslands);
            if (zoneCase is not (8 or 9 or 12 or 13)) Assert.Contains(surface.Storage.Hash.BorrowEntries(0), sid => sid != 0);
            Assert.Equal(0u, resources.FortTypeConversion.Current());
            Assert.False(objectState.Mission); Assert.False(objectState.Fort); Assert.False(objectState.Special); Assert.False(objectState.ChaffMode);
        }
        Assert.False(battle.EditorCheckpointReady); Assert.False(battle.EditorWorldLoaded);
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span)); Assert.NotEqual(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span));
        if (zoneCase == 4)
        {
            // 같은 Game의 실제 생성기는 전체 장부와 별도 최근5목록·현재 자원/역할을 직접 빌린다.
            RawLocalGeyser geysers = battle.WorldLocalGeyser; Assert.Same(battle.Pool, geysers.Pool); Assert.Same(surface.Storage.RecentGeysers, geysers.Recent); Assert.Same(gameplay.GameAux.ResourcePoolBox, geysers.ResourcePool);
            Assert.Equal(3, gameplay.GameAux.FirstLocalGeyserQuantityBox.Value); Assert.Equal(4, gameplay.GameAux.LastLocalGeyserQuantityBox.Value);
            Assert.Equal(1000f, surface.Storage.Types[(int)gameplay.GameAux.GeyserType].Cost); gameplay.GameAux.ResourcePool = 8000;
            uint[] stale = [31, 32, 33, 34, 35]; stale.CopyTo(geysers.Recent.Storage); geysers.Recent.Count = 3; int totalBefore = battle.SidLists.Geysers.Items().Length;
            battle.PopulateGeysers(1, new GameRandom(0xfed), new(16, 24, 48, 56), new());
            Assert.Equal(1u, geysers.Recent.Count); int created = (int)geysers.Recent.Storage[0]; ReadOnlySpan<byte> generated = battle.Pool.Slot(created);
            Assert.Equal(gameplay.GameAux.GeyserType, (uint)generated[10]); Assert.Equal(0, generated[11] & 7); Assert.Equal(7000, gameplay.GameAux.ResourcePool);
            Assert.Equal(stale.AsSpan(1).ToArray(), geysers.Recent.Storage[1..].ToArray()); Assert.Equal(totalBefore + 1, battle.SidLists.Geysers.Items().Length); Assert.Contains((uint)created, battle.SidLists.Geysers.Items().ToArray());
            float gx = BinaryPrimitives.ReadSingleLittleEndian(generated[14..]), gy = BinaryPrimitives.ReadSingleLittleEndian(generated[18..]); Assert.NotEqual(0, surface.Storage.Spots[(int)gy * 256 + (int)gx] & 2);
            // 비권한 요청은 실제 최근 목록을 지우지 않는다. 수량0도 원본 권한 관문을 따른다.
            gameplay.Authority.Boss = false; battle.PopulateGeysers(0, new GameRandom(123), default, new()); Assert.Equal(1u, geysers.Recent.Count);
            Assert.Same(battle.PlacementState, surface.Construction.RandomPlacementState());
            // 실제 전체 생성 부모를 일반 명령 입력으로 호출해 Even/전체 두 분기의 세계 배치를 확인한다.
            gameplay.Authority.Boss = true; startup.Configuration.SetInt("predictableGeysers", 1); gameplay.GameAux.FirstLocalGeyserQuantityBox.Value = 0; gameplay.GameAux.LastLocalGeyserQuantityBox.Value = 0;
            battle.BattleOptions[9] = 0; battle.BattleOptions[17] = 1; battle.BattleOptions[6] = 1; battle.BattleOptions.AsSpan(63, 8).Clear();
            // 로컬 수량0은 앞 단위의 실제 생성과 분리해 이번 세계 배치의 추가 등록을 관측하기 위한 입력이다.
            for (int owner = 1; owner <= 8; owner++) BinaryPrimitives.WriteUInt32LittleEndian(players.Span.Slice(owner * 180 + 0x2c, 4), owner <= 2 ? 1u : 0u);
            // 옵션 모드 2와 1에서 초기 간헐천 생성을 차례로 확인한다.
            foreach (byte mode in new byte[] { 2, 1 })
            {
                int countBefore = battle.SidLists.Geysers.Items().Length; battle.BattleOptions[18] = mode; gameplay.GameAux.ResourcePool = 100000;
                Assert.True(battle.DispatchAiUtilityCommand(new(AiUtilityCommandInput.CreateInitialGeysersCommand, 0, 0)));
                int added = battle.SidLists.Geysers.Items().Length - countBefore; Assert.True(added > 0, "실제 세계 배치의 추가 간헐천 없음: " + mode); Assert.Equal(100000 - added * 1000, gameplay.GameAux.ResourcePool);
                Assert.InRange(geysers.Recent.Count, 0u, 5u); Assert.Equal(2, gameplay.GameAux.WorldGeyserMargin);
            }
            Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span)); Assert.False(battle.EditorWorldLoaded);
        }
        if (zoneCase == 0 && !reconnect)
        {
            // 실제 중앙섬 지형 위에서 현재 장식 역할을 전체 MayPlace/Native factory·Pop으로 배치한다.
            Assert.Same(battle.PlacementState, surface.Construction.RandomPlacementState()); gameplay.Authority.Boss = true; gameplay.Authority.Server = true;
            gameplay.GameAux.FirstLocalGeyserQuantityBox.Value = 0; gameplay.GameAux.LastLocalGeyserQuantityBox.Value = 0; startup.Configuration.SetInt("predictableGeysers", 1); battle.BattleOptions[9] = 1; battle.BattleOptions[18] = 0;
            // 현재 역할의 살아 있는 슬롯을 센다. 생성은 실제 전체 부모만 수행한다.
            int Decorations() => Enumerable.Range(5, battle.Pool.Capacity - 5).Count(sid => gameplay.GameAux.WorldDecorationTypes.Contains((uint)battle.Pool.Slot(sid)[10]) && (battle.Pool.Slot(sid)[11] & 7) == 0);
            int beforeDecorations = Decorations();
            if (failModules)
            {
                // 모듈 실패 접두에는 중앙섬을 만들지 않았으므로 원문 범위 진단과 객체 보존을 확인한다.
                Assert.Contains("ChunkMap.bounds", Assert.Throws<InvalidOperationException>(battle.GenerateWorldGeysers).Message);
                Assert.Equal(beforeDecorations, Decorations());
            }
            else { battle.GenerateWorldGeysers(); Assert.True(Decorations() > beforeDecorations, "실제 세계 장식 생성 없음"); }
            Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span)); Assert.False(battle.EditorWorldLoaded);
        }
        if (zoneCase is 0 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13) return;
        gameplay.Subscribers!.MySubscriber.Value = 0x11223344; gameplay.Authority.Server = false; gameplay.Authority.Boss = false;
        gameplay.GameAux.TerrainEnabled = 1; local.CaptureEnd.Value = 0;
        local.ZoneStorage.Span[4..].Fill(0xe5); players.Span.Slice(2 * 180 + 12, 32).Fill(0xa6);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span[0x80..], zoneToken);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Immediate.Span[0x80..], zoneToken);
        // 서버 시간 등록은 Zone 반납 뒤에만 송수신 수와 응답모드를 바꾸며 다른 현재 표본/metadata를 보존한다.
        local.ClockSamples.Samples.Span.Fill(0xd1); byte[] clockSamples = local.ClockSamples.Samples.ToArray();
        local.ClockSamples.Sent.Value = 17; local.ClockSamples.Received.Value = 18; local.ClockSamples.Next.Value = 23;
        local.ClockSynchronization.ReplyMode.Value = 9; uint clockConnection = local.ClockSynchronization.Connection.Value;
        var clockRow = transport.Dispatch.Registration(5); var clockMetadata = (clockRow.Version, clockRow.Mismatch, clockRow.Length); var priorClockReceiver = clockRow.CanonicalReceive;
        uint replacement = 0;
        if (zoneHost)
        {
            source.Tcp.Listen(0, "127.0.0.1"); startup.Configuration.SetInt("gameServerPort", (int)source.Tcp.ListeningPort());
        }
        if (zoneCase == 2)
        {
            // 잘못된 포트(65536+)로 Serve가 실패하면 LAN client 역할·Zone·시계 상태를 그대로 보존한다.
            startup.Configuration.SetInt("gameServerPort", 70000);
            Assert.Throws<ArgumentOutOfRangeException>(() => game.InstallNativeGeneralBattleZone(battle));
            Assert.Equal(CompositeTransportRole.LanClient, transport.Role);
            Assert.Same(zone, local.ZonePackets.Acquire(zoneToken)); Assert.Equal(zoneToken, request.ZoneToken);
            Assert.Equal(zoneToken, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span[0x80..]));
            Assert.Equal(zoneToken, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x80..]));
        }
        else
        {
            if (zoneCase == 1) game.InstallNativeGeneralBattleZone(battle);
            else
            {
                // 실제 이름 콜백이 공유 전역/Player 쓰기를 즉시 보고 Serve가 바꾼 현재 토큰을 반납한다.
                battle.InstallGeneralBattleZone(new()
                {
                    LoginTimeout = () => 30, Seconds = surface.WallSeconds,
                    StoreNameBytes = (subscriber, name) =>
                    {
                        Assert.True(gameplay.Authority.Server); Assert.True(gameplay.Authority.Boss);
                        Assert.Equal(0x89abcdc0u, BinaryPrimitives.ReadUInt32LittleEndian(local.ZoneStorage.Span));
                        Assert.Equal(players.Slice(2 * 180 + 0x6c, 10), gameplay.CoreData.Current);
                        Assert.Equal(1u, gameplay.Player.PlayerKnown);
                        RawMissionPacketFields.SanitizePlayerName(subscriber, name.Span);
                    },
                    Serve = port =>
                    {
                        battle.CampaignTransport.Serve(port); replacement = local.ZonePackets.Adopt(new byte[15]);
                        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x80..], replacement);
                    }, Assertion = expression => Assert.Fail(expression),
                }, source.Tcp.ListeningPort());
            }
            Assert.True(source.Tcp.IsListening()); Assert.True(transport.InternalTransport.IsOpen());
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span[0x80..]));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span[0x80..]));
            if (replacement == 0)
            {
                Assert.Equal(0u, request.ZoneToken); Assert.Throws<ArgumentOutOfRangeException>(() => local.ZonePackets.Acquire(zoneToken));
            }
            else
            {
                Assert.Equal(zoneToken, request.ZoneToken); Assert.Same(zone, local.ZonePackets.Acquire(zoneToken));
                Assert.Throws<ArgumentOutOfRangeException>(() => local.ZonePackets.Acquire(replacement)); local.ZonePackets.Release(zoneToken);
            }
        }
        if (zoneCase == 1)
        {
            Assert.Equal(0u, local.ClockSamples.Sent.Value | local.ClockSamples.Received.Value); Assert.Equal(1u, local.ClockSynchronization.ReplyMode.Value);
            CanonicalPacketReceiver receiver = Assert.IsType<CanonicalPacketReceiver>(transport.Dispatch.Registration(5).CanonicalReceive); Assert.Equal(0x004c1f60u, receiver.NativeEntry);
        }
        else
        {
            Assert.Equal(17u, local.ClockSamples.Sent.Value); Assert.Equal(18u, local.ClockSamples.Received.Value); Assert.Equal(9u, local.ClockSynchronization.ReplyMode.Value);
            Assert.Same(priorClockReceiver, transport.Dispatch.Registration(5).CanonicalReceive);
        }
        Assert.Equal(clockSamples, local.ClockSamples.Samples.ToArray()); Assert.Equal(23, local.ClockSamples.Next.Value);
        Assert.Equal(clockConnection, local.ClockSynchronization.Connection.Value); clockRow = transport.Dispatch.Registration(5);
        Assert.Equal(clockMetadata, (clockRow.Version, clockRow.Mismatch, clockRow.Length));
        Assert.True(gameplay.Authority.Server); Assert.True(gameplay.Authority.Boss);
        Assert.Equal(0x89abcdc0u, BinaryPrimitives.ReadUInt32LittleEndian(local.ZoneStorage.Span));
        Assert.Equal(new byte[] { 0xe5, 0xe5, 0xe5, 0xe5 }, local.ZoneStorage.Span[4..].ToArray());
        Assert.Equal(0u, connections.Activity.ActiveStamp.Value); Assert.Equal(0x12345678u, connections.Activity.ActiveZoneWord.Value);
        Assert.True(local.CaptureEnd.Value >= 150); Assert.Equal(2u, gameplay.Player.TemplateOwner); Assert.Equal(2u, gameplay.Player.BattleOwner);
        Assert.Equal(1u, gameplay.Player.PlayerKnown); Assert.Equal(players.Slice(2 * 180 + 0x6c, 10), gameplay.CoreData.Current);
        Assert.Equal("AB", Encoding.Latin1.GetString(players.Span.Slice(2 * 180 + 12, 2))); Assert.Equal(0, players.Span[2 * 180 + 14]);
        Assert.Equal(0xa6, players.Span[2 * 180 + 19]); Assert.Equal(0x11223344u, BinaryPrimitives.ReadUInt32LittleEndian(players.Span[(2 * 180 + 0x2c)..]));
        Assert.Equal("Guild", Encoding.Latin1.GetString(players.Span.Slice(2 * 180 + 0x30, 5)));
        Assert.Equal(0x208u, BinaryPrimitives.ReadUInt32LittleEndian(players.Span[(2 * 180 + 0x50)..]) & 0x208u);
        Assert.Equal(zoneToken, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span[0x80..]));
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span)); Assert.NotEqual(8u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span));
        Assert.Throws<InvalidOperationException>(() => game.InstallNativeGeneralBattleZone(battle));
    }
}
