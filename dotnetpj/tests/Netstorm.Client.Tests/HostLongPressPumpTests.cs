using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// PumpMouse 층 길게 누르기 변환기의 DN 검사다.
// 계약 2.6절(CP1452)대로 변환하고 꺼짐 사건열 불변·짧은 클릭 동일·폴링 일치·시간 경계를 고정한다.
// 2026-12-07 DN-LPRC-2b용으로 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>왼쪽 버튼 변환·폴링 일치·시간 경계가 CP1452와 같은 사건열을 내는지 검증한다.</summary>
public sealed class HostLongPressPumpTests
{
    // 실제 설정 장치와 입력 큐로 펌프를 조립한다.
    private static HostLongPressPump CreatePump(out ConfigInterface config, out InputQueue queue)
    {
        config = new ConfigInterface(null);
        queue = new InputQueue();
        return new HostLongPressPump(config);
    }

    // 보류 판정용 UI 대상 사실을 돌려준다. 설정·물리 표식은 펌프가 덧쓴다.
    private static void HoldOnUi(HostLongPressPump pump)
    {
        pump.QueryFacts = (_, _) => new LongPressFacts { Surface = LongPressSurface.Ui, UiRightEffect = true };
    }

    // 큐에 남은 사건을 순서대로 꺼낸다.
    private static List<InputEvent> Drain(InputQueue queue)
    {
        // 빈 큐의 Pop은 기본 사건이므로 Empty로 먼저 가린다.
        var events = new List<InputEvent>();
        // 큐가 빌 때까지 사건을 꺼내 모은다.
        while (!queue.Empty) events.Add(queue.Pop(false));
        return events;
    }

    /// <summary>기능을 끄면 누름·뗌 사건열이 원본과 같다.</summary>
    [Fact]
    public void DisabledKeepsLegacyEventStream()
    {
        HostLongPressPump pump = CreatePump(out ConfigInterface config, out InputQueue queue);
        config.Set(LongPress.ConfigKey, "0");
        pump.LeftDown(10, 20, InputCode.Control, 5, queue);
        pump.LeftUp(30, 40, InputCode.Shift, queue);
        List<InputEvent> events = Drain(queue);
        Assert.Equal(2, events.Count);
        // 기존 ButtonCode와 같은 코드·좌표다.
        Assert.Equal(new InputEvent(InputCode.LeftButton, 10, 20), events[0]);
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Release, 30, 40), events[1]);
    }

    /// <summary>대상이 없으면 켜져 있어도 원본 코드로 즉시 전달한다.</summary>
    [Fact]
    public void PassThroughWithoutTargetMatchesLegacy()
    {
        HostLongPressPump pump = CreatePump(out _, out InputQueue queue);
        pump.LeftDown(10, 20, InputCode.Control, 5, queue);
        pump.Move(100, 200, queue);
        pump.Tick(100, queue);
        pump.LeftUp(30, 40, InputCode.Shift, queue);
        List<InputEvent> events = Drain(queue);
        Assert.Equal(2, events.Count);
        Assert.Equal(new InputEvent(InputCode.LeftButton, 10, 20), events[0]);
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Release, 30, 40), events[1]);
    }

    /// <summary>짧은 클릭은 원래 누름 좌표·수정 키와 뗌을 복원한다.</summary>
    [Fact]
    public void ShortClickRestoresOriginAndModifiers()
    {
        HostLongPressPump pump = CreatePump(out _, out InputQueue queue);
        HoldOnUi(pump);
        pump.LeftDown(10, 20, InputCode.Control, 5, queue);
        Assert.True(queue.Empty);
        pump.LeftUp(30, 40, InputCode.Shift, queue);
        List<InputEvent> events = Drain(queue);
        Assert.Equal(2, events.Count);
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Control, 10, 20), events[0]);
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Release | InputCode.Shift, 30, 40), events[1]);
    }

    /// <summary>기본 기한(1.5초) 경계에 정확히 오른쪽 클릭을 낸다.</summary>
    [Fact]
    public void HoldFiresRightAtDefaultBoundary()
    {
        HostLongPressPump pump = CreatePump(out _, out InputQueue queue);
        HoldOnUi(pump);
        pump.LeftDown(11, 22, InputCode.Alt, 5, queue);
        Assert.True(queue.Empty);
        pump.Tick(5 + 1.499, queue);
        Assert.True(queue.Empty);
        pump.Tick(5 + 1.5, queue);
        List<InputEvent> events = Drain(queue);
        Assert.Equal(2, events.Count);
        Assert.Equal(new InputEvent(InputCode.RightButton | InputCode.Alt, 11, 22), events[0]);
        Assert.Equal(new InputEvent(InputCode.RightButton | InputCode.Release | InputCode.Alt, 11, 22), events[1]);
        // 변환 뒤 왼쪽 뗌은 삼킨다.
        pump.LeftUp(11, 22, 0, queue);
        Assert.True(queue.Empty);
    }

    /// <summary>선택한 기한(1.0초)에도 같은 경계가 동작한다.</summary>
    [Fact]
    public void CustomMsBoundaryFiresOnce()
    {
        HostLongPressPump pump = CreatePump(out ConfigInterface config, out InputQueue queue);
        config.Set(LongPress.MsConfigKey, "1000");
        HoldOnUi(pump);
        pump.LeftDown(11, 22, 0, 0, queue);
        pump.Tick(0.999, queue);
        Assert.True(queue.Empty);
        pump.Tick(1.0, queue);
        Assert.Equal(2, Drain(queue).Count);
    }

    /// <summary>보류 중 설정 변경은 진행 중인 판정에 영향이 없고 다음 누름부터 적용된다.</summary>
    [Fact]
    public void MidHoldSettingChangeAppliesNextPress()
    {
        HostLongPressPump pump = CreatePump(out ConfigInterface config, out InputQueue queue);
        HoldOnUi(pump);
        pump.LeftDown(11, 22, 0, 5, queue);
        config.Set(LongPress.MsConfigKey, "1000");
        // 이번 보류는 1.5초 기준을 유지한다.
        pump.Tick(5 + 1.0, queue);
        Assert.True(queue.Empty);
        pump.Tick(5 + 1.5, queue);
        Assert.Equal(2, Drain(queue).Count);
        // 다음 누름은 1.0초 기준이다.
        pump.LeftUp(11, 22, 0, queue);
        pump.LeftDown(11, 22, 0, 20, queue);
        pump.Tick(20 + 1.0, queue);
        Assert.Equal(2, Drain(queue).Count);
    }

    /// <summary>허용치(8픽셀) 초과 이동은 보류한 왼쪽 누름을 즉시 낸다.</summary>
    [Fact]
    public void MoveBeyondToleranceCancelsImmediately()
    {
        HostLongPressPump pump = CreatePump(out _, out InputQueue queue);
        HoldOnUi(pump);
        pump.LeftDown(0, 0, 0, 0, queue);
        // 정확히 허용치 이동은 유지된다.
        pump.Move(8, 0, queue);
        Assert.True(queue.Empty);
        pump.Move(9, 0, queue);
        List<InputEvent> events = Drain(queue);
        Assert.Single(events);
        Assert.Equal(new InputEvent(InputCode.LeftButton, 0, 0), events[0]);
        // 취소 뒤에는 기한이 와도 변환하지 않는다.
        pump.Tick(10, queue);
        Assert.True(queue.Empty);
    }

    /// <summary>다른 버튼 누름은 보류 중인 왼쪽 누름을 즉시 낸다.</summary>
    [Fact]
    public void OtherButtonCancelFlushesHeldDown()
    {
        HostLongPressPump pump = CreatePump(out _, out InputQueue queue);
        HoldOnUi(pump);
        pump.LeftDown(10, 20, InputCode.Shift, 0, queue);
        pump.Cancel(queue);
        List<InputEvent> events = Drain(queue);
        Assert.Single(events);
        Assert.Equal(new InputEvent(InputCode.LeftButton | InputCode.Shift, 10, 20), events[0]);
    }

    /// <summary>보류·변환 중에만 왼쪽 폴링을 숨기고 다른 코드는 그대로 둔다.</summary>
    [Fact]
    public void PollHidesLeftWhileHeld()
    {
        HostLongPressPump pump = CreatePump(out _, out InputQueue queue);
        uint physical = InputCode.LeftButton | InputCode.PressedSince | InputCode.Outside;
        Assert.Equal(physical, pump.FilterPoll(physical));
        HoldOnUi(pump);
        pump.LeftDown(0, 0, 0, 0, queue);
        // 누름·지난 누름 비트를 숨기고 창밖 표시는 보존한다.
        Assert.Equal(InputCode.LeftButton | InputCode.Release | InputCode.Outside, pump.FilterPoll(physical));
        // 다른 버튼 폴링은 그대로 둔다.
        Assert.Equal(InputCode.RightButton | InputCode.PressedSince, pump.FilterPoll(InputCode.RightButton | InputCode.PressedSince));
        pump.LeftUp(0, 0, 0, queue);
        Assert.Equal(physical, pump.FilterPoll(physical));
    }

    /// <summary>가장자리 스크롤의 끌기 판정이 같은 숨김 상태를 본다.</summary>
    [Fact]
    public void HidesLeftExposedForEdgeScroll()
    {
        HostLongPressPump pump = CreatePump(out _, out _);
        Assert.False(pump.HidesLeft);
        HoldOnUi(pump);
        pump.LeftDown(0, 0, 0, 0, new InputQueue());
        Assert.True(pump.HidesLeft);
    }

    /// <summary>선택지 밖 기준 시간은 기본값으로 동작한다.</summary>
    [Fact]
    public void OutOfChoiceMsFallsBackToDefault()
    {
        HostLongPressPump pump = CreatePump(out ConfigInterface config, out InputQueue queue);
        config.Set(LongPress.MsConfigKey, "1250");
        HoldOnUi(pump);
        pump.LeftDown(11, 22, 0, 5, queue);
        pump.Tick(5 + 1.25, queue);
        Assert.True(queue.Empty);
        pump.Tick(5 + 1.5, queue);
        Assert.Equal(2, Drain(queue).Count);
    }
}
