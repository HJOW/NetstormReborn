using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 화면 밖 Pan 관문과 그 프레임의 실제 입력 큐 소비를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>Pan의 현재 폴링 결과와 큐 분배 경계를 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>화면 밖에서는 overlay 없이 Pan만 폴링하고 다음 프레임 관문을 초기화한다.</summary>
    [Fact]
    public void OutsidePointerStillPollsPanAndResetsConsumption()
    {
        var (_, _, router, _) = CursorInputMenuScene(); int calls = 0;
        router.CameraPan = _ => { calls++; return calls == 1; };
        Assert.Null(router.NotifyPointer(new(InputCode.Outside, -1, 200))); Assert.True(router.CameraPanConsumed);
        _ = router.NotifyPointer(new(InputCode.Outside, -1, 200)); Assert.False(router.CameraPanConsumed); Assert.Equal(2, calls);
    }
    /// <summary>화면 밖 허용 설정은 실제 Session Pan 본체에 도달해 이동 요청을 만든다.</summary>
    [Fact]
    public void OutsidePointerReachesActualSessionCameraPan()
    {
        var (session, _) = Scene(); var (_, _, router, _) = CursorInputMenuScene(); var requests = new List<string>();
        session.BuildCameraDevices(pan: new CameraPanHooks
        {
            Poll = _ => new(InputCode.Release, 0, 0),
            Globals = () => new() { ScrollWhileMouseOut = 1, Dialog = 0, Active = 1, ClientWidth = 1024, ClientHeight = 768, ViewX = 0, ViewY = 0, ViewWidth = 1024, ViewHeight = 768 },
            ClosePopups = () => requests.Add("close"), Request = (x, y) => requests.Add($"{x},{y}"),
        });
        router.CameraPan = session.ProcessCameraPan;
        Assert.Null(router.NotifyPointer(new(InputCode.Outside, -10, 200))); Assert.True(router.CameraPanConsumed);
        Assert.Equal(2, requests.Count); Assert.Equal("close", requests[0]);
    }
    /// <summary>Pan이 소비한 큐는 release를 포함해 비우며 정상 프레임에는 기존 분배를 유지한다.</summary>
    [Fact]
    public void PanDiscardConsumesQueuedEventsWithoutDispatch()
    {
        var queue = new InputQueue(); var driver = new HostFrameDriver(new Screen(4, 2), queue); var events = new List<InputEvent>();
        driver.BindInputHandler(input => { events.Add(input); return false; });
        queue.Push((uint)'A', 1, 2); queue.Push((uint)'A' | InputCode.Release, 1, 2);
        Assert.False(driver.ProcessInput(discard: true)); Assert.True(queue.Empty); Assert.Empty(events);
        queue.Push((uint)'B', 3, 4); Assert.False(driver.ProcessInput()); Assert.Single(events); Assert.Equal((uint)'B', events[0].Code);
    }
}
