using Netstorm.Client.Display;
using Netstorm.Client.Host;

namespace Netstorm.Client.Tests; // 메인 메뉴 자동 데모의 대기 시간 판정을 검사한다.

/// <summary>cpppj <c>IdleMainMenuActivity</c>의 관문·재설정·만료를 고정한다. 2026-12-23 R7-01에서 추가했다.</summary>
public sealed class MainMenuDemoTimerTests
{
    /// <summary>조작이 없으면 45초 뒤에 한 번 시작하고 상태를 버린다.</summary>
    [Fact]
    public void StartsAfterIdleSecondsOnce()
    {
        var timer = new MainMenuDemoTimer();
        var point = new ScreenPoint(10, 20);
        Assert.False(timer.Idle(true, false, point, 100));
        Assert.False(timer.Idle(true, false, point, 144.9));
        Assert.True(timer.Idle(true, false, point, 145));
        Assert.False(timer.Idle(true, false, point, 146));
    }

    /// <summary>포인터 이동·팝업·키 입력은 다시 세게 한다.</summary>
    [Fact]
    public void MovementPopupAndInputRestartTheWait()
    {
        var timer = new MainMenuDemoTimer();
        Assert.False(timer.Idle(true, false, new ScreenPoint(1, 1), 0));
        Assert.False(timer.Idle(true, false, new ScreenPoint(2, 1), 40));
        Assert.False(timer.Idle(true, false, new ScreenPoint(2, 1), 84));
        Assert.False(timer.Idle(true, true, new ScreenPoint(2, 1), 84.5));
        Assert.False(timer.Idle(true, false, new ScreenPoint(2, 1), 129));
        timer.Activity(129);
        Assert.False(timer.Idle(true, false, new ScreenPoint(2, 1), 173.9));
        Assert.True(timer.Idle(true, false, new ScreenPoint(2, 1), 174));
    }

    /// <summary>옵션이 꺼져 있거나 메뉴를 벗어났다 돌아오면 바로 시작하지 않는다.</summary>
    [Fact]
    public void DisabledAndResetDoNotStartImmediately()
    {
        var timer = new MainMenuDemoTimer();
        var point = new ScreenPoint(0, 0);
        Assert.False(timer.Idle(false, false, point, 0));
        Assert.False(timer.Idle(false, false, point, 1000));
        Assert.False(timer.Idle(true, false, point, 1000));
        timer.Reset();
        Assert.False(timer.Idle(true, false, point, 2000));
        Assert.True(timer.Idle(true, false, point, 2045));
    }
}
