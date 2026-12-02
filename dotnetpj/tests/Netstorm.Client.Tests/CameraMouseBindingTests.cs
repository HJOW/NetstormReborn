using Netstorm.Client.Display;
using Netstorm.Client.Host;

// 카메라 이동의 실제 마우스 표시 경계를 커서 배치 좌표와 구별한다.
namespace Netstorm.Client.Tests;

/// <summary>카메라 적용에서 포인터와 커서 좌표를 독립해 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>미연결 표시 장치는 이동의 정확한 효과 위치에서 실패하고 커서 좌표를 덮지 않는다.</summary>
    [Fact]
    public void CameraMouseMissingDeviceDoesNotOverwritePlacementCoordinates()
    {
        var (session, _) = Scene(); var cursor = session.Gameplay.Cursor;
        cursor.ScreenX = 17; cursor.ScreenY = 23;
        var hooks = new RawCameraCommitHooks { LockCursor = _ => { }, UnlockCursor = () => { }, RedrawRoots = () => { }, Scroll = (_, _, _, _, _, _) => { }, AddDirty = (_, _) => { } };
        session.BuildCameraFrameDevices(hooks); session.CameraViewport = new(0, 15, 1024, 768, new(0, 0, 1024, 768), new(0, 0, 1024, 768), new(500, 600));
        session.Gameplay.Camera.InitializeNativeRenderer(1024, 768, 256, new(), session.Gameplay.MapRevision); session.Gameplay.Camera.Target.Pixels[0] = 40;
        var error = Assert.Throws<InvalidOperationException>(session.CommitCameraNow);
        Assert.Contains("마우스 표시 장치 미연결", error.Message); Assert.Equal((17, 23), (cursor.ScreenX, cursor.ScreenY));
        Assert.Equal(40, session.Gameplay.Camera.RendererView.Pixels[0]);
        session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }
}
