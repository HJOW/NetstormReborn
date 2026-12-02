using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 편집 객체 취득의 원본 실행 관측과 실패 접두를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>독립 관측 96행과 선택된 의존 경계를 대조한다.</summary>
public sealed class CursorObjectPickupTests
{
    /// <summary>분리 후 타입·WORD 재조회와 Form 0 및 flags를 원문과 비교한다.</summary>
    [Fact]
    public void PickupMatchesOriginal96Rows()
    {
        string[][] rows = X86Fixture.Read("cursor-object-pickup");
        Assert.Equal(96, rows.Length);
        // 각 관측은 독립 풀과 원문 SID 50에서 시작한다.
        foreach (var row in rows)
        {
            uint flags = uint.Parse(row[0]), type = uint.Parse(row[1]), word = uint.Parse(row[2]);
            var pool = new RawSidPool(24000, false); int sid = 0;
            // 같은 실제 물리 SID까지 클라이언트 슬롯을 할당한다.
            while (sid < 50) sid = pool.Allocate(SidAllocation.Client);
            pool.AllocatedBytes(sid)[10] = (byte)type; BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(sid)[12..], (ushort)word);
            var events = new List<string>();
            var hooks = new CursorObjectPickupHooks
            {
                Unpop = (value, arg) => { events.Add($"U,{value},{arg}"); if (row[3] != "0") { pool.AllocatedBytes(value)[10] = 120; BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(value)[12..], 0x1234); } },
                Create = (value, t, w, f, attach, quality) => { events.Add($"F,{value},{t},{w},{f},{attach},{quality}"); return ushort.Parse(row[4]); },
                Take = (form, f) => events.Add($"T,{form},{f}"),
            };
            CursorObjectPickup.Pickup(pool, 50, flags, hooks);
            Assert.Equal(row[5], string.Join(';', events)); Assert.Equal(row[6], $"{pool.Slot(sid)[10]},{BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(sid)[12..])}");
        }
    }
    /// <summary>누락한 선택 경계가 선행 분리·생성 효과를 되돌리지 않는다.</summary>
    [Fact]
    public void PickupPreservesReachedFailurePrefix()
    {
        var pool = new RawSidPool(24000, false); int sid = pool.Allocate(SidAllocation.Client); int unpop = 0, create = 0;
        var hooks = new CursorObjectPickupHooks { Unpop = (_, _) => unpop++ };
        Assert.Throws<InvalidOperationException>(() => CursorObjectPickup.Pickup(pool, (uint)sid, 0, hooks)); Assert.Equal(1, unpop);
        hooks.Create = (_, _, _, _, _, _) => { create++; return 0; };
        Assert.Throws<InvalidOperationException>(() => CursorObjectPickup.Pickup(pool, (uint)sid, 0, hooks)); Assert.Equal(2, unpop); Assert.Equal(1, create);
        Assert.Throws<ArgumentOutOfRangeException>(() => CursorObjectPickup.Pickup(pool, uint.MaxValue, 0, hooks)); Assert.Equal(2, unpop);
    }
}
