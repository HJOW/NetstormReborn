using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 전체 읽기→서명→빈 이름표 본문→반납을 독립 x86 기대와 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>raw 부모의 원문64입력이며 실제 OS의 부분 I/O 거부 경계와 구별한다.</summary>
public sealed class DataManagerLiveReadTests
{
    /// <summary>격리 원문의 FILE/키/출력 할당과 같은 DWORD 토큰이다.</summary>
    private const uint FileToken = 0x12200000, KeyToken = 0x12300100, AllocationToken = 0x12302000, Poison = 0x65656565;
    /// <summary>독립 fixture의 원문 DWORD다.</summary>
    private static uint U(string value) => uint.Parse(value, CultureInfo.InvariantCulture);
    /// <summary>현재 여섯 File 필드의 DWORD 비트를 직렬화한다.</summary>
    private static string Fields(RawBaseFileState state) => $"{state.File},{state.Flags},{unchecked((uint)state.Offset)},{unchecked((uint)state.Length)},{state.Key},{state.KeyLength}";
    /// <summary>현재 MarkStream의 다섯 DWORD를 관찰 로그에만 복사한다.</summary>
    private static string Words(ReadOnlySpan<byte> bytes)
    {
        uint[] words = new uint[5];
        // 제품의 현재 포인터/커서는 건드리지 않고 로그의 폭만 읽는다.
        for (int index = 0; index < 5; index++) words[index] = BinaryPrimitives.ReadUInt32LittleEndian(bytes[(index * 4)..]);
        return string.Join(',', words);
    }
    /// <summary>이름의 첫 NUL 앞 원시 BYTE다.</summary>
    private static string TextHex(ReadOnlyMemory<byte> bytes)
    {
        int nul = bytes.Span.IndexOf((byte)0); return Convert.ToHexStringLower(nul < 0 ? bytes.Span : bytes.Span[..nul]);
    }
    /// <summary>선택된 실제 장치·서명·본문·반납의 명시 실패다.</summary>
    private sealed class BoundaryFailure : Exception
    {
        /// <summary>원문 관찰과 대조할 선택된 실패 종류다.</summary>
        internal readonly string Kind;
        /// <summary>현재 실패 장치의 이름을 보관한다.</summary>
        internal BoundaryFailure(string kind) : base(kind) { Kind = kind; }
    }
    /// <summary>입력6열만 공급하고 나머지7열의 실제 원문 반환/manager/File/효과/전체 할당을 전수 비교한다.</summary>
    [Fact]
    public void Original64InputsMatchWholeReadSignatureBodyAndCleanup()
    {
        int rows = 0;
        // 기존60행과 독립 본문4행을 같은 실제 raw parser로 실행한다.
        foreach (string[] row in X86Fixture.Read("datamanager-live-read").Concat(X86Fixture.Read("datamanager-live-body")))
        {
            Assert.Equal(13, row.Length); byte[] payload = X86Fixture.Bytes(row[0]); uint key = U(row[1]), subfile = U(row[2]), probe = U(row[3]), available = U(row[4]), scenario = U(row[5]), used = 0, position = 0;
            var events = new List<string>(); byte[] allocation = [], scratch = Enumerable.Repeat((byte)101, 4096).ToArray(), manager = new byte[276], names = [(byte)'/', (byte)'/', 0], nullPage = new byte[4], bodyObservation = [];
            BinaryPrimitives.WriteUInt32LittleEndian(manager.AsSpan(0x110), uint.MaxValue);
            var state = new RawBaseFileState { File = Poison, Flags = Poison, Offset = (int)Poison, Length = (int)Poison, Key = Poison, KeyLength = Poison };
            BaseFileWholeReadHooks whole = new()
            {
                Probe = physical => { events.Add("P:" + TextHex(physical)); return probe; },
                Open = (file, physical, mode, create) =>
                {
                    events.Add($"O:{TextHex(physical)}:{mode}:{create}:{Fields(file)}"); file.File = scenario == 2 ? 0 : FileToken; file.Flags = 0x80 | subfile;
                    file.Offset = subfile != 0 ? 37 : 0; file.Length = subfile != 0 ? payload.Length : 0; file.Key = key != 0 ? KeyToken : 0; file.KeyLength = key != 0 ? 3u : 0; position = subfile != 0 ? 37u : 0;
                    if (scenario == 1) throw new BoundaryFailure("open");
                },
                Allocate = size =>
                {
                    events.Add($"N:{size}"); if (scenario == 3) throw new BoundaryFailure("allocation"); allocation = Enumerable.Repeat((byte)205, checked((int)size)).ToArray();
                    return scenario == 7 ? new(0, nullPage) : new(AllocationToken, allocation);
                },
            };
            RawBaseFileIOHooks io = new()
            {
                Tell = token => { events.Add($"T:{token}"); return unchecked((int)position); },
                Seek = (token, offset, origin) => { events.Add($"S:{token}:{unchecked((uint)offset)}:{origin}"); position = origin == 2 ? (uint)payload.Length : unchecked((uint)offset); },
                Read = (token, destination, size, count) =>
                {
                    uint actual = Math.Min(unchecked(size * count), available); events.Add($"R:{token}:{size}:{count}:{actual}"); if (scenario == 4) throw new BoundaryFailure("read");
                    if (actual != 0) payload.AsMemory((int)used, (int)actual).CopyTo(destination); used += actual; available -= actual; position += actual;
                },
                Key = (token, size) => { Assert.Equal((nuint)KeyToken, token); Assert.Equal(3u, size); return "abc"u8.ToArray(); },
                Close = token => { events.Add($"C:{token}"); if (scenario == 5) throw new BoundaryFailure("close"); },
                FreeKey = token => events.Add($"F:{token}"),
            };
            var parent = new DataManagerFileHooks();
            parent.FileName = () => { events.Add("N:" + Convert.ToHexStringLower("input.fort"u8)); return "input.fort"; };
            parent.ReadFile = (name, check, output, extra) =>
            {
                Assert.Equal(1, check); Assert.Equal(0, extra); events.Add("W:1:0"); var length = new IntBox();
                nuint token = DataManagerFileRead.ReadBytes(state, Encoding.ASCII.GetBytes(name + '\0'), length, io, whole, scratch); BinaryPrimitives.WriteUInt32LittleEndian(output, unchecked((uint)length.Value)); return checked((uint)token);
            };
            parent.Signature = source =>
            {
                events.Add("G:" + Words(source)); if (scenario == 6) throw new BoundaryFailure("signature");
                bool result = RawDataManagerImage.ReadTemplateFileSignature(manager, source, new()
                {
                    Buffer = token => { Assert.Equal(AllocationToken, token); return allocation; }, TypeCount = () => 188, FileName = parent.FileName,
                    RejectFile = name => events.Add("X:" + Convert.ToHexStringLower(Encoding.ASCII.GetBytes(name))),
                });
                // 이후 첫 Names 관찰 전 제품 쓰기가 없으며 이 사본은 로그에만 사용한다.
                bodyObservation = source.ToArray(); return result;
            };
            parent.Image.Names = () => { events.Add("B:" + Words(bodyObservation)); if (scenario is 7 or 9) throw new BoundaryFailure("body"); return names; };
            parent.Image.Assertion = kind => { Assert.Equal(DataManagerImageAssertion.MarkPosition, kind); events.Add("D:42"); throw new BoundaryFailure("assertion"); };
            parent.ReleaseFile = token => { events.Add($"A:{token}"); if (scenario == 8) throw new BoundaryFailure("release"); };
            bool success = false; string outcome = "ok";
            try { success = RawDataManagerImage.ReadFile(manager, parent); } catch (BoundaryFailure failure) { outcome = failure.Kind; }
            Assert.Equal(row[6], outcome); Assert.Equal(row[7], success ? "1" : "0"); Assert.Equal(U(row[8]), BinaryPrimitives.ReadUInt32LittleEndian(manager.AsSpan(0x10c))); Assert.Equal(U(row[9]), BinaryPrimitives.ReadUInt32LittleEndian(manager.AsSpan(0x110)));
            Assert.Equal(row[10], Fields(state)); Assert.Equal(row[11], string.Join(';', events)); Assert.Equal(row[12], allocation.Length == 0 ? "-" : Convert.ToHexStringLower(allocation)); rows++;
        }
        Assert.Equal(64, rows);
    }
}
