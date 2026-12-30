using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostUberRootTests, Scene 형식이 있다.
namespace Netstorm.Tests;

// 같은 실제 트리/메뉴에 전체 HUD 부모 공장을 묶는다.
// 2026-11-26 1.074에서 R5-4a용으로 추가했다.
public sealed class HostUberRootTests
{
    /// <summary>HUD 배치 시험에 필요한 Gump 트리, 메뉴 상태, 도크 전역을 담는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>Uber 루트 시험에 쓸 640x480 Gump 트리를 만든다.</summary>
        public Scene()
        {
            var fixture = new GumpFontFixture("gumptext");
            Tree = new GumpButtonTree(640, 480, GumpBackgroundTestAssets.Assets(), 82, 0, new(9, 243, 57), fixture.Fonts,
                new() { Now = () => 1, Poll = _ => new(InputCode.Release, 0, 0), Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
            Menus = new MenuGumpState();
            Globals = new HudDockGlobals(Tree.Create, Tree.TreeState, new UIntBox(), new UIntBox());
        }

        /// <summary>HUD 구성 요소가 붙는 Gump 트리다.</summary>
        public GumpButtonTree Tree { get; }
        /// <summary>메뉴의 열림 상태를 보관한다.</summary>
        public MenuGumpState Menus { get; }
        /// <summary>HUD 도크의 전역 상태 값이다.</summary>
        public HudDockGlobals Globals { get; }
    }

    /// <summary>아무 설정 없는 Gump 노드를 하나 할당해 토큰을 돌려준다.</summary>
    private static uint PlainNode(Scene scene) => scene.Tree.AllocateNode(new GumpCreateNode());

    /// <summary>호출 순서를 기록하는 가짜 Uber 루트 생성자와 장치를 만든다.</summary>
    private static (HostUberRootFactories Factories, HostUberRootDevices Devices, List<string> Calls) Stubs(Scene scene)
    {
        var calls = new List<string>();
        var factories = new HostUberRootFactories
        {
            CreateMinimap = () => PlainNode(scene),
            CreateProduction = () => PlainNode(scene),
            CreateKnowledge = () => PlainNode(scene),
            CreateChat = () => PlainNode(scene),
        };
        var devices = new HostUberRootDevices
        {
            Poll = _ => new(InputCode.Release, 0, 0),
            Cursor = _ => { },
            BaseHandle = (_, _, _, _) => 0,
            ClosePopups = () => { },
            Changed = () => calls.Add("Changed"),
            Replaced = token => calls.Add($"Replaced:{token}"),
            Read = address => address switch { 0x5c78f0 => 640, 0x5c78f4 => 480, _ => 0 },
            Write = (_, _) => { },
            Type = _ => 0,
            Translate = _ => 0,
            Help = (_, _) => { },
            HelpWord = (_, _) => { },
            SavedMessage = () => 0,
            EqualText = (_, _) => false,
            ConstructMessage = (_, _) => { },
            FormatMessage = _ => 0,
            TestMessage = _ => 0,
            VisitMessage = _ => { },
            MessageEvent = (_, _, _, _) => { },
            RefreshTechnology = () => calls.Add("Refresh"),
            DockInvalidate = (_, _, _, _, _) => { },
            DockFinishResize = () => { },
            DockChatVisible = _ => { },
            DockChatInput = _ => { },
            DockBaseHandle = (_, _, _) => 0,
        };
        return (factories, devices, calls);
    }

    /// <summary>알림 버튼 등록이 없으면 ID 0의 전체 HUD 부모는 점멸하지 않는다.</summary>
    /// <remarks>2026-12-23 DN 2.389. 채팅 수신이 ID 0을 읽어 게임이 종료하던 결함의 재발 확인이다.</remarks>
    [Fact]
    public void UnregisteredChatAlertDoesNotPulseRoot()
    {
        var scene = new Scene();
        var (factories, devices, _) = Stubs(scene);
        var controls = HostUberRoot.Assemble(scene.Tree, scene.Menus, scene.Globals, factories, devices);
        controls.Replace();
        Assert.False(scene.Tree.PulseRegisteredIfIdle(scene.Tree.ChatAlertId.Value));
    }

    /// <summary>조립한 전체 부모를 교체하면 루트·구분선·네 자식이 살아 있고 구분선 제한이 선다.</summary>
    [Fact]
    public void ReplaceCreatesRootAndDividers()
    {
        var scene = new Scene();
        var (factories, devices, calls) = Stubs(scene);
        var controls = HostUberRoot.Assemble(scene.Tree, scene.Menus, scene.Globals, factories, devices);
        Assert.False(controls.Current());
        controls.Replace();
        Assert.True(controls.Current());
        var root = Assert.IsType<UberRootNode>(scene.Tree.Node(scene.Tree.Create.Entries[0]));
        Assert.NotEqual(0u, root.Vertical);
        Assert.NotEqual(0u, root.MinimapDivider);
        Assert.NotEqual(0u, root.ChatDivider);
        Assert.NotEqual(0u, root.Minimap);
        Assert.NotEqual(0u, root.Production);
        Assert.NotEqual(0u, root.Knowledge);
        Assert.NotEqual(0u, root.Chat);
        var vertical = Assert.IsType<HudDividerNode>(scene.Tree.Node(root.Vertical));
        Assert.Equal(60, vertical.MinX);
        var minimap = Assert.IsType<HudDividerNode>(scene.Tree.Node(root.MinimapDivider));
        Assert.Equal(480 - 123, minimap.MinY);
        Assert.Equal(480, minimap.MaxY);
        var chat = Assert.IsType<HudDividerNode>(scene.Tree.Node(root.ChatDivider));
        Assert.Equal(25, chat.MinY);
        Assert.Equal(480 - 25, chat.MaxY);
        Assert.Contains("Refresh", calls);
        Assert.Contains(calls, call => call.StartsWith("Replaced:", StringComparison.Ordinal));
    }

    /// <summary>빠진 자식 공장은 교체 위치에서 거부된다.</summary>
    [Fact]
    public void MissingFactoryThrowsOnReplace()
    {
        var scene = new Scene();
        var (factories, devices, _) = Stubs(scene);
        factories.CreateChat = null;
        var controls = HostUberRoot.Assemble(scene.Tree, scene.Menus, scene.Globals, factories, devices);
        Assert.Throws<InvalidOperationException>(() => controls.Replace());
    }
}
