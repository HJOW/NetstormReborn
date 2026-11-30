using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 독립 원문4416행의 현재 목록/기한/전체 슬롯과 기본 생성12행을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 타이머 생성/Frame·기본 Process와 선택된 누락/재진입을 확인한다.</summary>
public sealed class RawBombEffectTimerTests
{
    /// <summary>signed 기한과 DWORD 상위 비트를 함께 읽는다.</summary>
    private static long N(string value) => long.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원문 형식으로 현재 필드의 저장 비트를 기록한다.</summary>
    private static string Packed(BombEffectTimerFields fields) => BitConverter.DoubleToUInt64Bits(fields.EndTime).ToString(CultureInfo.InvariantCulture) + "," + fields.Flags.ToString(CultureInfo.InvariantCulture) + string.Concat(fields.Members.Select(value => "," + value.ToString(CultureInfo.InvariantCulture)));
    /// <summary>현재188TYPE를 준비한다.</summary>
    private static OriginalTypeRecord[] Types() => Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
    /// <summary>독립 원문과 같은 네 열의 전체 결과를 확인한다.</summary>
    [Fact]
    public void Native4416FramesMatchCurrentEffectsAndAllSlots()
    {
        var pool = new RawSidPool(24000); var types = Types(); int count = 0;
        // 원본 입력의 명시 콜백 변형만 설치하며 만료/상태 결과를 계산하지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-effect-timer-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(4, row.Length); long[] a = row[0].Split(',').Select(N).ToArray(); Assert.Equal(8, a.Length);
            double now = 100.25; types[133].Flags2 = unchecked((uint)a[3]); types[136].Flags2 = unchecked((uint)a[3]) ^ 0x200000;
            // 비활성/예약 대상도 원문의 물리 입력 그대로 설치한다.
            foreach (int sid in new[] { 1, 60, 127 })
            {
                Span<byte> raw = pool.RawSlot(sid); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x12200000); raw[10] = unchecked((byte)a[4]); raw[11] = unchecked((byte)a[1]); raw[40] = unchecked((byte)a[2]);
            }
            uint[] items = a[7] switch { 1 => [60], 2 => [60, 127, 60], 3 => [60, 1, 127], _ => [] };
            BombEffectTimerFields fields = new(); List<string> effects = []; bool didU = false, didR = false, didG = false;
            var hooks = new BombEffectTimerHooks
            {
                // 첫 unpop이 목록을 바꿔도 이번 호출의 대상은 캡처한 번호다.
                Unpop = (target, flags) => { effects.Add($"U:{target}:{flags}"); if (!didU) { didU = true; if (a[6] == 3) fields.Members[0] = 127; } },
                // 첫 repop이 현재 기한/flags/상태를 바꾸는 원문 입력이다.
                Repop = (target, flags) => { effects.Add($"R:{target}:{flags}"); if (!didR) { didR = true; if (a[6] == 1) fields.EndTime = 1000.25; if (a[6] == 2) { fields.Flags = 3; pool.RawSlot(target)[40] = 48; } } },
                // 은신 갱신 뒤의 현재 종류/죽음도 마비 처리에서 원문처럼 읽는다.
                Refresh = target => { effects.Add($"G:{target}"); if (!didG) { didG = true; if (a[6] == 4) pool.RawSlot(target)[10] = 136; if (a[6] == 5) pool.RawSlot(target)[11] |= 2; } },
                Fence = target => effects.Add($"F:{target}"),
            };
            var logic = new RawBombEffectTimer(pool, types, () => now, hooks); fields = logic.Construct(a[5] == 2 ? 0 : unchecked((int)a[5]), items, unchecked((uint)a[0]));
            if (a[5] == 2) fields.EndTime = BitConverter.UInt64BitsToDouble(0x7ff8000000000000);
            logic.Frame(fields, () => effects.Add("K:0"));
            Assert.Equal(row[1], effects.Count == 0 ? "-" : string.Join(';', effects)); Assert.Equal(row[2], Packed(fields));
            Assert.Equal(row[3], string.Concat(new[] { 1, 60, 127 }.Select(sid => Convert.ToHexStringLower(pool.Slot(sid))))); count++;
        }
        Assert.Equal(4416, count);
    }
    /// <summary>기본 cdecl은 Init/시각 조회/부착 없이 원문 필드와 미작성 heap flags를 보존한다.</summary>
    [Fact]
    public void Native12DefaultConstructorsKeepZeroDeadlineAndHeapFlags()
    {
        var pool = new RawSidPool(24000); var types = Types(); int count = 0;
        // 원문40BYTE에서 포인터와 구별한 의미 필드만 대조한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "bomb-timer-constructor-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(5, row.Length); byte[] native = Convert.FromHexString(row[3]); Assert.Equal(40, native.Length);
            uint fill = uint.Parse(row[0], CultureInfo.InvariantCulture), flags = unchecked(fill * 0x01010101u); double now = BitConverter.UInt64BitsToDouble(ulong.Parse(row[2], CultureInfo.InvariantCulture)); int reads = 0;
            uint free = pool.FreeCount; var process = new BombEffectTimerProcess(pool, types, () => { reads++; return now; }, new(), flags);
            Assert.Equal(0, reads); Assert.Equal(free, pool.FreeCount); Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(4)), (uint)process.Form()); Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(8)), (uint)process.Parent());
            Assert.Empty(process.Fields.Members); Assert.True(process.Fields.Members.Capacity >= 100); Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(16)), process.Fields.Capacity);
            Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(20)), (uint)process.Fields.Members.Count); Assert.Equal(BinaryPrimitives.ReadUInt64LittleEndian(native.AsSpan(24)), BitConverter.DoubleToUInt64Bits(process.Fields.EndTime)); Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(native.AsSpan(32)), process.Fields.Flags);
            byte[] untouched = Convert.FromHexString(row[4]); Assert.Equal(400, untouched.Length); Assert.All(untouched, value => Assert.Equal(0xd7, value));
            now = 99999.5; Assert.Equal(0, process.Fields.EndTime); Assert.Equal(flags, process.Fields.Flags); Assert.Equal(0, reads); process.Notify(1, 2, 3); count++;
        }
        Assert.Equal(12, count);
    }
    /// <summary>미도달 장치는 생략하며 범위/선택 누락은 실패하고 원문 접두 상태를 보존한다.</summary>
    [Fact]
    public void SelectedMissingHooksAndLiveClockKeepPartialEffects()
    {
        var pool = new RawSidPool(24000); var types = Types(); double now = 0;
        var hooks = new BombEffectTimerHooks(); var logic = new RawBombEffectTimer(pool, types, () => now, hooks); var empty = logic.Construct(1, [], 0); logic.Frame(empty, null);
        now = 1; Assert.Throws<InvalidOperationException>(() => logic.Frame(empty, null));
        var invalid = logic.Construct(1, [0x80000000], 0); Assert.Throws<ArgumentOutOfRangeException>(() => logic.Frame(invalid, null));
        pool.RawSlot(60).Clear(); pool.RawSlot(60)[10] = 133; pool.RawSlot(60)[40] = 0x30;
        var fields = logic.Construct(0, [60], 3); Assert.Throws<InvalidOperationException>(() => logic.Frame(fields, null));
        hooks.Unpop = (_, _) => now = 10; hooks.Repop = (_, _) => { }; Assert.Throws<InvalidOperationException>(() => logic.Frame(fields, null)); Assert.Equal(0x20, pool.Slot(60)[40]);
        var detached = new BombEffectTimerProcess(pool, types, () => now, new()); Assert.Throws<InvalidOperationException>(() => detached.RunFrame());
    }
    /// <summary>같은 실제 Host가57을 부착하고 유일한 필드/패킷을 공유하며 만료 때 Form/Kernel을 반납한다.</summary>
    [Fact]
    public void ActualHostOwnsSingleTimerAndReleasesItAtDeadline()
    {
        var pool = new RawSidPool(32768); var types = Types(); types[2].ConstructorAddress = OriginalConstructors.Address(OriginalEdition.Patch1078, 2);
        var kernel = new Kernel(8); var state = new SquidProcessState(); var destroy = new RawSquidDestroy(pool, new RawUnpop(pool, new RawSquidHash(), new byte[65536]), types);
        List<SquidDestroyEvent> effects = []; var host = new SquidProcessHost(pool, types, kernel, destroy, state, null, new() { Emit = effect => effects.Add(effect), Selected = () => 0 });
        int parent = pool.Allocate(SidAllocation.Client); pool.RawSlot(parent).Clear(); pool.RawSlot(parent)[10] = 70; double now = 10;
        var process = new BombEffectTimerProcess(pool, types, () => now, 1, [], 0, new()); Assert.Same(process, host.Attach(process, 57, parent, 0x50)); int form = process.Form(); uint free = pool.FreeCount;
        Assert.Equal(1, kernel.Size()); Assert.Same(process, host.FromForm(form)); process.Fields.Members.Add(60); byte[] packet = new byte[24];
        Assert.Equal(24u, process.WritePacket(packet, 99)); Assert.Equal((ushort)form, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4))); Assert.Equal((ushort)parent, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(6)));
        process.ReadPacket(packet); Assert.Equal(new uint[] { 60, 60 }, process.Fields.Members); process.RunFrame(); Assert.Equal(1, kernel.Size());
        now = 11; process.RunFrame(); Assert.Equal(0, kernel.Size()); Assert.Equal(free + 1, pool.FreeCount); Assert.NotEqual(0, pool.Slot(form)[11] & 1); Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(parent)[6..]));
    }
    /// <summary>실제 미부착 예약은 같은 필드/100칸 목록을 보존하고 생성 시점의 현재 시각만 읽는다.</summary>
    [Fact]
    public void ReservedProcessInitializesSameFieldsAndListAtCurrentTime()
    {
        var pool = new RawSidPool(24000); double now = 7; int reads = 0; var process = new BombEffectTimerProcess(pool, Types(), () => { reads++; return now; }, new());
        BombEffectTimerFields fields = process.Fields; List<uint> members = fields.Members; Assert.Equal(0, reads); now = 14.5; process.InitializeReserved(-3, [60, 60, 62], 2);
        Assert.Same(fields, process.Fields); Assert.Same(members, fields.Members); Assert.Equal(new uint[] { 60, 60, 62 }, fields.Members); Assert.Equal(11.5, fields.EndTime); Assert.Equal(2u, fields.Flags); Assert.Equal(100u, fields.Capacity); Assert.Equal(1, reads); Assert.Equal(0, process.Form());
    }
}
