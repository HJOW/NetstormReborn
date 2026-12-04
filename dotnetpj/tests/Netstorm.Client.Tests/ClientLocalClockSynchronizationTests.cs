using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 Client 시계와 Registry를 묶은 시간 응답/Commander의 같은 고정 노드 선택을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>Session 없이도 장기 Client 시각/표본/직접 송신만 사용하는지 확인한다.</summary>
public sealed class ClientLocalClockSynchronizationTests
{
    /// <summary>서버 응답은 처리 순간 보정 시각을 쓰고 Commander는 Player9 대신 보관한 opaque token으로 보낸다.</summary>
    [Fact]
    public async Task NativeReceiverUsesActualClockAndFixedConnectionToken()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var clock = new ClientClockGlobals(local);
        uint milliseconds = 1000; var surface = new ClientSurfaceGlobals(game, clock, new Kernel(), () => milliseconds);
        var connections = new ClientConnectionGlobals(local); var registry = connections.Registry;
        clock.InitializeFullTime(1000); clock.Frame.Value.Game = 90; local.GameTicks.Value = 125;
        local.ClockSamples.Samples.Span.Fill(0x4b); byte[] samples = local.ClockSamples.Samples.ToArray();
        local.ClockSamples.Sent.Value = 21; local.ClockSamples.Received.Value = 22; local.ClockSamples.Next.Value = 23; local.ClockSynchronization.Connection.Value = 24;
        RawClockSynchronization sync = ClientLocalClockSynchronization.Create(surface, connections);
        Assert.Equal(21u, local.ClockSamples.Sent.Value); Assert.Equal(22u, local.ClockSamples.Received.Value);
        Assert.Equal(23, local.ClockSamples.Next.Value); Assert.Equal(24u, local.ClockSynchronization.Connection.Value); Assert.Equal(samples, local.ClockSamples.Samples.ToArray());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        var tcp = new LocalTcpTransport(); var udp = new LocalUdpTransport(); using var meta = new MetaConnectionTransport(tcp, udp, registry);
        tcp.BindNativeRegistry(registry); udp.BindNativeRegistry(registry); connections.PacketSources.Publish(meta);
        try
        {
            uint port = (uint)((IPEndPoint)listener.LocalEndpoint).Port;
            Assert.True(tcp.Connect("127.0.0.1", port, 9)); using TcpClient other = await listener.AcceptTcpClientAsync(timeout.Token);
            Assert.True(tcp.Connect("127.0.0.1", port, 10)); using TcpClient peer = await listener.AcceptTcpClientAsync(timeout.Token);
            tcp.Poll(); Assert.Equal(1, tcp.Status(9)); Assert.Equal(1, tcp.Status(10));
            PacketConnection connection = Assert.IsType<PacketConnection>(tcp.Connection(10)); uint token = registry.TokenFor(connection);
            var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
            {
                Now = () => unchecked((uint)surface.WallSeconds()), Record = (_, _, _) => { },
                Terminate = _ => Assert.Fail("정상 시간 패킷의 예기치 않은 종료"), Close = _ => Assert.Fail("정상 시간 패킷의 예기치 않은 닫기"), Release = _ => Assert.Fail("정상 시간 패킷의 예기치 않은 반납"),
            }); tcp.BindPacketReceiver(dispatch); udp.BindPacketReceiver(dispatch); sync.InitializeServer(dispatch);
            Assert.Equal(0u, local.ClockSamples.Sent.Value | local.ClockSamples.Received.Value); Assert.Equal(1u, local.ClockSynchronization.ReplyMode.Value);
            Assert.Equal(samples, local.ClockSamples.Samples.ToArray()); Assert.Equal(23, local.ClockSamples.Next.Value); Assert.Equal(24u, local.ClockSynchronization.Connection.Value);
            CanonicalPacketReceiver receiver = Assert.IsType<CanonicalPacketReceiver>(dispatch.Registration(5).CanonicalReceive); Assert.Equal(0x004c1f60u, receiver.NativeEntry);
            milliseconds = 1600; byte[] request = new byte[32]; request[0] = 1; request[1] = 5; request[2] = 32;
            receiver.Invoke(9, connection, request);
            tcp.Flush(); byte[] received = new byte[36]; await peer.GetStream().ReadExactlyAsync(received, timeout.Token);
            Assert.Equal(new byte[] { 0xff, 4, 36, 0 }, received[..4]);
            Assert.Equal(surface.GameSeconds(), BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(received.AsSpan(20))));
            Assert.Equal(90, clock.Frame.Value.Game); Assert.False(game.Borrowed()); Assert.Equal(0, other.Available);
            sync.Attach(dispatch, token); milliseconds = 1700; sync.Poll(); tcp.Flush();
            await peer.GetStream().ReadExactlyAsync(received, timeout.Token);
            Assert.Equal(5, received[5]); Assert.Equal(1u, local.ClockSamples.Sent.Value); Assert.Equal(token, local.ClockSynchronization.Connection.Value);
            Assert.Equal(surface.WallSeconds(), BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(received.AsSpan(12))));
            Assert.Equal(125u, local.GameTicks.Value); Assert.Equal(90, clock.Frame.Value.Game); Assert.Equal(0, other.Available);
        }
        finally { listener.Stop(); connections.ShutdownDevices(); }
    }

    /// <summary>다른 LocalState의 연결표를 묶지 않으며 생성 검사는 시계를 조회하지 않는다.</summary>
    [Fact]
    public void CreateRejectsDifferentLocalOwnerBeforeReadingTime()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var clock = new ClientClockGlobals(local);
        var surface = new ClientSurfaceGlobals(game, clock, new Kernel(), () => throw new IOException("생성 중 시각 조회 금지"));
        var other = new ClientConnectionGlobals(new ClientLocalStateGlobals(game, new()));
        Assert.Throws<ArgumentException>(() => ClientLocalClockSynchronization.Create(surface, other));
        Assert.NotNull(ClientLocalClockSynchronization.Create(surface, new(local))); Assert.False(clock.Initialized);
    }
}
