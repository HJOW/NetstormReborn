using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Chat;
using Netstorm.Core.Original;

// 0x20 참가자 추가의 실제 Chat 이름 읽기와 자기 구독자 관문을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 Chat 저장소와 구독자 getter를 공유하는 참가자 추가 검사다.</summary>
public sealed class ClientMetaAddChatTests
{
    /// <summary>자기 참가자는 종료 NUL이 없는 이름도 읽지 않고 같은 채널 관문에 전달한다.</summary>
    [Fact]
    public void SelfDoesNotReadMissingName()
    {
        byte[] records = new byte[RawChatChannels.Bytes]; int reads = 0;
        // 같은 현재 구독자의 조회 횟수를 기록한다.
        uint Current() { reads++; return 0x12345678; }
        var channels = new RawChatChannels(OriginalEdition.Patch1078, records, Current);
        ClientMetaBattleChat.AddParticipant(channels, Current, 0x12345678, ReadOnlyMemory<byte>.Empty, 0x20);
        Assert.Equal(2, reads); Assert.All(records, value => Assert.Equal(0, value));
    }

    /// <summary>다른 구독자는 실제 NUL 앞의 바이트와 전체 DWORD를 같은 채널 기록에 저장한다.</summary>
    [Fact]
    public void OtherParticipantUsesWholeSubscriberAndTerminatedName()
    {
        byte[] records = new byte[RawChatChannels.Bytes]; var channels = new RawChatChannels(OriginalEdition.Patch1078, records, () => 1);
        ClientMetaBattleChat.AddParticipant(channels, () => 1, 0x12345678, Encoding.Latin1.GetBytes("Pilot\0Ignored"), 0x20);
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(0x2c, 4)));
        Assert.Equal("Pilot", Encoding.Latin1.GetString(records, 0, 5)); Assert.Equal(0x20, records[0x28] & 0x20);
    }

    /// <summary>다른 참가자의 NUL 없는 이름은 채널에 쓰기 전에 실패한다.</summary>
    [Fact]
    public void OtherParticipantRequiresTerminatorBeforeAdd()
    {
        byte[] records = new byte[RawChatChannels.Bytes]; var channels = new RawChatChannels(OriginalEdition.Patch1078, records, () => 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaBattleChat.AddParticipant(channels, () => 1, 2, new byte[] { 65 }, 0x20));
        Assert.All(records, value => Assert.Equal(0, value));
    }

    /// <summary>자기 판정과 실제 Add는 현재 구독자를 각각 읽으므로 중간 변경을 보존한다.</summary>
    [Fact]
    public void SelfGateAndAddRereadCurrentSubscriber()
    {
        byte[] records = new byte[RawChatChannels.Bytes]; int reads = 0;
        // 첫 판정과 실제 Add 사이에 현재 구독자가 바뀐다.
        uint Current() { reads++; return reads == 1 ? 2u : 3u; }
        var channels = new RawChatChannels(OriginalEdition.Patch1078, records, Current);
        ClientMetaBattleChat.AddParticipant(channels, Current, 2, ReadOnlyMemory<byte>.Empty, 0x20);
        Assert.Equal(2, reads); Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(0x2c, 4)));
        Assert.Equal("Unknown00000002", Encoding.Latin1.GetString(records, 0, 15));
    }
}
