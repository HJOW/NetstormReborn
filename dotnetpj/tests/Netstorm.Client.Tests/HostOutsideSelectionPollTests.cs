using Netstorm.Client.Input;

// 화면 밖에서도 월드 폴링 뒤 카메라 Pan을 실행하는 입력 순서를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>월드 좌표 통지와 Pan의 동일 프레임 순서다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>화면 밖에서 overlay 없이 현재 좌표를 월드에 전달한 뒤 Pan한다.</summary>
    [Fact]
    public void OutsidePointerNotifiesWorldBeforePan()
    {
        var (_, _, router, _) = CursorInputMenuScene(); var calls = new List<string>();
        router.CursorAfterOverlay = input => calls.Add($"world:{input.X},{input.Y}");
        router.CameraPan = _ => { calls.Add("pan"); return false; };
        Assert.Null(router.NotifyPointer(new(InputCode.Outside, -10, 200)));
        Assert.Equal(new[] { "world:-10,200", "pan" }, calls);
    }
}
