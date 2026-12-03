using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Chat;

// 현재 전투 참가자를 같은 장기 Chat 채널에 원문 순서로 반영한다.
namespace Netstorm.Client;

/// <summary>메타 전투 Chat의 현재 참가자 목록을 다시 구성한다.</summary>
public static class ClientMetaBattleChat
{
    /// <summary>자기 구독자는 이름을 읽지 않고 Chat에 전달하며 다른 참가자는 실제 NUL 이름을 추가한다.</summary>
    public static void AddParticipant(RawChatChannels channels, Func<uint> currentSubscriber, uint subscriber, ReadOnlyMemory<byte> name, uint flags)
    {
        if (subscriber == currentSubscriber())
        {
            _ = channels.Add(subscriber, null, flags);
            return;
        }
        int end = name.Span.IndexOf((byte)0);
        if (end < 0) throw new ArgumentOutOfRangeException(nameof(name), "20h Chat packet 이름의 실제 NUL 물리 부족");
        _ = channels.Add(subscriber, Encoding.Latin1.GetString(name.Span[..end]), flags);
    }

    /// <summary>현재 Chat 대상 접두를 원문 관문에서 바꾼 뒤 전투 참가자 목록을 갱신한다.</summary>
    public static void RefreshMode(ClientChallengeGlobals challenge, ClientGameplayGlobals game, ClientChatWindowGlobals window,
        uint mode, Func<string, string>? translate, Action<uint, string, uint>? changeRecipient, Action? refreshMembers)
    {
        if (window.Current.Value != 0 && (mode == 0 || game.Player.PlayerKnown == 0 || (challenge.Participant(game.Player.BattleOwner).Span[0x64] & 4) == 0))
        {
            string text = (translate ?? throw new InvalidOperationException("전투 Chat의 실제 번역 미연결"))("BATTLE");
            (changeRecipient ?? throw new InvalidOperationException("전투 Chat의 실제 대상 창 미연결"))(window.Current.Value, text, mode == 0 ? 1u : 0u);
        }
        (refreshMembers ?? throw new InvalidOperationException("전투 Chat의 실제 참가자 목록 미연결"))();
    }

    /// <summary>채널8을 먼저 비우고 현재 소유자의 전투에 있는 여덟 슬롯을 순서대로 추가한다.</summary>
    public static void RefreshMembers(ClientChallengeGlobals challenge, ClientGameplayGlobals game, RawChatChannels channels)
    {
        channels.Clear(8);
        if (game.Player.PlayerKnown == 0) return;
        uint battleId = BinaryPrimitives.ReadUInt32LittleEndian(challenge.Participant(game.Player.BattleOwner).Span.Slice(0xa4, 4));
        if (battleId == 0) return;
        Memory<byte> battle = challenge.Battle(battleId);
        // 선택한 같은 전투 슬롯을 고정하고 참가자 기록은 각 채널 추가 직전에 다시 읽는다.
        for (int index = 0; index < 8; index++)
        {
            uint participantId = BinaryPrimitives.ReadUInt32LittleEndian(battle.Span.Slice(0x38 + index * 4, 4));
            if (participantId == 0) continue;
            ReadOnlySpan<byte> participant = challenge.Participant(participantId).Span;
            uint subscriber = BinaryPrimitives.ReadUInt32LittleEndian(participant.Slice(4, 4));
            ReadOnlySpan<byte> name = participant[0x26..]; int end = name.IndexOf((byte)0);
            if (end < 0) throw new ArgumentOutOfRangeException(nameof(challenge), "메타 Chat 참가자 이름의 실제 NUL 없음");
            _ = channels.AddToChannel(subscriber, Encoding.Latin1.GetString(name[..end]), 8);
        }
    }
}
