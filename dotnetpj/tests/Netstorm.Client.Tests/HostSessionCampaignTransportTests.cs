using Netstorm.Net;

// 같은 실제 Session·Runtime·Registry만 수송을 빌리고 세대별로 반납하는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>세션의 복합 수송 등록과 명시 반납 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>수신 중 분리는 선택한 호출을 유지하고 복귀 전 새 세대 연결은 거부한다.</summary>
    [Fact]
    public void SessionTransportDetachesCurrentGenerationWithoutBreakingCallback()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        _ = session.BuildWorldDeletionRootDevices(); var runtime = HostMissionRuntime.Create(session, surface.Storage, []);
        using var transport = new CompositeMissionTransport(CompositeTransportRole.InternalMission, session.Gameplay.PlayerRecords.Records,
            () => true, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } },
            session.Connections.Registry, surface);
        using var other = new CompositeMissionTransport(CompositeTransportRole.InternalMission, session.Gameplay.PlayerRecords.Records,
            () => true, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } },
            new RawConnectionRegistry(), surface);
        Assert.Throws<ArgumentException>(() => session.BindCampaignTransport(other, runtime));
        var dispatch = transport.Dispatch; dispatch.Version(2, 1, 0); int calls = 0;
        dispatch.RegisterCanonicalDirect(2, 0x1234, (_, _, _) =>
        {
            calls++; Assert.True(session.CampaignTransport.CallbacksActive()); session.DetachCampaignTransport();
            Assert.True(transport.ConnectionCallbackActive()); Assert.Throws<InvalidOperationException>(() => session.BindCampaignTransport(transport, runtime));
            Assert.Throws<InvalidOperationException>(() => session.ReleasePlayerRecordViews());
            runtime.Dispose(); Assert.False(runtime.Released);
        });
        var original = dispatch.Registration(2).CanonicalReceive;
        session.BindCampaignTransport(transport, runtime); Assert.Same(transport, session.CampaignTransport.Transport);
        Assert.Throws<InvalidOperationException>(() => session.BindCampaignTransport(transport, runtime));
        Assert.True(dispatch.Dispatch(new PacketConnection(), new byte[] { 1, 2, 4, 0 }));
        Assert.Equal(1, calls); Assert.True(runtime.Released); Assert.False(transport.ConnectionCallbackActive());
        Assert.Same(original, dispatch.Registration(2).CanonicalReceive); Assert.Throws<InvalidOperationException>(() => session.CampaignTransport);
        session.ReleasePlayerRecordViews();
    }

    /// <summary>Session 반납은 남아 있는 수송 등록을 자동으로 복구한다.</summary>
    [Fact]
    public void SessionReleaseReturnsAttachedTransportRegistration()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        _ = session.BuildWorldDeletionRootDevices(); using var runtime = HostMissionRuntime.Create(session, surface.Storage, []);
        using var transport = new CompositeMissionTransport(CompositeTransportRole.InternalMission, session.Gameplay.PlayerRecords.Records,
            () => true, new() { Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } },
            session.Connections.Registry, surface);
        transport.Dispatch.RegisterCanonicalDirect(2, 0x1234, (_, _, _) => { });
        session.BindCampaignTransport(transport, runtime); Assert.True(transport.Dispatch.Registration(2).Leased);
        session.ReleasePlayerRecordViews(); Assert.False(transport.Dispatch.Registration(2).Leased);
        Assert.Throws<InvalidOperationException>(() => session.CampaignTransport);
    }
}
