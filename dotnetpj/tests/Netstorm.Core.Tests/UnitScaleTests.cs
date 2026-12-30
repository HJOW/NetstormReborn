using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 유닛별 배율 장치를 확인한다. 장치가 없거나 배율이 1이면 원래 계산 그대로여야 한다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.
namespace Netstorm.Core.Tests;

/// <summary>21차 캠페인의 업그레이드가 쓰는 피해·최대 HP·공급 반경의 배율 검사다. 사거리와 실제 결선은 dn_keep_island_upgrade.py가 본다.</summary>
public sealed class UnitScaleTests
{
    /// <summary>번호를 앞에서부터 할당한 10.78 풀이다.</summary>
    private static RawSidPool Pool()
    {
        var pool = new RawSidPool(24000, false, edition: OriginalEdition.Patch1078);
        // 5~60번을 쓸 수 있게 한다.
        for (int sid = 5; sid <= 60; sid++) Assert.Equal(sid, pool.Allocate(SidAllocation.Client));
        return pool;
    }

    /// <summary>빈 타입 표다.</summary>
    private static OriginalTypeRecord[] Types() => [.. Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord())];

    /// <summary>쏜 유닛의 배율만 피해에 곱한다.</summary>
    [Theory]
    [InlineData(0.0, 100)] [InlineData(1.0, 100)] [InlineData(1.2, 120)] [InlineData(1.4, 140)]
    public void GunHitMultipliesTheFiringUnitOnly(double scale, int expected)
    {
        RawSidPool pool = Pool(); OriginalTypeRecord[] types = Types(); types[128].Group = 1; GunHitType[] data = [.. types.Select(_ => new GunHitType())]; data[128].DamagePerSecond = 100;
        // 두 시설과 표적을 만든다.
        foreach ((int sid, byte type) in new[] { (50, (byte)128), (51, (byte)128), (60, (byte)71) }) { pool.RawSlot(sid)[10] = type; pool.RawSlot(sid)[11] = 0; pool.RawSlot(sid)[34] = 1; }
        var damage = new List<int>(); var hit = new RawGunHit(pool, types, data, new() { NotifySurface = _ => { }, Damage = (_, amount, _, _) => damage.Add(amount) });
        if (scale > 0) hit.Scale = sid => sid == 50 ? scale : 1;
        // 같은 1초를 두 시설로 쏜다.
        foreach (ushort sid in new ushort[] { 50, 51 }) { hit.SetTime(sid, 1); hit.Hit(sid, 60, 2); }
        Assert.Equal([expected, 100], damage);
    }

    /// <summary>공급 반경은 배율만큼 넓어지고, 0이면 공급하지 않는다. 장치를 떼면 원래 반경이다.</summary>
    [Fact]
    public void EnergyReachScalesTheRadius()
    {
        RawSidPool pool = Pool(); OriginalTypeRecord[] types = Types(); types[50].FootX = 2; types[50].FootY = 2; var state = new EnergySupplyState { RadiusSquared = 100 };
        var supply = new RawEnergySupply(pool, types, new RawPostPopList { Entries = new uint[256] }, new RawPostPopList { Entries = new uint[30] }, new uint[81], 256, state, new() { ProviderEntry = RawEnergySupply.EnergyProviderEntry, Requirement = _ => "" });
        Span<byte> raw = pool.RawSlot(50); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x00501ea0); raw[10] = 50;
        BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 61); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 61); raw[34] = 1; // 가운데가 (60, 60)이다.
        // 배율마다 마지막으로 닿는 칸 수를 센다.
        foreach ((double scale, int cells) in new[] { (1.0, 9), (1.2, 11), (1.4, 13), (0.0, 0) })
        {
            state.Reach = _ => scale; Assert.Equal(cells, Enumerable.Range(1, 30).Count(distance => supply.Covers(50, 60 + distance, 60, 0)));
        }
        state.Reach = null; Assert.Equal(9, Enumerable.Range(1, 30).Count(distance => supply.Covers(50, 60 + distance, 60, 0)));
    }

    /// <summary>최대 HP는 그 유닛만 배율을 곱해 반올림한다.</summary>
    [Fact]
    public void HitPointsScaleOneUnit()
    {
        RawSidPool pool = Pool(); OriginalTypeRecord[] types = Types(); types[128].MaxHitPoints = 333; pool.RawSlot(50)[10] = pool.RawSlot(51)[10] = 128;
        var state = new SquidRewardState(); var reward = new RawSquidReward(pool, types, new RawPostPopState(), state, new RawSpStore(new GameRandom(1), () => 1u));
        int plain = reward.MaxHitPoints(50); state.HitPointScale = sid => sid == 50 ? 1.4 : 1;
        Assert.True(plain > 0); Assert.Equal(((int)Math.Floor(plain * 1.4 + 0.5), plain), (reward.MaxHitPoints(50), reward.MaxHitPoints(51)));
    }

    /// <summary>회수 금액은 건설 가격에 들어간 돈을 더한 값의 25%에 남은 HP 비율을 곱한 것이고, 간헐천에는 돌려주지 않은 나머지가 쌓인다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</summary>
    [Fact]
    public void RefundCountsMoneySpentAfterBuilding()
    {
        RawSidPool pool = Pool(); OriginalTypeRecord[] types = Types(); types[128].MaxHitPoints = 1000; types[128].Cost = 400; types[128].Flags1 = 0x10; Span<byte> raw = pool.RawSlot(50); raw[10] = 128; raw[34] = 1;
        var state = new SquidRewardState(); var reward = new RawSquidReward(pool, types, new RawPostPopState(), state, new RawSpStore(new GameRandom(1), () => 1u)); state.HalfHealthMode = true;
        int max = reward.MaxHitPoints(50);
        // 남은 HP와 들어간 돈마다 환불액과 간헐천에 쌓이는 값을 본다.
        foreach ((int hp, int invested, int refund) in new[] { (max, 0, 100), (max, 880, 320), (max * 3 / 4, 880, 240), (max / 2 - 1, 880, 0) })
        {
            BinaryPrimitives.WriteInt32LittleEndian(pool.RawSlot(50)[26..], hp); state.Invested = sid => sid == 50 ? invested : 0; state.GeyserPool = 0;
            Assert.Equal(refund, reward.SalvageRefund(50, 128, 0)); SquidRewardResult result = reward.Refund(50, 1, true);
            Assert.Equal((refund, 400 + invested - refund), (result.Refund, state.GeyserPool));
        }
        // 전투로 잃은 유닛의 보상에는 들어간 돈을 넣지 않는다.
        state.GeyserPool = 0; SquidRewardResult lost = reward.Refund(50, 2, false); Assert.Equal(400 - lost.Refund, state.GeyserPool);
        state.Invested = null; BinaryPrimitives.WriteInt32LittleEndian(pool.RawSlot(50)[26..], max); Assert.Equal(100, reward.SalvageRefund(50, 128, 0));
    }
}
