using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Net;

// 제품 0x22 쫓겨남의 슬롯 효과와 실제 음향 선택 순서를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 메타 수신 부모가 선택하는 슬롯 진단과 음향이다.</summary>
public sealed class ClientMetaKickDispatchTests
{
    /// <summary>무효 전투 슬롯의 진단 뒤 자기 참가자의 우선순위1 쫓겨남 음향을 고른다.</summary>
    [Fact]
    public void KickedSoundFollowsInvalidSlotDiagnostic()
    {
        var subscribers = new ClientSubscriberGlobals(); subscribers.MySubscriber.Value = 0x111;
        var game = new ClientGameplayGlobals(subscribers); var local = new ClientLocalStateGlobals(game, new());
        var connections = new ClientConnectionGlobals(local); var surface = new ClientSurfaceGlobals(game, new(local), new Kernel(), () => 1000);
        var assertions = new List<uint>(); surface.BindDisplayDiagnostics((_, _, line) => assertions.Add(line));
        surface.Storage.OwnerMode.Challenge = true; game.Player.BattleOwner = 0;
        var challenge = new ClientChallengeGlobals(); challenge.Prepare();
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(0).Span.Slice(4), 0x111);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(0).Span.Slice(0xa8), 1);
        var calls = new List<(string Name, uint Priority)>();
        var dispatch = ClientPacketDispatch.Build(new PacketDispatchHooks { Now = () => 100, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } },
            game, connections, surface, new ClientChatWindowGlobals(), _ => { }, (_, _, _) => { },
            new ConnectionActivityHooks { WallSeconds = () => 100, FrameNumber = () => 100, Server = () => true, EraseStatus = (_, _) => { } },
            challenge, metaMoveAudio: new() { Sound = (name, priority) => { calls.Add((name, priority)); throw new InvalidOperationException("쫓김음 뒤 검사 중지"); } });
        byte[] packet = new byte[17]; packet[1] = 0x22; packet[5] = 8;
        Assert.Equal("쫓김음 뒤 검사 중지", Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x22, 0, null, packet)).Message);
        Assert.Contains(0x737u, assertions); Assert.Equal(new[] { ("kickedoff.wav", 1u) }, calls);
    }
}
