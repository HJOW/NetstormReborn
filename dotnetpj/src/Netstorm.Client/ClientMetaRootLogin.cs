using System.Buffers.Binary;

// Root와 Challenge가 공유하는 Root 로그인 요청의 실제 바이트 순서를 처리한다.
namespace Netstorm.Client;

/// <summary>Root 로그인 요청이 선택하는 현재 장치다.</summary>
public sealed class ClientMetaRootLoginHooks
{
    /// <summary>원문 미작성 바이트의 현재 할당 입력이다.</summary>
    public Action<Memory<byte>>? Allocation { get; init; }
    /// <summary>현재 단계의 서버 번호다.</summary>
    public Func<int>? ServerIndex { get; init; }
    /// <summary>선택 서버의 현재 구독자 번호며 무효 번호는 0이다.</summary>
    public Func<int, int>? ServerSubscriber { get; init; }
    /// <summary>현재 자기 구독자 번호다.</summary>
    public Func<uint>? Subscriber { get; init; }
    /// <summary>현재 Core와 기술 목록으로 산출한 가중치다.</summary>
    public Func<byte>? Weight { get; init; }
    /// <summary>현재 실제 연결과 변경 가능한 패킷으로 송신한다.</summary>
    public Func<int, Memory<byte>, bool>? Send { get; init; }
}

/// <summary>MetaConnectionRuntime의 0x16 Root 로그인 요청을 작성하고 송신한다.</summary>
public static class ClientMetaRootLogin
{
    /// <summary>실제로 선택된 위치의 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("Root 로그인 실제 선택 장치 미연결");

    /// <summary>현재 할당과 전역을 원본 순서로 읽어 선택한 연결에 실제 가변 패킷을 보낸다.</summary>
    /// <param name="connection">원본이 선택한 TCP 연결 번호다.</param>
    /// <param name="hooks">현재 할당·서버·구독자·Core·송신 장치다.</param>
    public static void Send(int connection, ClientMetaRootLoginHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        byte[] packet = new byte[78]; Need(hooks.Allocation)(packet);
        packet[0] = 1; packet[1] = 0x16; packet[2] = packet[3] = 0; packet[4] = 0;
        int index = Need(hooks.ServerIndex)();
        int server = Need(hooks.ServerSubscriber)(index);
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(6), server); packet[5] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(14), Need(hooks.Subscriber)());
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(10), Need(hooks.Weight)());
        _ = Need(hooks.Send)(connection, packet);
    }
}
