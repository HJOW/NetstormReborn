using Netstorm.Client.Input;

// 정지 중 공통 GUI 뒤의 실제 커서 입력 관문을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>일시정지 전후 커서 입력 분배를 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>정지 중 마우스는 소비하고 커서 동작을 실행하지 않으며 해제하면 다시 실행한다.</summary>
    [Fact]
    public void CursorPausedInputBlocksActionsUntilResume()
    {
        var (_, _, router, _) = CursorInputMenuScene(); bool paused = true; int canceled = 0, rotated = 0, dropped = 0;
        router.CursorInputPaused = () => paused;
        router.CursorCancel = () => { canceled++; return true; };
        router.CursorRotate = input => { if ((input.Code & 0x03ffffffu) != InputCode.RightButton) return false; rotated++; return true; };
        router.CursorDrop = input => { if ((input.Code & 0x03ffffffu) != InputCode.LeftButton) return false; dropped++; return true; };
        Assert.False(router.Dispatch(new(InputCode.LeftButton, 500, 500)));
        Assert.False(router.Dispatch(new(InputCode.RightButton, 500, 500)));
        Assert.False(router.Dispatch(new(InputCode.LeftButton | InputCode.Release, 500, 500)));
        Assert.False(router.Dispatch(new(0x1B0000, 500, 500)));
        Assert.Equal((0, 0, 0), (canceled, rotated, dropped));
        paused = false;
        Assert.False(router.Dispatch(new(InputCode.LeftButton, 500, 500)));
        Assert.False(router.Dispatch(new(InputCode.RightButton, 500, 500)));
        Assert.False(router.Dispatch(new(0x1B0000, 500, 500)));
        Assert.Equal((1, 1, 1), (canceled, rotated, dropped));
    }
}
