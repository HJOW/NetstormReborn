using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 감지된 아홉 버튼과 실제 일반 입력 큐/장기 예약 블록의 결선을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원문 Intro 위치·메뉴 재생성·PlayIntro 큐 및 release의 부분 쓰기 회귀다.</summary>
public sealed class HostIntroMenuTests
{
    /// <summary>창/음향을 열지 않고 실제 메뉴·HTML·원시 큐를 구성한다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>같은 실제 메뉴와 트리다.</summary>
        public HostMainMenu Menu { get; }
        /// <summary>같은 원시 입력 큐다.</summary>
        public InputQueue Queue { get; } = new();
        /// <summary>일반 명령 소비자다.</summary>
        public HostMenuInput Router { get; }
        /// <summary>인트로가 예약하는 현재144BYTE다. 나머지 입력은 a5로 보존한다.</summary>
        public LocalMissionStateStorage State { get; } = new() { Next = Enumerable.Repeat((byte)0xa5, 144).ToArray() };
        /// <summary>실제 HTML 창 수명이다.</summary>
        private readonly HostHtmlWindows _windows;
        /// <summary>실제 HTML 공장 수명이다.</summary>
        private readonly HostHtmlFactory _factory;
        /// <summary>최초 감지 결과만 메뉴에 전달하고 장기 상태를 실행 없이 결합한다.</summary>
        public Scene(bool intro)
        {
            string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data); var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
            Assert.True(screen.SetMode(ScreenMode.BackBufferDib)); startup.Draw(screen);
            HostMenuInput? router = null;
            Menu = new(startup, screen, new() { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 }, action => router!.Post(action), intro);
            var strings = new ScriptStringRing(); _windows = new(Menu, Queue, () => 1, _ => { });
            _windows.BindParser(startup, raw => ScriptCommand.QueueScriptCommand(raw, Queue, strings, new() { Lookup = DialogScriptCommands.Lookup, Unknown = name => throw new InvalidOperationException(name) }));
            var text = new HostHtmlText(Menu, _windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(_windows);
            var menus = new HostHtmlMenus(Menu, _windows, text, startup, screen, (_, _) => { });
            _factory = new(Menu, _windows, menus, startup, screen, Queue, strings, () => 1, _ => 0, _ => { });
            router = new(Menu, _windows, _factory, Queue, strings, () => { }, action => throw new InvalidOperationException(action.ToString())); Router = router; Router.BindNativeIntro(State);
        }
        /// <summary>이 메뉴가 소유한 공장/창을 같은 순서로 반납한다.</summary>
        public void Dispose() { _factory.Dispose(); _windows.CloseAll(); }
    }
    /// <summary>감지 성공 때만 Edit 뒤 Intro를 넣고 둘째 줄을 가운데에 놓는다.</summary>
    /// <remarks>근거는 cpppj RawButtonControls.cpp의 LayoutMainMenuControls(10.78)다. 2026-12-19 2.322에서 2.316 배치에 맞춰 기대값을 고쳤다.</remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InitialDetectionSelectsEightOrNineRealControls(bool intro)
    {
        using var scene = new Scene(intro); Assert.Equal(intro, scene.Menu.ControlPoint("Intro").HasValue);
        // 둘째 줄은 Intro가 있으면 5개이고 셋째 줄은 없다.
        Assert.Equal(new ScreenRect(intro ? 474 : 435, 334, intro ? 549 : 510, 354), scene.Menu.ControlBounds("Credits"));
        Assert.Equal(new ScreenRect(intro ? 632 : 593, 334, intro ? 707 : 668, 354), scene.Menu.ControlBounds("Quit"));
        if (intro) Assert.Equal(new ScreenRect(395, 334, 470, 354), scene.Menu.ControlBounds("Intro"));
        Assert.All(scene.State.Next.ToArray(), value => Assert.Equal(0xa5, value));
        AssertMenuFamilyDepth(scene.Menu);
    }
    /// <summary>실제 버튼 serial 통지가 같은 원시 큐를 거쳐 first/last DWORD만 쓴다.</summary>
    [Fact]
    public void IntroButtonNotificationQueuesOriginalCommandAndPreservesTail()
    {
        using var scene = new Scene(true); var rect = scene.Menu.ControlBounds("Intro")!.Value;
        uint token = scene.Menu.Tree.Create.Entries.First(value => scene.Menu.Tree.Node(value) is StoneButtonGumpNode && scene.Menu.Tree.Collection.Bounds(value) == rect);
        uint serial = scene.Menu.Tree.Node(token)!.Serial;
        Assert.Equal(1u, scene.Menu.Tree.EventHooks.Handle!(token, 0x0200002c, serial, 0));
        InputEvent input = scene.Queue.Pop(false); Assert.Equal(RawIntroMenu.PlayIntroCommand, input.Code); Assert.Equal(RawIntroMenu.PlayIntroCommand, DialogScriptCommands.Lookup("pLaYiNtRo"));
        Assert.False(scene.Router.Dispatch(input)); Assert.Equal(39u, BinaryPrimitives.ReadUInt32LittleEndian(scene.State.Next.Span)); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(scene.State.Next.Span[140..]));
        Assert.All(scene.State.Next.Slice(4, 136).ToArray(), value => Assert.Equal(0xa5, value));
        scene.Menu.Tree.Lifetime.Kill(token); scene.Menu.Tree.Lifetime.Cleanup(); scene.Menu.RestoreReleasedControls(); Assert.Equal(rect, scene.Menu.ControlBounds("Intro"));
        AssertMenuFamilyDepth(scene.Menu);
    }
    /// <summary>실제 정렬에 제출되는 돌 버튼과 배경 자식의 원문 깊이를 확인한다. State 배경 GIF(-43)에 덮이지 않아야 한다.</summary>
    private static void AssertMenuFamilyDepth(HostMainMenu menu)
    {
        // 현재 등록표의 같은 돌 버튼/배경 노드를 읽으며 깊이를 검사 때문에 바꾸지 않는다.
        foreach (uint token in menu.Tree.Create.Entries)
        {
            if (menu.Tree.Node(token) is not StoneButtonGumpNode stone) continue;
            Assert.Equal(unchecked((uint)-83), stone.Depth);
            Assert.Equal(unchecked((uint)-82), menu.Tree.Node(stone.Background)!.Depth);
        }
    }
    /// <summary>같은 실제 일반 입력의 release는 예약 블록 전체를 보존한다.</summary>
    [Fact]
    public void ReleasedIntroCommandDoesNotReserveAnyStateByte()
    {
        using var scene = new Scene(true); byte[] before = scene.State.Next.ToArray(); Assert.False(scene.Router.Dispatch(new(RawIntroMenu.PlayIntroCommand | InputCode.Release, 7, -2))); Assert.Equal(before, scene.State.Next.ToArray());
    }
}
