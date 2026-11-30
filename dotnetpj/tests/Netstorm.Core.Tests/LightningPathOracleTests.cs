using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 원본 경로의 64BYTE 중간 상태·난수·전체 120입자를 제품 계산과 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 216행과 저장소 소유권·직접 좌표 생성 경계를 검증한다.</summary>
public sealed class LightningPathOracleTests
{
    /// <summary>원문 DWORD의 10진 표현을 그대로 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문의 float 저장 비트만 복원한다.</summary>
    private static float F(string value) => BitConverter.UInt32BitsToSingle(N(value));
    /// <summary>원문 little endian DWORD를 출력 끝에 붙인다.</summary>
    private static void Append(List<byte> bytes, uint word)
    {
        Span<byte> raw = stackalloc byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(raw, word); bytes.AddRange(raw.ToArray());
    }
    /// <summary>한 시점의 전체 경로·꼬리·난수를 원본 순서로 기록한다.</summary>
    private static void Snapshot(List<byte> bytes, LightningPathFields fields, LightningParticles particles, GameRandom random)
    {
        bytes.AddRange(fields.Bytes); Append(bytes, (uint)particles.Total); Append(bytes, random.State());
    }
    /// <summary>미사용 꼬리까지 모든 24BYTE 입자를 같은 순서로 기록한다.</summary>
    private static byte[] Particles(LightningParticles particles)
    {
        List<byte> bytes = [];
        // 사용한 입자만 비교하면 미작성/초기화 오류를 놓치므로 실제 용량 전체를 읽는다.
        foreach (LightningParticle particle in particles.Values)
        {
            Append(bytes, BitConverter.SingleToUInt32Bits(particle.X)); Append(bytes, BitConverter.SingleToUInt32Bits(particle.Y)); Append(bytes, BitConverter.SingleToUInt32Bits(particle.Strength));
            Append(bytes, BitConverter.SingleToUInt32Bits(particle.JitterWeight)); Append(bytes, BitConverter.SingleToUInt32Bits(particle.Life)); Append(bytes, particle.Previous);
        }
        return bytes.ToArray();
    }
    /// <summary>원문 생성72행과 재귀/진행144행의 모든 비트를 각각 대조한다.</summary>
    [Theory]
    [InlineData(0, 72)]
    [InlineData(1, 144)]
    public void NativeConstructorAndGenerationMatchEveryByte(uint kind, int expected)
    {
        var pool = new RawSidPool(24000); int count = 0;
        // 동결한 원문 입력만 공급하며 기대값은 제품 출력으로 재생성하지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "lightning-path-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(13, row.Length); if (N(row[0]) != kind) continue;
            var state = new LightningPathState { ScaleX = F(row[7]), ScaleY = F(row[8]) }; var random = new GameRandom(N(row[9]));
            // 실제 생성자가 읽는 두 물리 슬롯만 원문 입력으로 구성한다.
            foreach (var input in new[] { (Sid: 50, Type: row[1], X: row[3], Y: row[4]), (Sid: 51, Type: row[2], X: row[5], Y: row[6]) })
            {
                Span<byte> raw = pool.RawSlot(input.Sid); raw.Clear(); raw[10] = (byte)N(input.Type); BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], N(input.X)); BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], N(input.Y));
            }
            var path = new RawLightningPath(pool, random, state, sid =>
            {
                ReadOnlySpan<byte> raw = pool.Slot(sid); int foot = raw[10] is 148 or 149 ? 3 : raw[10] == 144 ? 2 : 1;
                return ((float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) - foot * .5), (float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[18..]) - foot * .5));
            });
            var fields = new LightningPathFields(); fields.Bytes.AsSpan().Fill(0xa5); var particles = new LightningParticles { Values = new LightningParticle[120], Owner = 1 }; List<byte> trace = [];
            path.Initialize(fields, 50, 51, 1); Snapshot(trace, fields, particles, random);
            if (kind != 0)
            {
                path.Seed(fields, particles); Snapshot(trace, fields, particles, random);
                // 후퇴·완료 뒤 재호출까지 원문 입력 쌍 순서대로 전달한다.
                foreach (string step in row[10].Split(','))
                {
                    string[] pair = step.Split(':'); Assert.Equal(2, pair.Length); path.Step(fields, particles, F(pair[0]), F(pair[1])); Snapshot(trace, fields, particles, random);
                }
            }
            Assert.Equal(Convert.FromHexString(row[11]), trace.ToArray()); Assert.Equal(Convert.FromHexString(row[12]), Particles(particles)); count++;
        }
        Assert.Equal(expected, count);
    }
    /// <summary>다른 owner·용량 초과를 거부하며 완료 뒤 비유한 입력은 원문처럼 읽지 않는다.</summary>
    [Fact]
    public void OwnershipCapacityAndCompletedEarlyReturnPreservePrefixes()
    {
        var random = new GameRandom(55); var path = new RawLightningPath(new RawSidPool(24000), random, new(), _ => throw new InvalidOperationException("직접 좌표는 중심을 읽지 않는다"));
        var fields = new LightningPathFields(); path.InitializePoints(fields, (10, 20), (30, 40), 7); var particles = new LightningParticles { Values = new LightningParticle[1], Owner = 8 };
        byte[] before = fields.Bytes.ToArray(); Assert.Throws<ArgumentException>(() => path.Seed(fields, particles)); Assert.Equal(before, fields.Bytes); Assert.Equal(0, particles.Total); Assert.Equal(55u, random.State());
        particles.Owner = 7; path.Seed(fields, particles); Assert.Equal(1, particles.Total); Assert.Throws<InvalidOperationException>(() => path.Seed(fields, particles)); Assert.Equal(1, particles.Total);
        fields.Word(56, 1); path.Step(fields, particles, float.NaN, float.NaN); Assert.Equal(55u, random.State());
        fields.Word(56, 0); Assert.Throws<ArgumentException>(() => path.Step(fields, particles, float.PositiveInfinity, 0)); Assert.Equal(55u, random.State());
    }
}
