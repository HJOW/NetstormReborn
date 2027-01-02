using System.Buffers.Binary;

// 원문41e280/41e230/41e0a0/41e320의 실제 저장 폭과 현재 수신 조회를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>같은 Session의 실제 신규 factory/읽기/부착과 복귀 진단이다.</summary>
public sealed class BombTimerReceiveHooks
{
    /// <summary>현재 boss 진단cc와 점유 Form 진단e6이다. 복귀하면 원문 순서를 계속한다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>현재 Kernel 종류의 새 객체를0/0 인자로 생성한다.</summary>
    public Func<uint, uint, uint, uint>? Create { get; set; }
    /// <summary>새 객체에 실제 전체 패킷을 읽힌다.</summary>
    public Action<uint, ReadOnlyMemory<byte>>? Read { get; set; }
    /// <summary>새 객체/현재 종류/현재 패킷 부모/현재 Form/flags0를 실제 부착한다.</summary>
    public Action<uint, uint, int, int, uint>? Attach { get; set; }
}

/// <summary>상태 타이머의 실제 writer/누적 reader/부모 선택/신규 수신 본체다.</summary>
public static class RawBombTimerPacket
{
    /// <summary>선택된 실제 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("상태 타이머 패킷 실제 하위 미연결");
    /// <summary>각 원문 필드에 도달한 위치에서만 실제 버퍼 폭을 확인한다.</summary>
    private static int Bound(int length, long offset, int width)
    {
        if (offset < 0 || offset > length || width > length - offset) throw new ArgumentException("상태 타이머 패킷 길이 부족");
        return (int)offset;
    }
    /// <summary>현재 호출자 버퍼에서 비정렬 원문 WORD/DWORD/QWORD를 읽는다.</summary>
    private static ulong ReadValue(ReadOnlySpan<byte> bytes, long offset, int width)
    {
        int start = Bound(bytes.Length, offset, width);
        return width switch { 2 => BinaryPrimitives.ReadUInt16LittleEndian(bytes[start..]), 4 => BinaryPrimitives.ReadUInt32LittleEndian(bytes[start..]), 8 => BinaryPrimitives.ReadUInt64LittleEndian(bytes[start..]), _ => throw new ArgumentOutOfRangeException(nameof(width)) };
    }
    /// <summary>원문 반환 길이와 선언 길이를 구별하고 WORD 절단/순서/현재 기한 비트를 보존한다.</summary>
    public static uint Write(BombEffectTimerFields fields, int form, int parent, Span<byte> packet, uint declaredLength, byte protocol = 1, byte message = 0x7d)
    {
        ushort count = unchecked((ushort)fields.Members.Count); uint length = 22u + 2u * count;
        if (packet.Length < length) throw new ArgumentException("상태 타이머 출력 버퍼 부족", nameof(packet));
        packet[0] = (byte)(protocol & 0x7f); packet[1] = message; BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], unchecked((ushort)Math.Max(4u, declaredLength)));
        BinaryPrimitives.WriteUInt16LittleEndian(packet[4..], unchecked((ushort)form)); BinaryPrimitives.WriteUInt16LittleEndian(packet[6..], unchecked((ushort)parent));
        BinaryPrimitives.WriteUInt32LittleEndian(packet[18..], fields.Flags); BinaryPrimitives.WriteUInt16LittleEndian(packet[16..], count); BinaryPrimitives.WriteUInt64LittleEndian(packet[8..], BitConverter.DoubleToUInt64Bits(fields.EndTime));
        // 실제 대상 DWORD는 이 송신 경계에서만 WORD로 줄인다.
        for (int i = 0; i < count; i++) BinaryPrimitives.WriteUInt16LittleEndian(packet[(22 + 2 * i)..], unchecked((ushort)fields.Members[i]));
        return length;
    }
    /// <summary>flags를 먼저 쓰고 기존 목록에 한도까지 덧붙이며 포화 뒤에도 모든 입력 WORD를 읽는다.</summary>
    public static void Read(BombEffectTimerFields fields, ReadOnlySpan<byte> packet)
    {
        if (fields.Capacity > int.MaxValue) throw new ArgumentException("상태 타이머의 손상된 signed 목록 범위", nameof(fields));
        fields.Flags = (uint)ReadValue(packet, 18, 4);
        // 현재 count를 매번 다시 읽고 원문 입력을 끝까지 소비한다.
        for (int i = 0; i < (int)ReadValue(packet, 16, 2); i++)
        {
            uint member = (uint)ReadValue(packet, 22L + 2L * i, 2); if (fields.Members.Count < fields.Capacity) fields.Members.Add(member);
        }
        fields.EndTime = BitConverter.UInt64BitsToDouble(ReadValue(packet, 8, 8));
    }
    /// <summary>독립 typed 송신의 실제40b390 엄격 관문으로 현재 WORD count의 길이만 확정한다.</summary>
    public static void FinalizePacket(Span<byte> packet, bool writing)
    {
        if (!writing) return; uint count = (uint)ReadValue(packet, 16, 2);
        if (count == ushort.MaxValue) throw new InvalidOperationException("원본 상태 타이머 대상 수 진단bda");
        int offset = Bound(packet.Length, 2, 2); BinaryPrimitives.WriteUInt16LittleEndian(packet[offset..], unchecked((ushort)((count + 11) * 2)));
    }
    /// <summary>상태 필터 없이 현재 목록에서 genus40000000인 첫 물리 SID를 선택한다.</summary>
    public static int Parent(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, ReadOnlySpan<uint> members)
    {
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("상태 타이머 부모의 PATCH 풀/188TYPE 필요");
        // 원문 순서대로 현재 TYPE를 읽고 free/dead/void도 추가로 제외하지 않는다.
        foreach (uint member in members)
        {
            if (member >= pool.Capacity || member > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(members), "상태 타이머 부모의 물리 SID 범위");
            int kind = pool.Slot((int)member)[10]; if (kind >= types.Count) throw new ArgumentOutOfRangeException(nameof(members), "상태 타이머 부모의 TYPE 범위");
            if ((types[kind].Flags2 & 0x40000000) != 0) return (int)member;
        }
        return 0;
    }
    /// <summary>권한 진단→현재 free Form→실제 생성/읽기 뒤 현재 종류·부모·Form을 다시 읽어 부착한다.</summary>
    public static void Receive(RawSidPool pool, Func<uint> boss, Func<uint> processType, ReadOnlyMemory<byte> packet, BombTimerReceiveHooks hooks)
    {
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("상태 타이머 수신의 PATCH 풀 필요", nameof(pool));
        if (boss() != 0) Need(hooks.Assertion)(0xcc);
        int initial = (ushort)ReadValue(packet.Span, 4, 2);
        if ((pool.Slot(initial)[11] & 1) == 0) { Need(hooks.Assertion)(0xe6); return; }
        uint token = Need(hooks.Create)(processType(), 0, 0); Need(hooks.Read)(token, packet);
        int form = (ushort)ReadValue(packet.Span, 4, 2), parent = (ushort)ReadValue(packet.Span, 6, 2);
        Need(hooks.Attach)(token, processType(), parent, form, 0);
    }
}
