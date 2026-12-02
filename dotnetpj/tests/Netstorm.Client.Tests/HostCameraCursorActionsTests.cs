using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 카메라 Commit이 같은 현재 커서 수명의 잠금 경계를 실행한다.
namespace Netstorm.Client.Tests;

/// <summary>커서 설치 전후의 실제 카메라 갈고리를 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>설치된 커서는 실제 활성화·미리보기·화면 커서를 호출한다.</summary>
    [Fact]
    public void CameraUsesInstalledCursorActions()
    {
        var events = new List<string>();
        var effects = new CursorLifecycleHooks { PrepareCursor = () => events.Add("prepare"), SelectCursor = value => events.Add($"cursor:{value}"), CreatePreviews = () => events.Add("previews") };
        var (session, _) = CursorDeviceScene(effects); session.Gameplay.Cursor.LockDepth = 0;
        var hooks = new RawCameraCommitHooks(); session.BuildCameraFrameDevices(hooks);
        hooks.LockCursor!(0); hooks.UnlockCursor!();
        Assert.Equal(new[] { "prepare", "cursor:1", "previews", "cursor:2" }, events); Assert.Equal(0u, session.Gameplay.Cursor.LockDepth);
        session.ReleasePlayerRecordViews();
    }
    /// <summary>미설치일 때 비활성 깊이만 허용하며 실패 위치와 DWORD 감김을 보존한다.</summary>
    [Fact]
    public void CameraWithoutCursorPreservesNativeDepthAndFailurePrefix()
    {
        var (session, _) = Scene(); var hooks = new RawCameraCommitHooks(); session.BuildCameraFrameDevices(hooks);
        session.Gameplay.Cursor.LockDepth = 1; hooks.LockCursor!(0); Assert.Equal(2u, session.Gameplay.Cursor.LockDepth); hooks.UnlockCursor!(); Assert.Equal(1u, session.Gameplay.Cursor.LockDepth);
        Assert.Throws<InvalidOperationException>(() => hooks.UnlockCursor!()); Assert.Equal(0u, session.Gameplay.Cursor.LockDepth);
        Assert.Throws<InvalidOperationException>(() => hooks.LockCursor!(0)); Assert.Equal(0u, session.Gameplay.Cursor.LockDepth);
        hooks.UnlockCursor!(); Assert.Equal(uint.MaxValue, session.Gameplay.Cursor.LockDepth);
        session.ReleasePlayerRecordViews();
    }
}
