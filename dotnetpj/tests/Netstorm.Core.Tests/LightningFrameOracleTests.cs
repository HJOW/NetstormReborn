using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 원문 프레임/Draw의 전체 의미 상태·경로·입자와 출력 순서를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 시간/흔들림/소진220행과 선 출력30행의 모든 저장 비트를 확인한다.</summary>
public sealed class LightningFrameOracleTests
{
    /// <summary>원문 DWORD 표현이다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 hex의 빈 표현을 보존한다.</summary>
    private static byte[] Bytes(string value) => value == "-" ? [] : Convert.FromHexString(value);
    /// <summary>비정렬 little endian DWORD를 읽는다.</summary>
    private static uint U(byte[] raw, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(offset));
    /// <summary>float32의 원문 저장 비트를 읽는다.</summary>
    private static float F(byte[] raw, int offset) => BinaryPrimitives.ReadSingleLittleEndian(raw.AsSpan(offset));
    /// <summary>binary64의 원문 저장 비트를 읽는다.</summary>
    private static double D(byte[] raw, int offset) => BinaryPrimitives.ReadDoubleLittleEndian(raw.AsSpan(offset));
    /// <summary>DWORD를 원문 순서로 출력 끝에 쓴다.</summary>
    private static void Append(List<byte> bytes, uint word)
    {
        Span<byte> raw = stackalloc byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(raw, word); bytes.AddRange(raw.ToArray());
    }
    /// <summary>binary64를 하위/상위 DWORD 순서로 기록한다.</summary>
    private static void AppendDouble(List<byte> bytes, double value)
    {
        ulong bits = BitConverter.DoubleToUInt64Bits(value); Append(bytes, (uint)bits); Append(bytes, (uint)(bits >> 32));
    }
    /// <summary>64BYTE 의미 필드를 원문의 열 순서로 기록한다.</summary>
    private static byte[] Fields(LightningFrameFields fields)
    {
        List<byte> bytes = []; RenderProcessFields rect = fields.Registration;
        // 네 영역의 float 저장 비트를 보존한다.
        foreach (float value in new[] { rect.Left, rect.Top, rect.Right, rect.Bottom }) Append(bytes, BitConverter.SingleToUInt32Bits(value));
        Append(bytes, (uint)fields.Particles.Values.Length); Append(bytes, (uint)fields.Particles.Total); AppendDouble(bytes, fields.LastTime); AppendDouble(bytes, fields.Elapsed);
        Append(bytes, BitConverter.SingleToUInt32Bits(fields.Delta)); Append(bytes, BitConverter.SingleToUInt32Bits(fields.ScaledDelta)); Append(bytes, fields.First ? 1u : 0u);
        Append(bytes, unchecked((uint)fields.FirstLive)); Append(bytes, BitConverter.SingleToUInt32Bits(fields.Jitter)); Append(bytes, fields.Sound is null ? 0u : 1u); return bytes.ToArray();
    }
    /// <summary>용량 전체의 모든 입자를 원문24BYTE 순서로 기록한다.</summary>
    private static byte[] Particles(LightningParticles particles)
    {
        List<byte> bytes = [];
        // 미사용 입자와 음수 수명도 검사 범위에 넣는다.
        foreach (LightningParticle particle in particles.Values)
        {
            Append(bytes, BitConverter.SingleToUInt32Bits(particle.X)); Append(bytes, BitConverter.SingleToUInt32Bits(particle.Y)); Append(bytes, BitConverter.SingleToUInt32Bits(particle.Strength));
            Append(bytes, BitConverter.SingleToUInt32Bits(particle.JitterWeight)); Append(bytes, BitConverter.SingleToUInt32Bits(particle.Life)); Append(bytes, particle.Previous);
        }
        return bytes.ToArray();
    }
    /// <summary>초기화/후퇴/긴 간격/굵기/카메라 정수화의 독립250행을 대조한다.</summary>
    [Theory]
    [InlineData(0, 220)]
    [InlineData(1, 30)]
    public void NativeStepAndDrawMatchEveryByte(uint kind, int expected)
    {
        var pool = new RawSidPool(24000); int count = 0;
        // 기대값을 제품 계산으로 다시 만들지 않고 기존 원문 입력을 재생한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "lightning-frame-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(12, row.Length); if (N(row[0]) != kind) continue;
            byte[] before = Bytes(row[1]), pathBytes = Bytes(row[2]), particles = Bytes(row[3]), parent = Bytes(row[4]), stateBytes = Bytes(row[5]);
            Assert.Equal(64, before.Length); Assert.Equal(64, pathBytes.Length); Assert.Equal(50, parent.Length); Assert.Equal(28, stateBytes.Length); Assert.Equal(U(before, 16) * 24, (uint)particles.Length);
            parent.CopyTo(pool.RawSlot(50)); var random = new GameRandom(N(row[6])); var path = new RawLightningPath(pool, random, new(), _ => throw new InvalidOperationException("프레임은 중심을 재조회하지 않는다"));
            var state = new LightningFrameState { Now = D(stateBytes, 0), PixelScaleX = F(stateBytes, 8), PixelScaleY = F(stateBytes, 12), Rate = F(stateBytes, 16), CameraX = F(stateBytes, 20), CameraY = F(stateBytes, 24) };
            var fields = new LightningFrameFields { LastTime = D(before, 24), Elapsed = D(before, 32), Delta = F(before, 40), ScaledDelta = F(before, 44), First = U(before, 48) != 0, FirstLive = unchecked((int)U(before, 52)), Jitter = F(before, 56), Sound = U(before, 60) != 0 ? "shortZap.wav" : null };
            RenderProcessFields rect = fields.Registration; rect.Token = 1; rect.Form = 1234; rect.Parent = 50; rect.Left = F(before, 0); rect.Top = F(before, 4); rect.Right = F(before, 8); rect.Bottom = F(before, 12);
            fields.Particles.Values = new LightningParticle[U(before, 16)]; fields.Particles.Total = unchecked((int)U(before, 20)); fields.Particles.Owner = 1; pathBytes.CopyTo(fields.Path.Bytes, 0);
            // 동결한 이전 포인터를 같은 배열의 index+1 토큰으로 유지한다.
            for (int index = 0; index < fields.Particles.Values.Length; index++)
            {
                int offset = index * 24; fields.Particles.Values[index] = new() { X = F(particles, offset), Y = F(particles, offset + 4), Strength = F(particles, offset + 8), JitterWeight = F(particles, offset + 12), Life = F(particles, offset + 16), Previous = U(particles, offset + 20) };
            }
            List<byte> events = []; bool killed = false;
            var frame = new RawLightningFrame(pool, random, path, state, new()
            {
                Invalidate = (left, top, right, bottom) => { events.Add((byte)'D'); Append(events, unchecked((uint)left)); Append(events, unchecked((uint)top)); Append(events, unchecked((uint)right)); Append(events, unchecked((uint)bottom)); Append(events, 0); },
                Line = (x1, y1, x2, y2, color) => { events.Add((byte)'L'); Append(events, unchecked((uint)x1)); Append(events, unchecked((uint)y1)); Append(events, unchecked((uint)x2)); Append(events, unchecked((uint)y2)); Append(events, color); },
                Sound = (x, y, name) => { Assert.Equal("shortZap.wav", name); events.Add((byte)'S'); Append(events, BitConverter.SingleToUInt32Bits(x)); Append(events, BitConverter.SingleToUInt32Bits(y)); Append(events, 1); Append(events, 0); },
                RemoveForm = () => { events.Add((byte)'K'); Append(events, 0); killed = true; },
            });
            if (kind == 0) frame.Step(fields); if (!killed) frame.Draw(fields);
            Assert.Equal(Bytes(row[7]), Fields(fields)); Assert.Equal(Bytes(row[8]), fields.Path.Bytes); Assert.Equal(Bytes(row[9]), Particles(fields.Particles)); Assert.Equal(N(row[10]), random.State()); Assert.Equal(Bytes(row[11]), events.ToArray()); count++;
        }
        Assert.Equal(expected, count);
    }
}
