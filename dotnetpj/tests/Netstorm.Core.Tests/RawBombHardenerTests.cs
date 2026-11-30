using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 독립 PE21입력의 실제 방향/강화 후보·난수·프레임/플레어 순서를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 공통 프레임 지정기/게임 난수와 원문 후보 상한·누락 접두를 확인한다.</summary>
public sealed class RawBombHardenerTests
{
    /// <summary>원문 unsigned DWORD를 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>실제188TYPE의 빈 입력 표다.</summary>
    private static OriginalTypeRecord[] Types() => Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
    /// <summary>독립 원문10열의 현재 프레임/RNG/효과를 대조한다.</summary>
    [Fact]
    public void Native21InputsMatchSelectionRandomAndEffects()
    {
        int count = 0;
        // 매 독립 입력은 원문과 같은 새 실제 풀/표/난수에서 시작한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-hardener-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(10, row.Length);
            var pool = new RawSidPool(24000); int parent = pool.Allocate(SidAllocation.Client), target = pool.Allocate(SidAllocation.Client); pool.RawSlot(parent).Clear(); pool.RawSlot(target).Clear(); pool.RawSlot(parent)[10] = 119; pool.RawSlot(target)[10] = 94;
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(parent)[12..], N(row[3]) != 0 ? (ushort)target : (ushort)0); BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(target)[36..], N(row[4]));
            var types = Types(); types[94].Flags2 = N(row[1]); var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); byte[] input = Convert.FromHexString(row[5]); List<RiftFrameCode> codes = [];
            // 기대 프레임을 계산하지 않고 원문의 실제4BYTE 코드만 해독한다.
            for (int i = 0; i < input.Length; i += 4) codes.Add(new(input[i], input[i + 1], input[i + 2], input[i + 3]));
            frames[94] = new(codes); var random = new GameRandom(N(row[2])); int updates = 0; string trace = "";
            var setter = new SquidFrame(pool, types, new()
            {
                FrameSize = (_, _) => throw new InvalidOperationException("표면 크기 조회 금지"), Unpop = (_, _) => throw new InvalidOperationException("같은 레벨 해제 금지"), Pop = (_, _, _, _) => throw new InvalidOperationException("같은 레벨 배치 금지"),
                Update = (sid, flags) => { Assert.Equal(target, sid); Assert.Equal(0u, flags); if (++updates == 2) trace += "S"; },
            });
            var body = new RawBombHardener(pool, types, frames, random, setter, (sid, n, ev) => { Assert.Equal(target, sid); Assert.Equal(1, n); Assert.Equal(2u, ev); Assert.True(updates == 0 || updates == 2); trace += "F"; });
            if (row[0] == "E") { pool.RawSlot(target)[11] = 3; pool.RawSlot(target)[34] = 255; Assert.Equal(N(row[6]), body.MayTarget(target)); } else body.Apply(parent, target);
            Assert.Equal(N(row[7]), BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(target)[36..])); Assert.Equal(N(row[8]), random.State()); Assert.Equal(row[9], trace.Length == 0 ? "-" : trace); count++;
        }
        Assert.Equal(21, count);
    }
    /// <summary>실제 선택 플레어가 빠져도 완료된 프레임/두 갱신과 난수 소비는 되돌리지 않는다.</summary>
    [Fact]
    public void MissingFlareKeepsActualFrameAndRandomPrefix()
    {
        var pool = new RawSidPool(24000); int parent = pool.Allocate(SidAllocation.Client), target = pool.Allocate(SidAllocation.Client); pool.RawSlot(parent).Clear(); pool.RawSlot(target).Clear(); pool.RawSlot(target)[10] = 94;
        var types = Types(); types[94].Flags2 = 4; var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); frames[94] = new([new(65, 80, 0, 0), new(65, 80, 1, 64)]); int updates = 0;
        var setter = new SquidFrame(pool, types, new() { FrameSize = (_, _) => throw new InvalidOperationException(), Unpop = (_, _) => throw new InvalidOperationException(), Pop = (_, _, _, _) => throw new InvalidOperationException(), Update = (_, _) => updates++ });
        var random = new GameRandom(55); var body = new RawBombHardener(pool, types, frames, random, setter, null);
        Assert.Throws<InvalidOperationException>(() => body.Apply(parent, target)); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(pool.Slot(target)[36..])); Assert.Equal(0x003700a8u, random.State()); Assert.Equal(2, updates);
    }
}
