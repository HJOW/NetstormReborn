// H-1f3b3c Guide 단계 반복 구동: 실제 Game 프레임 입력이 RawMissionGuide 반복을 원문 순서로 도는지 검증한다.
// 탐침의 명시 호출 없이(Prepare/Run 직접 호출 없음) 실제 메뉴 입력 분배와 프레임 입력만으로 구동한다.
// 2026-12-07 1.867에서 H-1f3b3c용으로 추가했다.
using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Scripting;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostGuideStageDriverTests, DriverScene 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 Game 프레임이 Guide 반복(조회·대기 관문·단계 전진·재지연)을 원문 순서로 도는지 확인한다.
[Collection("ErrorLogSerial")]
public sealed class HostGuideStageDriverTests
{
    /// <summary>실제 Game의 메뉴 입력·문자열 고리·설정·자산을 빌려 Guide 반복 구동을 묶는다.</summary>
    private sealed class DriverScene : IDisposable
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
        public DriverScene()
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

        /// <summary>제품의 실제 프레임 입력 위치만 호출한다.</summary>
        public void Frame()
        {
            typeof(ClientHostGame).GetMethod("PrepareNativeFrameInput", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(Game, null);
        }

        /// <summary>실제 Game을 반납한다.</summary>
        public void Dispose() => Game.Dispose();
    }

    /// <summary>미션이 없으면 프레임 입력이 Guide 반복을 조용히 건너뛴다.</summary>
    [Fact]
    public void RealFrameInputWithoutMissionSkipsGuideRunQuietly()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new DriverScene();
        // 게임 객체의 비공개 필드를 이름으로 읽어 지정 형으로 돌려준다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(scene.Game)!;
        var local = Field<ClientLocalStateGlobals>("_localState");
        scene.Frame();
        scene.Frame();
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.False(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
    }

    /// <summary>실제 프레임 입력이 Begin 뒤 단계 0·1을 자동 전진하고 다음 루프에 전환을 소비한다.</summary>
    /// <remarks>
    /// 사용법은 제어 명령 큐잉 뒤 실제 메뉴 입력 분배와 프레임 입력만 호출한다. 원문 `RawMissionGuide.Run`의
    /// 진행(현재→대기 관문→Flags&1 전진→단계→6 종료) 순서와 Init 뒤 전환 큐 소비(H-3a1)를 실제 Game 장치로 확인한다.
    /// 1.867의 "Init 뒤 대기 관문이 다음 전진을 막고 조용히 유지"는 전환 소비자가 없던 때의 관측이며,
    /// H-3a1에서 다음 루프 설치로 바뀌었으므로 셋째 프레임 기대를 교체한다.
    /// </remarks>
    [Fact]
    public void RealFrameInputAdvancesStages01ThenConsumesTransitionNextLoop()
    {
        if (!OperatingSystem.IsWindows())
            return;
        using var scene = new DriverScene();
        var game = scene.Game;
        // 게임의 비공개 필드를 리플렉션으로 읽는다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        var local = Field<ClientLocalStateGlobals>("_localState");
        Assert.True(MissionGuideInput.QueueControlAction("missionbegin", "BC1Menu", scene.Input, scene.Strings));
        Assert.False(scene.MenuInput.Dispatch(scene.Input.Pop(false)));
        // 첫 프레임: 단계 0 First가 진행 요청 비트만 켠다.
        scene.Frame();
        GuideMissionOwner owner = (GuideMissionOwner)typeof(ClientHostGame).GetField("_nativeGuideOwner", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        Assert.Equal(0u, owner.Runtime!.State.Sequence);
        Assert.Equal(1u, owner.Runtime.State.Flags);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        // 둘째 프레임: 단계 1 Init이 Fort 요청·실제 next7·Zone 순번·전환 큐를 예약한다.
        scene.Frame();
        Assert.Equal(1u, owner.Runtime.State.Sequence);
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.Equal(1u, local.ZonePending.Value);
        Assert.NotNull((MissionFortLoadRequest?)typeof(ClientHostGame).GetField("_nativeGuideFortRequest", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game));
        Assert.True(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
        // 셋째 프레임: H-3a1부터 전환 큐를 다음 루프에 소비하므로 이전(1.867)의 조용한 유지가 아니다.
        // 전환 소비·next7 확정까지 진행한 뒤 State7 앞부분 장치에서 멈춘다. 이 최소 장면에는 실제
        // 장기 장치(커서 렌더러·음향 등)가 없으므로 명시 실패한다(전체 장면 검사는 HostMissionTransitionTests).
        var consumed = Assert.Throws<TargetInvocationException>(() => scene.Frame());
        Assert.Contains("미설치", consumed.InnerException?.Message ?? "");
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Next.Span));
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(local.State.Current.Span));
        Assert.False(Field<ClientStateTransitionQueue>("_nativeTransitions").Pending);
    }
}
