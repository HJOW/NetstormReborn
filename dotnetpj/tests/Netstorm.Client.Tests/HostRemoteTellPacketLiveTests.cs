using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 원격 Tell 등록과 같은 현재 Session의 실제 고정 수신을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>공유 미션 구성으로 70h의 송신 길이와 수신 수명을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>고정 수신은 선택된 실제 Tell을 호출하며 종료 요청에도 Runtime을 호출 끝까지 유지한다.</summary>
    [Fact]
    public void NativeRemoteTellUsesActualSessionAndPinsRuntime()
    {
        var (session, types, surface) = SquidPacketScene(); HostMissionRuntime? runtime = null; byte[]? received = null;
        session.BindSquidPacketDevices(surface.Storage, SquidPacketNames(session, types), new()
        {
            Tell = bytes => { Assert.True(session.Gameplay.RuntimeCallActive(session)); received = bytes.ToArray(); runtime!.Dispose(); Assert.False(runtime.Released); },
        });
        runtime = HostMissionRuntime.Create(session, surface.Storage); RawPacketDispatch dispatch = GunDispatch();
        NativeGameplayPacketReceivers.InstallTell(session.Gameplay, surface.Storage, dispatch);
        byte[] packet = RawRemoteTellPacket.Write("warning"u8.ToArray(), surface.Storage.AssertDisplay, 0x4ef);
        dispatch.Registration(0x70).PacketObserver!(packet, 1); Assert.Equal(16, BitConverter.ToUInt16(packet, 2));
        CanonicalPacketReceiver receiver = dispatch.SnapshotReceiver(0x70)!; packet[1] = 0x2c;
        receiver.Invoke(2, null, packet); Assert.Equal("warning"u8.ToArray(), received); Assert.True(runtime.Released);
        Assert.False(session.Gameplay.RuntimeCallActive(session)); session.ReleasePlayerProcesses();
    }

    /// <summary>설치는 다른 행을 보존하며 다른 고정 수신이나 metadata는 대여 전에 거부한다.</summary>
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    public void NativeRemoteTellRegistrationRejectsMismatches(int mutation)
    {
        var (session, _, surface) = SquidPacketScene(); RawPacketDispatch dispatch = GunDispatch(); dispatch.Version(0x32, 9, 7);
        NativeGameplayPacketReceivers.InstallTell(session.Gameplay, surface.Storage, dispatch); PacketRegistration row = dispatch.Registration(0x70);
        Assert.Equal(0x004cf980u, row.CanonicalReceive!.NativeEntry); Assert.Equal(1, row.Version); Assert.Equal(0, row.Mismatch); Assert.Equal(0xffff, row.Length);
        Assert.Null(row.Observer); Assert.NotNull(row.PacketObserver);
        using (dispatch.Registrations.BindSession(session.Gameplay)) NativeGameplayPacketReceivers.BindTell(dispatch);
        Assert.Equal(9, dispatch.Registration(0x32).Version); Assert.Equal(7, dispatch.Registration(0x32).Mismatch);
        switch (mutation)
        {
            case 0: dispatch.RegisterCanonicalDirect(0x70, 7, (_, _, _) => { }); break;
            case 1: row.Version = 2; break;
            case 2: row.Mismatch = 1; break;
            case 3: row.Length = 9; break;
            case 4: row.Observer = _ => { }; break;
            case 5: row.PacketObserver = null; break;
        }
        CanonicalPacketReceiver? before = row.CanonicalReceive; Assert.Throws<InvalidOperationException>(() => NativeGameplayPacketReceivers.BindTell(dispatch)); Assert.Same(before, row.CanonicalReceive);
        session.ReleasePlayerProcesses();
    }
}
