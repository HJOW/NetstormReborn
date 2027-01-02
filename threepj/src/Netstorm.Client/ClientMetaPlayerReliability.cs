using System.Buffers.Binary;

namespace Netstorm.Client; // 현재 CS 참가자의 원본 신뢰도를 계산한다.

/// <summary>cpppj NativeMetaPlayerMenu.cpp의 현재 00478310 신뢰도 관문이다.</summary>
public static class ClientMetaPlayerReliability
{
    /// <summary>메타가 아니면 기록을 조회하지 않고 100을, 메타면 실제 WORD 비율을 반환한다.</summary>
    /// <param name="metamap">현재 메타맵 상태다.</param>
    /// <param name="participant">현재 40행의 참가자 번호다.</param>
    /// <param name="record">같은 실제 참가자 기록 조회다.</param>
    /// <returns>원본 정수 나눗셈 결과 또는 원본 기본값 100이다.</returns>
    public static uint Calculate(bool metamap, uint participant, Func<uint, ReadOnlyMemory<byte>>? record)
    {
        if (!metamap) return 100;
        ReadOnlySpan<byte> bytes = (record ?? throw new InvalidOperationException("메타 신뢰도의 실제 참가자 기록 미연결"))(participant).Span;
        if (bytes.Length < 0x58) throw new ArgumentOutOfRangeException(nameof(record), "메타 신뢰도의 실제 WORD 범위");
        uint games = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(0x54, 2)); if (games == 0) return 100;
        uint score = (uint)BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(0x56, 2)) * 100u / games;
        return score < 101 ? score : 100;
    }
}
