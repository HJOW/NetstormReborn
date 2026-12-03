using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 패킷 대여가 명시 Runtime 반납을 호출 복귀까지 지연하는지 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 Session과 패킷 등록의 실제 외곽 수명 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>수신 콜백에서 Runtime 반납을 요청해도 같은 Session 물리는 수신 종료까지 유지된다.</summary>
    [Fact]
    public void PacketRegistrationPinsActualRuntimeUntilReceiverReturns()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        _ = session.BuildWorldDeletionRootDevices(); var runtime = HostMissionRuntime.Create(session, surface.Storage, []);
        var dispatch = new RawPacketDispatch(OriginalEdition.Patch1078, new()
        {
            Now = () => 0, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { },
        });
        dispatch.Version(0x24, 1, 0); using var lease = dispatch.Registrations.BindSession(runtime); int calls = 0;
        dispatch.RegisterCanonicalDirect(0x24, 0x1234, (_, _, _) =>
        {
            calls++; Assert.True(surface.Gameplay.RuntimeCallActive(session));
            Assert.Throws<InvalidOperationException>(() => session.ReleasePlayerRecordViews());
            runtime.Dispose(); Assert.False(runtime.Released); Assert.Same(session, surface.Gameplay.RequireSession());
        });
        Assert.True(dispatch.Dispatch(new PacketConnection(), new byte[] { 1, 0x24, 5, 0, 0 }));
        Assert.Equal(1, calls); Assert.True(runtime.Released); Assert.False(surface.Gameplay.Borrowed()); session.ReleasePlayerRecordViews();
    }
}
