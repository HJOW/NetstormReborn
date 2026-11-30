using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// Player 피해 통지의 독립 원문144행과 현재 모드/AI 주소 대여를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>실제9개 공유 기록에서 비영 AI만 호출하는 래퍼 계약이다.</summary>
public sealed class RawPlayerDamageNoticeTests
{
    /// <summary>동결 DWORD의 전체 비트를 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문144입력/호출 횟수·세 인수와 전체 Player 불변을 대조한다.</summary>
    [Fact]
    public void Native144InputsPreserveArgumentsAndPlayers()
    {
        int count = 0;
        // 기대값은 제품 분기에서 계산하지 않고 원문 관측 행에서 읽는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "player-damage-notice-x86.tsv")).Where(line => line.Length > 0 && line[0] != '#'))
        {
            string[] row = line.Split('\t'); int owner = int.Parse(row[0], CultureInfo.InvariantCulture); byte[] players = Enumerable.Repeat((byte)0x46, 9 * 180).ToArray(); BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(Math.Max(owner, 0) * 180 + 0xb0), N(row[2])); byte[] before = players.ToArray(); var mode = new SquidOwnerMode { Challenge = N(row[1]) != 0 }; uint calls = 0, ai = 0, victim = 0, attacker = 0;
            var notice = new RawPlayerDamageNotice(players, mode, (token, target, source) => { calls++; ai = token; victim = unchecked((uint)target); attacker = unchecked((uint)source); }); notice.Notice(owner, (ushort)N(row[3]), (ushort)N(row[4]));
            Assert.Equal(N(row[5]), calls); Assert.Equal(N(row[6]), ai); Assert.Equal(N(row[7]), victim); Assert.Equal(N(row[8]), attacker); Assert.Equal(before, players); count++;
        }
        Assert.Equal(144, count);
    }
    /// <summary>현재 Challenge/owner가 앞서고 도달한 현재 AI에만 실제 소비자가 필수다.</summary>
    [Fact]
    public void CurrentModeAndAiAreReadOnlyAtOriginalGate()
    {
        byte[] players = new byte[9 * 180]; var mode = new SquidOwnerMode(); var notice = new RawPlayerDamageNotice(players, mode); notice.Notice(1, 20000, 20001); BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(180 + 0xb0), uint.MaxValue);
        mode.Challenge = true; notice.Notice(39, 0, 0); mode.Challenge = false; Assert.Throws<InvalidOperationException>(() => notice.Notice(1, 20000, 20001)); BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(180 + 0xb0), 0); notice.Notice(1, 20000, 20001); Assert.Throws<ArgumentOutOfRangeException>(() => notice.Notice(9, 0, 0)); notice.Notice(int.MinValue, 0, 0); Assert.Throws<ArgumentException>(() => new RawPlayerDamageNotice(players[..^1], mode));
    }
    /// <summary>같은 주소의 교체를 다음 호출에서 다시 읽고 callback 예외 이전 Player를 보존한다.</summary>
    [Fact]
    public void SharedRecordRebindAndCallbackExceptionStayVisible()
    {
        byte[] players = new byte[9 * 180]; var mode = new SquidOwnerMode(); List<uint> seen = []; var notice = new RawPlayerDamageNotice(players, mode, (token, victim, attacker) => { seen.Add(token); Assert.Equal(65535, victim); Assert.Equal(0, attacker); if (token == 2) throw new IOException("실제 AI 실패"); }); BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(8 * 180 + 0xb0), 1); notice.Notice(8, 65535, 0); BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(8 * 180 + 0xb0), 2); byte[] before = players.ToArray(); Assert.Throws<IOException>(() => notice.Notice(8, 65535, 0)); Assert.Equal(new uint[] { 1, 2 }, seen); Assert.Equal(before, players);
    }
}
