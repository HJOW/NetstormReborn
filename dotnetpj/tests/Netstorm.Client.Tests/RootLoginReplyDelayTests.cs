using Netstorm.Client;
using Netstorm.Core.Original;
using Netstorm.Net;
using Xunit;

// 원문 47BYTE 관찰기와 Client의 strict compact 지연 복제 경계를 함께 검사한다(cpppj tests/RootLoginReplyDelayTests.cpp 이식). (2026-12-24 DN 2.436 DN-CP1447-1에서 추가)
namespace Netstorm.Client.Tests;

/// <summary>Root 로그인 응답(타입 15)의 완성 compact 보존, 넓은 송신 scratch, 잘못된 길이, 실제 지연 FIFO 배송을 고정한다.</summary>
/// <remarks>근거: cpppj tests/RootLoginReplyDelayTests.cpp 4사례와 docs/exe/cpp-lan-udp-reuse-1447-20261205.md. 2026-12-24 DN 2.436에서 추가했다.</remarks>
public sealed class RootLoginReplyDelayTests
{
    /// <summary>서버 목록 길이 2·존 1개의 정확한 25BYTE 10.71 compact 응답이다.</summary>
    private static byte[] CompactReply()
    {
        var packet = new byte[25];
        packet[0] = 1; packet[1] = 15; packet[2] = 25; packet[4] = 10; packet[6] = 71; packet[10] = 1; packet[12] = 2; packet[23] = 1;
        return packet;
    }

    /// <summary>원문 관찰기는 송신 방향에서 69BYTE로 쓰고, 호환 관찰기는 완성 compact 25BYTE를 그대로 둔다.</summary>
    [Fact]
    public void CompletedCompactPreservesAllBytes()
    {
        byte[] packet = CompactReply(), before = (byte[])packet.Clone(), raw = (byte[])packet.Clone();
        ClientRootLoginReply.Observe(raw, 1, null);
        Assert.Equal(69, raw[2]);
        ClientRootLoginReply.ObserveCompatible(packet, 1, null);
        Assert.Equal(before, packet);
    }

    /// <summary>선언 전의 넓은 송신 scratch(78BYTE)는 compact 수신으로 오인하지 않고 원문 69BYTE 계산을 쓴다.</summary>
    [Fact]
    public void WideScratchUsesOriginalObserver()
    {
        var packet = new byte[78];
        CompactReply().CopyTo(packet, 0);
        ClientRootLoginReply.ObserveCompatible(packet, 1, null);
        Assert.Equal(69, packet[2]);
        Assert.Equal(0, packet[3]);
    }

    /// <summary>버전만 10.71인 잘못된 길이에는 호환 예외를 적용하지 않고, 수신 방향은 그대로 둔다.</summary>
    [Fact]
    public void MalformedCompactIsNotBypassed()
    {
        byte[] packet = CompactReply();
        packet[2] = 24;
        ClientRootLoginReply.ObserveCompatible(packet, 1, null);
        Assert.Equal(69, packet[2]);
        byte[] incoming = CompactReply();
        incoming[2] = 24;
        byte[] before = (byte[])incoming.Clone();
        ClientRootLoginReply.ObserveCompatible(incoming, 0, null);
        Assert.Equal(before, incoming);
    }

    /// <summary>실제 지연 FIFO가 관찰기·복사 뒤 고정 수신기로 완성 compact 25BYTE를 그대로 배송한다.</summary>
    [Fact]
    public void ActualQueueDeliversCompletedCompact()
    {
        double wall = 0;
        byte[]? received = null;
        byte[] packet = CompactReply(), before = (byte[])packet.Clone();
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new PacketDispatchHooks
        {
            Now = () => 1u, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { },
        });
        dispatch.ObservePacket(15, (bytes, sending) => ClientRootLoginReply.ObserveCompatible(bytes, sending, null));
        dispatch.RegisterCanonicalDirect(15, 0x004b4250u, (_, _, bytes) => received = bytes.ToArray());
        var globals = new PacketDelayGlobals { Wall = () => wall, Random = () => 0u };
        var connection = new PacketConnection();
        RawPacketDelay.Prepare(connection, globals);
        Assert.Equal(0, dispatch.DeliverReceiver(15, connection, packet, 0));
        Assert.Null(received);
        Assert.Equal(before, packet);
        wall = 1;
        Assert.Equal(1, connection.DelayPump!(connection));
        Assert.Equal(before, received);
        Assert.Equal(0u, connection.Depth);
    }
}
