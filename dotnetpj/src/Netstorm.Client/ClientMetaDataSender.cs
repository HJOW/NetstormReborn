using System.Buffers.Binary;

// 실제 Meta 연결에 전달할 가변 0x67 바이트를 원문 순서로 만든다.
namespace Netstorm.Client;

/// <summary>전투 메타자료의 원문 166BYTE 한도와 실제 송신 장치를 연결한다.</summary>
public static class ClientMetaDataSender
{
    /// <summary>자료를 같은 선언 길이 4의 가변 패킷에 복사한 뒤 선택된 실제 장치로 보낸다.</summary>
    /// <param name="key">전투 번호의 하위 바이트다.</param>
    /// <param name="data">현재 복사할 자료다.</param>
    /// <param name="count">원문 DWORD 자료 길이다.</param>
    /// <param name="send">같은 가변 패킷을 실제 전송에 빌려주는 장치다.</param>
    public static void Send(uint key, ReadOnlyMemory<byte> data, uint count, Func<Memory<byte>, bool> send)
    {
        if (unchecked((int)count) >= 160) return;
        if (count > 159) throw new ArgumentOutOfRangeException(nameof(count), "메타자료의 음수 원문 할당/복사 물리 범위");
        byte[] packet = new byte[checked((int)count + 7)]; Array.Fill(packet, (byte)0xff);
        packet[0] = 1; packet[1] = 0x67; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), 4);
        packet[4] = unchecked((byte)key); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(5), (ushort)count);
        uint offset = 0;
        // 원문의 DWORD별 실제 읽기 뒤 쓰기 순서를 유지한다.
        for (; offset + 4 <= count; offset += 4)
        {
            if (offset > data.Length || data.Length - offset < 4) throw new ArgumentOutOfRangeException(nameof(data), "메타자료의 실제 source DWORD 부족");
            data.Span.Slice((int)offset, 4).CopyTo(packet.AsSpan((int)offset + 7, 4));
        }
        // 남은 0~3바이트는 각 읽기 뒤에 쓴다.
        for (; offset < count; offset++)
        {
            if (offset >= data.Length) throw new ArgumentOutOfRangeException(nameof(data), "메타자료의 실제 source BYTE 부족");
            packet[(int)offset + 7] = data.Span[(int)offset];
        }
        _ = (send ?? throw new InvalidOperationException("메타자료의 실제 송신 장치 미연결"))(packet);
    }
}
