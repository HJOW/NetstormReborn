using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Net;

// 메타 참가자 이동의 실제 프레임과 현재 값 재조회를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/NativeMetaParticipantMove.cpp의 mutable 패킷과 참조 값을 대조한다.</summary>
public sealed class ClientMetaParticipantMoveCurrentTests
{
    /// <summary>같은 CS·현재 전역과 장치를 제공한다.</summary>
    private sealed class Scene
    {
        /// <summary>현재 참가자 기록이다.</summary>
        public readonly ClientChallengeGlobals Challenge = new();
        /// <summary>현재 구독자다.</summary>
        public readonly UIntBox Subscriber = new();
        /// <summary>현재 known 값이다.</summary>
        public uint Known;
        /// <summary>현재 소유자다.</summary>
        public uint Owner;
        /// <summary>선택된 음향 횟수다.</summary>
        public int Kicked, Music;
        /// <summary>원본 CS를 준비한다.</summary>
        public Scene() => Assert.True(Challenge.Prepare());
        /// <summary>현재 값을 매번 읽는 장치들이다.</summary>
        public ClientMetaParticipantMoveHooks Hooks() => new()
        {
            Challenge = Challenge, OwnerModeChallenge = () => true, Subscriber = Subscriber, Known = () => Known,
            Owner = () => Owner, Assertion = (_, _, _) => { }, Kick = (_, _) => { }, Battle = _ => { },
            KickedSound = () => Kicked++, DropSound = () => { }, Thunder = (_, _) => { }, Music = () => Music++,
            Seat = (_, _, _) => [0, 0], Animate = _ => { }, ResetOptions = _ => { }, SendOptions = (_, _) => { },
            ChatMode = _ => { }, ChatMembers = () => { }, RefreshInfo = () => { }, Update = (_, _) => { },
            RefreshCore = () => { }, RebuildName = _ => { },
        };
        /// <summary>현재 같은 분배기에 수신기를 설치한다.</summary>
        public RawPacketDispatch Dispatch(ClientMetaParticipantMoveHooks hooks)
        {
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078,
                new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } });
            ClientMetaParticipantMove.Install(dispatch, hooks); return dispatch;
        }
        /// <summary>실제 고정 길이의 원본 패킷이다.</summary>
        public static byte[] Packet(byte id, byte flags, byte battle = 0)
        {
            byte[] packet = new byte[17]; packet[0] = 1; packet[1] = 0x22; packet[2] = 17;
            packet[4] = id; packet[5] = flags; packet[0xf] = battle; return packet;
        }
    }

    /// <summary>실제 프레임의 킥 플래그는 수신 뒤 같은 버퍼에서 지워진다.</summary>
    [Fact]
    public void DispatchMutatesTheActualFrame()
    {
        var scene = new Scene(); byte[] packet = Scene.Packet(1, 8); var dispatch = scene.Dispatch(scene.Hooks());
        Assert.True(dispatch.DispatchFrame(new PacketConnection(), packet)); Assert.Equal(0, packet[5] & 8);
    }

    /// <summary>후행 표시가 실패해도 앞서 수정한 같은 프레임은 원본처럼 유지된다.</summary>
    [Fact]
    public void FailedLaterEffectKeepsFrameMutation()
    {
        var scene = new Scene(); byte[] packet = Scene.Packet(1, 8); var hooks = scene.Hooks();
        hooks.Update = (_, _) => throw new InvalidOperationException("후행 표시 실패");
        Assert.Throws<InvalidOperationException>(() => scene.Dispatch(hooks).DispatchFrame(new PacketConnection(), packet));
        Assert.Equal(0, packet[5] & 8);
    }

    /// <summary>킥 콜백이 바꾼 구독자를 현재 참가자와 비교한다.</summary>
    [Fact]
    public void ReadsSubscriberAfterKick()
    {
        var scene = new Scene(); Memory<byte> participant = scene.Challenge.Participant(1);
        BinaryPrimitives.WriteUInt32LittleEndian(participant.Span[4..], 7);
        BinaryPrimitives.WriteUInt32LittleEndian(participant.Span[0xa4..], 1);
        var hooks = scene.Hooks(); hooks.Kick = (_, _) => { scene.Subscriber.Value = 7; participant.Span[0xa4] = 0; };
        scene.Dispatch(hooks).InvokeDirect(0x22, 9, null, Scene.Packet(1, 8)); Assert.Equal(1, scene.Kicked);
    }

    /// <summary>천둥 콜백이 바꾼 known 값을 읽어 현재 자기 참가자의 음악을 선택한다.</summary>
    [Fact]
    public void ReadsKnownAfterThunder()
    {
        var scene = new Scene { Owner = 1 }; scene.Challenge.Battle(1).Span[0] = 1;
        var hooks = scene.Hooks(); hooks.Thunder = (_, _) => scene.Known = 1;
        scene.Dispatch(hooks).InvokeDirect(0x22, 9, null, Scene.Packet(1, 0, 1)); Assert.Equal(1, scene.Music);
    }
}
