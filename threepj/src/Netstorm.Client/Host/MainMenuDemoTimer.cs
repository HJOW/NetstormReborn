using Netstorm.Client.Display;

namespace Netstorm.Client.Host; // 메인 메뉴의 자동 데모 대기 시간을 판정한다.

/// <summary>
/// 메인 메뉴에서 조작이 없을 때 자동 데모를 시작할 시각을 판정한다.
/// </summary>
/// <remarks>
/// 매 프레임 <see cref="Idle"/>을 부르고, 참이면 호출자가 데모 시작 명령을 넣는다.
/// 근거: cpppj <c>client/MainMenuActivity.cpp</c>의 <c>IdleMainMenuActivity</c>·<c>HandleMainMenuActivity</c>(원문 004cee80·004cebf0).
/// 원문은 메뉴를 다시 만들 때 상태가 초기화되므로 DN은 메뉴를 벗어나면 <see cref="Reset"/>한다. 2026-12-23 R7-01에서 추가했다.
/// </remarks>
public sealed class MainMenuDemoTimer
{
    /// <summary>마지막 조작 뒤 데모가 시작되기까지의 벽시계 초다.</summary>
    public const double IdleSeconds = 45.0;

    /// <summary>데모가 시작될 벽시각이다. 비어 있으면 다음 판정에서 새로 잡는다.</summary>
    private double? _deadline;
    /// <summary>마지막으로 시각을 다시 잡을 때의 포인터다.</summary>
    private ScreenPoint _pointer;

    /// <summary>메뉴를 벗어났을 때 대기 시간을 버린다.</summary>
    public void Reset() => _deadline = null;

    /// <summary>키·버튼 입력이 있었을 때 지금부터 다시 센다.</summary>
    /// <param name="now">현재 벽시각 초다.</param>
    public void Activity(double now) => _deadline = now + IdleSeconds;

    /// <summary>한 프레임을 판정한다.</summary>
    /// <param name="enabled">Options의 Auto-Demo 값이다. 거짓이면 아무것도 바꾸지 않는다.</param>
    /// <param name="blocked">안내 창이나 팝업이 열려 있으면 참이다. 다시 세기 시작한다.</param>
    /// <param name="pointer">현재 포인터다. 움직였으면 다시 센다.</param>
    /// <param name="now">현재 벽시각 초다.</param>
    /// <returns>데모를 시작해야 하면 참이다. 돌려준 뒤에는 상태를 버린다.</returns>
    public bool Idle(bool enabled, bool blocked, ScreenPoint pointer, double now)
    {
        if (!enabled) return false;
        if (_deadline is null || blocked || pointer != _pointer)
        {
            _deadline = now + IdleSeconds;
            _pointer = pointer;
        }

        if (now < _deadline) return false;
        _deadline = null;
        return true;
    }
}
