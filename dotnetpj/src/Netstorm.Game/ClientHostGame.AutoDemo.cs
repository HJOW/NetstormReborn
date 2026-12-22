using Microsoft.Xna.Framework.Input;
using Netstorm.Client.Display;
using Netstorm.Client.Input;

namespace Netstorm.Client.Host; // 제품 창의 메인 메뉴 자동 데모 연결이다.

/// <summary>메인 메뉴 자동 데모의 판정과 시작을 제품 프레임에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>자동 데모가 고르는 데모 대본 이름이다. cpppj <c>MainMenuActivity.cpp</c>의 큐 인자와 같다.</summary>
    private const string AutoDemoMissionName = "DemoStormRages";

    /// <summary>메인 메뉴의 무조작 시간이다.</summary>
    private readonly MainMenuDemoTimer _autoDemoTimer = new();

    /// <summary>메인 메뉴에 45초 동안 조작이 없으면 데모 시작 명령을 넣는다.</summary>
    /// <remarks>
    /// 매 프레임 입력 처리 뒤에 한 번 부른다. Options의 Auto-Demo가 꺼져 있거나 메인 메뉴가 아니면 시작하지 않는다.
    /// 시작은 메인 메뉴 Demo 목록과 같은 StartDemo 명령을 쓴다. 2026-12-23 R7-01에서 추가했다.
    /// </remarks>
    private void UpdateNativeAutoDemo()
    {
        if (_mainMenu is not { IsShowing: true } menu || _missionSession is not null || !_clientClock.Initialized
            || menu.Tree.LifeState.CurrentDialog != 0)
        {
            _autoDemoTimer.Reset();
            return;
        }

        double now = _clientClock.Clock.WallSeconds(_clock.Milliseconds);
        InputEvent pointer = Poll(0xffff);
        MouseState mouse = Mouse.GetState();
        if (Keyboard.GetState().GetPressedKeyCount() != 0 || mouse.LeftButton == ButtonState.Pressed
            || mouse.RightButton == ButtonState.Pressed || mouse.MiddleButton == ButtonState.Pressed)
            _autoDemoTimer.Activity(now);
        bool blocked = (_htmlWindows?.State.Instances ?? 0) != 0 || (_htmlMenus?.State.Instances ?? 0) != 0
            || menu.Tree.HasRootPopup();
        if (!_autoDemoTimer.Idle(_localState.AutoDemo.Value != 0, blocked, new ScreenPoint(pointer.X, pointer.Y), now)) return;
        int name = unchecked((int)_scriptStrings.Store(AutoDemoMissionName));
        _driver.Input.PushCommand(StartDemoCommand, name, name);
    }
}
