using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 운반체 위험 다리 판정을 독립 원본의 좌표·타입·프레임 입력과 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>현재 지면·프레임의 위험 비트와 물리 경계를 검사한다.</summary>
public sealed class RawCarrierNeedsEscapeTests
{
    /// <summary>원본 위험 칸 1,512행의 결과를 두 정밀도 관측과 비교한다.</summary>
    [Fact]
    public void MatchesNativeGroundRows()
    {
        var pool = new RawSidPool(24000);
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        var empty = new ushort[65536];
        var full = Enumerable.Repeat((ushort)60, 65536).ToArray();
        var alternating = new ushort[65536];
        // 원문의 교대 지면은 일곱 칸마다 빈 칸이며 나머지는 두 물리 SID를 쓴다.
        for (int index = 0; index < alternating.Length; index++)
            alternating[index] = index % 7 == 0 ? (ushort)0 : (ushort)(60 + index % 2);
        int count = 0;
        // 낙하·해방·지도 범위 행은 이 위험 칸 부분의 범위가 아니다.
        foreach (string[] fields in X86Fixture.Read("carrier-falling"))
        {
            uint[] row = fields[0].Split(',').Select(X86Fixture.UInt).ToArray();
            if (row[0] != 0) continue;
            Assert.Equal(19, row.Length);
            // 두 지면 SID의 TYPE·현재 프레임과 그 코드만 원본 입력에서 구성한다.
            for (int kind = 70; kind <= 71; kind++)
            {
                Span<byte> raw = pool.RawSlot(kind - 10);
                raw[10] = (byte)kind;
                BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], row[13]);
                types[kind].Flags2 = row[12] ^ (kind == 71 ? 4u : 0u);
                frames[kind] = new RiftTypeFrames(Enumerable.Range(0, 8).Select(index =>
                    new RiftFrameCode(65, 0, (byte)index, (byte)(row[14] ^ (uint)(index * 17) ^ (kind == 71 ? 32u : 0u)))));
            }
            ushort[] surface = row[16] != 0 ? alternating : row[15] != 0 ? full : empty;
            uint result = RawCarrierNeedsEscape.Check(pool, types, frames, surface,
                BitConverter.UInt32BitsToSingle(row[2]), BitConverter.UInt32BitsToSingle(row[3]));
            Assert.Equal(X86Fixture.UInt(fields[1]), result);
            Assert.Equal(X86Fixture.UInt(fields[6]), result);
            count++;
        }
        Assert.Equal(1512, count);
    }

    /// <summary>지면 선택 뒤의 잘못된 TYPE과 프레임만 각각 명시적으로 거부한다.</summary>
    [Fact]
    public void RejectsOnlySelectedInvalidTypeOrFrame()
    {
        var pool = new RawSidPool(24000);
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        var surface = new ushort[65536];
        surface[257] = 60;
        pool.RawSlot(60)[10] = 200;
        Assert.Equal(0u, RawCarrierNeedsEscape.Check(pool, types, frames, surface, 2, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => RawCarrierNeedsEscape.Check(pool, types, frames, surface, 1, 1));
        pool.RawSlot(60)[10] = 70;
        types[70].Flags2 = 4;
        Assert.Throws<ArgumentOutOfRangeException>(() => RawCarrierNeedsEscape.Check(pool, types, frames, surface, 1, 1));
    }
}
