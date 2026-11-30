using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 독립 원문300입력의 전체80BYTE와 실제 Host/Kernel 부착을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>Wind 세 주문의 현재 생성 한도·상태/시각·운반체 재조회와 실패 접두다.</summary>
public sealed class RawWindSpellTests
{
    /// <summary>원문 세 가상 표의 순서다.</summary>
    private static readonly uint[] Tables = [0x5025d8, 0x502e68, 0x502f30];
    /// <summary>원문 DWORD/WORD 입력만 기록한다.</summary>
    private static void Put(Span<byte> raw, int at, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[at..], unchecked((ushort)value)); else BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value);
    }
    /// <summary>CPP 독립 입력의 음수 signed spawns도 읽는다.</summary>
    private static int N(string text) => int.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>독립 원문300개 생성/부착 기록과 전체80BYTE가 일치한다.</summary>
    [Fact]
    public void Native300InputsMatchAllVariantsAndFullImages()
    {
        int rows = 0;
        // 동결4열의 기대값은 새 제품으로 재생성하지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "wind-spell-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(4, row.Length); int[] input = row[0].Split(',').Select(N).ToArray();
            int variant = input[0], mutation = input[4]; bool server = input[1] != 0; double now = 100; int[] counts = Enumerable.Repeat(input[3], 188).ToArray(); var state = new WindSpellState(counts, new() { Value = 59 });
            var pool = new RawSidPool(24000); pool.RawSlot(50).Clear(); Put(pool.RawSlot(50), 0, Tables[variant]); Put(pool.RawSlot(50), 12, 60, 2); List<string> events = [], images = [];
            var hooks = new WindSpellHooks
            {
                Exists = (parent, type) => { events.Add(FormattableString.Invariant($"F:{parent}:{type}:0:0")); if (mutation == 1) Put(pool.RawSlot(50), 12, 61, 2); return input[2] != 0; },
                Allocate = () => { events.Add("N:80"); var fields = new WindAviaryProcessFields(0xa5); if (mutation == 2) { server = false; state.ProcessType.Value = 60; now = 101.25; } return fields; },
                Attach = (fields, parent, type, flags) =>
                {
                    events.Add(FormattableString.Invariant($"A:{type}:{parent}:0:{flags}")); images.Add(Convert.ToHexStringLower(fields.Bytes));
                    if (mutation == 3) counts[171 + variant] = 1; if (mutation == 4) { Put(pool.RawSlot(50), 12, 62, 2); state.ProcessType.Value = 60; }
                },
            };
            var body = new RawWindSpell(pool, () => server, () => now, state, hooks); Assert.Same(pool, body.Pool); Assert.Equal(row[1] == "1", body.MayTarget(50));
            Assert.Equal(row[2], events.Count == 0 ? "-" : string.Join(';', events)); Assert.Equal(row[3], images.Count == 0 ? "-" : string.Join(',', images)); rows++;
        }
        Assert.Equal(300, rows);
    }
    /// <summary>선택되지 않은 장치/시각을 읽지 않고 확보 실패/부착 실패의 접두를 보존한다.</summary>
    [Fact]
    public void LazyGuardsAndAllocationFailuresKeepTheirPrefixes()
    {
        var pool = new RawSidPool(24000); Put(pool.RawSlot(50), 0, Tables[0]); Put(pool.RawSlot(50), 12, 60, 2); int[] counts = new int[188]; counts[171] = 1; var state = new WindSpellState(counts, new() { Value = 59 }); int timeReads = 0, allocations = 0;
        var hooks = new WindSpellHooks(); var body = new RawWindSpell(pool, () => false, () => throw new InvalidOperationException("미도달 시각"), state, hooks); Assert.False(body.MayTarget(50));
        body = new(pool, () => true, () => { timeReads++; return 99; }, state, hooks); Assert.Throws<InvalidOperationException>(() => body.MayTarget(50)); hooks.Exists = (_, _) => true; Assert.False(body.MayTarget(50)); Assert.Equal(0, timeReads);
        hooks.Exists = (_, _) => false; hooks.Allocate = () => { allocations++; return null; }; Assert.Throws<OutOfMemoryException>(() => body.MayTarget(50)); Assert.Equal(1, allocations); Assert.Equal(0, timeReads);
        WindAviaryProcessFields? captured = null; hooks.Allocate = () => captured = new(0xa5); Assert.Throws<InvalidOperationException>(() => body.MayTarget(50)); Assert.Equal(1, timeReads); Assert.NotNull(captured); Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(captured.Bytes.AsSpan(68))); Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(captured.Bytes.AsSpan(72))); Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(captured.Bytes.AsSpan(24)));
        Put(pool.RawSlot(50), 0, 0); Assert.Throws<ArgumentException>(() => new RawWindSpell(pool, () => false, () => 0, state, hooks).MayTarget(50));
    }
    /// <summary>선택TYPE는 고정하고 확보 뒤 한도/현재 서버·시각·역할/QA를 다시 읽는다.</summary>
    [Fact]
    public void CurrentCountAndConstructorGlobalsAreReadAfterAllocation()
    {
        var pool = new RawSidPool(24000); Put(pool.RawSlot(50), 0, Tables[1]); Put(pool.RawSlot(50), 12, 60, 2); int[] counts = new int[188]; counts[172] = 2; var role = new UIntBox { Value = 59 }; var state = new WindSpellState(counts, role);
        bool server = true; double now = 100; int attaches = 0; var hooks = new WindSpellHooks
        {
            Exists = (_, type) => { Assert.Equal(59u, type); return false; },
            Allocate = () => { server = false; now = 101.25; counts[172] = 1; state.Spells[1] = 173; counts[173] = 99; role.Value = 60; Put(pool.RawSlot(50), 12, 0x1234003d, 4); return new(0xa5); },
            Attach = (fields, parent, type, flags) => { attaches++; Assert.Equal(61, parent); Assert.Equal(60u, type); Assert.Equal(8u, flags); Assert.Equal(0xa5a5a5a5u, BinaryPrimitives.ReadUInt32LittleEndian(fields.Bytes.AsSpan(24))); Assert.Equal(0, BinaryPrimitives.ReadDoubleLittleEndian(fields.Bytes.AsSpan(16))); Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(fields.Bytes.AsSpan(68))); },
        };
        Assert.Same(role, state.ProcessType); Assert.Same(counts, state.Counts); Assert.False(new RawWindSpell(pool, () => server, () => now, state, hooks).MayTarget(50)); Assert.Equal(1, attaches);
    }
    /// <summary>새 생성 이미지를 실제 Wind Process/Host에 붙여 같은 Kernel에서 진행/반납한다.</summary>
    [Fact]
    public void ActualHostOwnsBothCreatedProcessesAndReleasesTheirForms()
    {
        var pool = new RawSidPool(24000, true); var types = Enumerable.Range(0, 188).Select(i => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(i) }).ToArray();
        // 실제 주문50/운반체60까지 Client 번호를 확보한다.
        for (int sid = 5; sid <= 60; sid++) Assert.Equal(sid, pool.Allocate(SidAllocation.Client));
        pool.RawSlot(50).Clear(); Put(pool.RawSlot(50), 0, Tables[0]); Put(pool.RawSlot(50), 12, 60, 2); pool.RawSlot(50)[10] = 171; pool.RawSlot(60).Clear(); pool.RawSlot(60)[10] = 133;
        var kernel = new Kernel(); var destroy = new RawSquidDestroy(pool, new RawUnpop(pool, new RawSquidHash(), new byte[65536]), types); byte[] packet = new byte[64]; List<int> sizes = [];
        var host = new SquidProcessHost(pool, types, kernel, destroy, new(), transmit: new() { WriteData = (process, changed) => Assert.IsType<WindAviaryProcess>(process).WritePacket(packet, changed), Transmit = size => sizes.Add(size) });
        var role = new UIntBox { Value = 59 }; var logic = new RawWindAviaryProcess(pool, new(() => false, () => true, () => true, () => 0, () => 100, role, new() { Value = 138 }, new() { Value = 139 }), new()); int[] counts = new int[188]; counts[171] = 2; List<WindAviaryProcess> owned = [];
        var hooks = new WindSpellHooks { Exists = (_, _) => false, Allocate = () => new(0xa5), Attach = (fields, parent, type, flags) => { var process = new WindAviaryProcess(logic, fields); Assert.Same(process, host.Attach(process, type, parent, flags)); owned.Add(process); } };
        try
        {
            Assert.False(new RawWindSpell(pool, () => true, () => 100, new(counts, role), hooks).MayTarget(50)); Assert.Equal(2, owned.Count); Assert.Equal(2, kernel.Size()); Assert.Equal(new[] { 45, 45 }, sizes);
            kernel.RunFrame();
            // 실제 상태기계가1→11→12로 진행하고 같은 Form/PID/운반체를 유지한다.
            for (int i = 0; i < owned.Count; i++) { var process = owned[i]; Assert.Same(process, host.FromForm(process.Form())); Assert.Equal(60, process.Parent()); Assert.Equal(59, pool.Slot(process.Form())[10]); Assert.Equal(12u, BinaryPrimitives.ReadUInt32LittleEndian(process.Fields.Bytes.AsSpan(24))); Assert.Equal(2, BinaryPrimitives.ReadInt32LittleEndian(process.Fields.Bytes.AsSpan(68))); Assert.Equal(i, BinaryPrimitives.ReadInt32LittleEndian(process.Fields.Bytes.AsSpan(72))); }
            int[] forms = owned.Select(process => process.Form()).ToArray();
            // 서버 삭제 패킷 장치가 없는 독립 Host에서 로컬 가상 Form 삭제로 실제 예약을 반납한다.
            foreach (var process in owned) host.Kill(process, 0x40);
            Assert.Equal(0, kernel.Size()); Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(60)[6..])); Assert.All(forms, form => Assert.Null(host.FromForm(form)));
        }
        finally { kernel.DrainOwnedForShutdown(); }
    }
}
