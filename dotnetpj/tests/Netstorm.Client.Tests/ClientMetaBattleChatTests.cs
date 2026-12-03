using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Chat;
using Netstorm.Core.Original;

// 같은 CS와 장기 Chat 기록의 전투 참가자 갱신을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>전투 채널 초기화와 현재 참가자의 선택 순서다.</summary>
public sealed class ClientMetaBattleChatTests
{
    /// <summary>known이 없으면 채널8만 먼저 지우고 존재하지 않는 CS를 읽지 않는다.</summary>
    [Fact]
    public void UnknownClearsOnlyBattleMembershipBeforeReturning()
    {
        var game = new ClientGameplayGlobals(); game.Player.PlayerKnown = 0; var challenge = new ClientChallengeGlobals();
        var chat = new ClientChatGlobals(OriginalEdition.Patch1078, () => 999);
        Assert.Equal(0, chat.Channels.AddToChannel(123, "Old", 9));
        ClientMetaBattleChat.RefreshMembers(challenge, game, chat.Channels);
        Assert.Equal(1, chat.Records[0x28]); Assert.Equal(0u, challenge.Current);
    }

    /// <summary>현재 전투의 비영 슬롯을 순서대로 읽고 이전 참가자 플래그와 다른 채널을 보존한다.</summary>
    [Fact]
    public void CurrentBattleReplacesMembersInSlotOrder()
    {
        var game = new ClientGameplayGlobals(); game.Player.PlayerKnown = 1; game.Player.BattleOwner = 3;
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(3).Span.Slice(0xa4), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(2).Span.Slice(0x38), 4);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(2).Span.Slice(0x40), 5);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(4).Span.Slice(4), 101);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(5).Span.Slice(4), 102);
        Encoding.Latin1.GetBytes("Alpha\0").CopyTo(challenge.Participant(4).Span.Slice(0x26));
        Encoding.Latin1.GetBytes("Beta\0").CopyTo(challenge.Participant(5).Span.Slice(0x26));
        var chat = new ClientChatGlobals(OriginalEdition.Patch1078, () => 999);
        Assert.Equal(0, chat.Channels.AddToChannel(700, "Old", 9));
        ClientMetaBattleChat.RefreshMembers(challenge, game, chat.Channels);
        Assert.Equal(1, chat.Records[0x28]);
        Assert.Equal(101u, BinaryPrimitives.ReadUInt32LittleEndian(chat.Records.AsSpan(48 + 0x2c, 4)));
        Assert.Equal(102u, BinaryPrimitives.ReadUInt32LittleEndian(chat.Records.AsSpan(96 + 0x2c, 4)));
        Assert.Equal(8, chat.Records[48 + 0x28] & 8); Assert.Equal(8, chat.Records[96 + 0x28] & 8);
    }

    /// <summary>채널 추가 중 CS가 바뀌면 고른 전투 슬롯은 유지하고 다음 참가자만 현재 CS에서 다시 읽는다.</summary>
    [Fact]
    public void AddCallbackKeepsBattleAndRereadsCurrentParticipants()
    {
        var game = new ClientGameplayGlobals(); game.Player.PlayerKnown = 1; game.Player.BattleOwner = 3;
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare()); uint first = challenge.Current;
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(3).Span.Slice(0xa4), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(2).Span.Slice(0x38), 4);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(2).Span.Slice(0x3c), 5);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(4).Span.Slice(4), 101);
        Encoding.Latin1.GetBytes("First\0").CopyTo(challenge.Participant(4).Span.Slice(0x26));
        challenge.Current = 0; Assert.True(challenge.Prepare()); uint second = challenge.Current;
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(5).Span.Slice(4), 202);
        Encoding.Latin1.GetBytes("Second\0").CopyTo(challenge.Participant(5).Span.Slice(0x26));
        challenge.Current = first; byte[] records = new byte[RawChatChannels.Bytes];
        var channels = new RawChatChannels(OriginalEdition.Patch1078, records, () => 999,
            (operation, subscriber) => { if (operation == ChatChannelCall.NameChanged && subscriber == 101) challenge.Current = second; });
        ClientMetaBattleChat.RefreshMembers(challenge, game, channels);
        Assert.Equal(second, challenge.Current);
        Assert.Equal(101u, BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(0x2c, 4)));
        Assert.Equal(202u, BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(48 + 0x2c, 4)));
    }
}
