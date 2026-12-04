using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Netstorm.Core.Original;
using Netstorm.Net;

// Fort writer가 전체 가변 예약을 실제 송신 gate/observer에 넘기는 순서를 검증한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 메타 TCP를 인계한 일반 전투 수송에서 예약/선언 범위와 실패 접두를 확인한다.</summary>
public sealed class MissionFortPacketSendTests
{
    /// <summary>같은 실제 Player와 TCP Poll에 필요한 시계/진단 장치다.</summary>
    private static PacketDispatchHooks Hooks(byte[] players) => new()
    {
        Now = () => 1, Players = () => players, Record = (_, _, _) => { },
        Terminate = _ => Assert.Fail("정상 Fort 송신의 예기치 않은 종료"), Close = _ => Assert.Fail("정상 Fort 송신의 예기치 않은 닫기"), Release = _ => Assert.Fail("정상 Fort 송신의 예기치 않은 반납"),
    };

    /// <summary>연결이 없으면 미확정 길이를 보존하며 실제 TCP 송신은 같은 배열의 길이만 observer에서 확정한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FullReservationReachesRealTcpGateBeforeLengthObserver(bool connected)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        byte[] players = new byte[1620]; var registry = new RawConnectionRegistry(); var routes = new ClientPacketSources(); routes.BindRegistry(registry);
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); using var meta = new MetaConnectionTransport(tcp, udp, registry);
        tcp.BindNativeRegistry(registry); udp.BindNativeRegistry(registry); routes.Publish(meta);
        using var transport = new CompositeMissionTransport(CompositeTransportRole.LanClient, players, () => false, Hooks(players), registry, players, network: meta.SharedNetwork());
        routes.Publish(transport); TcpClient? peer = null;
        try
        {
            if (connected)
            {
                Assert.True(tcp.Connect("127.0.0.1", (uint)((IPEndPoint)listener.LocalEndpoint).Port));
                peer = await listener.AcceptTcpClientAsync(timeout.Token); transport.Poll(); Assert.Equal(1, transport.Status(9));
            }
            int observers = 0; Memory<byte> reservation = default; byte[] before = []; bool sent = false;
            transport.Dispatch.ObservePacket(0x2a, (packet, sending) =>
            {
                observers++; Assert.Equal(reservation, packet); Assert.Equal(4, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[2..]));
                RawMissionPacketFields.ObserveClient(0x2a, packet, sending);
            });
            transport.Dispatch.Version(0x2a, 1, 0); transport.Dispatch.RequireLength(0x2a, 0xffff);
            var template = new FortTemplate();
            var writer = new RawMissionLoginPackets(OriginalEdition.Patch1078, players, new() { Current = _ => template, InitialLength = () => 4 }, new() { TypeCount = () => 188 }, new()
            {
                Log = (_, _) => { }, Send = (target, packet) =>
                {
                    reservation = packet; before = packet.ToArray();
                    Assert.Equal(4, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[2..]));
                    sent = transport.SendMutable(target, packet);
                },
            });
            Assert.True(writer.SendFort(1, 9, 0x12345678)); Assert.Equal(connected, sent); Assert.Equal(connected ? 1 : 0, observers);
            int size = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(reservation.Span[12..])); Assert.Equal(size + 20, reservation.Length);
            Assert.Equal(new byte[] { 0xff, 0xff, 0xff }, reservation.Span[^3..].ToArray());
            if (!connected) Assert.Equal(before, reservation.ToArray());
            else
            {
                int declared = BinaryPrimitives.ReadUInt16LittleEndian(reservation.Span[2..]); Assert.Equal(size + 17, declared);
                transport.Flush(); byte[] wire = new byte[declared + 4]; await peer!.GetStream().ReadExactlyAsync(wire, timeout.Token);
                Assert.Equal(0xff, wire[0]); Assert.Equal(4, wire[1]); Assert.Equal(wire.Length, BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(2)));
                Assert.Equal(reservation.Span[..declared].ToArray(), wire[4..]);
                Assert.Equal(before.AsSpan(4).ToArray(), reservation.Span[4..].ToArray());
            }
        }
        finally { peer?.Dispose(); listener.Stop(); transport.CloseRoom(); }
    }

    /// <summary>크기 진단이 정상 복귀하면 변경된 현재 하위WORD로 길이를 확정한다.</summary>
    [Fact]
    public void LengthObserverRereadsSizeLowWordAfterReturningAssertion()
    {
        byte[] packet = new byte[20]; Array.Fill(packet, (byte)0xee); BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(12), uint.MaxValue);
        int assertions = 0;
        RawMissionLoginPackets.FinalizeMissionFortPacket(packet, true, () => { assertions++; BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(12), 0x12345678); });
        Assert.Equal(1, assertions); Assert.Equal(0x5689, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(2))); Assert.Equal(0xee, packet[4]);
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(12)));
    }
}
