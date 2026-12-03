using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 Session·복합 수송의 등록 대여와 반납을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>복합 서비스의 현재 고정 F와 전체 Runtime 수명 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>02h 고정 수신을 동일 세대로 묶어 실행하고 대여 반납 시 이전 등록을 복구한다.</summary>
    [Fact]
    public void CampaignTransportServicesPinsRuntimeAndRestoresExistingReceivers()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        _ = session.BuildWorldDeletionRootDevices(); var runtime = HostMissionRuntime.Create(session, surface.Storage, []);
        using var transport = new CompositeMissionTransport(CompositeTransportRole.InternalMission, session.Gameplay.PlayerRecords.Records,
            () => true, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } },
            session.Connections.Registry, surface);
        var dispatch = transport.Dispatch; int calls = 0; CampaignTransportServices? services = null;
        dispatch.Version(2, 1, 0); dispatch.RegisterCanonicalDirect(2, 0x1234, (_, _, _) =>
        {
            calls++; Assert.True(services!.CallbacksActive()); runtime.Dispose(); Assert.False(runtime.Released);
        });
        dispatch.RegisterCanonicalDirect(0x69, 0x5678, (_, _, _) => { });
        var original = dispatch.Registration(2).CanonicalReceive; var technology = dispatch.Registration(0x69).CanonicalReceive;
        services = new CampaignTransportServices(transport, runtime);
        Assert.Same(transport.Registry, services.Registry); Assert.Same(dispatch, services.Dispatch); Assert.True(dispatch.Registration(2).Leased); Assert.True(dispatch.Registration(0x69).Leased);
        Assert.Same(original, dispatch.Registration(2).CanonicalReceive);
        Assert.Throws<InvalidOperationException>(() => new CampaignTransportServices(transport, runtime));
        Assert.True(dispatch.Dispatch(new PacketConnection(), new byte[] { 1, 2, 4, 0 }));
        Assert.Equal(1, calls); Assert.True(runtime.Released); services.Dispose();
        Assert.False(dispatch.Registration(2).Leased); Assert.Same(original, dispatch.Registration(2).CanonicalReceive);
        Assert.False(dispatch.Registration(0x69).Leased); Assert.Same(technology, dispatch.Registration(0x69).CanonicalReceive);
        session.ReleasePlayerRecordViews();
    }
}
