using Netstorm.Client.Input;

// 같은 Session의 실제 커서 수명·잠금·장치 후속을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>커서 동작의 실제 Session 결선과 반납 경계다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 커서 수명이 최초 잠금과 마지막 해제의 같은 하위 장치를 호출한다.</summary>
    [Fact]
    public void CursorActionsUseCurrentSessionLifecycleAndRejectRetirement()
    {
        var events = new List<string>();
        var effects = new CursorLifecycleHooks { PrepareCursor = () => events.Add("prepare"), SelectCursor = value => events.Add($"cursor:{value}"), CreatePreviews = () => events.Add("previews") };
        var (session, _) = CursorDeviceScene(effects); session.Gameplay.Cursor.LockDepth = 0;
        session.LockCursor(0); Assert.Equal(1u, session.Gameplay.Cursor.LockDepth);
        session.UnlockCursor(); Assert.Equal(0u, session.Gameplay.Cursor.LockDepth);
        Assert.Equal(new[] { "prepare", "cursor:1", "previews", "cursor:2" }, events);
        session.ReleasePlayerProcesses(); Assert.Throws<ObjectDisposedException>(() => session.LockCursor(0)); Assert.Throws<ObjectDisposedException>(session.UnlockCursor); Assert.Throws<ObjectDisposedException>(() => session.RotateCursor(2));
        session.ReleasePlayerRecordViews();
    }
}
