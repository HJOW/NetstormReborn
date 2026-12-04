using System.Buffers.Binary;

// Root 로그인 요청의 원문 작성 순서와 미작성 바이트를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 전역과 가변 수송으로 이어지는 Root 요청을 검사한다.</summary>
public sealed class ClientMetaRootLoginTests
{
    /// <summary>현재 서버·자기 구독자·가중치를 순서대로 읽고 같은 78바이트를 송신한다.</summary>
    [Fact]
    public void SendsCurrentFieldsAndPreservesUnwrittenAllocation()
    {
        var calls = new List<string>(); byte[]? observed = null;
        ClientMetaRootLogin.Send(11, new()
        {
            Allocation = memory => { memory.Span.Fill(0xa5); calls.Add("할당"); },
            ServerIndex = () => { calls.Add("서버번호"); return 7; },
            ServerSubscriber = index => { Assert.Equal(7, index); calls.Add("서버구독자"); return -2; },
            Subscriber = () => { calls.Add("자기구독자"); return 0x12345678; },
            Weight = () => { calls.Add("가중치"); return 0x81; },
            Send = (target, bytes) => { Assert.Equal(11, target); calls.Add("송신"); observed = bytes.ToArray(); return false; },
        });
        Assert.Equal(["할당", "서버번호", "서버구독자", "자기구독자", "가중치", "송신"], calls);
        Assert.NotNull(observed); Assert.Equal(78, observed.Length);
        Assert.Equal(new byte[] { 1, 0x16, 0, 0, 0, 1 }, observed[..6]);
        Assert.Equal(-2, BinaryPrimitives.ReadInt32LittleEndian(observed.AsSpan(6)));
        Assert.Equal(0x81u, BinaryPrimitives.ReadUInt32LittleEndian(observed.AsSpan(10)));
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(observed.AsSpan(14)));
        Assert.All(observed[18..], value => Assert.Equal(0xa5, value));
    }

    /// <summary>서버 조회 실패 시 앞선 헤더만 남고 뒤 구독자와 송신은 실행하지 않는다.</summary>
    [Fact]
    public void ServerFailureRetainsReachedPacketPrefix()
    {
        Memory<byte> packet = default; bool later = false;
        Assert.Throws<InvalidOperationException>(() => ClientMetaRootLogin.Send(10, new()
        {
            Allocation = memory => { packet = memory; memory.Span.Fill(0xcc); },
            ServerIndex = () => 5, ServerSubscriber = _ => throw new InvalidOperationException(),
            Subscriber = () => { later = true; return 0; },
        }));
        Assert.False(later); Assert.Equal(new byte[] { 1, 0x16, 0, 0, 0, 0xcc }, packet.Span[..6].ToArray());
        Assert.Equal(0xcc, packet.Span[14]);
    }
}
