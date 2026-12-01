using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 의식 선택의 삭제 전 다음 링크와 현재 패킷 재조회를 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>원본 의식 선택의 내용물 교체 및 부분 실패 검사다.</summary>
public sealed class RawRitualChoiceTests
{
    /// <summary>두 선택 Form을 순서대로 제거하고 삭제가 바꾼 현재 요청 종류로 새 Form을 부착한다.</summary>
    [Fact]
    public void RemovesSelectedFormsBeforeReadingCurrentKind()
    {
        var pool = new RawSidPool(32768); var forms = new RawSquidForms(pool); int parent = pool.Allocate();
        int first = forms.Create(6, SidAllocation.Server), keep = forms.Create(6, SidAllocation.Server), last = forms.Create(6, SidAllocation.Server);
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(parent)[6..], (ushort)first);
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(first)[4..], (ushort)keep);
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(keep)[4..], (ushort)last);
        pool.AllocatedBytes(first)[20] = 4; pool.AllocatedBytes(last)[20] = 4;
        var attached = new List<int>(); var create = new RawContainedCreate(pool, new(), new()
        {
            Create = (_, _) => forms.Create(6, SidAllocation.Server), NotifySurface = _ => { },
            Attach = (form, owner, flags) => { Assert.Equal(parent, owner); Assert.Equal(0u, flags); attached.Add(form); },
        });
        byte[] packet = new byte[10]; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(6), 71);
        var removed = new List<int>();
        RawRitualChoice.Receive(pool, new(), create, packet, (form, flags) =>
        {
            Assert.Equal(0u, flags); Assert.Equal(1, pool.Slot(form)[22]); removed.Add(form);
            BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(form)[4..], 0);
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(6), 72);
        });
        Assert.Equal(new[] { first, last }, removed); int result = Assert.Single(attached);
        Assert.Equal(72, BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(result)[18..])); Assert.Equal(4, pool.Slot(result)[20]); Assert.Equal(1, pool.Slot(result)[30]);
    }

    /// <summary>삭제 효과가 없으면 첫 선택에 표시한 뒤 실패하고 새 내용을 만들지 않는다.</summary>
    [Fact]
    public void MissingDestroyPreservesFirstWriteAndDoesNotCreate()
    {
        var pool = new RawSidPool(32768); var forms = new RawSquidForms(pool); int parent = pool.Allocate(), form = forms.Create(6, SidAllocation.Server);
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(parent)[6..], (ushort)form); pool.AllocatedBytes(form)[20] = 4; int creates = 0;
        var create = new RawContainedCreate(pool, new(), new() { Create = (_, _) => { creates++; return forms.Create(6, SidAllocation.Server); }, NotifySurface = _ => { }, Attach = (_, _, _) => { } });
        byte[] packet = new byte[10]; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent);
        Assert.Throws<InvalidOperationException>(() => RawRitualChoice.Receive(pool, new(), create, packet, null));
        Assert.Equal(1, pool.Slot(form)[22]); Assert.Equal(0, creates);
        pool.AllocatedBytes(parent)[11] |= 1; RawRitualChoice.Receive(pool, new(), create, packet, null); Assert.Equal(0, creates);
    }
}
