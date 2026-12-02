using System.Reflection;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 Session이 같은 카메라·스냅 및 커서 수명으로 위치를 갱신하는지 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>커서의 실세션 위치 갱신과 수명 꼬리 결선을 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>잠긴 이동도 화면점을 갱신하고 다음 호출에서 현재 카메라·스냅을 다시 읽는다.</summary>
    [Fact]
    public void CursorPositionUsesActualSessionCameraAndSnap()
    {
        var (session, _) = CursorDeviceScene(); var camera = session.Gameplay.Camera.Snapshot; var drop = session.Gameplay.Cursor;
        camera.WorldBits[0] = BitConverter.SingleToUInt32Bits(3.25f); camera.WorldBits[1] = BitConverter.SingleToUInt32Bits(-2.75f);
        session.Gameplay.CursorGlobals.SnapToGrid.Value = 1; drop.LockDepth = 1;
        session.MoveCursor(16, 11);
        Assert.Equal(0, drop.ScreenX); Assert.Equal(0, drop.ScreenY); Assert.Equal(4f, drop.X); Assert.Equal(-1f, drop.Y);
        camera.WorldBits[0] = BitConverter.SingleToUInt32Bits(8.75f); camera.WorldBits[1] = BitConverter.SingleToUInt32Bits(-4.25f);
        session.Gameplay.CursorGlobals.SnapToGrid.Value = 0;
        var hooks = (CursorLifecycleHooks)typeof(RawCursorLifecycle).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorLifecycle)!;
        hooks.UpdatePosition!(16, 11); Assert.Equal(9.75f, drop.X); Assert.Equal(-3.25f, drop.Y);
        session.ReleasePlayerProcesses(); Assert.Throws<ObjectDisposedException>(() => session.MoveCursor(16, 11));
        Assert.Throws<ObjectDisposedException>(() => hooks.UpdatePosition!(16, 11)); session.ReleasePlayerRecordViews();
    }

    /// <summary>호출자가 공급한 위치 효과는 세션 기본 결선이 덮지 않는다.</summary>
    [Fact]
    public void CursorPositionPreservesExplicitLifecycleHook()
    {
        (int X, int Y) point = default; var (session, _) = CursorDeviceScene(effects: new CursorLifecycleHooks { UpdatePosition = (x, y) => point = (x, y) });
        var hooks = (CursorLifecycleHooks)typeof(RawCursorLifecycle).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorLifecycle)!;
        hooks.UpdatePosition!(42, 51); Assert.Equal((42, 51), point); session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }
}
