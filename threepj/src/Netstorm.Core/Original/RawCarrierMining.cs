using System.Buffers.Binary;

// RawCarrierMining.cpp의 채취 통지 작성·송신·같은 패킷 로컬 처리를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>실제 현재 헤더와 두 소비자를 빌리는 PATCH 채취 통지다.</summary>
public sealed class RawCarrierMining
{
    /// <summary>같은 수신 대상의 실제 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>작성 직전에 읽는 현재 메시지·프로토콜·선언 길이다.</summary>
    private readonly Func<FormPacketHeader> _header;
    /// <summary>로컬 수신보다 먼저 실행할 실제 송신이다.</summary>
    private readonly Action<Memory<byte>>? _broadcast;
    /// <summary>송신 뒤 같은 여섯 바이트를 처리하는 실제 로컬 수신이다.</summary>
    private readonly Action<ReadOnlyMemory<byte>>? _receive;

    /// <summary>같은 PATCH 풀과 현재 헤더·효과를 보관하며 설치 중 게임값을 읽지 않는다.</summary>
    public RawCarrierMining(RawSidPool pool, Func<FormPacketHeader> header,
        Action<Memory<byte>>? broadcast, Action<ReadOnlyMemory<byte>>? receive)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(header);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("채취 통지 판본 오류", nameof(pool));
        Pool = pool; _header = header; _broadcast = broadcast; _receive = receive;
    }

    /// <summary>지면 사전 조회 없이 현재 헤더를 한 번 작성하고 송신 성공 뒤 같은 버퍼를 수신한다.</summary>
    public void Notify(ushort geyser)
    {
        FormPacketHeader header = _header();
        byte[] packet = new byte[6]; packet[0] = (byte)(header.Protocol & 0x7f); packet[1] = header.Message;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), header.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4), geyser);
        (_broadcast ?? throw new InvalidOperationException("채취 통지 실제 송신 미연결"))(packet);
        (_receive ?? throw new InvalidOperationException("채취 통지 실제 수신 미연결"))(packet);
    }
}
