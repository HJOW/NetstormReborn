using System.Globalization;
using System.Text;
using Netstorm.Core.Original;

// 전체41baa0 원문 기대와 같은 File/할당의 현재 물리를 대조한다.
namespace Netstorm.Tests;

/// <summary>전체133입력의 반환·출력·여섯 필드·모든 장치 호출·전체 할당을 검증한다.</summary>
public sealed class BaseFileWholeReadTests
{
    /// <summary>독립 원문 FILE·키·할당과 같은 DWORD 토큰이다.</summary>
    private const uint FileToken = 0x12200000, KeyToken = 0x12300100, AllocationToken = 0x12302000;
    /// <summary>미작성 여섯 필드와 선택 출력의 명시 입력 seed다.</summary>
    private const uint Poison = 0x65656565, LengthSentinel = 0xdeadbeef;
    /// <summary>fixture의 원문 DWORD를 손실 없이 읽는다.</summary>
    private static uint U(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>Native와 같은 여섯 필드 순서/DWORD 비트를 관찰한다.</summary>
    private static string Fields(RawBaseFileState state) => $"{state.File},{state.Flags},{unchecked((uint)state.Offset)},{unchecked((uint)state.Length)},{state.Key},{state.KeyLength}";
    /// <summary>원시 이름의 현재 NUL까지 실제 바이트만 직렬화한다.</summary>
    private static string TextHex(ReadOnlyMemory<byte> bytes)
    {
        int end = bytes.Span.IndexOf((byte)0); return Convert.ToHexStringLower(end < 0 ? bytes.Span : bytes.Span[..end]);
    }
    /// <summary>실제 도달한 open/new/read/close 실패 종류를 다른 호스트 예외와 구별한다.</summary>
    private sealed class BoundaryFailure : Exception
    {
        /// <summary>기대 출력이 아닌 장치가 지정한 실패 종류다.</summary>
        internal readonly string Kind;
        /// <summary>현재 장치의 실패 종류를 기록한다.</summary>
        internal BoundaryFailure(string kind) : base(kind) { Kind = kind; }
    }

    /// <summary>입력9열만 사용하고 마지막6열은 최종 전체 출력과 독립 비교한다.</summary>
    [Fact]
    public void Original133InputsMatchAllocationOutputFieldsAndAllEffects()
    {
        int rows = 0;
        // 각 행은 이전 출력의 재사용 없이 같은 원시 입력과 장치 효과만 준비한다.
        foreach (string[] row in X86Fixture.Read("basefile-whole-read"))
        {
            Assert.Equal(15, row.Length);
            uint length = U(row[0]), key = U(row[2]), subfile = U(row[3]), hasOutput = U(row[4]), check = U(row[5]), probe = U(row[6]), available = U(row[7]), scenario = U(row[8]);
            int extra = int.Parse(row[1], CultureInfo.InvariantCulture); uint used = 0, position = 0;
            var events = new List<string>(); byte[] allocation = [], scratch = Enumerable.Repeat((byte)101, 4096).ToArray(), name = new byte[256];
            Encoding.ASCII.GetBytes("sample.bin").CopyTo(name, 0);
            var state = new RawBaseFileState { File = Poison, Flags = Poison, Offset = (int)Poison, Length = (int)Poison, Key = Poison, KeyLength = Poison };
            var output = new IntBox { Value = unchecked((int)LengthSentinel) };
            BaseFileWholeReadHooks whole = new()
            {
                Probe = physical =>
                {
                    events.Add("P:" + TextHex(physical));
                    if (scenario == 6) { name.AsSpan().Clear(); Encoding.ASCII.GetBytes("changed.bin").CopyTo(name, 0); }
                    return probe;
                },
                Open = (file, physical, mode, create) =>
                {
                    events.Add($"O:{TextHex(physical)}:{mode}:{create}:{Fields(file)}");
                    file.File = scenario == 2 ? 0 : FileToken; file.Flags = 0x80 | subfile; file.Offset = subfile != 0 ? 37 : 0;
                    file.Length = subfile != 0 ? unchecked((int)length) : 0; file.Key = key != 0 ? KeyToken : 0; file.KeyLength = key != 0 ? 3u : 0;
                    position = subfile != 0 ? 37u : 0;
                    if (scenario == 1) throw new BoundaryFailure("open");
                },
                Allocate = requested =>
                {
                    events.Add($"N:{requested}"); if (scenario == 3) throw new BoundaryFailure("allocation");
                    allocation = Enumerable.Repeat((byte)205, checked((int)requested)).ToArray(); return new(scenario == 7 ? 0 : AllocationToken, allocation);
                },
            };
            RawBaseFileIOHooks io = new()
            {
                Tell = token => { events.Add($"T:{token}"); return unchecked((int)position); },
                Seek = (token, offset, origin) => { events.Add($"S:{token}:{unchecked((uint)offset)}:{origin}"); position = origin == 2 ? length : unchecked((uint)offset); },
                Read = (token, destination, size, elements) =>
                {
                    uint actual = Math.Min(unchecked(size * elements), available); events.Add($"R:{token}:{size}:{elements}:{actual}");
                    if (scenario == 4) throw new BoundaryFailure("read");
                    // 실제 fread가 쓴 접두만 공급하고 미작성 출력/이전 scratch는 보존한다.
                    for (uint index = 0; index < actual; index++) destination.Span[(int)index] = unchecked((byte)((used + index) * 29 + 7));
                    used += actual; available -= actual; position += actual;
                },
                Key = (token, size) => { Assert.Equal((nuint)KeyToken, token); Assert.Equal(3u, size); return "abc"u8.ToArray(); },
                Close = token => { events.Add($"C:{token}"); if (scenario == 5) throw new BoundaryFailure("close"); },
                FreeKey = token => events.Add($"F:{token}"),
            };
            nuint result = 0; string outcome = "ok";
            try { result = RawBaseFileWholeRead.ReadWholeBaseFile(state, name, check, hasOutput != 0 ? output : null, extra, io, whole, scratch); }
            catch (BoundaryFailure failure) { outcome = failure.Kind; }
            Assert.Equal(row[9], outcome); Assert.Equal((nuint)U(row[10]), result); Assert.Equal(U(row[11]), unchecked((uint)output.Value));
            Assert.Equal(row[12], Fields(state)); Assert.Equal(row[13], string.Join(';', events)); Assert.Equal(row[14], allocation.Length == 0 ? "-" : Convert.ToHexStringLower(allocation)); rows++;
        }
        Assert.Equal(133, rows);
    }

    /// <summary>음수 fread DWORD/추가폭 부족은 선택 출력과 읽기 전에 거부하고 완료 File만 한 번 반납한다.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void UnsafeReadSizeKeepsOutputAndDestroysCompletedFile(int length)
    {
        var state = new RawBaseFileState(); var output = new IntBox { Value = 99 }; int closes = 0, reads = 0, position = 0; uint requested = 0;
        BaseFileWholeReadHooks whole = new()
        {
            Open = (file, _, _, _) => file.File = FileToken,
            Allocate = size => { requested = size; return new(AllocationToken, new byte[checked((int)size)]); },
        };
        RawBaseFileIOHooks io = new()
        {
            Tell = _ => position, Seek = (_, offset, origin) => position = origin == 2 ? length : offset,
            Close = _ => closes++, Read = (_, _, _, _) => reads++,
        };
        Assert.Throws<ArgumentOutOfRangeException>(() => RawBaseFileWholeRead.ReadWholeBaseFile(state, "x\0"u8.ToArray(), 0, output, length < 0 ? 0 : -1, io, whole));
        Assert.Equal(4u, requested); Assert.Equal(1, closes); Assert.Equal(0, reads); Assert.Equal((nuint)0, state.File); Assert.Equal(99, output.Value);
    }

    /// <summary>미발견은 모든 입력을 보존하고 미선택 open/할당/IO를 요구하지 않는다.</summary>
    [Fact]
    public void MissingProbePreservesEveryFieldAndOutput()
    {
        var state = new RawBaseFileState { File = 17, Flags = 255, Offset = -7, Length = 88, Key = 99, KeyLength = 3 }; var output = new IntBox { Value = 101 };
        string before = Fields(state); byte[] name = "missing\0"u8.ToArray();
        Assert.Equal((nuint)0, RawBaseFileWholeRead.ReadWholeBaseFile(state, name, uint.MaxValue, output, int.MaxValue, new(), new() { Probe = bytes => { Assert.True(bytes.Span.SequenceEqual(name)); return 0; } }));
        Assert.Equal(before, Fields(state)); Assert.Equal(101, output.Value);
    }

    /// <summary>할당/읽기가 바꾼 현재 File·키를 뒤 단계에서 사용하고 길이는 최초 계산값을 공개한다.</summary>
    [Fact]
    public void CurrentFileAndKeyMutationUsesSamePhysicalBuffer()
    {
        var state = new RawBaseFileState(); var output = new IntBox { Value = -1 }; byte[] physical = Enumerable.Repeat((byte)205, 8).ToArray(); var events = new List<string>();
        BaseFileWholeReadHooks whole = new()
        {
            Open = (file, _, _, _) => { file.File = FileToken; file.Flags = 1; file.Length = 3; },
            Allocate = size => { Assert.Equal(8u, size); state.File = FileToken + 1; return new(0, physical); },
        };
        RawBaseFileIOHooks io = new()
        {
            Read = (file, bytes, size, count) =>
            {
                Assert.Equal((nuint)(FileToken + 1), file); Assert.Equal(3u, size); Assert.Equal(1u, count); bytes.Span[0] = 7;
                state.File = FileToken + 2; state.Key = KeyToken; state.KeyLength = 3; state.Length = 999;
            },
            Close = file => { events.Add($"C:{file}"); Assert.Equal(3, output.Value); },
            FreeKey = token => events.Add($"F:{token}"),
        };
        Assert.Equal((nuint)0, RawBaseFileWholeRead.ReadWholeBaseFile(state, "x\0"u8.ToArray(), 0, output, 5, io, whole));
        Assert.Equal(new byte[] { 7, 205, 205, 205, 205, 205, 205, 205 }, physical); Assert.Equal(new[] { $"C:{FileToken + 2}", $"F:{KeyToken}" }, events);
        Assert.Equal(3, output.Value); Assert.Equal((nuint)0, state.File); Assert.Equal((nuint)0, state.Key); Assert.Equal(3u, state.KeyLength);
    }
}
