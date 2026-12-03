using System.Buffers.Binary;
using Netstorm.Client;

// 메타 전투 제거의 실제 콜백 이후 읽기 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/NativeMetaBattleRemove.cpp의 진입 CS와 현재 패킷을 대조한다.</summary>
public sealed class ClientMetaBattleRemoveCurrentTests
{
    /// <summary>실제 CS와 제거할 전투를 준비한다.</summary>
    private static ClientChallengeGlobals Challenge()
    {
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        Memory<byte> battle = challenge.Battle(2); battle.Span[0] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(battle.Span[0x20..], 9); return challenge;
    }

    /// <summary>하차와 진단 콜백이 바꾼 현재 전투 번호를 각 반복에서 읽는다.</summary>
    [Fact]
    public void ReadsCurrentPacketAfterEachCallback()
    {
        var challenge = Challenge(); byte[] packet = [1, 0x24, 5, 0, 2];
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(5).Span[0xa4..], 3);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(6).Span[0xa4..], 4);
        int assertions = 0;
        var hooks = new ClientMetaBattleRemoveHooks { Challenge = challenge, Leave = _ => packet[4] = 3,
            Assertion = (_, _, _) => { assertions++; packet[4] = 4; }, Log = _ => { } };
        ClientMetaBattleRemove.Receive(hooks, packet); Assert.Equal(2, assertions);
    }

    /// <summary>하차 콜백이 현재 CS를 교체해도 진입 CS의 참가자들을 끝까지 검사한다.</summary>
    [Fact]
    public void KeepsEntryChallengeWhenCallbackReplacesCurrent()
    {
        var challenge = Challenge(); Memory<byte> entry = challenge.Bytes;
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(5).Span[0xa4..], 2); int assertions = 0;
        var hooks = new ClientMetaBattleRemoveHooks { Challenge = challenge,
            Leave = _ => { challenge.Current = 0; Assert.True(challenge.Prepare()); },
            Assertion = (_, _, _) => assertions++, Log = _ => { } };
        ClientMetaBattleRemove.Receive(hooks, new byte[] { 1, 0x24, 5, 0, 2 });
        Assert.False(entry.Equals(challenge.Bytes)); Assert.Equal(1, assertions);
    }
}
