using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;
using Netstorm.Net;

// 메타 참가자 수신에서 실제 전투 Chat 목록 갱신에 도달하는 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>0x22와 같은 현재 CS·Chat 기록의 결합 검사다.</summary>
public sealed class ClientMetaBattleChatDispatchTests
{
    /// <summary>다른 참가자가 자기 전투를 떠나면 슬롯 제거 뒤 남은 참가자 목록을 갱신한다.</summary>
    [Fact]
    public void PeerLeavingRefreshesRemainingBattleMembers()
    {
        var subscribers = new ClientSubscriberGlobals(); var game = new ClientGameplayGlobals(subscribers);
        var local = new ClientLocalStateGlobals(game, new()); var connections = new ClientConnectionGlobals(local);
        var surface = new ClientSurfaceGlobals(game, new(local), new Kernel(), () => 1000);
        surface.BindDisplayDiagnostics((_, _, _) => { }); surface.Storage.OwnerMode.Challenge = true;
        game.Player.BattleOwner = 0; game.Player.PlayerKnown = 1;
        var challenge = new ClientChallengeGlobals(); challenge.Prepare();
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(0).Span.Slice(0xa4), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(1).Span.Slice(0xa4), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(2).Span.Slice(4), 102);
        Encoding.Latin1.GetBytes("Remain\0").CopyTo(challenge.Participant(2).Span.Slice(0x26));
        Memory<byte> battle = challenge.Battle(3); battle.Span[0] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(battle.Span.Slice(0x38), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(battle.Span.Slice(0x3c), 2);
        var chat = new ClientChatGlobals(OriginalEdition.Patch1078, () => 999);
        var calls = new List<string>();
        var dispatch = ClientPacketDispatch.Build(new PacketDispatchHooks { Now = () => 100, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } },
            game, connections, surface, new ClientChatWindowGlobals(), _ => { }, (_, _, _) => { },
            new ConnectionActivityHooks { WallSeconds = () => 100, FrameNumber = () => 100, Server = () => true, EraseStatus = (_, _) => { } },
            challenge, updateMetaBattle: _ => calls.Add("전투"), refreshMetaBattleChatMembers: () =>
            {
                Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(battle.Span.Slice(0x38)));
                ClientMetaBattleChat.RefreshMembers(challenge, game, chat.Channels); calls.Add("Chat");
                throw new InvalidOperationException("Chat 뒤 검사 중지");
            });
        byte[] packet = new byte[17]; packet[1] = 0x22; packet[4] = 1;
        Assert.Equal("Chat 뒤 검사 중지", Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x22, 0, null, packet)).Message);
        Assert.Equal(new[] { "전투", "Chat" }, calls);
        Assert.Equal(102u, BinaryPrimitives.ReadUInt32LittleEndian(chat.Records.AsSpan(0x2c, 4)));
        Assert.Equal(8, chat.Records[0x28] & 8);
    }
}
