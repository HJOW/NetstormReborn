using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Core.Tests; // 원본 내용물 미리보기 프로세스의 독립 관측이다.

/// <summary>생성·실행·통지·소멸의 원본 필드와 효과를 비교한다.</summary>
public sealed class ContentPreviewProcessTests
{
    /// <summary>원본 957행에서 선택한 현재 시각·콜백 변경과 raw를 대조한다.</summary>
    [Fact]
    public void MatchesIndependentNativeRows()
    {
        var pool = new RawSidPool(24000, true); int count = 0;
        // 기대 필드와 효과는 독립 원본 출력 열에서만 읽는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "content-preview-process-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] columns = line.Split('\t'); ulong[] row = columns[0].Split(',').Select(ulong.Parse).ToArray();
            var fields = new ContentPreviewFields(); Array.Fill(fields.Bytes, (byte)0xa5);
            BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes, 0x503c1c); BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(4), 90);
            BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(8), (uint)row[4]); BinaryPrimitives.WriteUInt64LittleEndian(fields.Bytes.AsSpan(16), row[3]);
            int parent = (int)row[4]; BinaryPrimitives.WriteUInt16LittleEndian(pool.PhysicalMemory.Span.Slice(parent * RawSidPool.Stride + 6), (ushort)row[6]);
            double now = BitConverter.Int64BitsToDouble(unchecked((long)row[1])); var trace = new List<string>();
            var logic = new RawContentPreviewProcess(pool, () => now, () => (uint)row[5], new ContentPreviewHooks
            {
                Attach = (attached, sid, type, flags) =>
                {
                    trace.Add($"A:{type}:{sid}:0:{flags}:{Convert.ToHexString(attached.Bytes).ToLowerInvariant()}");
                    BinaryPrimitives.WriteUInt32LittleEndian(attached.Bytes.AsSpan(4), 90); BinaryPrimitives.WriteUInt32LittleEndian(attached.Bytes.AsSpan(8), (uint)sid);
                    if (row[7] == 1) now = 17.25;
                    if (row[7] == 2) BinaryPrimitives.WriteDoubleLittleEndian(attached.Bytes.AsSpan(16), 7.25);
                },
                Destroy = (sid, flags) => { trace.Add($"D:{sid}:{flags}"); if (row[7] == 4) Array.Fill(fields.Bytes, (byte)0xcc); },
                Assertion = () => { trace.Add("!:parent->getHead() != 0:164"); if (row[7] == 3) BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(8), 51); },
                Release = released => trace.Add("F:" + Convert.ToHexString(released.Bytes).ToLowerInvariant())
            });
            switch (row[0])
            {
                case 0: logic.Construct(fields, parent, BitConverter.UInt32BitsToSingle((uint)row[2])); break;
                case 1: logic.Run(fields); break;
                case 2: RawContentPreviewProcess.Notify(fields, (uint)row[8], 0x80000000, uint.MaxValue); break;
                case 3: logic.Destruct(fields, (uint)row[8]); break;
                default: throw new InvalidOperationException("원본 미리보기 사건 범위 오류");
            }
            Assert.Equal(columns[1], Convert.ToHexString(fields.Bytes).ToLowerInvariant());
            Assert.Equal(columns[2], trace.Count == 0 ? "-" : string.Join(';', trace)); count++;
        }
        Assert.Equal(957, count);
    }
}
