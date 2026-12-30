using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 방향키의 원본 회전 우선과 실제 카메라 목표를 확인한다.

/// <summary>11.01 방향키의 사건별 이동과 실제 Session 누적을 검사한다.</summary>
public sealed class CameraArrowInputTests
{
    /// <summary>네 키의 단일 이동은 수정키에도 같은 32픽셀이다.</summary>
    [Theory]
    [InlineData(0x250000u, -32, 0)]
    [InlineData(0x260000u, 0, -32)]
    [InlineData(0x270000u, 32, 0)]
    [InlineData(0x280000u, 0, 32)]
    public void FourDirections(uint key, int x, int y)
    {
        (int X, int Y) actual = default;
        Assert.True(CameraArrowInput.Dispatch(new InputEvent(key | InputCode.Shift, 0, 0), () => false, _ => false, (dx, dy) => actual = (dx, dy)));
        Assert.Equal((x, y), actual);
    }

    /// <summary>정지·뗌은 회전과 이동을 막고 활성 조각 회전은 카메라보다 우선한다.</summary>
    [Fact]
    public void PauseReleaseAndRotationTakePriority()
    {
        int rotates = 0, moves = 0;
        // 회전 호출 횟수를 센다.
        bool Rotate(InputEvent _) { rotates++; return true; }
        // 이동 호출 횟수를 센다.
        void Move(int _, int __) => moves++;
        Assert.True(CameraArrowInput.Dispatch(new InputEvent(0x250000u | InputCode.Release, 0, 0), () => false, Rotate, Move));
        Assert.True(CameraArrowInput.Dispatch(new InputEvent(0x250000u, 0, 0), () => true, Rotate, Move));
        Assert.True(CameraArrowInput.Dispatch(new InputEvent(0x250000u, 0, 0), () => false, Rotate, Move));
        Assert.False(CameraArrowInput.Dispatch(new InputEvent(0x290000u, 0, 0), () => false, Rotate, Move));
        Assert.Equal(1, rotates); Assert.Equal(0, moves);
    }

    /// <summary>동일 프레임 사건은 표시된 현재 뷰가 아니라 직전 목표에 누적된다.</summary>
    [Fact]
    public void RepeatedKeysAccumulateOnSameSessionTarget()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom());
        session.Gameplay.Camera.RendererView.Pixels[0] = 10; session.Gameplay.Camera.RendererView.Pixels[1] = 20;
        session.Gameplay.Camera.Target.Pixels[0] = 100; session.Gameplay.Camera.Target.Pixels[1] = 200;
        uint revision = session.LocalState.MetaRebuild.Value;
        // 방향키 이동량을 세션 카메라에 요청한다.
        void Move(int dx, int dy) => session.RequestCameraKeyDelta(dx, dy, 768);
        Assert.True(CameraArrowInput.Dispatch(new InputEvent(0x270000u, 0, 0), () => false, _ => false, Move));
        Assert.True(CameraArrowInput.Dispatch(new InputEvent(0x270000u, 0, 0), () => false, _ => false, Move));
        Assert.True(CameraArrowInput.Dispatch(new InputEvent(0x280000u, 0, 0), () => false, _ => false, Move));
        Assert.Equal(new[] { 164, 232 }, session.Gameplay.Camera.Target.Pixels);
        Assert.Equal(new[] { 10, 20 }, session.Gameplay.Camera.RendererView.Pixels);
        Assert.Equal(unchecked(revision + 3), session.LocalState.MetaRebuild.Value);
    }
}
