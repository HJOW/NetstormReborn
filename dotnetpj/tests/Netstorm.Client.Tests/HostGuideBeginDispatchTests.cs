// H-1f3b1 Guide Begin 분배·생성 순서: 실제 Game 메뉴 입력이 Guide 제어 사건을 원문 순서로 소비하는지 검증한다.
// 탐침의 명시 호출 없이(Prepare/Begin 직접 호출 없음) 실제 HostMenuInput.Dispatch만으로 Begin을 구동한다.
// 2026-12-07 1.864에서 H-1f3b1용으로 추가했다.
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Player;
using Netstorm.Client.Scripting;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostGuideBeginDispatchTests, GuideScene 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 Game의 메뉴 입력 분배가 Guide Begin을 원문 순서로 잇는지 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostGuideBeginDispatchTests
{
    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정을 빌려 Guide 명령을 묶는다.</summary>
    private sealed class GuideScene : IDisposable
    {
        /// <summary>검사 중인 실제 Game이다.</summary>
        public ClientHostGame Game { get; }

        /// <summary>같은 Game의 실제 메뉴 입력 분배기다.</summary>
        public HostMenuInput MenuInput { get; }

        /// <summary>실제 입력 큐다.</summary>
        public InputQueue Input { get; } = new();

        /// <summary>실제 문자열 고리다.</summary>
        public ScriptStringRing Strings { get; }

        /// <summary>Guide 뒤 AI 명령 호출 기록이다. Guide가 먼저 소비하면 비어 있다.</summary>
        public List<string> AfterGuide { get; } = [];

        /// <summary>실제 데이터로 Game을 조립하고 Guide 명령을 묶는다.</summary>
        public GuideScene()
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
            MenuInput.AiUtilityCommand = input => { AfterGuide.Add("ai"); return false; };
            Game.BindNativeGuideCommands();
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose() => Game.Dispose();
    }

    /// <summary>실제 Game 분배기로 두 번 Begin하면 종료→반납→생성 순서로 수명 토큰이 전진한다.</summary>
    /// <remarks>
    /// 사용법은 제어 명령 큐잉 뒤 실제 메뉴 입력 분배만 호출한다. 원문 <c>UberGump::Event</c> 1587~1599행의
    /// 전이(Begin→종료→반납→생성) 순서와 <c>CreateMission</c> 1039~1048행의 생성 guard를 실제 Game 장치로 확인한다.
    /// </remarks>
    [Fact]
    public void RealMenuDispatchRunsGuideBeginFinishReleaseCreateInOrder()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new GuideScene();
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        GuideMissionGlobals globals = (GuideMissionGlobals)typeof(ClientHostGame).GetField("_nativeGuideGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        GuideMissionOwner owner = (GuideMissionOwner)typeof(ClientHostGame).GetField("_nativeGuideOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        Assert.True(globals.MissionMode);
        Assert.Equal("BC1Menu", owner.Mission!.Name);
        Assert.Equal(1u, owner.Runtime!.SaveToken);
        // Guide가 Gump·AI보다 먼저 소비했으므로 뒤 명령은 호출되지 않는다.
        Assert.Empty(scene.AfterGuide);
        // 두 번째 Begin은 같은 분배로 종료→반납→생성 순서로 토큰을 전진시킨다.
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        Assert.True(globals.MissionMode);
        Assert.Equal("BC1Menu", owner.Mission!.Name);
        Assert.Equal(2u, owner.Runtime!.SaveToken);
        Assert.Empty(scene.AfterGuide);
    }

    /// <summary>실제 Game 분배기로 없는 미션을 Begin하면 대본을 보존하고 반납으로 회복한다.</summary>
    /// <remarks>
    /// 사용법은 제어 명령 큐잉 뒤 실제 메뉴 입력 분배만 호출한다. 원문 생성 guard(대본 적재 확인)의 실패 접두와
    /// 반납 뒤 재시작 가능성을 실제 Game 장치로 확인한다.
    /// </remarks>
    [Fact]
    public void RealMenuDispatchRejectsMissingMissionAndRecoversOnRelease()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new GuideScene();
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "missing", scene.Input, scene.Strings));
        var failure = Assert.Throws<InvalidOperationException>(() => scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        Assert.Contains("missing", failure.Message);
        GuideMissionGlobals globals = (GuideMissionGlobals)typeof(ClientHostGame).GetField("_nativeGuideGlobals", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        GuideMissionOwner owner = (GuideMissionOwner)typeof(ClientHostGame).GetField("_nativeGuideOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        Assert.NotNull(owner.Mission);
        Assert.Null(owner.Runtime);
        Assert.True(globals.MissionMode);
        // 명시 반납 뒤에는 같은 분배로 다시 Begin할 수 있다.
        owner.Release();
        Assert.Null(owner.Mission);
        Assert.False(globals.MissionMode);
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        Assert.Equal("BC1Menu", owner.Mission!.Name);
    }
}
