using Netstorm.Net;

// 실제 메타 송신이 공유하는 Client 테스트 네임스페이스다.
namespace Netstorm.Client.Tests;

// 전투 메타자료의 실제 가변 송신 경계와 범위를 검사한다.
public sealed class ClientMetaDataSenderTests
{
    /// <summary>현재 자료의 지정 폭만 복사하고 원문 헤더를 같은 가변 배열로 보낸다.</summary>
    [Fact]
    public void SendsExactHeaderAndBytesWithoutChangingSource()
    {
        byte[] source = [1, 2, 3, 4, 5, 6, 7, 8]; byte[]? observed = null;
        ClientMetaDataSender.Send(0x123, source, 7, packet => { observed = packet.ToArray(); packet.Span[2] = 14; return true; });
        Assert.Equal(new byte[] { 1, 0x67, 4, 0, 0x23, 7, 0, 1, 2, 3, 4, 5, 6, 7 }, observed);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, source);
    }

    /// <summary>원문의 길이 관문과 짧은 입력은 송신 전에 같은 순서로 처리한다.</summary>
    [Fact]
    public void SizeGuardAndTruncatedSourceDoNotSend()
    {
        // 실제 송신 선택 횟수를 기록한다.
        // 송신 호출 횟수를 세고 성공을 돌려준다.
        int calls = 0; bool Send(Memory<byte> _) { calls++; return true; }
        ClientMetaDataSender.Send(0, ReadOnlyMemory<byte>.Empty, 160, Send);
        ClientMetaDataSender.Send(0, ReadOnlyMemory<byte>.Empty, 160, null!);
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaDataSender.Send(0, ReadOnlyMemory<byte>.Empty, uint.MaxValue, Send));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaDataSender.Send(0, new byte[3], 4, Send));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMetaDataSender.Send(0, new byte[4], 5, Send));
        Assert.Equal(0, calls);
    }

    /// <summary>최대 159바이트와 0바이트는 각각 실제 크기를 보존한다.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(159)]
    public void BoundaryLengthsArePassedToSender(int length)
    {
        byte[] source = Enumerable.Range(0, length).Select(value => (byte)value).ToArray();
        ClientMetaDataSender.Send(1, source, (uint)length, packet => { Assert.Equal(length + 7, packet.Length); Assert.Equal(source, packet.Span[7..].ToArray()); return false; });
    }

    /// <summary>같은 11번 원문 Registry를 거쳐 현재 노드의 가변 송신 장치로 전달한다.</summary>
    [Fact]
    public void CurrentRegistrySlotElevenReceivesSameMutablePacket()
    {
        var registry = new RawConnectionRegistry(); byte[]? observed = null;
        uint token = registry.Track(new PacketConnection(), () => { }, () => { }, packet => { observed = packet.ToArray(); packet.Span[2] = 9; });
        registry.Cleanup().Transceivers[11] = token;
        ClientMetaDataSender.Send(2, new byte[] { 7, 8 }, 2,
            packet => registry.SendMutableNative(11, packet, ReadOnlyMemory<byte>.Empty, (_, _, _) => throw new InvalidOperationException()));
        Assert.Equal(new byte[] { 1, 0x67, 4, 0, 2, 2, 0, 7, 8 }, observed);
        registry.Cleanup().Transceivers[11] = 0;
        ClientMetaDataSender.Send(2, new byte[] { 9 }, 1,
            packet => registry.SendMutableNative(11, packet, ReadOnlyMemory<byte>.Empty, (_, _, _) => throw new InvalidOperationException()));
        Assert.Equal(7, observed![7]);
    }
}
