// 현재 메타 Session의 카메라를 같은 실제 화면과 표면에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>메타 Session과 현재 Game 표시 소유자의 카메라 뷰 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 Game의 준비된 메타 Session에서 현재 화면 뷰만 갱신한다.</summary>
    /// <param name="session">현재 Game이 소유하는 실제 메타 Session이다.</param>
    public void PublishNativeMetaCameraWorldView(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(_missionSession, session) || !_surfaceGlobals.Storage.OwnerMode.Challenge)
            throw new InvalidOperationException("메타 카메라 뷰의 실제 현재 Session·모드 필요");
        HostCameraWorldView.PublishMetaSurface(_surfaceGlobals, session, NativeMapView(), () => NativeRenderer);
    }
}
