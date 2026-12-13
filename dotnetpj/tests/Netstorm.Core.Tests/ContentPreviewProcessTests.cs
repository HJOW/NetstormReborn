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
    /// <summary>실제 Kernel·Form에서 미리보기 두 개를 붙이고 만료 또는 외부 부모 삭제로 함께 반납한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ActualHostReleasesBothPreviewsWithParent(bool external)
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        types[2].ConstructorAddress = OriginalConstructors.Address(OriginalEdition.Patch1078, 2);
        var kernel = new Kernel(8); var state = new SquidProcessState();
        var destroy = new RawSquidDestroy(pool, new RawUnpop(pool, new RawSquidHash(), new byte[65536]), types);
        var host = new SquidProcessHost(pool, types, kernel, destroy, state, null, new()
        {
            Selected = () => 0,
            Emit = effect =>
            {
                if (effect.Effect == SquidDestroyEffect.PreDestroy) destroy.CompletePreDestroy();
                else if (effect.Effect == SquidDestroyEffect.PostDestroy) destroy.CompletePostDestroy();
                else throw new InvalidOperationException("미리보기 장면에 없는 자산 삭제 효과");
            }
        });
        int parent = pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client); Span<byte> raw = pool.RawSlot(parent);
        raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x501dd0); raw[10] = 82; raw[11] = 4; raw[40] = 8;
        double now = 16777217.25; int deletes = 0; uint lastFlags = 0; ContentPreviewProcess? pending = null;
        var logic = new RawContentPreviewProcess(pool, () => now, () => 47, new ContentPreviewHooks
        {
            Attach = (fields, sid, type, flags) => { Assert.Same(pending!.Fields, fields); Assert.Same(pending, host.Attach(pending, type, sid, flags)); },
            Destroy = (sid, flags) => { deletes++; lastFlags = flags; destroy.Destroy(sid, flags, host.Hooks()); },
            Assertion = () => throw new InvalidOperationException("미리보기 부모의 실제 종속 머리 누락")
        });
        pending = new ContentPreviewProcess(logic); ContentPreviewProcess first = pending; logic.Construct(first.Fields, parent, 0.2f);
        int firstForm = first.Form(); double deadline = first.Fields.Deadline;
        pending = new ContentPreviewProcess(logic); ContentPreviewProcess second = pending; logic.Construct(second.Fields, parent, 0.8f);
        int secondForm = second.Form(); Assert.Equal(2, kernel.Size());
        now = Math.BitDecrement(deadline); kernel.RunFrame(); Assert.Equal(0, deletes); Assert.Equal(2, kernel.Size());
        if (external) destroy.Destroy(parent, 0, host.Hooks());
        else { now = deadline; kernel.RunFrame(); }
        Assert.Equal(0, kernel.Size()); Assert.NotEqual(0, pool.Slot(parent)[11] & 1);
        Assert.NotEqual(0, pool.Slot(firstForm)[11] & 1); Assert.NotEqual(0, pool.Slot(secondForm)[11] & 1);
        Assert.Equal(external ? 0 : 1, deletes); if (!external) Assert.Equal(0x400000u, lastFlags);
    }

}
