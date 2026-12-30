using System.Buffers.Binary;
using Netstorm.Client;

namespace Netstorm.Client.Tests; // 현재 참가자 WORD의 원본 신뢰도 판정을 검사한다.

/// <summary>메타 신뢰도의 분모·정수 나눗셈과 조회 관문이다.</summary>
public sealed class ClientMetaPlayerReliabilityTests
{
    /// <summary>비메타는 기록을 읽지 않고 100을 반환한다.</summary>
    [Fact]
    public void NonMetaDoesNotReadRecords()
    {
        Assert.Equal(100u, ClientMetaPlayerReliability.Calculate(false, 7, _ => throw new InvalidOperationException()));
    }

    /// <summary>현재 WORD 비율을 절삭하고 분모 0과 초과 비율은 100을 반환한다.</summary>
    [Fact]
    public void MetaUsesCurrentWordsAndBounds()
    {
        // 2번 참가자 기록의 메모리 구간을 돌려준다.
        byte[] storage = new byte[12 + 460]; ReadOnlyMemory<byte> Record(uint index) { Assert.Equal(2u, index); return storage.AsMemory(12, 460); }
        Assert.Equal(100u, ClientMetaPlayerReliability.Calculate(true, 2, Record));
        BinaryPrimitives.WriteUInt16LittleEndian(storage.AsSpan(12 + 0x54, 2), 3);
        BinaryPrimitives.WriteUInt16LittleEndian(storage.AsSpan(12 + 0x56, 2), 2);
        Assert.Equal(66u, ClientMetaPlayerReliability.Calculate(true, 2, Record));
        BinaryPrimitives.WriteUInt16LittleEndian(storage.AsSpan(12 + 0x56, 2), 4);
        Assert.Equal(100u, ClientMetaPlayerReliability.Calculate(true, 2, Record));
        Assert.Throws<InvalidOperationException>(() => ClientMetaPlayerReliability.Calculate(true, 2, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaPlayerReliability.Calculate(true, 2, _ => new byte[0x57]));
    }
}
