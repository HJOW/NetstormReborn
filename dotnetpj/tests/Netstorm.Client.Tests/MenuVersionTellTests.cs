using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using System.Text;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 MenuVersionTellTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// RU-3d 버전 차이 Tell의 실제 메뉴 연결 계약이다. 0.990에서 추가됐다.
public sealed class MenuVersionTellTests
{
    /// <summary>창이나 음향을 열지 않고 원본 자산과 같은 메뉴 Tell 장치를 구성한다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>동일 실제 팔레트와 8비트 화면이다.</summary>
        public readonly Screen Screen;
        /// <summary>수신 옵션과 HTML 생성기가 공유하는 실제 시작 설정이다.</summary>
        public readonly HostStartupScene Startup;
        /// <summary>같은 HTML과 controlled 메뉴가 사용하는 실제 사건 큐다.</summary>
        public readonly InputQueue Queue = new();
        /// <summary>같은 실제 메뉴와 공통 노드 트리다.</summary>
        public readonly HostMainMenu Menu;
        /// <summary>비교할 기존 HTML 닫기 소유자다.</summary>
        public readonly HostHtmlWindows Html;
        /// <summary>같은 실제 공유 조각과 스크롤 장치다.</summary>
        public readonly HostHtmlText Text;
        /// <summary>실제 controlled 스택이다.</summary>
        public readonly HostHtmlMenus Menus;
        /// <summary>같은 실제 원문 문자열 고리다.</summary>
        public readonly ScriptStringRing Strings = new();
        /// <summary>같은 실제 Tell 생성기다.</summary>
        public readonly HostHtmlFactory Factory;
        /// <summary>같은 실제 메뉴 입력 분배기다.</summary>
        public readonly HostMenuInput MenuInput;

        /// <summary>기존 실제 메뉴와 문자와 controlled 메뉴를 조립한다.</summary>
        public Scene()
        {
            string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data); Startup = new HostStartupScene(data); Screen = new(1024, 768); Assert.True(Screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); Startup.Draw(Screen);
            Menu = new(Startup, Screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Html = new(Menu, Queue, () => 1, _ => { }); Html.BindParser(Startup, _ => { }); Text = new(Menu, Html, Screen, _ => default, (_, _) => { }, _ => { }, _ => { }); Text.Bind(Html); Menus = new(Menu, Html, Text, Startup, Screen, (_, _) => { }); Menus.BindInput(Queue, _ => { }, (_, _) => { });
            Factory = new(Menu, Html, Menus, Startup, Screen, Queue, Strings, () => 1.0, _ => 0u, _ => { });
            MenuInput = new(Menu, Html, Factory, Queue, Strings, () => { }, _ => { });
        }

        /// <summary>최종 owner 반납 뒤 기존 실제 HTML 저장소도 정리한다.</summary>
        public void Dispose() { Html.CloseAll(); }
    }

    /// <summary>빈 창 닫기는 항상 성공한다.</summary>
    [Fact]
    public void TryShowTellBlankClosesAndReturnsTrue()
    {
        using var scene = new Scene();
        Assert.True(scene.MenuInput.TryShowTell("Blank"));
    }

    /// <summary>없는 Tell은 거짓만 돌려주고 예외로 꾸미지 않는다.</summary>
    [Fact]
    public void TryShowTellMissingReturnsFalseWithoutThrow()
    {
        using var scene = new Scene();
        Assert.False(scene.MenuInput.TryShowTell("NoSuchTellSectionXYZ123"));
    }

    /// <summary>버전 차이 Tell은 실제 tell 자료에서 찾아 HTML 창을 연다.</summary>
    [Fact]
    public void TryShowTellVersionDifferenceResolves()
    {
        using var scene = new Scene();
        Assert.True(scene.MenuInput.TryShowTell("MetaVerDiff(9.0)"));
    }

    /// <summary>건설 비용 안내는 실제 Tell 자료의 섹션과 인자로 HTML 창을 만든다.</summary>
    [Theory]
    [InlineData("ClientCheated(Alice)")]
    [InlineData("ServerCheated(Alice)")]
    [InlineData("ServerThinksYouCheated")]
    public void ConstructionShortfallTellResolves(string target)
    {
        using var scene = new Scene(); Assert.True(scene.MenuInput.TryShowTell(target));
    }

    /// <summary>있는 Tell은 실제 HTML 창을 연다.</summary>
    [Fact]
    public void TryShowTellExistingOpensWindow()
    {
        using var scene = new Scene();
        Assert.True(scene.MenuInput.TryShowTell("Credits"));
    }

    /// <summary>Tell 입력은 참가자 정적 토큰의 현재 값을 쓰며 나머지는 기존 고리에서 읽는다.</summary>
    [Fact]
    public void TellCommandResolvesCurrentPlayerStaticTextAndRing()
    {
        var state = new PlayerMenuState(); Encoding.Latin1.GetBytes("Credits\0").CopyTo(state.SendMission, 0);
        using (var scene = new Scene())
        {
            scene.MenuInput.StaticTellText = state.ResolveText;
            Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x02000095, 0, unchecked((int)state.MissionTextToken))));
            Assert.True(scene.Html.State.Instances > 0);
        }
        Encoding.Latin1.GetBytes("Blank\0").CopyTo(state.SendMission, 0);
        Assert.Equal("Blank", state.ResolveText(state.MissionTextToken));
        using (var scene = new Scene())
        {
            scene.MenuInput.StaticTellText = state.ResolveText; uint token = scene.Strings.Store("Credits");
            Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x02000095, 0, unchecked((int)token))));
            Assert.True(scene.Html.State.Instances > 0);
        }
        Assert.Null(state.ResolveText(123));
        Array.Fill(state.SendLobby, (byte)1);
        Assert.Throws<ArgumentException>(() => state.ResolveText(state.LobbyTextToken));
    }

    /// <summary>정적 토큰 예약은 새 고리 칸과의 충돌을 막고 기존 칸을 변경하지 않는다.</summary>
    [Fact]
    public void ScriptRingSkipsReservedStaticToken()
    {
        var strings = new ScriptStringRing(); strings.ReserveToken(101);
        uint token = strings.Store("Credits"); Assert.Equal(102u, token); Assert.Equal("Credits", strings.Resolve(token));
        Assert.Throws<ArgumentOutOfRangeException>(() => strings.ReserveToken(token));
    }

    /// <summary>일반 메뉴 입력의 ESC 문자는 실제 월드 분배 장치에 전달된다.</summary>
    [Fact]
    public void InputRoutesEscapeCharacterToWorldHandler()
    {
        using var scene = new Scene(); int called = 0;
        scene.MenuInput.GameEscape = input => { if (GameMenuCommands.IsEscapeKeyPress(input)) { called++; return true; } return false; };
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x1b, 0, 0))); Assert.Equal(1, called);
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x1b | InputCode.Release, 0, 0))); Assert.Equal(1, called);
    }

    /// <summary>F9는 정지 중에도 먼저 예약하고 목록 명령의 누름만 실제 장치에 전달한다.</summary>
    [Fact]
    public void PlayerListKeyAndCommandUseQueueBeforePause()
    {
        using var scene = new Scene(); int opened = 0;
        scene.MenuInput.CursorInputPaused = () => true;
        scene.MenuInput.GamePlayerListKey = input => GameMenuCommands.QueuePlayerListKey(input, scene.Queue);
        scene.MenuInput.GamePlayerList = () => opened++;
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x78u << InputCode.VirtualKeyShift, 0, 0)));
        Assert.False(scene.Queue.Empty); InputEvent command = scene.Queue.Pop(false);
        Assert.Equal(0x020000f0u, command.Code);
        Assert.False(scene.MenuInput.Dispatch(command)); Assert.Equal(1, opened);
        Assert.False(scene.MenuInput.Dispatch(command with { Code = command.Code | InputCode.Release })); Assert.Equal(1, opened);
    }

    /// <summary>F1은 원본 도움말 명령을 큐에 예약하고 실제 명령 인자를 소비자에 보존한다.</summary>
    [Fact]
    public void HelpKeyQueuesAndRoutesActualCommand()
    {
        using var scene = new Scene(); var calls = new List<InputEvent>();
        scene.MenuInput.QuickHelpCommand = input => { if ((input.Code & 0x03ffffffu) != 0x02000017u) return false; calls.Add(input); return true; };
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x70u << InputCode.VirtualKeyShift, 0, 0)));
        Assert.False(scene.Queue.Empty); InputEvent command = scene.Queue.Pop(false);
        Assert.Equal(0x02000017u, command.Code); Assert.Equal(0x61000003, command.Y);
        Assert.False(scene.MenuInput.Dispatch(command)); Assert.Equal(command, Assert.Single(calls));
        Assert.False(scene.MenuInput.Dispatch(new InputEvent((0x70u << InputCode.VirtualKeyShift) | InputCode.Release, 0, 0)));
        Assert.True(scene.Queue.Empty);
    }

    /// <summary>Cheat 하위는 controlled 스택을 바꾸지 않고 실제 1만 SP 명령 행을 소유한다.</summary>
    [Fact]
    public void CheatChildUsesActualMenuAndPreservesControlledStack()
    {
        using var scene = new Scene(); uint index = scene.Menus.State.Index; uint before = scene.Menus.State.Instances;
        uint token = scene.Menus.CreateCheatMenu(value => value, () => 0x02000061u);
        var menu = Assert.IsType<MenuGumpNode>(scene.Menu.Tree.Node(token));
        Assert.Equal(index, scene.Menus.State.Index); Assert.Equal(before + 1, scene.Menus.State.Instances);
        Assert.Equal(0x80000u, menu.MenuFlags); Assert.Equal(1u, menu.ItemCount);
        Assert.Equal(0x02000061u, menu.Items[0].Command); Assert.Equal(10000u, menu.Items[0].Parameter);
        Assert.Equal("Get 10,000", Encoding.Latin1.GetString(menu.Items[0].Label).TrimEnd('\0'));
    }

    /// <summary>Shift+F9가 예약한 정지 명령을 일반 메뉴 입력이 실제 소비자에 전달한다.</summary>
    [Fact]
    public void ShiftPlayerListKeyRoutesPauseCommand()
    {
        using var scene = new Scene(); int calls = 0;
        scene.MenuInput.GamePlayerListKey = input => GameMenuCommands.QueuePlayerListKey(input, scene.Queue);
        scene.MenuInput.GamePauseCommand = input => GameMenuPause.Dispatch(input, new GameMenuPauseHooks
        { Mission = () => 0, Editor = () => 0 });
        Assert.False(scene.MenuInput.Dispatch(new InputEvent((0x78u << InputCode.VirtualKeyShift) | InputCode.Shift, 0, 0)));
        InputEvent command = scene.Queue.Pop(false); Assert.Equal(0x020000cfu, command.Code);
        scene.MenuInput.GamePauseCommand = input => { calls++; return GameMenuPause.Dispatch(input, new() { Mission = () => 0, Editor = () => 0 }); };
        Assert.False(scene.MenuInput.Dispatch(command)); Assert.Equal(1, calls);
    }

    /// <summary>세계에서 처리한 키와 UI에만 넘긴 키는 뒤쪽 월드 명령에 다시 도달하지 않는다.</summary>
    [Fact]
    public void CameraArrowRoutingStopsAfterWorldOrUi()
    {
        using var scene = new Scene(); int calls = 0;
        scene.MenuInput.GameCameraArrow = _ => { calls++; return CameraArrowRouting.WorldHandled; };
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x260000u, 0, 0)));
        scene.MenuInput.GameCameraArrow = _ => { calls++; return CameraArrowRouting.UiOnly; };
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x260000u, 0, 0)));
        Assert.Equal(2, calls);
    }

    /// <summary>미션 종료 요청은 실제 Tell 확인창을 열고 즉시 종료 명령을 예약하지 않는다.</summary>
    [Fact]
    public void QuitRequestOpensActualConfirmation()
    {
        using var scene = new Scene();
        scene.MenuInput.GameQuitRequest = input => GameMenuQuitRequest.Dispatch(input, new()
        {
            Editor = () => 0, Fort = () => 0, Challenge = () => 0,
            Tell = scene.MenuInput.ShowTell, Queue = scene.Queue.PushCommand
        });
        Assert.False(scene.MenuInput.Dispatch(new InputEvent(0x02000094u, 0, 0)));
        Assert.True(scene.Html.State.Instances > 0); Assert.True(scene.Queue.Empty);
    }
}
