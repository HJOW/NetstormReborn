using System.Buffers.Binary;

// 건설 확정의 실제512BYTE 지역 통지와 가변 길이 최종화·현재 필드 조회를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>Confirm 입구에서 읽는 현재 메시지 등록 BYTE/BYTE/WORD다.</summary>
public sealed class ConstructionPacketHeader
{
    /// <summary>PATCH0052edea의 현재 메시지 BYTE다.</summary>
    public byte Message { get; set; } = 0x3f;
    /// <summary>PATCH0052edeb의 현재 프로토콜이며 작성 시 상위 비트만 제거한다.</summary>
    public byte Protocol { get; set; } = 1;
    /// <summary>00544c58의 현재 선언 길이며 초기 helper에서만 최소4를 적용한다.</summary>
    public ushort DeclaredLength { get; set; }
}
/// <summary>건설 통지의 typed 필드이며 실제 wire 조회에는 현재 버퍼 뷰를 사용한다.</summary>
public sealed class ConstructionNotice
{
    /// <summary>통지+4의 타입 BYTE다.</summary>
    public byte Type { get; set; }
    /// <summary>통지+5의 x 좌표 비트다.</summary>
    public float X { get; set; }
    /// <summary>통지+9의 y 좌표 비트다.</summary>
    public float Y { get; set; }
    /// <summary>통지+0xd의 decoder 인자 BYTE다.</summary>
    public byte Argument { get; set; }
    /// <summary>통지+0xe의 방향 BYTE다.</summary>
    public byte Direction { get; set; }
    /// <summary>통지+0xf의 소유자 BYTE다.</summary>
    public byte Player { get; set; }
    /// <summary>통지+0x10의 배치 플래그 BYTE다.</summary>
    public byte Flags { get; set; }
    /// <summary>통지+0x11의 다리 품질 BYTE다.</summary>
    public byte Quality { get; set; }
    /// <summary>통지+0x12의 사제 도착 시각 하위 DWORD다.</summary>
    public uint TimeLow { get; set; }
    /// <summary>통지+0x16의 사제 도착 시각 상위 DWORD다.</summary>
    public uint TimeHigh { get; set; }
    /// <summary>통지+0x1b부터 작성하는 decoder 순서의 SID WORD 목록이다.</summary>
    public List<ushort> Sids { get; } = [];
}
/// <summary>같은 원문 BYTE 버퍼를 빌려 각 필드의 실제 소비 위치에서만 읽는다.</summary>
public sealed class ConstructionPacketView
{
    /// <summary>방송/직접 수신이 공유하는 같은 현재 메모리이며 내용 사본을 만들지 않는다.</summary>
    private readonly ReadOnlyMemory<byte> _packet;
    /// <summary>전체 필드/SID/선언 길이를 선검사하지 않고 현재 물리 참조만 빌린다.</summary>
    public ConstructionPacketView(ReadOnlyMemory<byte> packet) => _packet = packet;
    /// <summary>선택된 필드의 물리 범위만 보호하고 앞선 부분 효과를 되돌리지 않는다.</summary>
    private uint Read(long offset, int width)
    {
        if (offset > _packet.Length || width > _packet.Length - offset) throw new ArgumentOutOfRangeException(nameof(offset), "건설 통지의 현재 wire 필드 물리 부족");
        ReadOnlySpan<byte> raw = _packet.Span.Slice((int)offset, width); uint value = 0;
        // 비정렬 WORD/DWORD를 낮은 BYTE부터 지정 폭만 조립한다.
        for (int index = 0; index < width; index++) value |= (uint)raw[index] << (8 * index);
        return value;
    }
    /// <summary>현재 타입 BYTE를 읽는다.</summary>
    public uint Type() => Read(4, 1);
    /// <summary>현재 x 좌표의 비정렬 float 비트를 읽는다.</summary>
    public float X() => BitConverter.UInt32BitsToSingle(Read(5, 4));
    /// <summary>현재 y 좌표의 비정렬 float 비트를 읽는다.</summary>
    public float Y() => BitConverter.UInt32BitsToSingle(Read(9, 4));
    /// <summary>진입에서 보관할 현재 decoder 인자 BYTE다.</summary>
    public uint Argument() => Read(13, 1);
    /// <summary>진입에서 보관할 현재 방향 BYTE다.</summary>
    public uint Direction() => Read(14, 1);
    /// <summary>각 하위 효과 뒤 다시 조회하는 현재 소유자 BYTE다.</summary>
    public uint Player() => Read(15, 1);
    /// <summary>Clear 뒤 abstract/Builder 선택에 사용하는 현재 플래그 BYTE다.</summary>
    public uint Flags() => Read(16, 1);
    /// <summary>Place 직전 보관할 현재 품질 BYTE다.</summary>
    public uint Quality() => Read(17, 1);
    /// <summary>Builder 이동 분기에서만 읽는 현재 시각 하위 DWORD다.</summary>
    public uint TimeLow() => Read(18, 4);
    /// <summary>Builder 이동 분기에서만 읽는 현재 시각 상위 DWORD다.</summary>
    public uint TimeHigh() => Read(22, 4);
    /// <summary>Place에 전달할 현재 선언 SID 개수 BYTE다.</summary>
    public uint SidCount() => Read(26, 1);
    /// <summary>선언 count/정상19개 제한을 앞세우지 않고 요청한 현재 WORD만 읽는다.</summary>
    public ushort SidAt(uint index) => (ushort)Read(RawConstructionPacket.PayloadStart + (long)index * 2, 2);
}
/// <summary>004df590 초기화/필드 작성과0040a800 송신 직전 길이 확정을 분리한다.</summary>
public static class RawConstructionPacket
{
    /// <summary>Confirm이 호출별로 소유하는 실제 지역 예약 크기다.</summary>
    public const int TemporarySize = 512;
    /// <summary>첫 SID WORD가 시작하는 실제 비정렬 위치다.</summary>
    public const int PayloadStart = 27;
    /// <summary>typed 정상 writer에서 허용하는 SID 개수 상한이다.</summary>
    public const int MaxSids = 19;
    /// <summary>decoder/Create 전에 첫512BYTE만ff로 지우고 현재 헤더/최소 길이만 기록한다.</summary>
    public static void Initialize(ConstructionPacketHeader header, Span<byte> packet)
    {
        ArgumentNullException.ThrowIfNull(header); if (packet.Length < TemporarySize) throw new ArgumentOutOfRangeException(nameof(packet), "건설 초기 패킷512BYTE 물리 부족");
        packet[..TemporarySize].Fill(0xff); packet[0] = (byte)(header.Protocol & 0x7f); packet[1] = header.Message; BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], (ushort)Math.Max(4, (int)header.DeclaredLength));
    }
    /// <summary>전체512BYTE를 초기화하고 SID→원본 필드 순서로 작성하며 호출자 꼬리는 보존한다.</summary>
    public static int Write(ConstructionNotice notice, ConstructionPacketHeader header, Span<byte> packet)
    {
        ArgumentNullException.ThrowIfNull(notice); if (packet.Length < TemporarySize || notice.Sids.Count > MaxSids) throw new ArgumentOutOfRangeException(nameof(packet), "건설 패킷512BYTE/정상SID19개 범위 오류");
        Initialize(header, packet);
        // 원문 decoder 순서대로 현재 SID 목록의 각 WORD를 먼저 기록한다.
        for (int index = 0; index < notice.Sids.Count; index++) BinaryPrimitives.WriteUInt16LittleEndian(packet[(PayloadStart + index * 2)..], notice.Sids[index]);
        packet[4] = notice.Type; BinaryPrimitives.WriteUInt32LittleEndian(packet[5..], BitConverter.SingleToUInt32Bits(notice.X)); BinaryPrimitives.WriteUInt32LittleEndian(packet[9..], BitConverter.SingleToUInt32Bits(notice.Y));
        packet[14] = notice.Direction; packet[13] = notice.Argument; packet[15] = notice.Player; BinaryPrimitives.WriteUInt32LittleEndian(packet[18..], notice.TimeLow); packet[26] = (byte)notice.Sids.Count; BinaryPrimitives.WriteUInt32LittleEndian(packet[22..], notice.TimeHigh); packet[16] = notice.Flags; packet[17] = notice.Quality;
        return TemporarySize;
    }
    /// <summary>sending0이면 아무 바이트도 읽지 않고255 진단 정상 복귀 뒤 현재 count로 길이를 갱신한다.</summary>
    public static void FinalizeLength(Span<byte> packet, bool sending, Action? invalidCount = null)
    {
        if (!sending) return; if (packet.Length < PayloadStart) throw new ArgumentOutOfRangeException(nameof(packet), "건설 패킷 길이 확정의 현재 버퍼 부족");
        if (packet[26] == 255) { if (invalidCount is null) throw new InvalidOperationException("건설 패킷sidCount 원본 진단 미연결"); invalidCount(); }
        BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], (ushort)((uint)packet[26] * 2 + PayloadStart));
    }
}
