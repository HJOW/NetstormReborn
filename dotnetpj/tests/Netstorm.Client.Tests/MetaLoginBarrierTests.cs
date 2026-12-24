using System.Buffers.Binary;
using Netstorm.Core.Original;
using Xunit;

// 메타→전투 초기 Login 경합(DN-CP1563-1)의 27h 보관 판정 시험이다. (2026-12-24 DN 2.443에서 추가)
namespace Netstorm.Client.Tests;

/// <summary>cpppj NativeMetaLoginBarrierTests와 같은 CS 조건으로 배정 상대 27h만 보관하는지 고정한다.</summary>
/// <remarks>근거: cpppj NativeLoginPacketReceivers.cpp PauseNativeMetaLoginFrame(CP1563). 2026-12-24 DN 2.443에서 추가했다.</remarks>
public sealed class MetaLoginBarrierTests
{
    /// <summary>자기(owner 2, 준비된 master)와 상대(참가자 5, 좌석 sender-1=2)를 같은 전투 3에 앉힌 CS를 만든다.</summary>
    private static ClientChallengeGlobals Seated(uint ownFlags = 0x2007, uint peerSeat = 2)
    {
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        Span<byte> own = challenge.Participant(2).Span, peer = challenge.Participant(5).Span, battle = challenge.Battle(3).Span;
        BinaryPrimitives.WriteUInt32LittleEndian(own[0x64..], ownFlags); BinaryPrimitives.WriteUInt32LittleEndian(own[0xa4..], 3);
        BinaryPrimitives.WriteUInt32LittleEndian(battle[(0x38 + 2 * 4)..], 5);
        BinaryPrimitives.WriteUInt32LittleEndian(peer[0x64..], 3); BinaryPrimitives.WriteUInt32LittleEndian(peer[0xa4..], 3); BinaryPrimitives.WriteUInt32LittleEndian(peer[0xa8..], peerSeat);
        return challenge;
    }

    /// <summary>길이 WORD가 맞는 패킷 하나를 만든다.</summary>
    private static byte[] Packet(byte type, int length) { byte[] bytes = new byte[length]; bytes[0] = 1; bytes[1] = type; bytes[2] = (byte)length; bytes[3] = (byte)(length >> 8); return bytes; }

    /// <summary>배정 상대의 완성 27h와 27h를 담은 평탄한 집합만 보관한다.</summary>
    [Fact]
    public void HoldsAssignedPeerLoginOnly()
    {
        var cs = Seated();
        Assert.True(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, false, cs, 2, 3, Packet(0x27, 20)));
        byte[] aggregate = [1, 4, 28, 0, .. Packet(0x64, 4), .. Packet(0x27, 20)];
        Assert.True(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, false, cs, 2, 3, aggregate));
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, false, cs, 2, 3, Packet(0x64, 4)));
    }

    /// <summary>서버·전투 모드·메타 아님·미확정·잘못된 sender·좌석 불일치·master 통지 전·길이 불일치는 보관하지 않는다.</summary>
    [Fact]
    public void RejectsOtherModesAndSeats()
    {
        var cs = Seated(); byte[] login = Packet(0x27, 20);
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(true, 1, true, false, cs, 2, 3, login));
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, true, cs, 2, 3, login));
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, false, false, cs, 2, 3, login));
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 0, true, false, cs, 2, 3, login));
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, false, cs, 2, 9, login));
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, false, cs, 2, 4, login));
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, false, Seated(ownFlags: 0x7), 2, 3, login));
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, false, Seated(peerSeat: 1), 2, 3, login));
        byte[] wrongLength = Packet(0x27, 20); wrongLength[2] = 19;
        Assert.False(NativeLoginPacketReceivers.PauseMetaLoginFrame(false, 1, true, false, cs, 2, 3, wrongLength));
    }
}
