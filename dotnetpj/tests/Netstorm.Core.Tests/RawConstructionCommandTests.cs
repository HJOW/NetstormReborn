using System.Buffers.Binary;
using Netstorm.Core.Original;
using static Netstorm.Core.Tests.RawPathProcessTests;

// 실제 건설 요청 송신208관측과 현재 전역/패킷 재조회·실패 접두를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>원문25BYTE 송신64입력·직접 수신144입력의 경계 효과를 대조한다.</summary>
public sealed class RawConstructionCommandTests
{
    /// <summary>명시된64개 원문 송신 버퍼와 뒤 저장소 보존을 대조한다.</summary>
    [Fact]
    public void Writes64OriginalPacketsAndPreservesSuffix()
    {
        int count = 0;
        // 열 이름을 제외한 입력만 메시지 생성에 사용한다.
        foreach (string[] row in Rows("construction-command-write-x86.tsv").Where(row => row[0] != "type"))
        {
            var message = new ConstructionLocalMessage(unchecked((byte)U(row[0])), F(row[1]), F(row[2]), unchecked((ushort)U(row[3])), unchecked((byte)U(row[4])), unchecked((byte)U(row[5])));
            byte[] packet = Enumerable.Repeat((byte)0xa5, 32).ToArray(); Assert.Equal(25, RawConstructionCommand.Write(message, packet)); Assert.Equal(row[6], Convert.ToHexString(packet.AsSpan(0, 25)).ToLowerInvariant()); Assert.All(packet[25..], value => Assert.Equal((byte)0xa5, value)); count++;
        }
        Assert.Equal(64, count);
    }

    /// <summary>차단·부족/NaN·로컬/전체 sender와 Money/Request 뒤 재조회144입력을 대조한다.</summary>
    [Fact]
    public void Receives144OriginalObservations()
    {
        int count = 0;
        // 원문이 기록한 TYPE 조회 표식은 외부 효과가 아니므로 비교에서만 제외한다.
        foreach (string[] row in Rows("construction-command-receive-x86.tsv").Where(row => row[0] != "blocked"))
        {
            var types = Types(); types[100].Cost = F(row[5]); var state = new ConstructionCommandState { Blocked = U(row[0]), ChargeBlocked = U(row[1]) != 0, LocalPlayer = U(row[3]) }; byte[] packet = Packet(); var events = new List<string>(); uint mutation = U(row[7]);
            var hooks = new ConstructionCommandHooks
            {
                Money = player => { events.Add($"M:{player}"); if (mutation == 1) { types[100].Cost = 1; packet[4] = 101; BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(5), 0xc0500000); } return F(row[4]); },
                Shortfall = request => events.Add(Event("S", request, false)),
                Request = request => { events.Add(Event("Q", request, true)); if (mutation == 2) { packet[4] = 101; BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(9), 0xc0200000); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(13), 0x1234); packet[15] = 9; } return U(row[6]) != 0; },
                Reject = request => events.Add(Event("R", request, false)),
            };
            new RawConstructionCommand(types, state, hooks).Receive(U(row[2]), packet);
            string expected = string.Join(';', row[8].Split(';').Where(value => value != "-" && !value.StartsWith("T:"))); Assert.Equal(expected, string.Join(';', events)); count++;
        }
        Assert.Equal(144, count);
    }

    /// <summary>선언 WORD/프로토콜·비영 시각은 실제25BYTE 폭과 구별하며 짧은 저장소는 먼저 거부한다.</summary>
    [Fact]
    public void WriterKeepsHeaderWidthAndExplicitTimeBits()
    {
        var message = new ConstructionLocalMessage(255, BitConverter.UInt32BitsToSingle(0x7fc01234), -2.5f, 0xffff, 254, 253, 0x89abcdef, 0xfedcba98); var header = new ConstructionCommandHeader { Protocol = 0xff, Message = 0xfe, Length = 17 }; byte[] packet = Enumerable.Repeat((byte)0xa5, 32).ToArray();
        Assert.Equal(25, RawConstructionCommand.Write(message, packet, header)); Assert.Equal("7ffe1100", Convert.ToHexString(packet.AsSpan(0, 4)).ToLowerInvariant()); Assert.Equal(0x7fc01234u, BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(5))); Assert.Equal(0x89abcdefu, BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(17))); Assert.Equal(0xfedcba98u, BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(21))); Assert.All(packet[25..], value => Assert.Equal((byte)0xa5, value));
        byte[] shortPacket = Enumerable.Repeat((byte)0xc7, 24).ToArray(); Assert.Throws<ArgumentOutOfRangeException>(() => RawConstructionCommand.Write(message, shortPacket, header)); Assert.All(shortPacket, value => Assert.Equal((byte)0xc7, value));
    }

    /// <summary>현재 비용 관문은 로컬 비교보다 먼저 읽고 최초 차단/TYPE 검사는 그 조회도 생략한다.</summary>
    [Fact]
    public void CurrentChargeGatePreservesReadOrderAndWholeSender()
    {
        var types = Types(); types[100].Cost = 100; bool current = true; uint local = 1; int reads = 0, localReads = 0, money = 0, requests = 0, shortfalls = 0; var blocked = new UIntBox();
        var state = new ConstructionCommandState { SharedBlocked = blocked, ChargeBlockedRead = () => { reads++; return current; }, SharedLocalPlayer = () => { localReads++; return local; } };
        var hooks = new ConstructionCommandHooks
        {
            Money = sender => { Assert.Equal(uint.MaxValue, sender); money++; return 0; }, Shortfall = request => { Assert.Equal(uint.MaxValue, request.Player); shortfalls++; },
            Request = request => { Assert.True(request.Player == uint.MaxValue || request.Player == 1); requests++; return true; }, Reject = _ => throw new InvalidOperationException("성공 요청의 환불 금지"),
        };
        var body = new RawConstructionCommand(types, state, hooks); byte[] packet = Packet();
        body.Receive(uint.MaxValue, packet); Assert.Equal(1, reads); Assert.Equal(0, localReads); Assert.Equal(0, money); Assert.Equal(1, requests);
        current = false; body.Receive(uint.MaxValue, packet); Assert.Equal(2, reads); Assert.Equal(1, localReads); Assert.Equal(1, money); Assert.Equal(1, shortfalls);
        body.Receive(1, packet); Assert.Equal(3, reads); Assert.Equal(2, localReads); Assert.Equal(1, money); Assert.Equal(2, requests);
        local = uint.MaxValue; body.Receive(uint.MaxValue, packet); Assert.Equal(4, reads); Assert.Equal(3, localReads); Assert.Equal(1, money); Assert.Equal(3, requests);
        int before = reads; packet[4] = 255; Assert.Throws<ArgumentOutOfRangeException>(() => body.Receive(uint.MaxValue, packet)); Assert.Equal(before, reads);
        blocked.Value = 0x80000000; body.Receive(uint.MaxValue, ReadOnlyMemory<byte>.Empty); Assert.Equal(before, reads); Assert.False(state.ChargeBlocked);
    }

    /// <summary>직접 수신은17BYTE만 요구하고 헤더/미존재 시각을 읽지 않으며 전체 sender를 유지한다.</summary>
    [Theory]
    [InlineData(1u)]
    [InlineData(0xffffffffu)]
    public void DirectReceiveNeedsOnlySeventeenBytes(uint sender)
    {
        var state = new ConstructionCommandState { ChargeBlocked = true }; var requests = new List<ConstructionConfirmRequest>(); var hooks = Hooks() with { Request = request => { requests.Add(request); return true; } }; var body = new RawConstructionCommand(Types(), state, hooks); byte[] packet = Packet()[..17]; packet.AsSpan(0, 4).Fill(0xff);
        body.Receive(sender, packet); var request = Assert.Single(requests); Assert.Equal(sender, request.Player); Assert.Equal(100u, request.Type); Assert.Equal(0u, request.Flags | request.TimeLow | request.TimeHigh); Assert.Equal(0x80u, request.Quality);
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Receive(sender, packet.AsMemory(0, 16))); Assert.Single(requests);
    }

    /// <summary>필수 효과·TYPE 표는 생성 때 확인하고 실제 하위 예외는 후속 환불 없이 전파한다.</summary>
    [Fact]
    public void ConstructorAndCallbackFailuresPreservePrefixes()
    {
        Assert.Throws<ArgumentException>(() => new RawConstructionCommand(Types()[..187], new(), Hooks())); Assert.Throws<ArgumentException>(() => new RawConstructionCommand(Types(), new(), Hooks() with { Reject = null }));
        int requested = 0, rejected = 0; var failure = new IOException("현재 SP 조회 실패"); var hooks = Hooks() with { Money = _ => throw failure, Request = _ => { requested++; return false; }, Reject = _ => rejected++ };
        Assert.Same(failure, Assert.Throws<IOException>(() => new RawConstructionCommand(Types(), new(), hooks).Receive(2, Packet()))); Assert.Equal(0, requested); Assert.Equal(0, rejected);
        hooks = hooks with { Request = _ => { requested++; throw failure; } }; Assert.Same(failure, Assert.Throws<IOException>(() => new RawConstructionCommand(Types(), new() { ChargeBlocked = true }, hooks).Receive(2, Packet()))); Assert.Equal(1, requested); Assert.Equal(0, rejected);
    }

    /// <summary>원문 현재 TYPE188개를 독립 입력으로 준비한다.</summary>
    private static OriginalTypeRecord[] Types() => Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
    /// <summary>기대 출력과 분리된 원래25BYTE 수신 입력이다.</summary>
    private static byte[] Packet() => Convert.FromHexString("013e1900640000a4410000aa41efbefa80efcdab890000f87f");
    /// <summary>기본 성공 효과를 준비하고 각 검사가 필요한 경계만 바꾼다.</summary>
    private static ConstructionCommandHooks Hooks() => new() { Money = _ => 0, Shortfall = _ => { }, Request = _ => true, Reject = _ => { } };
    /// <summary>원문의 하위 호출 인자 순서로 사건 문자열을 조립한다.</summary>
    private static string Event(string label, ConstructionConfirmRequest request, bool whole) => label + ":" + string.Join(':', whole ? new uint[] { request.Type, BitConverter.SingleToUInt32Bits(request.X), BitConverter.SingleToUInt32Bits(request.Y), request.Player, request.Argument, request.Direction, request.Flags, request.TimeLow, request.TimeHigh, request.Quality } : new uint[] { request.Type, request.Player, BitConverter.SingleToUInt32Bits(request.X), BitConverter.SingleToUInt32Bits(request.Y), request.Argument, request.Direction });
}
