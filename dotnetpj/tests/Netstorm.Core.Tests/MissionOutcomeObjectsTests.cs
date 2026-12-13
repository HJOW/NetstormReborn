using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Core.Tests; // 원본 Form 저장소를 사용해 미션 객체 조건의 읽기 순서를 확인한다.

/// <summary>신전 체력·사망과 사제 구출 조건을 검증한다.</summary>
public sealed class MissionOutcomeObjectsTests
{
    /// <summary>패치와 CD의 최대 체력 조회 전후 읽기 순서를 같은 슬롯 변경으로 구분한다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078, true)]
    [InlineData(OriginalEdition.Cd1072, false)]
    public void HalfHealthUsesEditionSpecificReadOrder(OriginalEdition edition, bool expected)
    {
        var pool = new RawSidPool(23004, edition: edition); var priests = new PriestPostPopState();
        Memory<byte> form = pool.PhysicalMemory.Slice(20 * pool.SlotStride, pool.SlotStride);
        BinaryPrimitives.WriteInt32LittleEndian(form.Span.Slice(26, 4), 49);
        var hooks = new MissionOutcomeObjectsHooks
        {
            Temple = _ => 20, MaximumHitPoints = _ => { BinaryPrimitives.WriteInt32LittleEndian(form.Span.Slice(26, 4), 100); return 100; },
            LocalPlayer = () => 1, RegionOwner = (_, _) => 1
        };
        Assert.Equal(expected, new MissionOutcomeObjects(pool, priests, hooks).TempleHalfDead(1));
    }

    /// <summary>현재 신전·사제 목록과 지역 조회 뒤 바뀐 로컬 값을 각각 원본 시점에 읽는다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)]
    [InlineData(OriginalEdition.Cd1072)]
    public void CurrentTempleAndPriestRegionUseSamePool(OriginalEdition edition)
    {
        var pool = new RawSidPool(23004, edition: edition); var priests = new PriestPostPopState();
        Memory<byte> temple = pool.PhysicalMemory.Slice(20 * pool.SlotStride, pool.SlotStride);
        Memory<byte> priest = pool.PhysicalMemory.Slice(21 * pool.SlotStride, pool.SlotStride);
        temple.Span[RawSidPool.StateOffset] = RawSidPool.DeadBit;
        priest.Span[RawSidPool.StateOffset] = 0; priest.Span[edition == OriginalEdition.Patch1078 ? 34 : 32] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(priest.Span.Slice(14, 4), BitConverter.SingleToUInt32Bits(3.5f));
        BinaryPrimitives.WriteUInt32LittleEndian(priest.Span.Slice(18, 4), BitConverter.SingleToUInt32Bits(-2f));
        priests.Priests.Entries = [21]; priests.Priests.Count = 1; uint local = 1, selectedTemple = 20;
        var hooks = new MissionOutcomeObjectsHooks
        {
            Temple = _ => selectedTemple, MaximumHitPoints = _ => 100, LocalPlayer = () => local,
            RegionOwner = (x, y) => { Assert.Equal(3.5f, x); Assert.Equal(-2f, y); local = 2; return 1; }
        };
        var outcome = new MissionOutcomeObjects(pool, priests, hooks);
        Assert.True(outcome.TempleDead(1)); selectedTemple = 0; Assert.True(outcome.TempleHalfDead(1));
        Assert.True(outcome.PriestSaved(2)); priest.Span[RawSidPool.StateOffset] = RawSidPool.DeadBit;
        Assert.False(outcome.PriestSaved(2));
    }
}
