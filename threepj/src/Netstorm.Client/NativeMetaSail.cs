using System.Buffers.Binary;
using Netstorm.Client.Input;

// cpppj/src/client/NativeMetaSail.cpp의 메타 전투 참가(좌석)·임의 위치 항해 요청이다. 고정 14바이트 1eh를 TCP 11로 보내고
// 자기 참가자 기록과 섬 이동 연출을 바꾼다. 2026-12-20 2.341에서 추가했다. 그전에는 메타맵에서 섬을 옮길 수 없었다.
namespace Netstorm.Client;

/// <summary>항해 요청이 선택하는 실제 장치다. 2026-12-20 2.341에서 추가했다.</summary>
public sealed class NativeMetaSailHooks
{
    /// <summary>현재 자기 구독자 번호다. 검색 직전에 읽는다.</summary>
    public required Func<uint> Subscriber { get; init; }

    /// <summary>참가자·전투·좌석의 현재 좌표다.</summary>
    public required Func<ReadOnlyMemory<byte>, uint, uint, float[]> Seat { get; init; }

    /// <summary>14바이트 1eh를 TCP 11로 보낸다.</summary>
    public required Action<byte[]> Send { get; init; }

    /// <summary>같은 참가자의 섬 이동 연출을 새 목표로 바꾼다.</summary>
    public required Action<ReadOnlyMemory<byte>> Animate { get; init; }
}

/// <summary>입력 큐의 6b/6c/e3/fe 명령이 선택하는 장치다. 2026-12-20 2.341에서 추가했다.</summary>
public sealed class NativeMetaSailInputHooks
{
    /// <summary>접속 진단 통과 값이다.</summary>
    public required Func<int> PassedDiagnostics { get; init; }

    /// <summary>진단 실패 경고를 끈 설정 값이다.</summary>
    public required Func<int> NoShowWarning { get; init; }

    /// <summary>현재 서버 선택 번호다.</summary>
    public required Func<int> ServerSelection { get; init; }

    /// <summary>전투의 빈 좌석 수다.</summary>
    public required Func<uint, uint> FreeSlots { get; init; }

    /// <summary>안내 창을 연다.</summary>
    public required Action<string> Tell { get; init; }

    /// <summary>좌석 참가를 요청한다.</summary>
    public required Action<uint> Join { get; init; }

    /// <summary>지정 위치로 항해한다. 값은 float32 좌표 두 개의 비트다.</summary>
    public required Action<uint, uint> Sail { get; init; }

    /// <summary>진단 실패 경고를 끄는 설정을 저장한다.</summary>
    public required Action Suppress { get; init; }
}

/// <summary>메타 참가·항해의 송신과 기록 쓰기 순서를 원문대로 처리한다. 2026-12-20 2.341에서 추가했다.</summary>
public static class NativeMetaSail
{
    /// <summary>임의 위치 항해 명령이다.</summary>
    public const uint PositionCommand = 0x0200006cu;

    /// <summary>좌석 참가 명령(경고 확인 포함)이다.</summary>
    public const uint JoinCommand = 0x0200006bu;

    /// <summary>경고를 확인한 좌석 참가 명령이다.</summary>
    public const uint ConfirmedJoinCommand = 0x020000e3u;

    /// <summary>경고를 끄고 참가하는 명령이다.</summary>
    public const uint SuppressedJoinCommand = 0x020000feu;

    /// <summary>좌석에 참가한다. 좌석·전투 번호 → 자기 검색 → 좌표·기록 쓰기 → 송신 → 연출 순서다(42be00).</summary>
    public static void Join(ClientChallengeGlobals challenge, uint parameter, NativeMetaSailHooks hooks)
    {
        byte[] packet = Packet();
        uint seat = parameter & 15, battle = (parameter >> 8) & 255;
        packet[12] = (byte)battle;
        packet[13] = (byte)seat;
        Memory<byte> own = Own(challenge, hooks);
        float[] point = hooks.Seat(own, battle, seat);
        BinaryPrimitives.WriteSingleLittleEndian(own.Span[0x9c..], point[0]);
        BinaryPrimitives.WriteSingleLittleEndian(own.Span[0xa0..], point[1]);
        own.Span.Slice(0x9c, 8).CopyTo(packet.AsSpan(4));
        hooks.Send(packet);
        hooks.Animate(own);
    }

    /// <summary>임의 위치로 항해한다. 송신 → 자기 검색 → 기록 쓰기 → 연출 순서다(42beb0).</summary>
    public static void Sail(ClientChallengeGlobals challenge, uint xBits, uint yBits, NativeMetaSailHooks hooks)
    {
        byte[] packet = Packet();
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4), xBits);
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8), yBits);
        hooks.Send(packet);
        Memory<byte> own = Own(challenge, hooks);
        BinaryPrimitives.WriteUInt32LittleEndian(own.Span[0x9c..], xBits);
        BinaryPrimitives.WriteUInt32LittleEndian(own.Span[0xa0..], yBits);
        hooks.Animate(own);
    }

    /// <summary>항해·참가 명령이면 처리하고 참을 돌려준다. 뗌은 장치를 읽지 않고 소비한다.</summary>
    public static bool Dispatch(InputEvent input, Func<NativeMetaSailInputHooks> bind)
    {
        uint code = input.Code & 0x03ffffffu;
        if (code is not (PositionCommand or JoinCommand or ConfirmedJoinCommand or SuppressedJoinCommand)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        NativeMetaSailInputHooks hooks = bind();
        uint parameter = unchecked((uint)input.Y);
        if (code == PositionCommand)
        {
            // 상위 WORD는 부호 있는 X, 하위 WORD는 부호 없는 Y다.
            hooks.Sail(BitConverter.SingleToUInt32Bits(input.Y >> 16), BitConverter.SingleToUInt32Bits(parameter & 65535u));
        }
        else if (code == JoinCommand)
        {
            bool warn = hooks.PassedDiagnostics() == 0 && hooks.NoShowWarning() == 0 && hooks.ServerSelection() != -1;
            uint battle = unchecked((uint)(input.Y >> 8));
            if (hooks.FreeSlots(battle) == 8 && warn) hooks.Tell($"WarnFailedDiags({input.Y})");
            else hooks.Join(parameter);
        }
        else
        {
            if (code == SuppressedJoinCommand) hooks.Suppress();
            hooks.Join(parameter);
        }

        return true;
    }

    /// <summary>고정 머리(1, 1eh, 길이 14)를 가진 패킷이다.</summary>
    private static byte[] Packet()
    {
        var packet = new byte[14];
        packet[0] = 1;
        packet[1] = 0x1e;
        packet[2] = 14;
        return packet;
    }

    /// <summary>현재 자기 구독자의 참가자 기록이다.</summary>
    private static Memory<byte> Own(ClientChallengeGlobals challenge, NativeMetaSailHooks hooks) =>
        challenge.Participant(challenge.FindParticipantBySubscriber(hooks.Subscriber())
            ?? throw new InvalidOperationException("메타 항해의 현재 참가자 없음"));
}
