using Netstorm.Client.Display;

// 원본 가장자리의 2픽셀 관문·시간 가속·버튼 상태와 카메라 목표 요청을 옮긴다. OS·Renderer와 독립이다.
namespace Netstorm.Client.Input;

/// <summary>가장자리에 닿은 시각을 프레임 사이에 이어 가는 원문 전역이다.</summary>
public sealed class RawEdgeScrollState
{
    /// <summary>가장자리에 닿기 시작한 벽시계 초다. 0이면 닿지 않은 상태다.</summary>
    public double Since { get; set; }
}

/// <summary>한 프레임의 현재 포인터·화면·옵션이다.</summary>
/// <param name="Enabled">옵션이 켜져 있고 창이 활성이면 참이다.</param>
/// <param name="Windowed">창 테두리가 있으면 참이며 원문은 테두리 없는 화면에서만 움직인다.</param>
/// <param name="Dialog">현재 모달 창 토큰이다. 0이 아니면 움직이지 않는다.</param>
/// <param name="MenuSerial">상단 게임 메뉴의 직렬 번호다. 살아 있으면 위쪽으로 움직이지 않는다.</param>
/// <param name="Width">논리 화면 폭이다.</param>
/// <param name="Height">논리 화면 높이다.</param>
/// <param name="X">논리 포인터 X다.</param>
/// <param name="Y">논리 포인터 Y다.</param>
/// <param name="Speed">한 프레임의 최대 이동 픽셀이다.</param>
/// <param name="Wall">현재 프레임의 벽시계 초다.</param>
public readonly record struct RawEdgeScrollInput(bool Enabled, bool Windowed, uint Dialog, uint MenuSerial,
    int Width, int Height, int X, int Y, int Speed, double Wall);

/// <summary>원문 순서대로 도달할 때만 부르는 현재 장치다.</summary>
public sealed class RawEdgeScrollHooks
{
    /// <summary>왼쪽 버튼과 Shift를 폴링한다.</summary>
    public required Func<uint, InputEvent> Poll { get; init; }
    /// <summary>직렬 번호가 가리키는 살아 있는 Gump 토큰이다. 없으면 0이다.</summary>
    public required Func<uint, uint> Menu { get; init; }
    /// <summary>객체 메뉴처럼 화면을 막는 팝업이 떠 있으면 참이다.</summary>
    public required Func<bool> BlockingPopup { get; init; }
    /// <summary>떠 있는 일반 팝업을 닫는다.</summary>
    public required Action ClosePopups { get; init; }
    /// <summary>현재 카메라 기준의 이동을 요청한다.</summary>
    public required Action<int, int> Request { get; init; }
}

/// <summary>화면 끝에 닿은 포인터로 카메라 목표를 옮기는 원문 본체다. 사용법: 포인터 통지 앞에서 프레임마다 한 번 부른다.</summary>
/// <remarks>근거: cpppj RawEdgeScroll.cpp의 ProcessEdgeScroll(4d65de~4d67ad)이다. 이동량은 초당이 아니라 프레임당 픽셀이다.
/// 2026-12-27 DN 2.483(DN-EXP-I-04·I-05)에서 옛 EdgeScrollController를 대신해 추가했다. 옛 구현은 팝업·상단 메뉴 관문과 팝업 닫기가 없었다.</remarks>
public static class RawEdgeScroll
{
    /// <summary>현재 프레임의 이동을 한 번 판정하고 요청한다.</summary>
    /// <param name="state">이어 가는 가속 시각이다.</param>
    /// <param name="input">현재 포인터·화면·옵션이다.</param>
    /// <param name="hooks">도달할 때만 부를 장치다.</param>
    /// <returns>이동을 요청했으면 참이다.</returns>
    public static bool Process(RawEdgeScrollState state, in RawEdgeScrollInput input, RawEdgeScrollHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (!input.Enabled || input.Windowed || input.Dialog != 0) return false;
        if ((hooks.Poll(InputCode.LeftButton).Code & InputCode.Release) == 0) return false;
        int x = 0, y = 0;
        if (input.X < 2) x = -1;
        if (input.Y < 2 && hooks.Menu(input.MenuSerial) == 0) y = -1;
        if (input.X >= input.Width - 1) x = 1;
        if (input.Y >= input.Height - 1) y = 1;
        if ((x == 0 && y == 0) || hooks.BlockingPopup()) { state.Since = 0; return false; }
        if (state.Since == 0) state.Since = input.Wall;
        // 닿은 뒤 1초에 30픽셀씩 빨라져 옵션의 최대값에서 멈춘다.
        int amount = Math.Min(input.Speed, RawCameraView.FtolLow((input.Wall - state.Since) * 30.0 + 2.0));
        hooks.ClosePopups();
        // Shift를 누르면 한 축만 남긴다. 크기가 같은 모서리에서는 세로가 남는다.
        if ((hooks.Poll(RawCameraPan.ShiftStatePollCode).Code & InputCode.Release) == 0) { if (Math.Abs(y) < Math.Abs(x)) y = 0; else x = 0; }
        hooks.Request(amount * x, amount * y);
        return true;
    }
}
