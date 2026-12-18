using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 크랩 최초 예약과 공통 후처리를 원본 관측 및 선택 실패 경계와 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>두 원본 부동소수점 모드의 크랩 후처리 행과 가상표를 검사한다.</summary>
public sealed class RawCarrierStealPostPopTests
{
    /// <summary>원본 크랩 후처리 300행에서 호출 순서·변경된 권한·extra 바이트를 대조한다.</summary>
    [Fact]
    public void MatchesNativePostPopRows()
    {
        var pool = new RawSidPool(24000);
        int count = 0;
        // 다른 포획·정지·수신 행은 각각 다른 본체의 범위다.
        foreach (string[] fields in X86Fixture.Read("carrier-steal"))
        {
            uint[] row = fields[0].Split(',').Select(X86Fixture.UInt).ToArray();
            if (row[0] != 3) continue;
            Assert.Equal(30, row.Length);
            bool boss = row[1] != 0;
            pool.RawSlot(50)[40] = (byte)row[26];
            var trace = new List<string>();
            var body = new RawCarrierStealPostPop(pool, () => boss, new()
            {
                ReserveRegular = () =>
                {
                    trace.Add("N:40");
                    if (row[17] == 12) { boss = false; pool.RawSlot(50)[40] = 9; }
                    return row[27] != 0;
                },
                AddRegular = (sid, ev, value) => trace.Add($"R:{sid}:{ev}:{BitConverter.SingleToUInt32Bits(value)}"),
                CarrierCheck = sid =>
                {
                    trace.Add($"K:{sid}");
                    if (row[17] == 13) { boss = true; pool.RawSlot(50)[40] = 4; }
                },
                Damageable = (sid, flags) => trace.Add($"Z:{sid}:{flags}"),
            });
            body.PostPop(50, row[25]);
            Assert.Equal(fields[1], trace.Count == 0 ? "-" : string.Join(';', trace));
            Assert.Equal(fields[2], $"0:{(boss ? 1 : 0)}:{row[2]}:{row[22]}:{row[24]}".Replace(':', ','));
            byte[] expected = Convert.FromHexString(fields[3].Split(',')[0]);
            Assert.Equal(expected[40], pool.Slot(50)[40]);
            Assert.Equal(fields[1], fields[5]);
            Assert.Equal(fields[2], fields[6]);
            Assert.Equal(fields[3], fields[7]);
            count++;
        }
        Assert.Equal(300, count);
    }

    /// <summary>두 전용 가상표만 선택하며 가상표와 독립된 다른 본문 호출은 제한하지 않는다.</summary>
    [Fact]
    public void HandlesOnlyBothNativeTables()
    {
        var pool = new RawSidPool(24000);
        var body = new RawCarrierStealPostPop(pool, () => true, new());
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(50), 0x503f20);
        Assert.True(body.Handles(50));
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(50), 0x503ff0);
        Assert.True(body.Handles(50));
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(50), 0x503d80);
        Assert.False(body.Handles(50));
        Assert.Same(pool, body.Pool);
    }

    /// <summary>제품 공통 분배가 두 크랩 가상표를 전용 몸체로 보내고 등록 반납을 따른다.</summary>
    [Fact]
    public void ProductDispatchRoutesBothTablesToStealBody()
    {
        var pool = new RawSidPool(24000);
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var state = new RawPostPopState { Depth = 1, Suppressed = true };
        var common = new RawPostPop(pool, types, state); common.BindCurrentTypes(types);
        var trace = new List<string>();
        var body = new RawCarrierStealPostPop(pool, () => true, new()
        {
            ReserveRegular = () => { trace.Add("N:40"); return true; },
            AddRegular = (sid, ev, value) => trace.Add($"R:{sid}:{ev}:{BitConverter.SingleToUInt32Bits(value)}"),
            Damageable = (sid, flags) => trace.Add($"Z:{sid}:{flags}"),
        });
        pool.RawSlot(50)[RawSidPool.StateOffset] = 0; pool.RawSlot(50)[10] = 156; pool.RawSlot(50)[40] = 0;
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(50), 0x503f20);
        Assert.True(RawPostPop.RequiresDedicatedPostPop(pool, 50));
        Assert.False(common.HandlesCarrierSteal(50));
        common.SetCarrierStealPostPop(body);
        Assert.True(common.HandlesDerived(50)); Assert.True(common.HandlesCarrierSteal(50));
        common.PostPopVirtual(50, 1);
        Assert.Equal(new[] { "N:40", "R:50:1170:1065353216", "Z:50:1" }, trace);
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(50), 0x503ff0);
        Assert.True(common.HandlesCarrierSteal(50));
        common.Validate(50, 0, default);
        var other = new RawPostPop(new RawSidPool(24000), types, new());
        Assert.Throws<ArgumentException>(() => other.SetCarrierStealPostPop(body));
        common.ReleaseRuntimeBindings();
        Assert.False(common.HandlesCarrierSteal(50)); Assert.False(common.HandlesDerived(50));
    }

    /// <summary>도달한 예약 뒤 생성 장치가 없으면 예약 효과를 되돌리지 않는다.</summary>
    [Fact]
    public void MissingSelectedDevicePreservesPrefix()
    {
        var pool = new RawSidPool(24000);
        pool.RawSlot(50)[40] = 0;
        int reserved = 0;
        var hooks = new CarrierStealPostPopHooks { ReserveRegular = () => { reserved++; return true; } };
        var body = new RawCarrierStealPostPop(pool, () => true, hooks);
        hooks.ReserveRegular = null;
        Assert.Throws<InvalidOperationException>(() => body.PostPop(50, 1));
        Assert.Equal(1, reserved);
    }
}
