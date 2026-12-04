using System.Buffers.Binary;

// Challenge 로그인 요청의 현재 전역과 원본 쓰기 순서를 처리한다.
namespace Netstorm.Client;

/// <summary>Challenge 로그인 요청이 선택하는 현재 실제 장치다.</summary>
public sealed class ClientMetaChallengeLoginHooks
{
    /// <summary>현재 채팅 관리자를 재생성한다.</summary>
    public Action? InitializeChat { get; init; }
    /// <summary>미작성 바이트를 현재 할당 입력으로 채운다.</summary>
    public Action<Memory<byte>>? Allocation { get; init; }
    /// <summary>현재 자기 구독자 번호다.</summary>
    public Func<uint>? Subscriber { get; init; }
    /// <summary>같은 현재 상태 144바이트다.</summary>
    public Func<Memory<byte>>? CurrentState { get; init; }
    /// <summary>현재 Core 10바이트를 선택한다.</summary>
    public Func<Memory<byte>>? Core { get; init; }
    /// <summary>선택한 현재 Core와 기술 목록의 가중치다.</summary>
    public Func<Memory<byte>, byte>? Weight { get; init; }
    /// <summary>현재 원본 언어 번호다.</summary>
    public Func<int>? Language { get; init; }
    /// <summary>현재 CD 확인 결과다.</summary>
    public Func<bool>? CdPresent { get; init; }
    /// <summary>현재 진단 통과 여부다.</summary>
    public Func<bool>? PassedDiagnostics { get; init; }
    /// <summary>현재 실제 NUL 종료 사용자 이름이다.</summary>
    public Func<ReadOnlyMemory<byte>>? Handle { get; init; }
    /// <summary>현재 실제 TCP에 변경 가능한 패킷을 보낸다.</summary>
    public Func<int, Memory<byte>, bool>? Send { get; init; }
}

/// <summary>MetaConnectionRuntime의 0x1c Challenge 로그인 본체다.</summary>
public static class ClientMetaChallengeLogin
{
    /// <summary>선택된 실제 장치만 해당 시점에 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("Challenge 로그인 실제 선택 장치 미연결");
    /// <summary>현재 상태의 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(Memory<byte> state, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(state.Span[offset..]);
    /// <summary>현재 장치로 원본 300BYTE 요청을 구성하고 같은 실제 11 연결에 송신한다.</summary>
    public static void Send(ClientMetaChallengeLoginHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks); Need(hooks.InitializeChat)();
        byte[] packet = new byte[300]; Need(hooks.Allocation)(packet);
        packet[0] = 1; packet[1] = 0x1c; packet[2] = packet[3] = 0;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), 10);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6), 78);
        uint subscriber = Need(hooks.Subscriber)();
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(11), subscriber == 0 ? uint.MaxValue : subscriber);
        Memory<byte> state = Need(hooks.CurrentState)();
        packet[19] = unchecked((byte)Read(state, 0x34));
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(20), Read(state, 0x48));
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(24), unchecked((ushort)Read(state, 0x4c)));
        Memory<byte> core = Need(hooks.Core)();
        if (core.Length < 10) throw new ArgumentOutOfRangeException(nameof(hooks), "Challenge 로그인 현재 Core10BYTE 부족");
        core.Span[..10].CopyTo(packet.AsSpan(26));
        packet[36] = Need(hooks.Weight)(Need(hooks.Core)());
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(37), 0);
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(15), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(8), 78);
        packet[10] = unchecked((byte)Need(hooks.Language)());
        if (!Need(hooks.CdPresent)()) BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(37), 0x200);
        if (!Need(hooks.PassedDiagnostics)())
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(37), (uint)(BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(37)) | 0x800));
        ReadOnlyMemory<byte> handle = Need(hooks.Handle)(); int end = handle.Span.IndexOf((byte)0);
        if (end < 0) throw new ArgumentOutOfRangeException(nameof(hooks), "Challenge 로그인 현재 이름 NUL 없음");
        int length = end + 1;
        if (length > byte.MaxValue || length > packet.Length - 46) throw new ArgumentOutOfRangeException(nameof(hooks), "Challenge 로그인 현재 이름 범위 초과");
        packet[45] = unchecked((byte)length); handle.Span[..length].CopyTo(packet.AsSpan(46));
        _ = Need(hooks.Send)(11, packet);
    }
}
