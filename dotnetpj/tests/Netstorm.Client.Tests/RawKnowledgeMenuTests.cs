using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;

// 원본 Storm/World 선택 두 행을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/RawKnowledgeMenu.cpp의 측면 메뉴를 검사한다.</summary>
public sealed class RawKnowledgeMenuTests
{
    /// <summary>같은 메뉴 저장소와 호출 기록이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>메타맵 차단 여부다.</summary>
        public bool BlockedValue;

        /// <summary>다음 토큰이다.</summary>
        public uint Next = 7;

        /// <summary>같은 저장소 노드다.</summary>
        public readonly Dictionary<uint, MenuGumpNode> Nodes = [];

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public KnowledgeMenuHooks Hooks() => new()
        {
            Blocked = () => { Calls.Add("blocked"); return BlockedValue; },
            Cancel = () => Calls.Add("cancel"),
            CurrentTechnology = () => { Calls.Add("tech"); return 0; },
            Owns = (_, _) => { Calls.Add("owns"); return false; },
            Mana = _ => { Calls.Add("mana"); return string.Empty; },
            Description = _ => { Calls.Add("desc"); return string.Empty; },
            InProduction = _ => { Calls.Add("prod"); return false; },
            Excluded = _ => { Calls.Add("excl"); return false; },
            Translate = text => { Calls.Add($"tr:{text}"); return text; },
            Begin = () => { Calls.Add("begin"); return Next++; },
            Node = token => { Calls.Add($"node:{token}"); return Nodes[token]; },
            Title = text => Calls.Add($"title:{text}"),
            Separator = () => Calls.Add("sep"),
            Item = (text, command, parameter, force) => Calls.Add($"item:{text},{command:x},{parameter.Number},{parameter.IsNumber},{force}"),
            Attach = (x, y) => Calls.Add($"attach:{x},{y}"),
            Push = token => Calls.Add($"push:{token}"),
            Pop = token => Calls.Add($"pop:{token}"),
            Width = (token, width) => Calls.Add($"width:{token},{width}"),
            Height = (token, height) => Calls.Add($"height:{token},{height}"),
            Position = token => { Calls.Add($"pos:{token}"); return new ScreenPoint(0, 0); },
            Mark = command => Calls.Add($"mark:{command:x}"),
        };

        /// <summary>두 노드를 미리 둔다.</summary>
        public void Put()
        {
            Nodes[7] = new MenuGumpNode();
            Nodes[8] = new MenuGumpNode();
        }
    }

    /// <summary>차단되면 빈 목록만 돌리고 취소도 하지 않는다.</summary>
    [Fact]
    public void BlockedReturnsEmpty()
    {
        var scene = new Scene { BlockedValue = true };
        Assert.Empty(RawKnowledgeMenu.ShowKnowledgeSideMenu(new KnowledgeMenuState(), scene.Hooks()));
        Assert.Equal(["blocked"], scene.Calls);
    }

    /// <summary>Storm·World 두 메뉴를 순서대로 만든다.</summary>
    [Fact]
    public void SideMenusFollowOriginalOrder()
    {
        var scene = new Scene();
        scene.Put();
        List<uint> menus = RawKnowledgeMenu.ShowKnowledgeSideMenu(new KnowledgeMenuState(), scene.Hooks());
        Assert.Equal([7u, 8u], menus);
        Assert.Equal(["blocked", "cancel", "begin", "node:7", "item:~[IMANA.16],20000a0,0,True,True", "item:~3      The Furies of the Storm,20000a0,0,True,True", "attach:60,50", "push:7", "width:7,300", "height:7,300", "pop:7", "node:7", "begin", "node:8", "item:~[IMANA.16],2000133,0,True,True", "item:~3      The Furies of the World,2000133,0,True,True", "attach:380,50", "push:8", "width:8,300", "height:8,300", "pop:8", "node:8", "pos:7", "pos:8", "node:7", "node:8", "mark:2000132"], scene.Calls);
    }

    /// <summary>완성 뒤에만 팝업 표식을 켠다.</summary>
    [Fact]
    public void PopupBitsAreSetLast()
    {
        var scene = new Scene();
        scene.Put();
        RawKnowledgeMenu.ShowKnowledgeSideMenu(new KnowledgeMenuState(), scene.Hooks());
        Assert.Equal(0x1000000u, scene.Nodes[7].MenuFlags);
        Assert.Equal(0x4000u, scene.Nodes[7].Flags);
        Assert.Equal(0x4000u, scene.Nodes[8].Flags);
    }

    /// <summary>미연결 경계는 요구 시점에 거부한다.</summary>
    [Fact]
    public void MissingHookThrows()
    {
        Assert.Throws<InvalidOperationException>(() => RawKnowledgeMenu.ShowKnowledgeSideMenu(new KnowledgeMenuState(), new KnowledgeMenuHooks()));
    }
}
