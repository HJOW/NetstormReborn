using Netstorm.Core.Original;
using Netstorm.Tests;

namespace Netstorm.Core.Tests; // 두 판본 표면 소유자와 좌표 snap을 독립 원본 관측으로 확인한다.

/// <summary>같은 실제 표면·Form의 지역 소유자 조회다.</summary>
public sealed class RegionOwnerNativeTests
{
    /// <summary>두 원본 실행 파일의 1,632행을 실제 풀과 표면에 입력해 결과를 대조한다.</summary>
    [Fact]
    public void RegionOwnerMatchesBothOriginalExecutables()
    {
        string[][] rows = X86Fixture.Read("region-owner"); Assert.Equal(1632, rows.Length);
        var patch = new RawSidPool(32768, edition: OriginalEdition.Patch1078); var cd = new RawSidPool(32768, edition: OriginalEdition.Cd1072);
        ushort[] surfaces = new ushort[65536];
        // 원본 행마다 같은 판본 풀과 실제 표면을 재사용한다.
        foreach (string[] row in rows)
        {
            bool isPatch = row[0] == "originals"; var pool = isPatch ? patch : cd;
            uint x = X86Fixture.UInt(row[2]), y = X86Fixture.UInt(row[3]), sid = X86Fixture.UInt(row[4]), terrain = X86Fixture.UInt(row[5]);
            Span<byte> raw = pool.PhysicalMemory.Span.Slice(5 * pool.SlotStride, pool.SlotStride);
            raw[10] = checked((byte)X86Fixture.UInt(row[6])); raw[11] = checked((byte)X86Fixture.UInt(row[8])); raw[isPatch ? 34 : 32] = checked((byte)X86Fixture.UInt(row[7]));
            Array.Fill(surfaces, checked((ushort)sid)); var owner = new RawRegionOwner(pool, surfaces, () => terrain);
            uint actual = row[1] == "Integer" ? owner.At(unchecked((int)x), unchecked((int)y)) : owner.At(BitConverter.UInt32BitsToSingle(x), BitConverter.UInt32BitsToSingle(y));
            Assert.Equal(X86Fixture.UInt(row[9]), actual);
        }
    }

    /// <summary>실제 표면·타입·소유자 변경이 같은 조회 객체에 즉시 반영된다.</summary>
    [Fact]
    public void OwnerReadsCurrentSurfaceTypeAndSlot()
    {
        var pool = new RawSidPool(32768); ushort[] surfaces = new ushort[65536]; uint terrain = 97;
        Span<byte> raw = pool.PhysicalMemory.Span.Slice(5 * pool.SlotStride, pool.SlotStride); raw[10] = 97; raw[11] = 7; raw[34] = 255; surfaces[0] = 5;
        var owner = new RawRegionOwner(pool, surfaces, () => terrain); Assert.Same(pool, owner.Pool); Assert.Equal(255u, owner.At(0, 0));
        raw[34] = 2; Assert.Equal(2u, owner.At(0f, 0f)); terrain = 98; Assert.Equal(0u, owner.At(0, 0));
        raw[10] = 98; Assert.Equal(2u, owner.At(0, 0)); surfaces[0] = 0; Assert.Equal(0u, owner.At(0, 0));
        Assert.Equal(0u, owner.At(-1, 0)); Assert.Equal(0u, owner.At(256, 0));
        Assert.Throws<ArgumentException>(() => new RawRegionOwner(pool, new ushort[65535], () => terrain));
    }
}
