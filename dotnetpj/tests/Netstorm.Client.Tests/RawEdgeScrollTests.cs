using Netstorm.Client.Host;
using Netstorm.Client.Input;

// 가장자리 스크롤의 원문 관문·가속과 키 사건 거름을 창 없이 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj RawEdgeScroll.cpp와 ClientMain.cpp KeyEvent의 규칙을 지키는지 확인한다. 2026-12-27 DN 2.483(DN-EXP-I-03~I-05·I-10)에서 추가했다.</summary>
public sealed class RawEdgeScrollTests
{
    /// <summary>요청과 팝업 닫기를 기록하며 한 프레임을 실행한다.</summary>
    private static (int X, int Y, int Closed)? Run(RawEdgeScrollState state, int x, int y, double wall = 1, bool enabled = true, bool windowed = false,
        uint dialog = 0, uint menu = 0, bool popup = false, bool left = false, bool shift = false, int speed = 20)
    {
        (int X, int Y, int Closed)? result = null; int closed = 0;
        bool moved = RawEdgeScroll.Process(state, new(enabled, windowed, dialog, 7, 1024, 768, x, y, speed, wall), new()
        {
            Poll = code => new((code == InputCode.LeftButton ? left : shift) ? code : code | InputCode.Release, x, y),
            Menu = serial => { Assert.Equal(7u, serial); return menu; }, BlockingPopup = () => popup, ClosePopups = () => closed++,
            Request = (dx, dy) => result = (dx, dy, closed),
        });
        Assert.Equal(moved, result is not null); return result;
    }

    /// <summary>네 끝과 모서리의 방향, 두 픽셀 관문, 팝업을 먼저 닫는 순서를 확인한다.</summary>
    [Fact]
    public void EdgesRequestInitialStepAfterClosingPopups()
    {
        Assert.Equal((-2, 0, 1), Run(new(), 1, 400)); Assert.Null(Run(new(), 2, 400));
        Assert.Equal((2, 0, 1), Run(new(), 1023, 400)); Assert.Null(Run(new(), 1022, 400));
        Assert.Equal((0, -2, 1), Run(new(), 500, 1)); Assert.Equal((0, 2, 1), Run(new(), 500, 767));
        Assert.Equal((2, 2, 1), Run(new(), 1023, 767)); Assert.Equal((0, 2, 1), Run(new(), 1023, 767, shift: true)); Assert.Equal((-2, 0, 1), Run(new(), 0, 400, shift: true));
    }

    /// <summary>옵션·창 모드·모달·누른 왼쪽 버튼·팝업·상단 메뉴가 이동을 막는지 확인한다.</summary>
    [Fact]
    public void GatesBlockScroll()
    {
        Assert.Null(Run(new(), 0, 400, enabled: false)); Assert.Null(Run(new(), 0, 400, windowed: true)); Assert.Null(Run(new(), 0, 400, dialog: 5));
        Assert.Null(Run(new(), 0, 400, left: true)); Assert.Null(Run(new(), 0, 400, popup: true));
        Assert.Null(Run(new(), 500, 0, menu: 9)); Assert.Equal((-2, 0, 1), Run(new(), 0, 0, menu: 9)); // 위쪽만 상단 메뉴가 막는다.
    }

    /// <summary>머문 시간에 따라 초당 30픽셀씩 빨라지고 최대값에서 멈추며, 벗어나거나 팝업이 뜨면 처음부터 다시 가속하는지 확인한다.</summary>
    [Fact]
    public void SpeedGrowsWithTimeAndResets()
    {
        var state = new RawEdgeScrollState();
        Assert.Equal((-2, 0, 1), Run(state, 0, 400, 10)); Assert.Equal((-17, 0, 1), Run(state, 0, 400, 10.5)); Assert.Equal((-20, 0, 1), Run(state, 0, 400, 12));
        Assert.Null(Run(state, 500, 400, 12.1)); Assert.Equal((-2, 0, 1), Run(state, 0, 400, 12.2));
        Assert.Null(Run(state, 0, 400, 12.9, popup: true)); Assert.Equal((-2, 0, 1), Run(state, 0, 400, 13));
    }

    /// <summary>화살표 같은 이동 키만 자동 반복되고 기능 키·Pause는 한 번, Tab은 글자로만 들어오는지 확인한다.</summary>
    [Theory]
    [InlineData(0x25, true, true)]
    [InlineData(0x28, true, true)]
    [InlineData(0x22, true, true)]
    [InlineData(0x2e, true, true)]
    [InlineData(0x74, true, false)]
    [InlineData(0x13, true, false)]
    [InlineData(0x52, true, false)]
    [InlineData(0x09, false, false)]
    public void KeyDownFiltersRepeatsAndTab(int key, bool first, bool repeat)
    {
        Assert.Equal(first, HostInputMapper.SendsKeyDown(key, true)); Assert.Equal(repeat, HostInputMapper.SendsKeyDown(key, false));
    }
}
