// 월드 객체·파생 메뉴의 순수 판정을 검사한다.
using System.Runtime.InteropServices;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawWorldObjectMenuTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj 객체·파생 메뉴 본체의 DN 순수 판정을 확인한다.</summary>
/// <remarks>2026-12-14 R6-G5c2b1에서 추가했다. 근거: cpppj src/client/RawObjectMenu.cpp 44~95행·src/client/RawObjectMenuVariants.cpp 18~87행이다. 제품 호출자 결선과 실제 창 확인은 단위 문서에 둔다.</remarks>
public sealed class RawWorldObjectMenuTests
{
    /// <summary>검사 풀·TYPE·슬롯을 만든다.</summary>
    private static (RawSidPool Pool, OriginalTypeRecord[] Types) Scene(uint flags2 = 0, float cost = 0f)
    {
        var pool = new RawSidPool(24000, true);
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        types[70].Flags2 = flags2; types[70].Cost = cost;
        Span<byte> raw = MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(pool.Slot(5)), pool.SlotStride);
        raw.Clear(); raw[10] = 70; raw[34] = 1;
        return (pool, types);
    }

    /// <summary>기본 갈고리를 만든다.</summary>
    private static (WorldObjectMenuHooks Hooks, List<string> Calls) Basic(WorldObjectMenuState? state = null)
    {
        state ??= new WorldObjectMenuState { HelpWord = "Help!" };
        var calls = new List<string>();
        var hooks = new WorldObjectMenuHooks
        {
            HasHitPoints = _ => { calls.Add("hp"); return true; },
            Count = _ => { calls.Add("count"); return 3u; },
            SalvageRefund = (_, _, _) => { calls.Add("refund"); return 10; },
            Format = (key, _) => { calls.Add($"format:{key}"); return key; },
            ItemCount = () => 0u,
            Separator = () => calls.Add("separator"),
            Item = (label, command, _) => calls.Add($"item:{label},{command:X8}"),
            Submenu = (label, _) => calls.Add($"submenu:{label}"),
            SetConfig = (key, value) => calls.Add($"config:{key}={value}"),
            OwnerSubscriber = owner => { calls.Add($"subscriber:{owner}"); return owner; },
            PlayerMenu = (subscriber, _, _) => { calls.Add($"player:{subscriber}"); return 9u; },
        };
        return (hooks, calls);
    }

    /// <summary>편집 객체는 Destroy 항목만 작성한다.</summary>
    [Fact]
    public void EditorObjectWritesDestroyOnly()
    {
        var (pool, types) = Scene();
        var (hooks, calls) = Basic(new WorldObjectMenuState { Editor = true, HelpWord = "Help!" });
        new RawWorldObjectMenu(pool, types, new WorldObjectMenuState { Editor = true, HelpWord = "Help!" }, hooks).Open(5);
        Assert.Equal(["item:Destroy,03000015", "item:Help!,02000017", "format:CHEAT Set Owner", "item:CHEAT Set Owner,02000095", "subscriber:1", "format:Player", "player:1", "submenu:Player"], calls);
    }

    /// <summary>소유 객체는 도움말 뒤 Player 하위를 작성한다.</summary>
    [Fact]
    public void OwnedObjectWritesPlayerSubmenu()
    {
        var (pool, types) = Scene();
        var (hooks, calls) = Basic();
        new RawWorldObjectMenu(pool, types, new WorldObjectMenuState { HelpWord = "Help!" }, hooks).Open(5);
        Assert.Equal(["item:Help!,02000017", "subscriber:1", "format:Player", "player:1", "submenu:Player"], calls);
    }

    /// <summary>내 Damageable은 회수 뒤 공통 메뉴를 작성한다.</summary>
    [Fact]
    public void DamageableAddsSalvageForLocalOwner()
    {
        var (pool, types) = Scene(flags2: 0x200u, cost: 5f);
        var (hooks, calls) = Basic();
        var state = new WorldObjectMenuState { HelpWord = "Help!" };
        new RawWorldObjectMenu(pool, types, state, hooks).OpenDamageable(5);
        Assert.Equal(
        [
            "count", "refund", "format:Salvage gains %d~[IfortGump.3]", "config:global.salvageSid=5",
            "item:Salvage gains %d~[IfortGump.3],02000095", "item:Help!,02000017",
            "subscriber:1", "format:Player", "player:1", "submenu:Player",
        ], calls);
    }

    /// <summary>남 객체의 회수는 조용히 건너뛴다.</summary>
    [Fact]
    public void ForeignSalvageIsSilent()
    {
        var (pool, types) = Scene(flags2: 0x200u, cost: 5f);
        var (hooks, calls) = Basic();
        var state = new WorldObjectMenuState { HelpWord = "Help!", LocalOwner = 2 };
        new RawWorldObjectMenu(pool, types, state, hooks).AddSalvage(5, 70, 1);
        Assert.Empty(calls);
    }

    /// <summary>파생 명령 표를 조회한다.</summary>
    [Fact]
    public void VariantCommandsResolve()
    {
        Assert.Equal(0x030000f8u, WorldObjectMenuVariantCommands.CommandValue(0x542ad4u));
        Assert.Null(WorldObjectMenuVariantCommands.CommandValue(0x12345678u));
        Assert.True(WorldObjectMenuVariantCommands.IsCommand(0x03000074u));
        Assert.False(WorldObjectMenuVariantCommands.IsCommand(0xdeadbeefu));
    }

    /// <summary>미등록 파생은 거부한다.</summary>
    [Fact]
    public void UnknownVariantThrows()
    {
        var (pool, _) = Scene();
        var hooks = new WorldObjectMenuVariantHooks
        {
            Global = _ => 0u, LocalOwner = () => 1u, MaximumHp = _ => 100, EventZero = _ => false,
            HasBrain = _ => false, AiMenu = _ => { }, Count = _ => 0u, Translate = s => s,
            HelpWord = () => "H", Format = (pattern, _) => pattern, Header = _ => { },
            Item = (_, _, _, _, _) => { }, Separator = () => { }, Object = _ => { },
            Damageable = _ => { }, Salvage = (_, _, _) => { },
        };
        Assert.Throws<InvalidOperationException>(() => new RawWorldObjectMenuVariants(pool, hooks).Open(5, 0xdeadbeefu));
    }
}
