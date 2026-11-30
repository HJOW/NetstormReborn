using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 보호 PE602행의 생성·누적 읽기·writer·수신·부모 선택을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>동일 목록/현재 패킷의 전체 출력과 실제 경계/부분 실패를 확인한다.</summary>
public sealed class RawBombTimerPacketTests
{
    /// <summary>원문 DWORD의 signed 입력/상위 비트를 함께 읽는다.</summary>
    private static long N(string value) => long.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 입력 목록의 중복/0/상위 비트를 그대로 준비한다.</summary>
    private static uint[] Members(int count)
    {
        uint[] values = [60, 127, 60, 0, 65535, 0x12345678], result = new uint[count];
        // 입력 순서만 반복하며 송신 절단은 제품에 맡긴다.
        for (int i = 0; i < count; i++) result[i] = values[i % values.Length];
        return result;
    }
    /// <summary>명시 원문 DWORD/WORD 입력을 설치한다.</summary>
    private static void Put(Span<byte> bytes, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(bytes[offset..], unchecked((ushort)value));
        else BinaryPrimitives.WriteUInt32LittleEndian(bytes[offset..], value);
    }
    /// <summary>각 모드에서 제품의 실제 출력만 기존 원문 다섯 열에 대조한다.</summary>
    [Fact]
    public void Native602InputsMatchAllFieldsAndFullPackets()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[131].Flags2 = 0x40000000; int count = 0;
        // 생성/쓰기/읽기/수신/부모의 독립 입력을 기대값 변경 없이 실행한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-timer-packet-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(5, row.Length); string[] parts = row[0].Split(','); string mode = parts[0]; long[] a = parts.Skip(1).Select(N).ToArray();
            BombEffectTimerFields fields = new() { EndTime = BitConverter.UInt64BitsToDouble(0x7ff8000000001234), Flags = 0x80000003 };
            byte[] packet = new byte[256]; Array.Fill(packet, (byte)0xa5); Put(packet, 4, 50, 2); Put(packet, 6, 60, 2); Put(packet, 16, 3, 2); Put(packet, 18, 2); BinaryPrimitives.WriteUInt64LittleEndian(packet.AsSpan(8), BitConverter.DoubleToUInt64Bits(123.25));
            uint[] input = Members(105); List<string> effects = []; string result = "-";
            // 원문의 WORD 입력 패킷을 별도로 준비한다.
            for (int i = 0; i < input.Length; i++) Put(packet, 22 + 2 * i, input[i], 2);
            switch (mode)
            {
                case "C":
                    double now = new double[] { 0, 100.25, 1e12 }[(int)a[2]]; fields = new RawBombEffectTimer(pool, types, () => now, new()).Construct((int)a[1], input.AsSpan(0, (int)a[0]), (uint)a[3]); Assert.Equal("N:400", row[2]); break;
                case "W":
                    fields.Members.AddRange(Members((int)a[0])); result = RawBombTimerPacket.Write(fields, 50, 60, packet, unchecked((ushort)a[1]), unchecked((byte)a[2])).ToString(CultureInfo.InvariantCulture); break;
                case "R":
                    fields.Capacity = (uint)a[0]; Put(packet, 16, (uint)a[2], 2);
                    // 기존 목록은 제품 읽기 전에 입력하며 포화 판정은 재계산하지 않는다.
                    for (int i = 0; i < a[1]; i++) fields.Members.Add((uint)(900 + i));
                    if (a[4] != 0) { Put(packet, 8, 0x4321); Put(packet, 12, 0x7ff80000); }
                    // 반복 수신으로 포화 뒤 입력 소비도 확인한다.
                    for (int i = 0; i <= a[3]; i++) RawBombTimerPacket.Read(fields, packet);
                    break;
                case "A":
                    pool.RawSlot(50)[11] = (byte)a[0]; uint boss = (uint)a[1], kind = 57;
                    var hooks = new BombTimerReceiveHooks
                    {
                        // 복귀 진단이 원문 Form 상태를 바꾸는 명시 입력이다.
                        Assertion = value => { effects.Add($"D:{value}"); if (value == 0xcc && a[2] == 1) pool.RawSlot(50)[11] = 1; },
                        // 생성의 현재 종류와 이후 부착의 현재 종류를 구별한다.
                        Create = (type, x, y) => { effects.Add($"T:{type}"); effects.Add($"C:{x}:{y}"); fields.Capacity = 100; fields.Members.Clear(); if (a[2] == 2) kind = 58; return 1; },
                        // reader 중 바뀐 현재 부모/Form을 같은 버퍼에서 읽는다.
                        Read = (token, current) => { Assert.Equal(1u, token); if (a[2] == 3) { Put(packet, 4, 51, 2); Put(packet, 6, 70, 2); } RawBombTimerPacket.Read(fields, current.Span); },
                        Attach = (token, type, parent, form, flags) => { Assert.Equal(1u, token); effects.Add($"A:{type}:{parent}:{form}:{flags}"); },
                    };
                    RawBombTimerPacket.Receive(pool, () => boss, () => kind, packet, hooks); break;
                case "P":
                    uint[][] lists = [[], [60], [60, 127, 1], [1, 127, 60]];
                    // 상태 값도 별도 필터 없이 원문대로 공급한다.
                    foreach ((int sid, byte type) in new (int, byte)[] { (60, 130), (127, 131), (1, 132) }) { pool.RawSlot(sid)[10] = type; pool.RawSlot(sid)[11] = (byte)a[2]; }
                    if (a[1] == 1) pool.RawSlot(60)[10] = 131; if (a[1] == 2) pool.RawSlot(127)[10] = 130;
                    result = RawBombTimerPacket.Parent(pool, types, lists[(int)a[0]]).ToString(CultureInfo.InvariantCulture); break;
                default: Assert.Fail("원문 타이머 검사 모드 오류"); break;
            }
            string packed = fields.Capacity.ToString(CultureInfo.InvariantCulture) + "," + BitConverter.DoubleToUInt64Bits(fields.EndTime).ToString(CultureInfo.InvariantCulture) + "," + fields.Flags.ToString(CultureInfo.InvariantCulture) + string.Concat(fields.Members.Select(value => "," + value.ToString(CultureInfo.InvariantCulture)));
            Assert.Equal(row[1], result); if (mode != "C") Assert.Equal(row[2], effects.Count == 0 ? "-" : string.Join(';', effects)); Assert.Equal(row[3], packed); Assert.Equal(row[4], Convert.ToHexStringLower(packet)); count++;
        }
        Assert.Equal(602, count);
    }
    /// <summary>실제 경계/포화 뒤 짧은 입력도 거부하고 flags/접두 목록은 보존한다.</summary>
    [Fact]
    public void InvalidBoundsPreserveReachedPartialReads()
    {
        var fields = new BombEffectTimerFields { Members = [60] }; byte[] packet = new byte[23];
        Assert.Throws<ArgumentException>(() => RawBombTimerPacket.Write(fields, 50, 60, packet, 22)); Put(packet, 16, 1, 2); Put(packet, 18, 3);
        fields.Capacity = 1; fields.EndTime = 999; Assert.Throws<ArgumentException>(() => RawBombTimerPacket.Read(fields, packet)); Assert.Equal(3u, fields.Flags); Assert.Equal(999, fields.EndTime); Assert.Equal(new uint[] { 60 }, fields.Members);
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); Assert.Throws<ArgumentOutOfRangeException>(() => RawBombTimerPacket.Parent(pool, types, [0x80000000]));
        fields.Capacity = uint.MaxValue; Assert.Throws<ArgumentException>(() => RawBombTimerPacket.Read(fields, packet));
    }
}
