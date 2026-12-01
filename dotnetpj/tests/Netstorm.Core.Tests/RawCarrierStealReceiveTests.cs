using System.Buffers.Binary;
using Netstorm.Core.Original;

// 크랩 수신의 현재 패킷 재조회와 선택된 하위 실패 순서를 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>크랩 내용물 이동 수신의 원본 순서 검사다.</summary>
public sealed class RawCarrierStealReceiveTests
{
    /// <summary>분리와 부착이 바꾼 현재 부모를 다음 단계에서 다시 읽는다.</summary>
    [Fact]
    public void ReadsCurrentParentAfterEachEffect()
    {
        var pool = new RawSidPool(32768); int first = pool.Allocate(), second = pool.Allocate(), third = pool.Allocate(), content = pool.Allocate();
        byte[] packet = new byte[10]; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)first); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), (ushort)content);
        var events = new List<string>();
        RawCarrierStealReceive.Receive(pool, packet,
            (sid, flags) => { Assert.Equal(content, sid); Assert.Equal(0u, flags); events.Add("분리"); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)second); },
            (sid, parent, flags) => { Assert.Equal(content, sid); Assert.Equal(second, parent); Assert.Equal(0u, flags); events.Add("부착"); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)third); },
            parent => { Assert.Equal(third, parent); events.Add("표시"); }, () => events.Add("음향"));
        Assert.Equal(new[] { "분리", "부착", "표시", "음향" }, events);
    }

    /// <summary>free 슬롯은 하위를 호출하지 않고, 부착 누락은 이미 실행된 분리를 보존한다.</summary>
    [Fact]
    public void FreeReturnsAndMissingAttachKeepsDetach()
    {
        var pool = new RawSidPool(32768); int parent = pool.Allocate(), content = pool.Allocate(); byte[] packet = new byte[8];
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), (ushort)parent); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), (ushort)content);
        pool.AllocatedBytes(content)[11] |= 1; RawCarrierStealReceive.Receive(pool, packet, null, null, null, null);
        pool.RawSlot(content)[11] &= 0xfe; int detached = 0;
        Assert.Throws<InvalidOperationException>(() => RawCarrierStealReceive.Receive(pool, packet, (_, _) => detached++, null, null, null)); Assert.Equal(1, detached);
    }
}
