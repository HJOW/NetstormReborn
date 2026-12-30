using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 21차 캠페인의 유닛 업그레이드 규칙과 메뉴 행을 검사한다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>공통 자료와 기록용 장치로 업그레이드의 대상·값·시간·회복·정리를 확인한다. 실제 결선은 dn_keep_island_upgrade.py가 본다.</summary>
public sealed class KeepIslandUpgradeTests
{
    /// <summary>저장소의 캠페인 자료 폴더다.</summary>
    private static readonly string Assets = Path.Combine(OriginalInputs.Repository, "assets", "keep-your-island");
    /// <summary>실제 자료의 업그레이드 규칙이다.</summary>
    private static readonly KeepIslandUpgradeRules Rules = KeepIslandStages.Parse(File.ReadAllBytes(Path.Combine(Assets, "stages.json"))).Rules.Upgrade;

    /// <summary>실제 풀에 유닛만 만들고 부른 일을 적는 장치다.</summary>
    private sealed class Stand
    {
        /// <summary>공격 시설, 아크 스파이어로 볼 유닛, 비행 유닛의 TYPE이다.</summary>
        public const byte Gun = 71, Spire = 94, Whirligig = 73;
        /// <summary>객체 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000);
        /// <summary>현재 게임 시각이다.</summary>
        public double Now;
        /// <summary>플레이어의 스톰파워다.</summary>
        public float Money = 1000;
        /// <summary>비행 유닛의 둥지다.</summary>
        public int Nest;
        /// <summary>부른 일의 기록이다.</summary>
        public readonly List<string> Log = [];
        /// <summary>검사할 업그레이드다.</summary>
        public readonly KeepIslandUpgrades Upgrades;

        /// <summary>기록용 장치로 만든다.</summary>
        public Stand()
        {
            var gun = new OriginalTypeRecord { Group = 0, Flags2 = 0x8000000 }; var flyer = new OriginalTypeRecord { Group = 255, Flags2 = 0x100000 };
            Upgrades = new(Rules, name => name == "thunderFence" ? Spire : throw new InvalidOperationException(name), new()
            {
                Pool = Pool, Now = () => Now, Record = type => type == Whirligig ? flyer : gun, Fixed = _ => false, Cost = _ => 400, Money = () => Money, Pay = amount => Money -= amount,
                MaxHitPoints = sid => (int)(500 * Upgrades!.Scale(sid)), Home = _ => Nest, Picture = type => { int sid = Unit((byte)type); Log.Add("picture"); return sid; },
                Owner = (_, _) => { }, Pop = (_, x, y) => Log.Add(y > 20 ? $"pop {x}" : "뒤에 놓임"), Construct = (_, seconds) => Log.Add("construct " + seconds),
                Destroy = sid => { Pool.AllocatedBytes(sid)[11] = 1; Log.Add("destroy"); }, Display = _ => Log.Add("display"), Completed = () => Log.Add("sound"),
            });
        }
        /// <summary>플레이어의 유닛 하나를 만든다.</summary>
        public int Unit(byte type, byte owner = 1)
        {
            int sid = Pool.Allocate(SidAllocation.Server); Span<byte> raw = Pool.AllocatedBytes(sid); raw[10] = type; raw[11] = 0; raw[34] = owner; raw[40] = 0;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 10); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 20); return sid;
        }
        /// <summary>현재 HP다.</summary>
        public int HitPoints(int sid) => BinaryPrimitives.ReadInt32LittleEndian(Pool.Slot(sid)[26..]);
    }

    /// <summary>규칙은 AGENTS.md와 사용자 결정의 값이고, 10레벨까지 가격과 힘은 복리로, 사거리는 3레벨까지만 늘며 4초 뒤 HP가 가득 찬다. 2026-12-30 DN 2.511(DN-KYIS-12)에서 새 정책으로 바꿨다.</summary>
    [Fact]
    public void UpgradesToTenWithCompoundPrice()
    {
        Assert.Equal((10, 20, 20, 10, 3, 4.0), (Rules.MaxLevel, Rules.Percent, Rules.CostPercent, Rules.RangePercent, Rules.RangeMaxLevel, Rules.Seconds)); Assert.Equal([KeyValuePair.Create("thunderFence", 5)], Rules.LinearDamage);
        Assert.Equal([1, 1.2, 1.44, 1.728, 5.16], new[] { 1, 2, 3, 4, 10 }.Select(level => Math.Round(KeepIslandUpgrades.PowerScale(level, Rules.Percent), 3)));
        Assert.Equal([1, 1.1, 1.2, 1.2, 1.2], new[] { 1, 2, 3, 4, 10 }.Select(level => KeepIslandUpgrades.RangeScale(level, Rules.RangePercent, Rules.RangeMaxLevel)));
        var stand = new Stand { Money = 8518 }; KeepIslandUpgrades upgrades = stand.Upgrades; int sid = stand.Unit(Stand.Gun), other = stand.Unit(Stand.Gun);
        // 건설 가격 400과 HP 500에서 시작해 최고 레벨까지 아홉 번 올린다.
        foreach ((int level, int price, int hp) in new[] { (2, 400, 600), (3, 480, 720), (4, 576, 864), (5, 691, 1036), (6, 829, 1244), (7, 995, 1492), (8, 1194, 1791), (9, 1433, 2149), (10, 1720, 2579) })
        {
            RawSquidHitPoints.Set(stand.Pool, sid, 10); float money = stand.Money; stand.Log.Clear();
            Assert.Equal(new KeepIslandUpgradeState(level - 1, level, price, KeepIslandUpgradeReason.Ready), upgrades.State(sid)); Assert.True(upgrades.Request(sid)); Assert.Equal(price, money - stand.Money);
            Assert.Equal(["picture", "pop 10", "construct 4"], stand.Log); Assert.Equal(0x20, stand.Pool.Slot(sid)[40]); Assert.Equal(0, upgrades.Reach(sid)); Assert.Equal(1, upgrades.Reach(other));
            stand.Now += 3.9; upgrades.Frame(stand.Now); Assert.True(upgrades.Busy(sid)); Assert.False(upgrades.Request(sid)); Assert.Equal(10, stand.HitPoints(sid));
            stand.Now += 0.1; upgrades.Frame(stand.Now); Assert.Equal((level, hp, 0), (upgrades.Level(sid), stand.HitPoints(sid), stand.Pool.Slot(sid)[40])); Assert.Equal(["destroy", "display", "sound"], stand.Log[3..]);
        }
        Assert.Equal(KeepIslandUpgradeReason.Max, upgrades.State(sid)!.Value.Reason); Assert.False(upgrades.Request(sid)); Assert.Equal((1, 1.0, 1.0), (upgrades.Level(other), upgrades.Scale(other), upgrades.Range(other)));
        Assert.Equal(KeepIslandUpgradeReason.Money, upgrades.State(other)!.Value.Reason); Assert.False(upgrades.Request(other)); Assert.Equal(200, stand.Money);
        int flyer = stand.Unit(Stand.Whirligig); stand.Nest = other; Assert.Equal(1, upgrades.Scale(flyer)); stand.Nest = sid; Assert.Equal((5.16, 1.2), (Math.Round(upgrades.Scale(flyer), 3), upgrades.Range(flyer))); // 비행 유닛은 둥지의 레벨을 쓴다.
    }

    /// <summary>적·짓는 중인 유닛은 대상이 아니고, 도중에 사라진 유닛의 기록과 그림은 남지 않는다.</summary>
    [Fact]
    public void SkipsOthersAndForgetsRemovedUnits()
    {
        var stand = new Stand(); KeepIslandUpgrades upgrades = stand.Upgrades; int building = stand.Unit(Stand.Gun); stand.Pool.AllocatedBytes(building)[40] = 1;
        Assert.All(new[] { stand.Unit(Stand.Gun, 2), stand.Unit(Stand.Whirligig), building, 0, 23999 }, sid => { Assert.Null(upgrades.State(sid)); Assert.False(upgrades.Request(sid)); });
        int unit = stand.Unit(Stand.Gun); Assert.True(upgrades.Request(unit)); upgrades.Removed(unit); Assert.Equal("destroy", stand.Log[^1]); Assert.False(upgrades.Busy(unit));
        stand.Now = 10; upgrades.Frame(10); Assert.Equal(1, upgrades.Level(unit)); Assert.DoesNotContain("sound", stand.Log); upgrades.Removed(unit); Assert.Equal(1, stand.Log.Count(line => line == "destroy"));
        stand.Money = 1000; int last = stand.Unit(Stand.Gun); upgrades.Request(last); upgrades.Close(); Assert.Equal((false, 1.0), (upgrades.Busy(last), upgrades.Scale(last)));
    }

    /// <summary>아크 스파이어의 전류는 이어진 둘 중 낮은 레벨을 쓰고 공격력은 5%씩만 더해진다. HP는 다른 유닛과 같은 복리다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</summary>
    [Fact]
    public void ArcSpiresUseTheLowerLevel()
    {
        Assert.Equal([1, 1.05, 1.1, 1.2, 1.45], new[] { 1, 2, 3, 5, 10 }.Select(level => KeepIslandUpgrades.LinearScale(level, 5)));
        var stand = new Stand { Money = 1_000_000 }; KeepIslandUpgrades upgrades = stand.Upgrades; int middle = stand.Unit(Stand.Spire), right = stand.Unit(Stand.Spire), below = stand.Unit(Stand.Spire);
        // 정해진 레벨까지 올린다.
        void Raise(int sid, int level) { while (upgrades.Level(sid) < level) { Assert.True(upgrades.Request(sid)); stand.Now += 4; upgrades.Frame(stand.Now); } }
        Raise(middle, 5); Raise(right, 3); Raise(below, 10);
        Assert.Equal((new ArcSpireLink(1.2, 1.1), new ArcSpireLink(1.2, 1.2), new ArcSpireLink(1.2, 1.2)), (upgrades.ArcLink(middle, right), upgrades.ArcLink(middle, below), upgrades.ArcLink(middle, middle)));
        Assert.Equal(new ArcSpireLink(1, 1), upgrades.ArcLink(below, stand.Unit(Stand.Spire))); Assert.Equal(5.16, Math.Round(upgrades.Scale(below), 3));
    }

    /// <summary>들어간 돈은 끝난 업그레이드만 센다. 진행 중인 값은 워크샾처럼 넣지 않고, 사라진 유닛의 번호에는 남지 않는다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</summary>
    [Fact]
    public void InvestedCountsOnlyFinishedUpgrades()
    {
        var stand = new Stand { Money = 100_000 }; KeepIslandUpgrades upgrades = stand.Upgrades; int sid = stand.Unit(Stand.Gun); var sums = new List<int>();
        // 최고 레벨까지 올리며 레벨마다, 그리고 진행 중에 들어간 돈을 본다.
        while (upgrades.State(sid) is { Reason: KeepIslandUpgradeReason.Ready })
        {
            int before = upgrades.Invested(sid); sums.Add(before); upgrades.Request(sid); Assert.Equal(before, upgrades.Invested(sid)); stand.Now += 4; upgrades.Frame(stand.Now);
        }
        sums.Add(upgrades.Invested(sid)); Assert.Equal([0, 400, 880, 1456, 2147, 2976, 3971, 5165, 6598, 8318], sums); upgrades.Removed(sid); Assert.Equal(0, upgrades.Invested(sid));
    }

    /// <summary>올릴 수 있는 유닛만 메뉴 행이 있고, 돈이 모자라면 그렇다고 알린다. 진행 중이거나 최대 레벨이거나 대상이 아니면 행이 없다.</summary>
    [Fact]
    public void MenuRowAppearsOnlyWhenTheUnitCanGrow()
    {
        // 업그레이드 가능 상태의 이유에 따라 만들어지는 메뉴 행을 돌려준다.
        (int Cost, bool Affordable, string Target)? Row(KeepIslandUpgradeReason reason) => KeepIslandText.UpgradeItem(15001, new KeepIslandUpgradeState(1, 2, 400, reason));
        Assert.Equal((400, true, "Patch1101.KeepIslandUpgrade(15001)"), Row(KeepIslandUpgradeReason.Ready)); Assert.Equal((400, false, "Patch1101.KeepIslandUpgrade(15001)"), Row(KeepIslandUpgradeReason.Money));
        Assert.Null(Row(KeepIslandUpgradeReason.Busy)); Assert.Null(Row(KeepIslandUpgradeReason.Max)); Assert.Null(KeepIslandText.UpgradeItem(15001, null));
        Assert.Equal(15001, KeepIslandText.UpgradeSid("Patch1101.KeepIslandUpgrade(15001)"));
        Assert.All(new[] { KeepIslandText.NextWaveTarget, "Patch1101.KeepIslandUpgrade()", "Patch1101.KeepIslandUpgrade(-1)", "Patch1101.KeepIslandUpgrade(70000)" }, target => Assert.Null(KeepIslandText.UpgradeSid(target)));
    }
}
