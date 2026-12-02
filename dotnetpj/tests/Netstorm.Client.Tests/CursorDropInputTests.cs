using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 공통 GUI 뒤의 활성 커서 좌클릭을 같은 Session의 내려놓기로 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>입력 큐와 실제 커서 장치의 좌클릭 분배를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>잠금과 뗌을 거르고 화면 밖 표식이 있는 누름을 Session에 전달한다.</summary>
    [Fact]
    public void CursorDropInputReachesCurrentSessionAfterMenu()
    {
        HostSession? current = null; int queries = 0;
        var dropping = new CursorDropHooks { QueryCursor = () => { queries++; current!.Gameplay.Cursor.Legal = 0; } };
        (current, _) = CursorDeviceScene(dropEffects: dropping); var cursor = current.Gameplay.Cursor;
        var (_, _, router, _) = CursorInputMenuScene(); router.CursorDrop = current.TryDropCursor;
        cursor.LockDepth = 1; Assert.False(current.TryDropCursor(new(InputCode.LeftButton, 1, 2))); Assert.Equal(0, queries);
        cursor.LockDepth = 0; Assert.False(current.TryDropCursor(new(InputCode.LeftButton | InputCode.Release, 1, 2)));
        Assert.False(current.TryDropCursor(new(InputCode.RightButton, 1, 2))); Assert.Equal(0, queries);
        Assert.False(router.Dispatch(new(InputCode.LeftButton | InputCode.Outside, 1, 2))); Assert.Equal(1, queries);
        Assert.Equal(0u, cursor.LockDepth); current.ReleasePlayerProcesses(); current.ReleasePlayerRecordViews();
    }
}
