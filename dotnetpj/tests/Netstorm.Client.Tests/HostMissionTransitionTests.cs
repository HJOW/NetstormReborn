// H-3a1 미션 전환 소비·State7 부모: 메뉴 경로 LoadMissionFort 전환이 다음 루프에 소비되어
// next7→current7 확정·State7 앞부분·이전 Session 부재 관문까지 도는지 검증한다.
// 탐침의 명시 호출 없이(Prepare 직접 호출 없음) 실제 메뉴 입력 분배와 프레임 입력만으로 구동한다.
// 2026-12-07 1.873에서 H-3a1용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests;

// 메뉴 경로 미션 전환의 다음 루프 소비와 State7 부모 진입을 실제 Game 장치로 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostMissionTransitionTests
{
    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 미션 전환 소비를 묶는다.</summary>
    private sealed class TransitionScene : IDisposable
    {
        /// <summary>검사 중인 실제 Game이다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 Game의 실제 메뉴 입력 분배기다.</summary>
        public HostMenuInput MenuInput { get; }

        /// <summary>실제 입력 큐다.</summary>
        public InputQueue Input { get; } = new();

        /// <summary>실제 문자열 고리다.</summary>
        public ScriptStringRing Strings { get; }

        /// <summary>격리 작업본이다.</summary>
        public EditorTempRoot Temp { get; } = new();

        /// <summary>실제 데이터와 자산으로 Game을 조립한다(State7 앞부분까지 도는 전체 장치).</summary>
        public TransitionScene()
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            Game = new ClientHostGame(new HostFrameDriver(screen, Input), HostOptions.Parse([]), startup);
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            Init("PrepareNativeAssetTables");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Set("_mainMenu", menu);
            Strings = Field<ScriptStringRing>("_scriptStrings");
            var windows = new HostHtmlWindows(menu, Input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, Input, Strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, Input, Strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(Input, _ => { }, (_, _) => { });
            MenuInput = new HostMenuInput(menu, windows, factory, Input, Strings, () => { }, _ => { });
            Set("_menuInput", MenuInput);
            Init("InitializeNativeWarningMessages");
            var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals");
            var colors = Game.ColorSortInput;
            colors.CaptureWithPrimary(screen.LogicalPalette, new byte[0x3800]);
            colors.OwnerTables.Initialize(colors.Primary, surface.Storage.Types.Count, 82, new());
            colors.Rebuild(0);
            Set("_textEntry", new HostTextEntry(menu, windows, text, screen, () => 1, (_, _) => { }));
            Init("InitializeNativeChatEditing");
            Init("InitializeNativeChatGeometry");
            Game.BindNativeMapView(() => menu.CurrentMapView);
            Init("PrepareNativeRenderer");
            Init("InitializeNativeGumpForms");
            Init("InitializeNativeTextPictures");
            Init("InitializeNativeProductionContext");
            Init("InitializeNativeChatWindows");
            Init("InitializeNativeMinimap");
            Init("InitializeNativeHudDock");
            Init("InitializeNativeUberRoot");
            Init("InstallClientPacketDispatch");
            Init("InitializeNativeObjectHints");
            Init("InitializeNativeFloatingSp");
            var resources = Field<ClientStateResources>("_stateResources");
            var audio = new HostMissionAudio(startup, () => 1, resources.Music);
            audio.PushMute();
            Set("_missionAudio", audio);
            Init("BindNativeSceneMusic");
            var workspace = new EditorCatalogWorkspace(new GameFileSystem(Temp.Source, []), Temp.Work);
            var editor = new HostEditorSelection(startup, Strings, _ => { }, workspace: workspace, sharedTemplates: resources.Templates, fortNames: resources.FortNames);
            Set("_editor", editor);
            var gameplay = Field<ClientGameplayGlobals>("_gameplay");
            ClientPlayerRuntime.Initialize(gameplay);
            gameplay.Player.BattleOwner = 1;
            gameplay.Player.TemplateOwner = 1;
            gameplay.Player.PlayerKnown = 1;
            Game.BindNativeGuideCommands();
        }

        /// <summary>소유자1~8의 SP에 서로 다른 0이 아닌 값을 심는다.</summary>
        public void SeedSp()
        {
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var sp = Field<ClientSpGlobals>("_spGlobals");
            for (uint owner = 1; owner <= 8; owner++) sp.Store.Set(owner, BitConverter.SingleToUInt32Bits(1000f + owner));
        }

        /// <summary>소유자1~8의 현재 SP 비트를 읽는다.</summary>
        public uint[] ReadSp()
        {
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            var sp = Field<ClientSpGlobals>("_spGlobals");
            var values = new uint[9];
            for (uint owner = 1; owner <= 8; owner++) values[owner] = sp.Store.Get(owner);
            return values;
        }

        /// <summary>제품의 실제 프레임 입력 위치만 호출한다.</summary>
        public void Frame()
        {
            typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose()
        {
            Game.Dispose();
            Temp.Dispose();
        }
    }

    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 전환 계약 위반을 묶는다.</summary>
    private sealed class MinimalScene : IDisposable
    {
        /// <summary>검사 중인 실제 Game이다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 Game의 실제 메뉴 입력 분배기다.</summary>
        public HostMenuInput MenuInput { get; }

        /// <summary>실제 입력 큐다.</summary>
        public InputQueue Input { get; } = new();

        /// <summary>실제 문자열 고리다.</summary>
        public ScriptStringRing Strings { get; }

        /// <summary>실제 데이터와 자산으로 Game을 조립하고 Guide 명령을 묶는다.</summary>
        public MinimalScene()
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            Game = new ClientHostGame(new HostFrameDriver(screen, Input), HostOptions.Parse([]), startup);
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            void Init(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
            Init("PrepareNativeAssetTables");
            Strings = Field<ScriptStringRing>("_scriptStrings");
            var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Set("_mainMenu", menu);
            var windows = new HostHtmlWindows(menu, Input, () => 1, _ => { });
            windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, Input, Strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = _ => { } }));
            var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { });
            text.Bind(windows);
            var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
            var factory = new HostHtmlFactory(menu, windows, menus, startup, screen, Input, Strings, () => 1, _ => 0, _ => { });
            Set("_htmlWindows", windows);
            Set("_htmlText", text);
            Set("_htmlMenus", menus);
            Set("_htmlFactory", factory);
            menus.BindInput(Input, _ => { }, (_, _) => { });
            MenuInput = new HostMenuInput(menu, windows, factory, Input, Strings, () => { }, _ => { });
            Set("_menuInput", MenuInput);
            Game.BindNativeGuideCommands();
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose() => Game.Dispose();
    }

    /// <summary>실제 프레임이 LoadMissionFort 전환을 다음 루프에 소비해 State7 부모·월드 설치·Start까지 잇는다.</summary>
    /// <remarks>
    /// 사용법은 실제 메뉴 입력 분배 뒤 프레임 입력만 호출한다. 원문 `UberGump::LoadMissionWorld`의 10.78 분기 중
    /// 요청 확인·next7→current7 확정·State7 앞부분·이전 Session 부재 관문·월드 본체 설치와 단계 3 Start의
    /// 개시·로딩 공개·순번 전진을 실제 Game 장치로 확인한다. BC1Menu에는 "init" 안내 섹션이 없어 TellGlobal이
    /// 조용히 넘어가 같은 프레임에 Start까지 돈다. 단계 4의 실제 프레임은 R6에서 잇는다.
    /// </remarks>
    [Fact]
    public void RealFrameConsumesLoadMissionFortThroughState7Parent()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new TransitionScene();
        var game = scene.Game;
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        var local = Field<ClientLocalStateGlobals>("_localState");
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.SeedSp();
        // 첫 프레임: 전환 큐가 비어 조용히 넘기고 단계 0 First가 진행 요청 비트만 켠다.
        scene.Frame();
        GuideMissionOwner owner = (GuideMissionOwner)typeof(ClientHostGame).GetField("_nativeGuideOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        Assert.Equal(0u, owner.Runtime!.State.Sequence);
        Assert.Equal(1u, owner.Runtime.State.Flags);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        // 둘째 프레임: 단계 1 Init이 Fort 요청·실제 next7·Zone 순번·전환 큐를 예약하고 대기 관문이 다음 전진을 막는다.
        scene.Frame();
        Assert.Equal(1u, owner.Runtime.State.Sequence);
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.True(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
        // 셋째 프레임: 전환을 다음 루프에 소비해 next7을 확정하고 State7 앞부분 뒤 월드 본체를 설치한다.
        // 이어서 단계 2 TellGlobal("init" 섹션이 없어 조용히 넘김)과 단계 3 Start가 같은 프레임에 돌고,
        // 단계 4의 실제 프레임은 R6에서 이으므로 명시 실패로 끝난다.
        var staged = Assert.Throws<TargetInvocationException>(() => scene.Frame());
        Assert.Contains("R6", staged.InnerException?.Message ?? "");
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
        Assert.False(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
        // State7 앞부분의 정리(Cleanup)가 같은 경로로 소유자1~8의 SP를 썼다.
        uint[] after = scene.ReadSp();
        for (uint o = 1; o <= 8; o++)
            Assert.NotEqual(BitConverter.SingleToUInt32Bits(1000f + o), after[o]);
        // 설치된 월드 본체가 현재 Session·Runtime으로 살아 있고 Start가 공개·시작 표식을 남겼다.
        Assert.NotNull(Raw("_missionSession"));
        Assert.NotNull(Raw("_missionRuntime"));
        Assert.False(game.NativeLoadingActive);
        Assert.Equal(1u, owner.Runtime.Gate.Started);
        Assert.Equal(4u, owner.Runtime.State.Sequence);
        // Start의 대본 개시 효과가 같은 Guide 전역에 닿았다(BC1Menu 대본 값).
        Assert.Equal(1, owner.StartGlobals.Aux.AllowAnyCapture);
        Assert.Equal(1u, owner.StartGlobals.Aux.OrdinaryGeysers);
    }

    /// <summary>다음7 예약 없이 미션 월드 부모를 단독 호출하면 원문 계약 위반으로 실패한다.</summary>
    [Fact]
    public void StandaloneMissionWorldWithoutNext7ReservationFails()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new MinimalScene();
        var game = scene.Game;
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        var missing = Assert.Throws<InvalidOperationException>(() => game.LoadOwnedNativeMissionWorld("BC1Menu"));
        Assert.Contains("다음7 예약 필요", missing.Message);
    }

    /// <summary>원문에 없는 미션 전환 명령은 소비하지 않고 명시 실패한다.</summary>
    [Fact]
    public void UnknownMissionTransitionCommandFails()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new MinimalScene();
        var game = scene.Game;
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        Field<ClientStateTransitionQueue>("_nativeTransitions").Post(new ClientDialogAction { Command = "NoSuchCommand", Argument = "x" });
        var unknown = Assert.Throws<InvalidOperationException>(() => game.PollNativeMissionTransition());
        Assert.Contains("원문 명령 위반", unknown.Message);
    }
}
