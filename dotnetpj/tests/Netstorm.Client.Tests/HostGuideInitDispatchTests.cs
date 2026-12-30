// H-1f3b2 Guide Init 순서: 실제 Game 분배기가 Tutorial Init을 원문 순서로 부르고 Fort 요청으로 next7을 예약하는지 검증한다.
// 탐침의 명시 호출 없이(Prepare/Initialize 직접 호출 없음) 실제 메뉴 입력 분배와 단계 분배만으로 구동한다.
// 2026-12-07 1.865에서 H-1f3b2용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Scripting;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostGuideInitDispatchTests, InitScene 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 Game의 Begin→Init이 Fort 요청과 next7 예약을 원문 순서로 잇는지 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostGuideInitDispatchTests
{
    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 Guide Begin·Init을 묶는다.</summary>
    private sealed class InitScene : IDisposable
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
        public InitScene()
        {
            var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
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

    /// <summary>실제 분배의 Begin 뒤 단계 Init이 Fort 요청·next7·순번·전환을 원문 순서로 예약한다.</summary>
    /// <remarks>
    /// 사용법은 제어 명령 큐잉 뒤 실제 메뉴 입력 분배와 단계 분배만 호출한다. 원문 `InitializeMission`
    /// (cpppj `UberGump.cpp` 1068~1079행: clearTemplates→resetOptions→RequestFort→Header)와
    /// `RequestMissionFort`(1081~1090행: next7·포트·복제·순번) 순서를 실제 Game 장치로 확인한다.
    /// </remarks>
    [Fact]
    public void RealMenuDispatchBeginThenStageInitReservesNext7WithFortRequest()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new InitScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var local = Field<ClientLocalStateGlobals>("_localState");
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        game.RunNativeGuideStage(1);
        var request = (MissionFortLoadRequest?)typeof(ClientHostGame).GetField("_nativeGuideFortRequest", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game);
        Assert.NotNull(request);
        // 같은 실제 다음 State에 7·포트·복제 토큰을 예약하고 순번을 전진시킨다.
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.Equal(1u, local.ZonePending.Value);
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(request.NextSnapshot));
        Assert.Equal("BC1Menu", request.Fort);
        Assert.Equal(1u, request.Sequence);
        // 같은 전환 큐에 LoadMissionFort를 예약한다.
        var pending = Field<ClientStateTransitionQueue>("_nativeTransitions").Take();
        Assert.NotNull(pending);
        Assert.Equal("LoadMissionFort", pending.Command);
        Assert.Equal("BC1Menu", pending.Argument);
    }

    /// <summary>미션 없이 단계 Init을 부르면 실제 다음 State를 쓰지 않고 명시 실패한다.</summary>
    /// <remarks>
    /// 사용법은 단계 분배만 호출한다. 원문 Init의 계약 판정(`mission_·missionRuntime_·guided` 누락 거부)이
    /// 실제 다음 State 쓰기보다 먼저 동작함을 확인한다.
    /// </remarks>
    [Fact]
    public void RealStageInitWithoutMissionFailsBeforeWritingNext()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new InitScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var local = Field<ClientLocalStateGlobals>("_localState");
        Assert.Throws<InvalidOperationException>(() => game.RunNativeGuideStage(1));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.Null((MissionFortLoadRequest?)typeof(ClientHostGame).GetField("_nativeGuideFortRequest", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game));
        Assert.False(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
    }
}
