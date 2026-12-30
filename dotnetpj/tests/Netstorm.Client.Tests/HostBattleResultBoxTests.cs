// H-3b 결과 상자 공유: cleanup/이탈·State3/State6·음악 감독이 같은 결과 상자를 쓰는지 검증한다.
// 메뉴→미션→메뉴 왕복에서 같은 상자를 쓰고 이전 Session 참조가 남지 않음을 실제 Game 장치로 확인한다.
// GUI 왕복 완료 판정은 전체 State UI 교체 뒤로 남긴다.
// 2026-12-07 1.876에서 H-3b용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Audio;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostBattleResultBoxTests, ResultScene 형식이 있다.
namespace Netstorm.Client.Tests;

// 메뉴·이탈·복귀·음악 감독이 같은 결과 상자를 공유하는지 실제 Game 장치로 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostBattleResultBoxTests
{
    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 결과 상자 왕복을 묶는다.</summary>
    private sealed class ResultScene : IDisposable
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

        /// <summary>실제 시작 설정·파일 namespace다.</summary>
        public HostStartupScene Startup { get; }

        /// <summary>실제 데이터와 자산으로 Game을 조립한다(H-3a2와 같은 전체 장치).</summary>
        public ResultScene()
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
            Startup = startup;
            var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
            startup.Draw(screen);
            Game = new ClientHostGame(new HostFrameDriver(screen, Input), HostOptions.Parse([]), startup);
            // 게임의 비공개 필드를 읽는다.
            T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Game)!;
            // 게임의 비공개 필드에 값을 넣는다.
            void Set(string name, object value) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(Game, value);
            // 게임의 비공개 초기화 메서드를 이름으로 부른다.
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

    /// <summary>다섯144BYTE 로컬 상태를 만든다.</summary>
    private static LocalMissionStateStorage Blocks() => new()
    {
        Old = new byte[144],
        Phase = new byte[144],
        Immediate = new byte[144],
        Current = new byte[144],
        Next = new byte[144],
    };

    /// <summary>DWORD 블록의 원문 little endian 값을 쓴다.</summary>
    private static void Word(Memory<byte> block, int index, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(block.Span.Slice(index * 4, 4), value);

    /// <summary>같은 공유 상자를 읽는 State3 부모를 묶는다.</summary>
    private static (NativeMainMenuStateGlobals Globals, NativeMainMenuStateHooks Hooks, List<string> Calls, List<string> Musics) MenuScene(LocalMissionStateStorage state, UIntBox outcome)
    {
        Word(state.Current, 0, 3);
        Word(state.Phase, 0, 4);
        var calls = new List<string>();
        var musics = new List<string>();
        var globals = new NativeMainMenuStateGlobals(state, new UIntBox(), outcome, new UIntBox(), new byte[80], new byte[256], Memory<byte>.Empty, () => false, () => 0u)
        {
            UserUpdated = () => 1u,
            TellTips = () => 1u,
        };
        var hooks = new NativeMainMenuStateHooks
        {
            ConfigInt = _ => 1,
            Request = code => calls.Add("request:" + code),
            DeleteSavedState = () => calls.Add("delete"),
            RequestMusic = name => musics.Add(name),
            SourceBackground = _ => null,
            LeaveBattle = () => calls.Add("leave"),
            Prefix = () => calls.Add("prefix"),
            HudPrefix = () => calls.Add("hud"),
            Title = () => calls.Add("title"),
            CloseGuide = () => calls.Add("close"),
            Tell = _ => { },
            Startup = () => 0u,
            EditorPlayers = () => calls.Add("editor"),
            Tail = () => calls.Add("tail"),
            ChangedState = () => throw new InvalidOperationException("예상 밖 변경"),
        };
        return (globals, hooks, calls, musics);
    }

    /// <summary>메뉴·미션·메뉴 왕복이 같은 결과 상자를 쓰고 이전 Session 참조가 남지 않는다.</summary>
    /// <remarks>
    /// 사용법은 공유 상자 하나로 State3 설치·H-3a 미션 설치·이탈 정리·State6 복귀를 순서대로 호출한다.
    /// 단계는 실제 Game 프레임을 돌고 나머지는 원문 부모를 직접 호출한다(GUI 왕복 완료는 전체 State UI 교체 뒤).
    /// </remarks>
    [Fact]
    public void MenuMissionMenuRoundTripSharesSameResultBox()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new ResultScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        var box = Field<ClientStateResources>("_stateResources").Music.ResultStateBox;
        // 음악 감독이 같은 ClientStateResources 상자를 본다.
        Assert.Same(box, Field<HostMissionAudio>("_missionAudio").Scene.ResultStateBox);
        // 1) 메뉴 State3: 저장된 승리 결과를 읽어 fanfare를 틀고 상자를 비운다.
        box.Value = 1;
        var menu = MenuScene(Blocks(), box);
        Word(menu.Globals.State.Current, 0, 3);
        Assert.Equal(LocalMissionParentResult.Commit, NativeMainMenuState.InstallNativeMainMenuState(menu.Globals, menu.Hooks));
        Assert.Equal(new[] { "fanfare.mus" }, menu.Musics.ToArray());
        Assert.Equal(0u, box.Value);
        // 2) 메뉴 미션 설치: H-3a 경로로 월드를 설치한다.
        var local = Field<ClientLocalStateGlobals>("_localState");
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        scene.Frame();
        scene.Frame();
        scene.Frame();
        Assert.NotNull(Raw("_missionSession"));
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
        // 3) 이탈 정리: 전투 중 중단은 같은 상자에 3을 쓰고 다음 6을 예약한다.
        var abortState = Blocks();
        var abortCalls = new List<string>();
        RawBattleLeave.PrepareAbort(new BattleAbortStateGlobals
        {
            State = abortState, AbortPending = new UIntBox(), Outcome = box,
            MissionPost = () => false, Editor = () => 0u, Metamap = () => false, Battle = () => true,
        }, () => abortCalls.Add("delete"));
        Assert.Equal(3u, box.Value);
        Assert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(abortState.Next.Span));
        // 4) 복귀 State6: 같은 상자 3을 읽어 타이틀 배경만 두고 상자를 비운다.
        var backState = Blocks();
        Word(backState.Current, 0, 6);
        var backCalls = new List<string>();
        var backMusics = new List<string>();
        var back = new NativeBattleReturnGlobals(backState, new UIntBox(), box, () => false, new byte[80]);
        var backHooks = new NativeBattleReturnHooks
        {
            DeleteSavedState = () => backCalls.Add("delete"),
            RequestMusic = name => backMusics.Add(name),
            SourceBackground = _ => null,
            LeaveBattle = () => backCalls.Add("leave"),
            Prefix = () => backCalls.Add("prefix"),
            InstallFort = saved =>
            {
                Assert.Equal(3u, saved.Outcome);
                return LocalMissionParentResult.Commit;
            },
        };
        Assert.Equal(LocalMissionParentResult.Commit, NativeBattleReturnState.Install(back, backHooks));
        Assert.Empty(backMusics);
        Assert.Equal("titleMenu", System.Text.Encoding.Latin1.GetString(back.Background.Span[..9]));
        Assert.Equal(0u, box.Value);
        // 설치된 세션이 그대로 살아 있다(교체·유실 없음).
        Assert.NotNull(Raw("_missionSession"));
        Assert.True(ReferenceEquals(game.StateResources.Music, Field<ClientStateResources>("_stateResources").Music));
        // 설치 뒤 Start는 갈고리로 읽은 실제 전투 모드(true)를 보고 원소 곡을 고른다.
        var battleSupervisor = new SceneMusic(game.StateResources.Music, new GameRandom(2), new SceneMusicHooks
        {
            WallSeconds = () => 0.0,
            CurrentName = () => "ser22.mus",
            Select = name => backMusics.Add("battle:" + name),
            Duration = () => 100.0,
            Sacrificing = _ => false,
            WaitingRoom = () => false,
            Refresh = () => { },
            AscendancyPalette = () => false,
            LoadPalette = _ => { },
            ThunderFlash = () => { },
            WeatherSound = _ => { },
        });
        Assert.NotNull(game.StateResources.Music.CurrentBattle);
        Assert.Equal(1u, battleSupervisor.CurrentBattle());
        battleSupervisor.Start();
        Assert.Contains(backMusics[^1], new[] { "battle:wind22.mus", "battle:rain22.mus", "battle:thu22.mus", "battle:sun22.mus" });
    }

    /// <summary>미션을 떠나 State3 메뉴로 돌아간 뒤에도 Guide 단계 반복이 반납한 프레임을 부르지 않는다.</summary>
    /// <remarks>
    /// 2026-12-19 2.284에서 승리 확인(MissionAbort) 뒤 메뉴 복귀가 "Guide의 실제 튜토리얼 프레임 없음"으로 종료되던 결함을 고정하려고 추가했다.
    /// 원문 NativeMainMenuState의 closeGuide는 현재 Guide 미션 전체(ReleaseCurrentGuideMission)를 해제한다.
    /// </remarks>
    [Fact]
    public void MenuReturnReleasesGuideMission()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new ResultScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 게임 객체의 비공개 필드 값을 이름으로 읽어 형 변환 없이 돌려준다.
        object? Raw(string name) => typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 안내 단계와 미션 설치가 끝날 때까지 실제 프레임을 돌린다.
        for (int frame = 0; frame < 4; frame++) scene.Frame();
        Assert.NotNull(Raw("_missionSession"));
        // 실제 제품은 인트로를 본 뒤에만 State3 메뉴를 설치한다. 인트로 전 상태면 State3가 State39로 넘어간다.
        scene.Startup.Configuration.SetInt("intro", 1);
        typeof(ClientHostGame).GetMethod("InitializeNativeBackgroundGifs", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        game.RequestNativeMainMenu();
        // 메뉴 State3 설치와 그 뒤의 Guide 단계 반복을 지난다.
        for (int frame = 0; frame < 4; frame++) scene.Frame();
        Assert.Null(Raw("_missionSession"));
        Assert.Null(Field<GuideMissionOwner>("_nativeGuideOwner").Runtime);
    }

    /// <summary>스커미시 항목과 설정 선택은 게임을 종료하지 않고 처리되며 선택이 설정에 남는다.</summary>
    /// <remarks>2026-12-19 2.286에서 Campaign ▸ Skirmish 클릭의 "Tell 섹션 없음" 종료를 고정하려고 추가했고 2.319에서 설정 화면 선택으로 바꿨다.</remarks>
    [Fact]
    public void SkirmishTargetsOpenScreensAndStoreChoices()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new ResultScene();
        scene.MenuInput.Skirmish = target => (bool)typeof(ClientHostGame).GetMethod("DispatchSkirmishTell", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(scene.Game, [target])!;
        // 설정 화면을 열고 값을 고르는 순서다.
        foreach (string target in new[] { "Patch1101.Skirmish", "Patch1101.SkirmishCount", "Patch1101.SkirmishSet(count;3)", "Patch1101.SkirmishAi(2)",
            "Patch1101.SkirmishSet(diff;2;3)", "Patch1101.SkirmishSet(ally;2;1)", "Patch1101.SkirmishBans(0)", "Patch1101.SkirmishSet(ban;26;2)" })
            scene.MenuInput.ShowTell(target);
        var startup = (HostStartupScene)typeof(ClientHostGame).GetField("_startup", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var config = startup.Configuration.Configuration;
        Assert.Equal("3", config.Get("skirmishAiCount")); Assert.Equal("3", config.Get("skirmishAi2Diff"));
        Assert.Equal("1", config.Get("skirmishAi2Ally")); Assert.Equal("outpost", config.Get("skirmishBans"));
    }

    /// <summary>대본의 오타 명령과 없는 Tell 섹션은 아무 일도 하지 않고 게임을 종료하지 않는다.</summary>
    /// <remarks>2026-12-19 2.286에서 사용자 제작 미션의 "Show Technology" 단추와 오타 섹션이 게임을 종료하던 결함을 고정하려고 추가했다.</remarks>
    [Fact]
    public void UnknownScriptCommandAndMissingSectionAreIgnored()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new ResultScene();
        Assert.Equal(0xffffffffu, DialogScriptCommands.Lookup("Show Technology"));
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0xffffffffu, 0, 55)));
        scene.MenuInput.ShowTell("tel");
    }

    /// <summary>소비자가 없는 원본 입력 명령은 로그만 남기고 게임을 종료하지 않는다.</summary>
    /// <remarks>2026-12-19 2.288에서 플레이 중 미연결 명령 하나가 게임을 종료하지 않게 하려고 추가했다.</remarks>
    [Fact]
    public void UnhandledInputCommandIsLoggedNotFatal()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new ResultScene();
        scene.Game.DispatchNativeMainMenuCommand(new MainMenuAction("Command", "0200009f"));
        Assert.Throws<InvalidOperationException>(() => scene.Game.DispatchNativeMainMenuCommand(new MainMenuAction("UnknownCommand", "")));
    }

    /// <summary>대본·직접 Tell의 Reset All 확정은 초기화 장치를 부르지 않는다.</summary>
    /// <remarks>2026-12-19 2.289에서 추가했다. 확정은 확인 창 단추가 제출한 토큰만 실행한다.</remarks>
    [Fact]
    public void DirectResetAllConfirmationIsIgnored()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new ResultScene();
        int calls = 0;
        scene.MenuInput.ResetAllConfirmed = () => calls++;
        scene.MenuInput.ShowTell("Patch1101.ResetAllConfirmed");
        uint token = scene.Strings.Store("Patch1101.ResetAllConfirmed");
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x02000095, 0, unchecked((int)token))));
        Assert.Equal(0, calls);
    }

    /// <summary>정리 중단이 현재 전투를 읽어 공유 상자에 쓰고 메뉴가 같은 상자를 읽는다.</summary>
    [Fact]
    public void CleanupAbortReadsLiveBattleIntoSharedBox()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new ResultScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var box = Field<ClientStateResources>("_stateResources").Music.ResultStateBox;
        // 전투 중이 아니면 상자를 0으로 두고 메뉴로 돌아간다.
        RawBattleLeave.PrepareAbort(new BattleAbortStateGlobals
        {
            State = Blocks(), AbortPending = new UIntBox(), Outcome = box,
            MissionPost = () => false, Editor = () => 0u, Metamap = () => false, Battle = () => false,
        }, () => { });
        Assert.Equal(0u, box.Value);
        // 유효하지 않은 중단 이유는 계약 위반으로 실패한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => RawBattleLeave.PrepareLeave(0, new BattleLeaveStateGlobals(), () => { }));
    }

    /// <summary>음악 감독의 승리 요청이 공유 상자와 SongEnd를 함께 쓴다.</summary>
    [Fact]
    public void SceneMusicRequestUsesSharedResultAndSongEnd()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new ResultScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var music = Field<ClientStateResources>("_stateResources").Music;
        // 음악 감독과 State 자원이 같은 전역 상자를 본다(공유 확인).
        Assert.Same(music.ResultStateBox, Field<HostMissionAudio>("_missionAudio").Scene.ResultStateBox);
        Assert.Same(music.SongEnd, Field<HostMissionAudio>("_missionAudio").Scene.SongEnd);
        var selected = new List<string>();
        double wall = 1000.0;
        string current = "ser22.mus";
        var supervisor = new SceneMusic(music, new GameRandom(1), new()
        {
            WallSeconds = () => wall,
            CurrentName = () => current,
            Select = name => { selected.Add(name); current = name; },
            Duration = () => 100.0,
            Sacrificing = _ => false,
            WaitingRoom = () => false,
            Refresh = () => { },
            AscendancyPalette = () => false,
            LoadPalette = _ => { },
            ThunderFlash = () => { },
            WeatherSound = _ => { },
        });
        // 결과 0이면 fanfare 요청을 거부하고 SongEnd를 건드리지 않는다(같은 공유 상자).
        music.ResultStateBox.Value = 0;
        supervisor.Request(SceneMusic.FanfareMusic);
        Assert.Empty(selected);
        Assert.Equal(0.0, music.SongEnd.Value);
        // 결과 1이면 fanfare를 틀고 같은 SongEnd 상자에 끝시각을 쓴다.
        music.ResultStateBox.Value = 1;
        supervisor.Request(SceneMusic.FanfareMusic);
        Assert.Equal(new[] { "fanfare.mus" }, selected.ToArray());
        Assert.Equal(1100.0, music.SongEnd.Value);
        // 패배 곡은 결과 값과 무관하게 틀고 SongEnd를 갱신한다. 단, fanfare 잠금 중에는 거부된다(원문 잠금).
        supervisor.Request(SceneMusic.DefeatMusic);
        Assert.Equal(new[] { "fanfare.mus" }, selected.ToArray());
        wall = 2000.0;
        supervisor.Request(SceneMusic.DefeatMusic);
        Assert.Equal(new[] { "fanfare.mus", "defeat.mus" }, selected.ToArray());
        Assert.Equal(2100.0, music.SongEnd.Value);
        // Start는 현재 battle을 읽어 전투 중이면 원소 곡, 아니면 메뉴 곡을 고른다.
        // 제품은 실제 Surface 전투 모드를 읽는 갈고리를 연결하므로(BindCurrentMusicOwners) fallback 필드가 아닌 갈고리가 이긴다.
        Assert.NotNull(music.CurrentBattle);
        Assert.Equal(0u, supervisor.CurrentBattle());
        wall = 5000.0;
        supervisor.Start();
        Assert.Equal("ser22.mus", selected[^1]);
        // 전투 중 분기는 설치된 미션이 있는 왕복 검사에서 확인한다(같은 갈고리가 실제 Surface 전투 모드를 읽는다).
    }
}
