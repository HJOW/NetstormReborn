using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// Devastation 피해 후단이 재사용할 방어·특수 피격을 독립 원문 입력으로 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문432행과 공격자0의216행·미선택/부분 효과 계약이다.</summary>
public sealed class RawSpecialDamageTests
{
    /// <summary>동결 DWORD 입력의 부호 비트를 보존한다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>현재 raw DWORD의 지정 네 바이트만 쓴다.</summary>
    private static void Put(Span<byte> raw, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value);
    /// <summary>기대값을 계산하지 않고 주석 밖 동결 행을 읽는다.</summary>
    private static IEnumerable<string[]> Rows(string name) => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", name)).Where(line => line.Length > 0 && line[0] != '#').Select(line => line.Split('\t'));
    /// <summary>신전의 실제 경계 호출/반환과 윈드 타워 중심/방향432입력을 그대로 대조한다.</summary>
    [Fact]
    public void Native432SpecialDamageInputsMatch()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); int count = 0;
        // 모든 행의 raw/현재 TYPE/효과 반환을 독립 입력으로 다시 설치한다.
        foreach (string[] row in Rows("special-damage-x86.tsv"))
        {
            uint[] a = row[0].Split(',').Select(N).ToArray(); Span<byte> target = pool.RawSlot(15000), source = pool.RawSlot(15001); target.Clear(); source.Clear(); target[10] = 142; source[10] = 128; Put(target, 14, BitConverter.SingleToUInt32Bits(50)); Put(target, 18, BitConverter.SingleToUInt32Bits(50)); types[142].FootX = types[142].FootY = 2; List<string> calls = []; bool actual;
            if (a[0] == 0)
            {
                target[40] = (byte)a[1]; var hooks = new VortexDamageHooks
                {
                    ConstructionType = () => 30,
                    Find = (sid, type, index, remove) => { calls.Add($"F:{sid},{type},{index},{(remove ? 1 : 0)}"); return (int)a[2]; },
                    ResetEnd = (sid, amount) => calls.Add($"C:{sid},{amount}"), Refresh = sid => calls.Add($"R:{sid}"),
                    General = (sid, amount, owner, attacker) => { calls.Add($"H:{sid},{unchecked((uint)amount)},{owner},{attacker}"); return a[5] != 0; },
                };
                actual = RawSpecialDamage.Vortex(pool, 15000, unchecked((int)a[3]), a[4], 15001, hooks);
            }
            else
            {
                source[10] = (byte)a[2]; Put(source, 14, a[4]); Put(source, 18, a[5]); types[a[2]].Flags2 = a[1]; types[a[2]].FootX = unchecked((int)a[6]); types[a[2]].FootY = unchecked((int)a[7]);
                var frames = Enumerable.Range(0, 188).Select(type => new RiftTypeFrames([new((byte)(type == 142 ? a[3] : 0), 0, 0, 0)])).ToArray();
                actual = RawSpecialDamage.WindTowerDefense(pool, types, frames, 15000, 15001);
            }
            Assert.Equal(N(row[1]) != 0, actual); Assert.Equal(row[2], string.Join(';', calls)); count++;
        }
        Assert.Equal(432, count);
    }
    /// <summary>공격자0도 현재0슬롯의 TYPE/좌표로 읽는 원문216행을 대조한다.</summary>
    [Fact]
    public void Native216ZeroAttackerInputsReadActualZeroSlot()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); int count = 0;
        // 각0슬롯 입력은 독립 기하/속성으로 설치하며0을 다른 SID로 대체하지 않는다.
        foreach (string[] row in Rows("wind-tower-zero-x86.tsv"))
        {
            uint[] a = row[0].Split(',').Select(N).ToArray(); Span<byte> target = pool.RawSlot(15000), source = pool.RawSlot(0); target.Clear(); source.Clear(); target[10] = 142; source[10] = (byte)a[2]; Put(target, 14, BitConverter.SingleToUInt32Bits(50)); Put(target, 18, BitConverter.SingleToUInt32Bits(50)); Put(source, 14, a[4]); Put(source, 18, a[5]); types[142].FootX = types[142].FootY = 2; types[a[2]].Flags2 = a[1]; types[a[2]].FootX = unchecked((int)a[6]); types[a[2]].FootY = unchecked((int)a[7]);
            var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); frames[142] = new([new((byte)a[3], 0, 0, 0)]);
            Assert.Equal(N(row[1]) != 0, RawSpecialDamage.WindTowerDefense(pool, types, frames, 15000, 0)); Assert.Empty(row[2]); count++;
        }
        Assert.Equal(216, count);
    }
    /// <summary>건설 Form 부재는 다른 효과 없이 true이며 도달한 장치 누락은 선행 효과만 남긴다.</summary>
    [Fact]
    public void VortexSelectedDevicesAndCurrentCallbacksKeepOrder()
    {
        var pool = new RawSidPool(24000); pool.RawSlot(50)[40] = 1; int finds = 0, resets = 0; var hooks = new VortexDamageHooks { ConstructionType = () => 30, Find = (_, _, _, _) => { finds++; return 0; } };
        Assert.True(RawSpecialDamage.Vortex(pool, 50, -3, 0xffffffff, 60, hooks)); Assert.Equal(1, finds);
        hooks.Find = (_, _, _, _) => { finds++; return 70; }; hooks.ResetEnd = (_, _) => resets++;
        Assert.Throws<InvalidOperationException>(() => RawSpecialDamage.Vortex(pool, 50, -3, 1, 60, hooks)); Assert.Equal(2, finds); Assert.Equal(0, resets);
        hooks.Refresh = _ => throw new IOException("현재 표시 실패"); hooks.ResetEnd = (sid, amount) => { Assert.Equal(70, sid); Assert.Equal(unchecked((uint)-3), amount); resets++; };
        Assert.Throws<IOException>(() => RawSpecialDamage.Vortex(pool, 50, -3, 1, 60, hooks)); Assert.Equal(1, resets);
        hooks.ConstructionType = () => { hooks.Find = (sid, type, index, remove) => { Assert.Equal(99u, type); return 0; }; return 99; };
        Assert.True(RawSpecialDamage.Vortex(pool, 50, 0, 1, 60, hooks)); Assert.Equal(1, resets);
        pool.RawSlot(50)[40] = 0; hooks.General = (_, amount, owner, attacker) => { Assert.Equal(int.MinValue, amount); Assert.Equal(uint.MaxValue, owner); Assert.Equal(65535, attacker); return false; };
        Assert.False(RawSpecialDamage.Vortex(pool, 50, int.MinValue, uint.MaxValue, 65535, hooks));
    }
    /// <summary>공격자 제외가 피해자 물리/프레임 조회보다 앞서고 전체 현재 Arc 역할을 비교한다.</summary>
    [Fact]
    public void WindExclusionsPrecedeTargetReadsAndKeepWholeRole()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); pool.RawSlot(0)[10] = 149;
        Assert.False(RawSpecialDamage.WindTowerDefense(pool, types, [], 24000, 0));
        Assert.Throws<ArgumentException>(() => RawSpecialDamage.WindTowerDefense(pool, types, [], 24000, 0, 149 + 256));
        pool.RawSlot(0)[10] = 128; types[128].Flags2 = 0x100000; Assert.False(RawSpecialDamage.WindTowerDefense(pool, types, [], 0, 0)); types[128].Flags2 = 0x100; Assert.False(RawSpecialDamage.WindTowerDefense(pool, types, [], 0, 0));
        types[128].Flags2 = 0; pool.RawSlot(50)[10] = 142; Assert.Throws<ArgumentOutOfRangeException>(() => RawSpecialDamage.WindTowerDefense(pool, types, [], 50, 0));
        var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); frames[142] = new([new((byte)'L', 0, 0, 0)]); Put(pool.RawSlot(50), 36, 1); Assert.Throws<ArgumentOutOfRangeException>(() => RawSpecialDamage.WindTowerDefense(pool, types, frames, 50, 0));
    }
}
