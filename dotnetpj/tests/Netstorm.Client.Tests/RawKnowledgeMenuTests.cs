using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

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

    /// <summary>같은 TYPE 표와 카드 장치 묶음이다.</summary>
    private sealed class ThemeScene
    {
        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>현재 TYPE 표다.</summary>
        public readonly List<OriginalTypeRecord> Types = [];

        /// <summary>같은 저장소 노드다.</summary>
        public readonly Dictionary<uint, MenuGumpNode> Nodes = [];

        /// <summary>다음 토큰이다.</summary>
        public uint Next = 100;

        /// <summary>제외 TYPE 집합이다.</summary>
        public readonly HashSet<uint> ExcludedTypes = [];

        /// <summary>현재 언어다.</summary>
        public uint Language = 1;

        /// <summary>TYPE을 기록한다.</summary>
        public void Put(int group, int theme, uint flags2 = 0)
        {
            Types.Add(new OriginalTypeRecord { Group = group, Theme = theme, Flags2 = flags2 });
        }

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public KnowledgeMenuHooks Hooks() => new()
        {
            Blocked = () => { Calls.Add("blocked"); return false; },
            Cancel = () => Calls.Add("cancel"),
            CurrentTechnology = () => { Calls.Add("tech"); return 5; },
            Owns = (_, type) => type is 2 or 4,
            Mana = type => type == 0 ? string.Empty : "10",
            Description = type => type == 2 ? "Fire ball" : "Rain",
            InProduction = _ => false,
            Excluded = type => ExcludedTypes.Contains(type),
            Translate = text => { Calls.Add($"tr:{text}"); return text; },
            Begin = () => { Calls.Add("begin"); return Next++; },
            Node = token => { if (!Nodes.TryGetValue(token, out MenuGumpNode? node)) { node = new MenuGumpNode(); Nodes[token] = node; } return node; },
            Title = text => Calls.Add($"title:{text}"),
            Separator = () => Calls.Add("sep"),
            Item = (text, command, parameter, force) => Calls.Add($"item:{text},{command:x},{parameter.Number},{parameter.Text},{parameter.IsNumber},{force}"),
            Attach = (x, y) => Calls.Add($"attach:{x},{y}"),
            Push = token => Calls.Add($"push:{token}"),
            Width = (token, width) => Calls.Add($"width:{token},{width}"),
            Height = (token, height) => Calls.Add($"height:{token},{height}"),
            Pop = token => Calls.Add($"pop:{token}"),
            Position = token => { Calls.Add($"pos:{token}"); return new ScreenPoint(0, 0); },
            Mark = command => Calls.Add($"mark:{command:x}"),
        };
    }

    /// <summary>필터·정렬·행 나눔·표식을 같은 순서로 잇는다.</summary>
    [Fact]
    public void StormThemeOrdersCards()
    {
        var scene = new ThemeScene();
        scene.Put(10, 0);
        scene.Put(0, 0, 0x200000);
        scene.Put(0, 0);
        scene.Put(0, 1);
        scene.Put(0, 5);
        scene.Put(0, 2);
        List<uint> menus = RawKnowledgeMenu.ShowKnowledgeMenu(scene.Types, new KnowledgeMenuState(), scene.Hooks());
        Assert.Equal(7, menus.Count);
        Assert.Equal("mark:20000a0", scene.Calls[^1]);
        Assert.Contains("item:~[Imana.4],2000017,0,themeHelp,False,True", scene.Calls);
        Assert.Contains("item:~[I2.#],2000017,2,,True,True", scene.Calls);
        Assert.Contains("item:~5Fire,2000017,2,,True,True", scene.Calls);
        Assert.Contains("item:~5ball,2000017,2,,True,True", scene.Calls);
    }

    /// <summary>World 카드는 theme 4..7만 고르고 다른 표시를 쓴다.</summary>
    [Fact]
    public void WorldThemeFiltersAndMarks()
    {
        var scene = new ThemeScene();
        scene.Put(10, 0);
        scene.Put(0, 0, 0x200000);
        scene.Put(0, 0);
        scene.Put(0, 1);
        scene.Put(0, 5);
        scene.Put(0, 2);
        List<uint> menus = RawKnowledgeMenu.ShowWorldKnowledgeMenu(scene.Types, new KnowledgeMenuState(), scene.Hooks());
        Assert.Equal(5, menus.Count);
        Assert.Equal("mark:2000133", scene.Calls[^1]);
        Assert.Contains("item:~[Imana.12],2000017,0,themeHelp,False,True", scene.Calls);
    }

    /// <summary>빈 마나는 보유 없이도 올리고 기술 표식은 기술 명령을 쓴다.</summary>
    [Fact]
    public void EmptyManaIsAvailable()
    {
        var scene = new ThemeScene();
        scene.Put(0, 0);
        RawKnowledgeMenu.ShowKnowledgeMenu(scene.Types, new KnowledgeMenuState(), scene.Hooks());
        Assert.Contains("item:~[I0.#],2000017,0,,True,True", scene.Calls);
    }

    /// <summary>제외·언어3은 빈 두 줄을 쓴다.</summary>
    [Fact]
    public void ExcludedAndLanguageUseEmptyRows()
    {
        var scene = new ThemeScene();
        scene.Put(0, 0);
        scene.ExcludedTypes.Add(0);
        RawKnowledgeMenu.ShowKnowledgeMenu(scene.Types, new KnowledgeMenuState(), scene.Hooks());
        Assert.Contains("item:~y~EExcluded,2000017,0,,True,True", scene.Calls);
        var third = new ThemeScene();
        third.Put(0, 0);
        third.Language = 3;
        RawKnowledgeMenu.ShowKnowledgeMenu(third.Types, new KnowledgeMenuState { Language = 3 }, third.Hooks());
        Assert.DoesNotContain(third.Calls, call => call.StartsWith("item:~5", StringComparison.Ordinal));
    }

    /// <summary>문자열 범위를 넘기면 거부한다.</summary>
    [Fact]
    public void LongStringsThrow()
    {
        var scene = new ThemeScene();
        scene.Put(0, 0);
        var longMana = new KnowledgeMenuHooks
        {
            Blocked = () => false, Cancel = () => { }, CurrentTechnology = () => 0, Owns = (_, _) => true,
            Mana = _ => new string('1', 10), Description = _ => string.Empty, InProduction = _ => false, Excluded = _ => false,
            Translate = text => text, Begin = () => 1, Node = _ => new MenuGumpNode(), Title = _ => { }, Separator = () => { },
            Item = (_, _, _, _) => { }, Attach = (_, _) => { }, Push = _ => { }, Width = (_, _) => { }, Height = (_, _) => { },
            Position = _ => new ScreenPoint(0, 0), Mark = _ => { },
        };
        Assert.Throws<InvalidOperationException>(() => RawKnowledgeMenu.ShowKnowledgeMenu(scene.Types, new KnowledgeMenuState(), longMana));
        var many = new ThemeScene();
        // 테마 항목을 100개 넣어 용량을 넘는 상황을 만든다.
        for (int index = 0; index < 100; index++)
        {
            many.Put(0, 0);
        }

        Assert.Throws<InvalidOperationException>(() => RawKnowledgeMenu.ShowKnowledgeMenu(many.Types, new KnowledgeMenuState(), many.Hooks()));
    }
}
