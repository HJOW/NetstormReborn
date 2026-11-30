using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문86입력의 전체512BYTE와 현재 버퍼 조회/진단 뒤 길이 재조회를 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 writer와 가변 길이 확정의 서로 다른 물리·부분 효과 경계다.</summary>
public sealed class RawConstructionPacketTests
{
    /// <summary>원문 입력의 DWORD를 순서대로 읽고 기대 출력은 계산에 공급하지 않는다.</summary>
    private static uint[] Numbers(string input) => input.Split(',').Select(X86Fixture.UInt).ToArray();
    /// <summary>헤더 행을 제외한 원문86입력의 전체512바이트와 호출자 꼬리5바이트를 대조한다.</summary>
    [Fact]
    public void MatchesOriginalPacketWriteAndFinalizeObservations()
    {
        string[][] rows = X86Fixture.Read("construction-packet").Where(row => row[0] != "operation").ToArray(); Assert.Equal(86, rows.Length);
        // 각 독립 입력의 typed 필드/현재 버퍼만 보충하고 원문 전체 출력을 비교한다.
        foreach (string[] row in rows)
        {
            byte[] bytes = Enumerable.Repeat((byte)0xcc, 517).ToArray();
            if (row[0] == "Write")
            {
                uint[] input = Numbers(row[1]), header = Numbers(row[2]); var notice = new ConstructionNotice { Type = unchecked((byte)input[0]), X = BitConverter.UInt32BitsToSingle(input[1]), Y = BitConverter.UInt32BitsToSingle(input[2]), Argument = unchecked((byte)input[3]), Direction = unchecked((byte)input[4]), Player = unchecked((byte)input[5]), Flags = unchecked((byte)input[6]), Quality = unchecked((byte)input[7]), TimeLow = input[8], TimeHigh = input[9] };
                if (row[3] != "-") notice.Sids.AddRange(Numbers(row[3]).Select(value => unchecked((ushort)value)));
                Assert.Equal(512, RawConstructionPacket.Write(notice, new() { Message = (byte)header[0], Protocol = (byte)header[1], DeclaredLength = (ushort)header[2] }, bytes));
            }
            else
            {
                Assert.Equal("Finalize", row[0]); byte[] before = X86Fixture.Bytes(row[3]); Assert.Equal(512, before.Length); before.CopyTo(bytes, 0); int assertions = 0; RawConstructionPacket.FinalizeLength(bytes, X86Fixture.UInt(row[1]) != 0, () => assertions++); Assert.Equal(row[5] == "Assert" ? 1 : 0, assertions);
            }
            Assert.Equal(X86Fixture.Bytes(row[4]), bytes[..512]); Assert.All(bytes[512..], value => Assert.Equal((byte)0xcc, value));
        }
    }
    /// <summary>짧은 물리 버퍼와 과도한 SID는 초기화 전에 거부하고 sending0은 빈 입력도 읽지 않는다.</summary>
    [Fact]
    public void PhysicalContractsFailBeforeWritesAndDisabledFinalizeDoesNotRead()
    {
        byte[] bytes = Enumerable.Repeat((byte)0x11, 511).ToArray(); var notice = new ConstructionNotice(); Assert.Throws<ArgumentOutOfRangeException>(() => RawConstructionPacket.Write(notice, new(), bytes)); Assert.All(bytes, value => Assert.Equal((byte)0x11, value));
        bytes = Enumerable.Repeat((byte)0x11, 512).ToArray(); notice.Sids.AddRange(Enumerable.Repeat((ushort)1, 20)); Assert.Throws<ArgumentOutOfRangeException>(() => RawConstructionPacket.Write(notice, new(), bytes)); Assert.All(bytes, value => Assert.Equal((byte)0x11, value)); RawConstructionPacket.FinalizeLength([], false); Assert.Throws<ArgumentOutOfRangeException>(() => RawConstructionPacket.FinalizeLength([], true));
    }
    /// <summary>생성 때 전체 필드를 선검사/복사하지 않고 현재 메모리의 개별 필드와 선언count 밖의 실제 WORD를 읽는다.</summary>
    [Fact]
    public void ViewBorrowsCurrentBytesAndChecksOnlyConsumedField()
    {
        var empty = new ConstructionPacketView(ReadOnlyMemory<byte>.Empty); Assert.Throws<ArgumentOutOfRangeException>(() => empty.Type()); byte[] bytes = new byte[29]; var view = new ConstructionPacketView(bytes); bytes[4] = 173; Assert.Equal(173u, view.Type()); bytes[4] = 174; Assert.Equal(174u, view.Type());
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(5), 0x7fc01234); BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(9), 0x80000000); Assert.Equal(0x7fc01234u, BitConverter.SingleToUInt32Bits(view.X())); Assert.Equal(0x80000000u, BitConverter.SingleToUInt32Bits(view.Y()));
        bytes[13] = 7; bytes[14] = 6; bytes[15] = 5; bytes[16] = 4; bytes[17] = 3; BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(18), 0x12345678); BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(22), 0x87654321);
        Assert.Equal((7u, 6u, 5u, 4u, 3u, 0x12345678u, 0x87654321u), (view.Argument(), view.Direction(), view.Player(), view.Flags(), view.Quality(), view.TimeLow(), view.TimeHigh())); BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(27), 0xabcd); Assert.Equal(0u, view.SidCount()); Assert.Equal((ushort)0xabcd, view.SidAt(0)); Assert.Throws<ArgumentOutOfRangeException>(() => view.SidAt(1)); Assert.Throws<ArgumentOutOfRangeException>(() => view.SidAt(uint.MaxValue));
        var shortView = new ConstructionPacketView(bytes.AsMemory(0, 5)); Assert.Equal(174u, shortView.Type()); Assert.Throws<ArgumentOutOfRangeException>(() => shortView.X());
    }
    /// <summary>255 진단의 정상 복귀 뒤 count를 다시 읽으며 누락/예외 시 기존 길이는 보존한다.</summary>
    [Fact]
    public void FinalizeRereadsCountAfterDiagnosticWithoutEagerSidValidation()
    {
        byte[] bytes = new byte[27]; bytes[26] = 255; BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(2), 0xbeef); Assert.Throws<InvalidOperationException>(() => RawConstructionPacket.FinalizeLength(bytes, true)); Assert.Equal((ushort)0xbeef, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(2)));
        Assert.Throws<IOException>(() => RawConstructionPacket.FinalizeLength(bytes, true, () => throw new IOException("원문 진단 중단"))); Assert.Equal((ushort)0xbeef, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(2)));
        RawConstructionPacket.FinalizeLength(bytes, true, () => bytes[26] = 2); Assert.Equal((ushort)31, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(2))); bytes[26] = 255; RawConstructionPacket.FinalizeLength(bytes, true, () => { }); Assert.Equal((ushort)537, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(2)));
    }
}
