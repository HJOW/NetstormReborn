using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 원문580입력/전체50BYTE와 선택된 효과 이후의 부분 쓰기를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>PATCH buried 최초 후처리의 원문 순서와 현재 공유 값 계약이다.</summary>
public sealed class RawBuriedPostPopTests
{
    /// <summary>원본 DWORD 입력을 읽는다.</summary>
    private static uint N(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>현재 실제 DWORD를 낮은 BYTE부터 쓴다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    /// <summary>580행의 현재 권한/로딩/확보 변경과 전체 객체·순서를 원문 관측에 대조한다.</summary>
    [Fact]
    public void Native580InputsPreserveWholeObjectAndEffects()
    {
        var pool = new RawSidPool(24000); int rows = 0;
        // 입력만 공급하고 기대 객체/효과는 독립 원문 관측 파일에서 읽는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "buried-postpop-x86.tsv")).Skip(1))
        {
            string[] row = line.Split('\t'); Assert.Equal(5, row.Length); uint[] input = row[0].Split(',').Select(N).ToArray(); bool boss = input[0] != 0; uint loading = input[1], allocations = 0; List<string> trace = [];
            Span<byte> raw = pool.RawSlot(50); raw.Fill(0xa5); Put(raw, 0, 0x50a748); raw[10] = 112; raw[11] = 0; raw[34] = 1; raw[40] = 0; BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], (ushort)input[4]);
            var body = new RawBuriedPostPop(pool, () => boss, () => loading, new()
            {
                ChooseType = tier => { trace.Add($"Choose,{tier}"); if (input[6] == 3) { boss = false; loading = 1; } return input[5]; },
                ReserveRegular = () => { trace.Add("Reserve,40"); bool success = ((input[3] >> (int)allocations) & 1) != 0; allocations++; if (input[6] == 1 && allocations == 1) BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(50)[12..], 0xbeef); return success; },
                AddRegular = (sid, ev, delay) => { trace.Add($"Regular,{ev},{sid},{BitConverter.SingleToUInt32Bits(delay)}"); if (input[6] == 2 && ev == 0) loading = 1; },
                Base = (sid, flags) => { trace.Add($"Base,{flags}"); if (input[6] == 4) BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(sid)[12..], 0x7777); },
            });
            Assert.True(body.Handles(50)); body.PostPop(50, input[2]); Assert.Equal(row[1], Convert.ToHexString(pool.Slot(50)).ToLowerInvariant()); Assert.Equal(N(row[2]) != 0, boss); Assert.Equal(N(row[3]), loading); Assert.Equal(row[4], string.Join(';', trace)); rows++;
        }
        Assert.Equal(580, rows);
    }
    /// <summary>추첨의 수명/TYPE 변경 뒤 낮은 WORD를 먼저 저장하고 현재 Bridge에만 통지한다.</summary>
    [Fact]
    public void CurrentBridgeAndPartialFailureFollowQaWrite()
    {
        var pool = new RawSidPool(24000); Put(pool.RawSlot(50), 0, 0x50a748); uint bridge = 82; int reserves = 0; List<string> calls = [];
        var hooks = new BuriedPostPopHooks
        {
            ChooseType = tier => { Assert.Equal(5u, tier); calls.Add("choose"); pool.RawSlot(50)[10] = 74; pool.RawSlot(50)[11] = 1; bridge = 74; return 0x12345678; },
            NotifySurface = sid => { Assert.Equal(0x5678, BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(sid)[12..])); calls.Add("notify"); pool.RawSlot(sid)[10] = 255; },
            ReserveRegular = () => { reserves++; return false; }, Base = (_, _) => calls.Add("base"),
        };
        var body = new RawBuriedPostPop(pool, () => true, () => 0, hooks, () => bridge); body.PostPop(50, 1); Assert.Equal(["choose", "notify", "base"], calls); Assert.Equal(2, reserves);
        hooks.NotifySurface = null; var missing = new RawBuriedPostPop(pool, () => true, () => 0, hooks, () => bridge); reserves = 0; Assert.Throws<InvalidOperationException>(() => missing.PostPop(50, 1)); Assert.Equal(0, reserves); Assert.Equal(0x5678, BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(50)[12..]));
        bridge = 74 + 256; reserves = 0; hooks.ChooseType = _ => 0x12345678;
        new RawBuriedPostPop(pool, () => true, () => 0, hooks, () => bridge).PostPop(50, 1); Assert.Equal(2, reserves);
    }
    /// <summary>명시 Validate를 실제 몸체 앞에 끼우지 않고 미선택 장치와 QA 범위 검사를 생략한다.</summary>
    [Fact]
    public void ExplicitValidationAndPhysicalQaReadStaySeparate()
    {
        var pool = new RawSidPool(24000); int bases = 0; var body = new RawBuriedPostPop(pool, () => throw new IOException(), () => throw new IOException(), new() { ValidateBase = (_, _, _) => throw new IOException("명시 검사"), Base = (_, _) => bases++ });
        Put(pool.RawSlot(50), 0, 0x50a748); BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(50)[12..], 65535); Assert.Throws<IOException>(() => body.Validate(50, 0)); body.PostPop(50, 0); Assert.Equal(1, bases); Put(pool.RawSlot(50), 0, 0); Assert.False(body.Handles(50)); Assert.Throws<ArgumentException>(() => body.Validate(50, 0)); body.PostPop(50, 2); Assert.Equal(2, bases); Assert.ThrowsAny<ArgumentException>(() => body.PostPop(24000, 0)); Assert.Equal(2, bases);
    }
    /// <summary>첫 확보 실패 뒤 두 번째 생성과 성공한 확보 뒤 생성 누락의 부분 효과를 구분한다.</summary>
    [Fact]
    public void IndependentReservationsKeepSelectedFailures()
    {
        var pool = new RawSidPool(24000); int allocations = 0, bases = 0; List<uint> events = []; var hooks = new BuriedPostPopHooks { ReserveRegular = () => ++allocations == 2, AddRegular = (sid, ev, payload) => { Assert.Equal(50, sid); Assert.Equal(0x3c23d70au, BitConverter.SingleToUInt32Bits(payload)); events.Add(ev); }, Base = (_, _) => bases++ };
        new RawBuriedPostPop(pool, () => false, () => 0, hooks).PostPop(50, 1); Assert.Equal([1u], events); Assert.Equal(2, allocations); Assert.Equal(1, bases);
        hooks.ReserveRegular = () => { allocations++; return true; }; hooks.AddRegular = null; allocations = 0; Assert.Throws<InvalidOperationException>(() => new RawBuriedPostPop(pool, () => false, () => 0, hooks).PostPop(50, 1)); Assert.Equal(1, allocations); Assert.Equal(1, bases);
    }
}
