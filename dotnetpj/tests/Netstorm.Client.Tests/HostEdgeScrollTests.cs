using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Display;

namespace Netstorm.Client.Tests;

// 전체화면 가장자리 스크롤의 실제 카메라 목표 적용과 조건 경계를 검사한다.
// 2026-12-05 R5-5a에서 추가했다. 근거: docs/exe/edge-scroll.md와 cpppj RawCameraPan.RequestCameraDelta(497e00).
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 실제 세션 카메라의 view를 기준으로 목표와 재구성 수를 되돌린다.</summary>
    private static void ResetEdgeScrollTarget(HostSession session)
    {
        session.Gameplay.Camera.Target.Pixels[0] = session.Gameplay.Camera.RendererView.Pixels[0];
        session.Gameplay.Camera.Target.Pixels[1] = session.Gameplay.Camera.RendererView.Pixels[1];
        session.LocalState.MetaRebuild.Value = 0;
    }

    /// <summary>현재 화면 크기와 커서 위치로 원문 조건을 만든다.</summary>
    private static EdgeScrollInput EdgeAt(int x, int y, bool enabled = true, bool borderless = true, bool left = false, bool shift = false, bool popup = false)
        => new(x, y, 1024, 768, enabled, borderless, left, shift, popup, false);

    /// <summary>네 방향이 같은 실제 카메라 목표를 원문 부호대로 옮기는지 검사한다.</summary>
    [Fact]
    public void FourEdgesMoveRealCameraTarget()
    {
        var (session, _, _) = CameraFrameScene(0, 0);
        double frame = 1.0 / EdgeScrollController.ReferenceFramesPerSecond * 2;
        // 왼쪽·위는 음수, 오른쪽·아래는 양수이며 반대 축은 0이다.
        foreach ((int x, int y, int expectedX, int expectedY) in new[] { (0, 400, -1, 0), (512, 0, 0, -1), (1023, 400, 1, 0), (512, 767, 0, 1) })
        {
            ResetEdgeScrollTarget(session);
            var controller = new EdgeScrollController();
            Assert.True(NativeEdgeScroll.Apply(controller, session, 768, EdgeAt(x, y), frame));
            Assert.True(Math.Sign(session.Gameplay.Camera.Target.Pixels[0] - session.Gameplay.Camera.RendererView.Pixels[0]) == expectedX, $"x {x},{y}");
            Assert.True(Math.Sign(session.Gameplay.Camera.Target.Pixels[1] - session.Gameplay.Camera.RendererView.Pixels[1]) == expectedY, $"y {x},{y}");
            Assert.Equal(1u, session.LocalState.MetaRebuild.Value);
        }
    }

    /// <summary>옵션 꺼짐·창 모드·팝업·드래그 중에는 카메라를 옮기지 않는지 검사한다.</summary>
    [Fact]
    public void ConditionsKeepCameraTarget()
    {
        var (session, _, _) = CameraFrameScene(0, 0);
        double frame = 0.05;
        foreach (EdgeScrollInput blocked in new[]
        {
            EdgeAt(0, 400, enabled: false), EdgeAt(0, 400, borderless: false), EdgeAt(0, 400, left: true), EdgeAt(0, 400, popup: true), EdgeAt(512, 400),
        })
        {
            ResetEdgeScrollTarget(session);
            Assert.False(NativeEdgeScroll.Apply(new EdgeScrollController(), session, 768, blocked, frame));
            Assert.Equal(0, session.Gameplay.Camera.Target.Pixels[0]);
            Assert.Equal(0, session.Gameplay.Camera.Target.Pixels[1]);
            Assert.Equal(0u, session.LocalState.MetaRebuild.Value);
        }
    }

    /// <summary>모서리에서 Shift는 원문004d6762대로 한 축만 남기는지 검사한다.</summary>
    [Fact]
    public void ShiftCornerKeepsSingleAxis()
    {
        var (session, _, _) = CameraFrameScene(0, 0);
        // x가 y보다 크면 x만 남고, 같거나 y가 크면 y만 남는다. 두 입력 모두 정수 좌표에서 x와 y 절댓값이 같으므로 y만 남는다.
        ResetEdgeScrollTarget(session);
        Assert.True(NativeEdgeScroll.Apply(new EdgeScrollController(), session, 768, EdgeAt(1023, 767, shift: true), 0.05));
        Assert.Equal(0, session.Gameplay.Camera.Target.Pixels[0]);
        Assert.NotEqual(0, session.Gameplay.Camera.Target.Pixels[1]);
    }

    /// <summary>가장자리에 머문 시간이 속도 곡선을 이어 가는지 실제 두 프레임에서 검사한다.</summary>
    [Fact]
    public void HeldEdgeAcceleratesAcrossFrames()
    {
        var (session, _, _) = CameraFrameScene(0, 0);
        var controller = new EdgeScrollController();
        Assert.True(NativeEdgeScroll.Apply(controller, session, 768, EdgeAt(1023, 400), 0.05));
        int first = session.Gameplay.Camera.Target.Pixels[0];
        ResetEdgeScrollTarget(session);
        Assert.True(NativeEdgeScroll.Apply(controller, session, 768, EdgeAt(1023, 400), 0.05));
        int second = session.Gameplay.Camera.Target.Pixels[0];
        Assert.True(second > first, $"{first} -> {second}");
        // 가장자리를 벗어나면 가속 시각을 처음부터 다시 시작한다.
        Assert.False(NativeEdgeScroll.Apply(controller, session, 768, EdgeAt(512, 400), 0.05));
        Assert.True(NativeEdgeScroll.Apply(controller, session, 768, EdgeAt(1023, 400), 0.05));
        Assert.Equal(first, session.Gameplay.Camera.Target.Pixels[0]);
    }
}
