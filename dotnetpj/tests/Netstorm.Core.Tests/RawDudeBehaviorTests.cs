using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 제품 결과로 기대값을 만들지 않고 원문410입력의 두 정밀도 관측과 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>Dude 부모 반환·효과 순서·전체 population과 Native 현재 읽기를 검증한다.</summary>
public sealed class RawDudeBehaviorTests
{
    /// <summary>원문 DWORD를 문화권과 무관하게 읽는다.</summary>
    private static uint Number(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>원본 입력을 실제 풀50에 대입하고 두 독립 결과/순서/물리 꼬리를 모두 확인한다.</summary>
    [Fact]
    public void Original410InputsMatchBothPrecisionsAndLeaveParentUntouched()
    {
        var pool = new RawSidPool(24000, false); byte[] spots = new byte[65536]; int count = 0;
        // 같은 원문50 번호를 실제 client 할당으로 확보한다.
        for (int sid = 5; sid <= 50; sid++) Assert.Equal(sid, pool.Allocate(SidAllocation.Client));
        uint[][] patterns = [[50, 51, 50, 52, 99], [51, 52, 53, 54, 99], [50, 50, 50, 50, 99], [51, 50, 52, 50, 99]];
        // 모든 원문 행을 현재 슬롯/지도/목록 입력만으로 재생한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "dude-behavior-x86.tsv")))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue; string[] row = line.Split('\t'); Assert.Equal(3, row.Length); uint[] input = row[0].Split(',').Select(Number).ToArray(); Assert.Equal(6, input.Length);
            Span<byte> raw = pool.RawSlot(50); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x508cc8); raw[10] = 70; raw[11] = (byte)input[1]; BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], (ushort)input[2]); BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20.75f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 21.25f); raw[40] = (byte)(input[5] >> 8);
            Array.Fill(spots, (byte)(input[3] ^ 6)); spots[21 * 256 + 20] = (byte)input[3]; var population = new RawPostPopList { Entries = patterns[input[5] & 3].ToArray(), Count = 4 }; var trace = new List<string>();
            var checking = new RawCheckingFlag(); checking.Set(input[4]);
            var body = new RawDudeBehavior(pool, spots, new() { Checking = checking, Population = population }, new()
            {
                Task = (sid, task, delay) => trace.Add($"task:{sid}:{task}:{BitConverter.SingleToUInt32Bits(delay)}"),
                MovementType = type => { trace.Add($"type:{type}"); return 24; }, Find = (sid, type, index, remove) => { trace.Add($"lookup:{sid}:{type}:{index}:{(remove ? 1 : 0)}"); return 0; },
                Destroy = (sid, flags) => trace.Add($"destroy:{sid}:{flags}"), BasePostDestroy = (sid, flags) => trace.Add($"post:{sid}:{flags}"), Assertion = number => trace.Add($"assert:{number}"),
            });
            byte[] before = raw.ToArray(); string result = input[0] switch
            {
                0 => body.Halt(50).ToString(CultureInfo.InvariantCulture), 1 => body.CheckSpace(50) ? "1" : "0", 2 => body.Fall(50) ? "1" : "0", 3 => body.Arrival(50).ToString(CultureInfo.InvariantCulture), 4 => Post(body), _ => throw new InvalidOperationException("원문 Dude 부모 입력 종류 오류"),
            };
            result += $"|{(trace.Count == 0 ? "-" : string.Join(';', trace))}|{population.Count}|{string.Join(',', population.Entries)}";
            Assert.Equal(row[1], row[2]); Assert.Equal(row[1], result); Assert.Equal(before, pool.RawSlot(50).ToArray()); count++;
        }
        Assert.Equal(410, count);
    }
    /// <summary>반환값 없는 원문 Post의 표기와 실제 flags를 유지한다.</summary>
    private static string Post(RawDudeBehavior body) { body.PostDestroy(50, 0x12345678); return "-"; }
    /// <summary>Native 음수 count는 배열/용량을 읽지 않고 추가 TYPE/상태 검사 없이 공통 Post로 간다.</summary>
    [Fact]
    public void NativePostDestroySkipsTypedAndListPrevalidation()
    {
        var pool = new RawSidPool(24000, false); pool.RawSlot(50).Clear(); uint count = uint.MaxValue; int calls = 0;
        var population = new RawPostPopList(); population.BindCurrent(new()
        {
            Storage = () => throw new InvalidOperationException("음수 count에서 배열 읽기"), Capacity = () => throw new InvalidOperationException("음수 count에서 용량 읽기"), ReadCount = () => count, WriteCount = value => count = value,
        });
        var body = new RawDudeBehavior(pool, new byte[65536], new() { Population = population, Native = true }, new() { BasePostDestroy = (sid, flags) => { Assert.Equal(50, sid); Assert.Equal(7u, flags); Assert.Equal(uint.MaxValue, count); calls++; } });
        Assert.Same(pool, body.Pool); Assert.Same(population, body.Population); body.PostDestroy(50, 7); Assert.Equal(1, calls); Assert.Equal(uint.MaxValue, count);
    }
    /// <summary>task 효과 후 현재TYPE와 같은 지도/진단 변경을 실제 소비 위치에서 읽는다.</summary>
    [Fact]
    public void NativeTaskRereadsTypeAndArrivalReadsCurrentChecking()
    {
        var pool = new RawSidPool(24000, false); Span<byte> raw = pool.RawSlot(50); raw.Clear(); raw[10] = 70; BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 20); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 21); byte[] spots = new byte[65536]; Array.Fill(spots, (byte)6);
        var checking = new RawCheckingFlag(); var trace = new List<uint>(); var body = new RawDudeBehavior(pool, spots, new() { Checking = checking, Population = new(), Native = true }, new()
        {
            Task = (sid, task, delay) => { Assert.Equal(0, delay); trace.Add(task); pool.RawSlot(sid)[10] = 255; }, MovementType = type => { trace.Add(type); return 91; },
            Find = (sid, type, index, remove) => { Assert.Equal(50, sid); Assert.Equal(91u, type); Assert.Equal(0u, index); Assert.True(remove); return 0; }, Assertion = trace.Add, Destroy = (sid, flags) => { Assert.Equal(0u, flags); trace.Add((uint)sid); },
        });
        Assert.Equal(10u, body.Halt(50)); spots[21 * 256 + 20] = 0; Assert.True(body.CheckSpace(50)); Assert.Equal(new uint[] { 0x5105, 255 }, trace); trace.Clear(); BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], 0x5101); Assert.Equal(1001u, body.Arrival(50)); Assert.Equal(new uint[] { 50 }, trace);
        trace.Clear(); checking.Set(0x100u); Assert.Equal(1001u, body.Arrival(50)); Assert.Equal(new uint[] { 0x153, 50 }, trace);
    }
}
