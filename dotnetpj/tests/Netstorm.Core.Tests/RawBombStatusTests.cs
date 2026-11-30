using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 상태 주문 원문612행의 전체 슬롯·대상 자격·가상 효과·typed 송신 마무리를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 은신/마비·동맹·재진입/지연 쓰기와 Wind 적용 경계를 확인한다.</summary>
public sealed class RawBombStatusTests
{
    /// <summary>현재188TYPE의 입력 표를 준비한다.</summary>
    private static OriginalTypeRecord[] Types() => Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
    /// <summary>원문 비정렬 DWORD/WORD를 쓴다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], unchecked((ushort)value));
        else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>원문 다섯 열의 반환·순서·전체 raw/패킷을 기대값 변경 없이 대조한다.</summary>
    [Fact]
    public void Native612InputsMatchCurrentStateAndFullPackets()
    {
        var pool = new RawSidPool(24000); var types = Types(); int count = 0;
        // 같은 명시 슬롯/전역/외부 변경만 원문처럼 공급한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-status-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(5, row.Length); string[] input = row[0].Split(','); string mode = input[0]; uint[] a = input.Skip(1).Select(value => uint.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            uint[] alliances = new uint[81]; alliances[11] = a[5];
            // 원문 owner/표와 물리 입력만 설치한다.
            foreach (int sid in new[] { 50, 60 }) { Span<byte> raw = pool.RawSlot(sid); raw.Clear(); Put(raw, 0, 0x12200000); raw[34] = sid == 50 ? (byte)1 : (byte)2; }
            Put(pool.RawSlot(50), 12, a[4] != 0 ? 60u : 0, 2); pool.RawSlot(60)[10] = unchecked((byte)a[0]); pool.RawSlot(60)[11] = unchecked((byte)a[2]); pool.RawSlot(60)[40] = unchecked((byte)a[3]);
            // 현재 TYPE 변경 뒤 읽는 genus도 같은 원문 표를 사용한다.
            foreach (OriginalTypeRecord type in types) type.Flags2 = a[1]; types[136].Flags2 ^= 0x200000;
            var state = new BombStatusState { Alliances = alliances }; List<string> effects = []; string result = "-";
            // 선택된 효과 뒤의 명시 TYPE/전역/상태 변경만 공급한다.
            void Mutation() { if (a[6] == 1) pool.RawSlot(60)[10] = 136; if (a[6] == 2) state.Flare = 107; if (a[6] == 3) pool.RawSlot(60)[11] = 7; }
            var hooks = new BombStatusHooks
            {
                Refresh = sid => { effects.Add($"R:{sid}"); Mutation(); },
                Unpop = (sid, flags) => { effects.Add($"U:{sid}:{flags}"); Mutation(); },
                Repop = (sid, flags) => { effects.Add($"P:{sid}:{flags}"); Mutation(); },
                Fence = sid => { effects.Add($"F:{sid}"); if (a[6] == 1) state.Flare = 107; },
                Flare = (sid, n, ev, kind, direction) => effects.Add($"L:{sid}:{n}:{ev}:{kind}:{direction}"),
            };
            byte[] packet = new byte[32]; Array.Fill(packet, (byte)0xa5);
            if (mode == "H") { Put(packet, 16, a[0], 2); RawBombTimerPacket.FinalizePacket(packet, a[1] != 0); }
            else
            {
                Put(pool.RawSlot(50), 0, mode == "I" || mode == "i" ? 0x502510u : 0x502ff8u); var body = new RawBombStatus(pool, types, state, hooks);
                if (mode == "i" || mode == "p") result = body.MayTarget(50, 60) ? "1" : "0"; else body.Apply(50, 60);
                Put(pool.RawSlot(50), 0, 0x12200000);
            }
            string expected = mode == "i" || mode == "p" ? (uint.Parse(row[1], CultureInfo.InvariantCulture) != 0 ? "1" : "0") : row[1];
            Assert.Equal(expected, result); Assert.Equal(row[2], effects.Count == 0 ? "-" : string.Join(';', effects)); Assert.Equal(row[3], Convert.ToHexStringLower(pool.Slot(50)) + Convert.ToHexStringLower(pool.Slot(60))); Assert.Equal(row[4], Convert.ToHexStringLower(packet)); count++;
        }
        Assert.Equal(612, count);
    }
    /// <summary>Wind의 실제 공통 적용/별도 자격과 선택된 누락/동맹/선행 상태 쓰기를 확인한다.</summary>
    [Fact]
    public void WindApplicationAndSelectedMissingEffectsKeepOriginalBoundaries()
    {
        var pool = new RawSidPool(24000); var types = Types(); pool.RawSlot(50).Clear(); pool.RawSlot(60).Clear(); pool.RawSlot(60)[10] = 70; Put(pool.RawSlot(50), 0, 0x502e68);
        var state = new BombStatusState(); var hooks = new BombStatusHooks(); var body = new RawBombStatus(pool, types, state, hooks);
        Assert.Throws<ArgumentException>(() => body.MayTarget(50, 60)); Assert.Throws<InvalidOperationException>(() => body.Apply(50, 60)); Assert.Equal(0x10, pool.Slot(60)[40]);
        int refresh = 0; hooks.Refresh = _ => refresh++; body.Apply(50, 60); Assert.Equal(1, refresh); Put(pool.RawSlot(50), 0, 0x502f30); body.Apply(50, 60); Assert.Equal(2, refresh);
        Put(pool.RawSlot(50), 0, 0x502ff8); pool.RawSlot(60)[10] = 158; Assert.Throws<ArgumentOutOfRangeException>(() => body.Apply(50, 60));
        uint[] alliances = new uint[81]; alliances[0] = 1; state.Alliances = alliances; byte before = pool.Slot(60)[40]; body.Apply(50, 60); Assert.Equal(before, pool.Slot(60)[40]);
        RawBombTimerPacket.FinalizePacket(Span<byte>.Empty, false); byte[] packet = new byte[18]; Put(packet, 16, 65535, 2); Assert.Throws<InvalidOperationException>(() => RawBombTimerPacket.FinalizePacket(packet, true)); Assert.Throws<ArgumentException>(() => RawBombTimerPacket.FinalizePacket(new byte[17], true));
    }
}
