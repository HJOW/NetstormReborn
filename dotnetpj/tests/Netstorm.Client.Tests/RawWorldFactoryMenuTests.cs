// 월드 공장 메뉴의 순수 판정을 검사한다.
using System.Runtime.InteropServices;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawWorldFactoryMenuTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj 공장 메뉴 본체의 DN 순수 판정을 확인한다.</summary>
/// <remarks>2026-12-14 R6-G5c2b3에서 추가했다. 근거: cpppj src/client/RawFactoryMenu.cpp 31~96행이다. 제품 호출자 결선과 실제 창 확인은 단위 문서에 둔다.</remarks>
public sealed class RawWorldFactoryMenuTests
{
    /// <summary>검사 풀·TYPE을 만든다.</summary>
    private static (RawSidPool Pool, OriginalTypeRecord[] Types) Scene()
    {
        var pool = new RawSidPool(24000, true);
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        return (pool, types);
    }

    /// <summary>기본 갈고리를 만든다.</summary>
    private static (WorldFactoryMenuHooks Hooks, List<string> Calls) Basic(WorldFactoryMenuState? state = null)
    {
        state ??= new WorldFactoryMenuState();
        var calls = new List<string>();
        var hooks = new WorldFactoryMenuHooks
        {
            LocalOwner = () => 1u,
            Editor = () => false,
            TechnologyType = (_, _) => 0u,
            Capacity = _ => 4,
            Level = _ => 4,
            Allowed = _ => true,
            InProduction = _ => false,
            Cost = _ => 0,
            Money = _ => 1000f,
            Description = type => "Type" + type,
            Mana = _ => "mana",
            HelpWord = () => "Help!",
            Format = (key, values) => PlayerMenuText.Format(key, values),
            BeginFancy = () => calls.Add("beginFancy"),
            Title = text => calls.Add($"title:{text}"),
            Header = text => calls.Add($"header:{text}"),
            TakeMenu = () => { calls.Add("takeMenu"); return 77u; },
            Submenu = (label, _) => calls.Add($"submenu:{label}"),
            Item = (label, command, _, _, _) => calls.Add($"item:{label},{command:X8}"),
            CurrentTechnology = () => 6u,
            BaseMenu = sid => calls.Add($"base:{sid}"),
        };
        return (hooks, calls);
    }

    /// <summary>마나 문자→그림 변환을 확인한다.</summary>
    [Fact]
    public void ManaLettersMapToFrames()
    {
        Assert.Equal("~[I103.0]", WorldFactoryMana.Format("w", 0, 103));
        Assert.Equal("~[I103.11]", WorldFactoryMana.Format("w", 1, 103));
        Assert.Equal("", WorldFactoryMana.Format("", 0, 103));
        Assert.Throws<InvalidOperationException>(() => WorldFactoryMana.Format(new string('w', 300), 0, 103));
    }

    /// <summary>지식 후보는 공장이 아니라 현재 기술 부모에서 읽고, 생산 중이 아닌 항목을 보여 준다.</summary>
    /// <remarks>2026-12-19 2.301에서 추가했다. 공장 번호로 읽어 "All Knowledge is in Production"만 나오던 것을 고정한다.</remarks>
    [Fact]
    public void KnowledgeIsReadFromCurrentTechnologyParent()
    {
        var (pool, types) = Scene();
        types[120].Description = "Sun Cannon";
        Span<byte> raw = MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(pool.Slot(5)), pool.SlotStride);
        raw.Clear(); raw[10] = 70; raw[34] = 1;
        // Factory 가상 표를 써 Available이 받는 부모로 만든다.
        raw[0] = 0x48; raw[1] = 0x91; raw[2] = 0x50;
        var parents = new List<int>();
        var (_, calls) = Basic();
        var hooks = new WorldFactoryMenuHooks
        {
            LocalOwner = () => 1u, Editor = () => false, Capacity = _ => 4, Level = _ => 4, Allowed = _ => true, InProduction = _ => false,
            Cost = _ => 0, Money = _ => 1000f, Description = type => "Type" + type, Mana = _ => "mana", HelpWord = () => "Help!",
            Format = (key, values) => PlayerMenuText.Format(key, values), BeginFancy = () => calls.Add("beginFancy"),
            Title = text => calls.Add($"title:{text}"), Header = text => calls.Add($"header:{text}"), TakeMenu = () => 77u,
            Submenu = (label, _) => calls.Add($"submenu:{label}"), Item = (label, command, _, _, _) => calls.Add($"item:{label},{command:X8}"),
            CurrentTechnology = () => 6u, BaseMenu = sid => calls.Add($"base:{sid}"),
            TechnologyType = (parent, index) =>
            {
                parents.Add(parent);
                return index == 0 ? 120u : 0u;
            },
        };
        new RawWorldFactoryMenu(pool, types, new ContainedFinderState(), new RawPostPopList(), new WorldFactoryMenuState(), hooks).Available(5);
        Assert.All(parents, parent => Assert.Equal(6, parent));
        Assert.Contains(calls, call => call.StartsWith("item:Type120,", StringComparison.Ordinal));
        Assert.DoesNotContain(calls, call => call.StartsWith("item:All Knowledge", StringComparison.Ordinal));
    }

    /// <summary>소유가 다르면 기본 메뉴만 호출한다.</summary>
    [Fact]
    public void ForeignFactoryFallsBackToBase()
    {
        var (pool, types) = Scene();
        Span<byte> raw = MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(pool.Slot(5)), pool.SlotStride);
        raw.Clear(); raw[10] = 70; raw[34] = 2;
        Span<byte> vt = stackalloc byte[4];
        vt[0] = 0x48; vt[1] = 0x91; vt[2] = 0x50; vt[3] = 0x00;
        vt.CopyTo(raw);
        var state = new WorldFactoryMenuState();
        var (hooks, calls) = Basic(state);
        new RawWorldFactoryMenu(pool, types, new ContainedFinderState(), new RawPostPopList(), state, hooks).Open(5);
        Assert.Equal(["base:5"], calls);
    }

    /// <summary>빈 공장은 현재 생산 하위와 지식 하위를 작성한다.</summary>
    [Fact]
    public void EmptyFactoryWritesProductionAndKnowledge()
    {
        var (pool, types) = Scene();
        Span<byte> raw = MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(pool.Slot(5)), pool.SlotStride);
        raw.Clear(); raw[10] = 70; raw[34] = 1;
        Span<byte> vt = stackalloc byte[4];
        vt[0] = 0x48; vt[1] = 0x91; vt[2] = 0x50; vt[3] = 0x00;
        vt.CopyTo(raw);
        var state = new WorldFactoryMenuState();
        var (hooks, calls) = Basic(state);
        new RawWorldFactoryMenu(pool, types, new ContainedFinderState(), new RawPostPopList(), state, hooks).Open(5);
        Assert.Contains("title:Current Production\n", calls);
        Assert.Contains("title:Knowledge Available\n", calls);
        Assert.Contains("base:5", calls);
    }
}
