using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 불워크 원문492행의 두 슬롯·일반 피격 인수와 전체 DWORD 반환을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>공격자0/비행 속성만 판정하는 불워크 피해 관문이다.</summary>
public sealed class RawBulwarkHitTests
{
    /// <summary>DWORD 입력을 부호 변환 없이 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>같은 raw 슬롯의 현재 DWORD를 쓴다.</summary>
    private static void Put(Span<byte> raw, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value);
    /// <summary>원문492입력의 효과열/전체100BYTE/반환 DWORD를 기대값 계산 없이 대조한다.</summary>
    [Fact]
    public void Native492InputsKeepWholeResultAndBothSlots()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); int count = 0;
        // 입력의 free/dead/owner와 비행 속성을 그대로 설치한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bulwark-hit-x86.tsv")).Where(line => line.Length > 0 && line[0] != '#'))
        {
            string[] row = line.Split('\t'); uint[] a = row[0].Split(',').Select(N).ToArray(); Span<byte> target = pool.RawSlot(50), source = pool.RawSlot(60); target.Clear(); source.Clear(); Put(target, 0, 0x50ea08); Put(source, 0, 0x12200000); target[10] = 79; source[10] = (byte)a[1]; target[34] = 2; source[34] = 1; Put(target, 26, 0x12345678); source[11] = (byte)a[3]; source[40] = (byte)a[4]; types[a[1]].Flags2 = a[2]; string effects = "-";
            uint result = RawBulwarkHit.Run(pool, types, 50, unchecked((int)a[5]), a[6], (int)a[0], (victim, amount, owner, attacker) =>
            {
                effects = $"H:{victim}:{unchecked((uint)amount)}:{owner}:{attacker}"; Put(pool.RawSlot(victim), 26, unchecked(0x12345678u - (uint)amount)); pool.RawSlot(victim)[34] = (byte)owner; if (attacker != 0) pool.RawSlot(attacker)[10] = 70; return a[7];
            });
            Assert.Equal(row[1], effects); Assert.Equal(row[2], Convert.ToHexStringLower(pool.Slot(50)) + Convert.ToHexStringLower(pool.Slot(60))); Assert.Equal(N(row[3]), result); count++;
        }
        Assert.Equal(492, count);
    }
    /// <summary>공격자0은0슬롯을 읽지 않고 비행자는 피해자와 일반 장치가 없어도 원문0으로 끝난다.</summary>
    [Fact]
    public void ZeroAndFlyingAttackerSkipOnlyOriginalReads()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); pool.RawSlot(0)[10] = 255;
        Assert.Equal(uint.MaxValue, RawBulwarkHit.Run(pool, types, 24000, -7, 0x12345678, 0, (victim, amount, owner, attacker) => { Assert.Equal(24000, victim); Assert.Equal(-7, amount); Assert.Equal(0x12345678u, owner); Assert.Equal(0, attacker); return uint.MaxValue; }));
        pool.RawSlot(60)[10] = 70; pool.RawSlot(60)[11] = 7; pool.RawSlot(60)[40] = 255; types[70].Flags2 = 0x100000;
        Assert.Equal(0u, RawBulwarkHit.Run(pool, types, 24000, 0, 0, 60, null)); types[70].Flags2 = 0x20000; Assert.Throws<InvalidOperationException>(() => RawBulwarkHit.Run(pool, types, 50, 0, 0, 60, null));
    }
    /// <summary>잘못된 현재 TYPE/물리 범위와 판본은 일반 피해로 대신 실행하지 않는다.</summary>
    [Fact]
    public void PhysicalTypeAndEditionFailuresStayExplicit()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); pool.RawSlot(60)[10] = 188;
        Assert.Throws<ArgumentOutOfRangeException>(() => RawBulwarkHit.Run(pool, types, 50, 0, 0, 60, null)); Assert.ThrowsAny<ArgumentException>(() => RawBulwarkHit.Run(pool, types, 50, 0, 0, 24000, null)); Assert.Throws<ArgumentException>(() => RawBulwarkHit.Run(pool, types[..187], 50, 0, 0, 0, null)); Assert.Throws<ArgumentException>(() => RawBulwarkHit.Run(new(24000, edition: OriginalEdition.Cd1072), types, 50, 0, 0, 0, null));
    }
}
