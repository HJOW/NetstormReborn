using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using static Netstorm.Core.Tests.RawPathProcessTests;

// 실제 원본 회피 관측의 입력·사건 순서·슬롯 변경을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>네 방향·주변 후보·진단과 현재 경로의 원본 관측을 검증한다.</summary>
public sealed class RawCarrierEscapeTests
{
    /// <summary>관측 입력의 각 DWORD와 마지막 QWORD를 축소하지 않고 읽는다.</summary>
    private static ulong[] Numbers(string text) => text.Split(',').Select(value => ulong.Parse(value, CultureInfo.InvariantCulture)).ToArray();
    /// <summary>같은 실제 풀의 지정 슬롯을 관측용으로 빌린다.</summary>
    private static Span<byte> Slot(RawSidPool pool, int sid) => pool.PhysicalMemory.Span.Slice(sid * pool.SlotStride, pool.SlotStride);
    /// <summary>지정 슬롯의 위치 DWORD 비트만 쓴다.</summary>
    private static void Set(RawSidPool pool, int sid, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(Slot(pool, sid)[offset..], value);
    /// <summary>현재 float를 원본 사건 DWORD로 표현한다.</summary>
    private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>원본 관측기와 같은 입력 경로만 임시 BFS에 채운다.</summary>
    private static void Route(RawPathRuntime output, uint mode, int which, uint mask)
    {
        if ((mask & (1u << (which - 60))) == 0) return;
        float[][] lengths = [[2, 4], [2, 2], [4, 2], [.125f, .25f]];
        output.SetPath([new(0, 0), new(lengths[mode][which - 60], 0)], [0, 0]);
    }

    /// <summary>독립 x86 원본 1,807행의 결과·하위 호출·현재 물리를 비교한다.</summary>
    [Fact]
    public void OriginalEscapeObservationsPreserveCurrentEffects()
    {
        var pool = new RawSidPool(24000, false); int count = 0;
        // 원본 행의 입력만 설치하고 기대 결과는 검사에만 사용한다.
        foreach (string[] row in Rows("carrier-escape-x86.tsv"))
        {
            Assert.Equal(9, row.Length); ulong[] input = Numbers(row[0]); Assert.Equal(20, input.Length);
            // 관측 입력의 index번째 값을 DWORD로 읽는다.
            uint D(int index) => unchecked((uint)input[index]);
            pool.PhysicalMemory.Span[..0x10000].Fill(0xa5); var hash = new RawSquidHash();
            var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            int[][] scenes = [[], [60], [60, 61], [61, 60]]; int[] scene = scenes[D(10)];
            // 부모와 후보의 raw 필드만 원본 관측 입력으로 초기화한다.
            foreach (int sid in new[] { 50, 60, 61 })
            {
                Span<byte> raw = Slot(pool, sid); raw[10] = (byte)(sid == 50 ? D(6) : (sid == 60 ? 70u : 71u)); raw[11] = 0; raw[40] = 0; raw[33] = 1;
                Put(raw, 14, sid == 50 ? D(16) : Bits(sid == 60 ? 22.25f : 22.75f)); Put(raw, 18, sid == 50 ? D(17) : Bits(22.5f));
                BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], 0);
            }
            // 같은 버킷의 원본 종속 순서와 마지막 0을 재구성한다.
            for (int index = 0; index < scene.Length; index++) BinaryPrimitives.WriteUInt16LittleEndian(Slot(pool, scene[index])[4..], (ushort)(index + 1 < scene.Length ? scene[index + 1] : 0));
            if (scene.Length != 0) hash.Bucket(1, 22.25f, 22.5f) = (ushort)scene[0];
            types[70].FootX = types[70].FootY = types[71].FootX = types[71].FootY = 1;
            types[70].Flags1 = (D(11) & 1) != 0 ? 0x800u : 0; types[71].Flags1 = (D(11) & 2) != 0 ? 0x800u : 0;
            // 부모로 선택될 수 있는 네 TYPE의 현재 분류를 입력 그대로 둔다.
            foreach (int kind in new[] { 133, 137, 135, 158 }) types[kind].Flags2 = D(5);
            byte[] spots = Enumerable.Repeat((byte)(D(7) != 0 ? 16 : 0), 65536).ToArray(); double now = BitConverter.UInt64BitsToDouble(input[19]); bool checking = D(4) != 0;
            RawPathRuntime? old = new(OriginalEdition.Patch1078) { MoveAwayDepth = unchecked((int)D(2)) };
            var fresh = new RawPathRuntime(OriginalEdition.Patch1078) { MoveAwayDepth = 12345 }; uint starts = 0; int active = 0; bool deleted = false;
            var events = new List<string>();
            // 하위 효과의 인자 비트를 원본 관측 순서로 기록한다.
            void Emit(string name, params uint[] args) => events.Add(name + ":" + string.Join(':', args));
            var hooks = new CarrierEscapeHooks
            {
                Path = sid => { Emit("P", (uint)sid); if (D(15) == 1) { Set(pool, 50, 14, Bits(25.25f)); Set(pool, 50, 18, Bits(26.25f)); old!.MoveAwayDepth = 1; } return D(3) != 0 ? old : null; },
                Random = (low, high) => { Emit("R", (uint)low, (uint)high); if (D(15) == 2) { Set(pool, 50, 14, Bits(1)); Set(pool, 50, 18, Bits(2)); } return unchecked((int)D(9)); },
                Start = (sid, point) =>
                {
                    starts++; Emit("S", (uint)sid, Bits(point.X), Bits(point.Y));
                    if (D(15) == 3) { Set(pool, 50, 14, Bits(42.25f)); Set(pool, 50, 18, Bits(43.5f)); checking = false; }
                    if (D(3) != 0 && old is not null) { old = null; deleted = true; }
                    return D(8) != 0 && starts == D(8) ? fresh : null;
                },
                Scan = area => Emit("F", unchecked((uint)area.Left), unchecked((uint)area.Top), unchecked((uint)area.Right), unchecked((uint)area.Bottom)),
                Blocker = point =>
                {
                    Emit("O", Bits(point.X), Bits(point.Y)); active = 0;
                    // 현재 후보의 좌표가 관측기의 어느 입력인지 구별한다.
                    foreach (int sid in new[] { 60, 61 }) if (Get(Slot(pool, sid), 14) == Bits(point.X) && Get(Slot(pool, sid), 18) == Bits(point.Y)) { active = sid; break; }
                    if (active == 0) throw new InvalidOperationException("회피 검사 후보 좌표 입력 불일치");
                    if (D(15) == 4) { Slot(pool, 50)[10] = 137; Set(pool, active, 18, Bits(23.5f)); }
                    return (D(12) & (1u << (active - 60))) != 0 ? 70 : 0;
                },
                Search = (output, sid, source, destination, flags) =>
                {
                    Assert.Equal(50, sid); Emit("B", Bits(source.X), Bits(source.Y), Bits(destination.X), Bits(destination.Y), flags); Assert.Equal(0, output.Count);
                    Route(output, D(14), active, D(13));
                    if (D(15) == 5) { now = 1000.25; Slot(pool, 50)[10] = 135; }
                    if (D(15) is 6 or 8) { Set(pool, active, 14, Bits(D(15) == 6 ? 23f : 0f)); Set(pool, active, 18, Bits(23f)); }
                },
                Movement = sid => (Slot(pool, sid)[10] == 135 ? 3.25f : BitConverter.UInt32BitsToSingle(D(18)), 90),
                Valid = point => point.X > 0 && point.X < 256 && point.Y > 0 && point.Y < 256,
                Assertion = line => { Emit("A", line); if (D(15) is 7 or 9) old!.MoveAwayDepth = 0; if (D(15) == 7) checking = false; },
            };
            var escape = new RawCarrierEscape(pool, hash, types, spots, () => now, new RawCheckingFlag(() => checking), new uint[] { 137, 156, 135, 187 }, new(), hooks);
            Assert.Same(pool, escape.Pool); uint result = escape.Run(50, BitConverter.UInt32BitsToSingle(D(0)), D(1));
            string state = string.Join(',', unchecked((uint)fresh.MoveAwayDepth), deleted ? 1 : 0, checking ? 1 : 0, BitConverter.DoubleToUInt64Bits(now));
            string raws = string.Join(',', new[] { 50, 60, 61 }.Select(sid => Convert.ToHexString(Slot(pool, sid)).ToLowerInvariant()));
            Assert.True(result.ToString(CultureInfo.InvariantCulture) == row[1] && string.Join(';', events) == row[2] && state == row[3] && raws == row[4], $"입력 {row[0]} / 실제 {result} {string.Join(';', events)} {state} {raws}");
            count++;
        }
        Assert.Equal(1807, count);
    }

    /// <summary>비행 단위 거리는 미선택 경계를 요구하지 않고 CD와 누락된 실제 하위를 거부한다.</summary>
    [Fact]
    public void EditionAndReachedDependenciesAreChecked()
    {
        var pool = new RawSidPool(24000, false); var hash = new RawSquidHash(); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        Slot(pool, 50)[10] = 133; Set(pool, 50, 14, Bits(20)); Set(pool, 50, 18, Bits(21)); types[133].Flags2 = 0x20000;
        var hooks = new CarrierEscapeHooks { Path = _ => null }; var escape = new RawCarrierEscape(pool, hash, types, new byte[65536], () => 0, new(), new uint[] { 137, 156, 135, 187 }, new(), hooks);
        Assert.Equal(1000u, escape.Run(50, 1, 0)); types[133].Flags2 = 0x10000; Assert.Throws<InvalidOperationException>(() => escape.Run(50, 1, 0));
        var cd = new RawSidPool(24000, false, edition: OriginalEdition.Cd1072); Assert.Throws<ArgumentException>(() => new RawCarrierEscape(cd, hash, types, new byte[65536], () => 0, new(), new uint[] { 137, 156, 135, 187 }, new(), hooks));
    }
}
