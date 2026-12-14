using Netstorm.Core.Original;

// 채취 통지의 실제 여섯 바이트와 외부 효과 순서·실패 접두를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>현재 헤더 변경·존재하지 않는 지면·송신 실패를 독립 입력으로 대조한다.</summary>
public sealed class CarrierMiningTests
{
    /// <summary>원본 두 정밀도의 864입력에서 헤더 변경·송신 버퍼 변경·지면 변경을 그대로 대조한다.</summary>
    [Fact]
    public void MatchesBothOriginalPrecisionsAcrossAll864Inputs()
    {
        var pool = new RawSidPool(24000); int count = 0;
        // 원본 관측의 입력만 해석하며 예상 효과·현재 전역은 fixture 원문과 비교한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "carrier-mining-x86.tsv")))
        {
            if (line.StartsWith('#') || string.IsNullOrWhiteSpace(line)) continue;
            string[] row = line.Split('\t'); uint[] input = row[0].Split(',').Select(uint.Parse).ToArray();
            FormPacketHeader header = new((byte)input[1], (byte)input[0], (ushort)input[2]);
            int geyser = (int)input[3]; pool.RawSlot(geyser)[11] = 0; string events = "", actual = "";
            var body = new RawCarrierMining(pool, () => header, packet =>
            {
                events = "S:" + Convert.ToHexString(packet.Span).ToLowerInvariant();
                if (input[4] == 1) header = new(0x23, 0x81, 7);
                if (input[4] == 2) System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(packet.Span[4..], 61);
                if (input[4] == 3) pool.RawSlot(geyser)[11] = 1;
            }, packet => { actual = Convert.ToHexString(packet.Span).ToLowerInvariant(); events += ";L:" + actual; });
            body.Notify((ushort)geyser);
            string current = $"{header.Protocol},{header.Message},{header.Length},{pool.Slot(geyser)[11]}";
            Assert.Equal(row[1], events); Assert.Equal(row[2], actual); Assert.Equal(row[3], current);
            Assert.Equal(row[4], events); Assert.Equal(row[5], actual); Assert.Equal(row[6], current); count++;
        }
        Assert.Equal(864, count);
    }

    /// <summary>실제 현재 헤더를 한 번만 읽고 송신 효과 뒤에도 같은 패킷을 로컬 수신한다.</summary>
    [Theory]
    [InlineData(0, 0xff, 0xabcd, "7F5B0000CDAB")]
    [InlineData(6, 1, 15000, "015B0600983A")]
    public void NotifyPreservesPacketAcrossBroadcast(ushort length, byte protocol, ushort geyser, string expected)
    {
        var pool = new RawSidPool(23010); FormPacketHeader header = new(0x5b, protocol, length);
        int reads = 0; var events = new List<string>(); ReadOnlyMemory<byte> sent = default;
        var body = new RawCarrierMining(pool, () => { reads++; return header; }, packet =>
        {
            events.Add("send"); sent = packet; Assert.Equal(expected, Convert.ToHexString(packet.Span));
            header = new(0x77, 0, 9);
        }, packet =>
        {
            events.Add("receive"); Assert.True(sent.Equals(packet)); Assert.Equal(expected, Convert.ToHexString(packet.Span));
        });
        body.Notify(geyser); Assert.Same(pool, body.Pool); Assert.Equal(1, reads); Assert.Equal(new[] { "send", "receive" }, events);
    }

    /// <summary>송신 예외가 나면 수량 변경을 담당하는 로컬 수신은 실행하지 않는다.</summary>
    [Fact]
    public void BroadcastFailurePreventsLocalReceive()
    {
        bool received = false;
        var body = new RawCarrierMining(new RawSidPool(23010), () => new(0x5b, 1, 6),
            _ => throw new IOException("송신 실패"), _ => received = true);
        Assert.Throws<IOException>(() => body.Notify(0)); Assert.False(received);
    }
}
