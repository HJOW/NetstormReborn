// PumpMouse 층의 왼쪽 버튼 길게 누르기 변환 결선이다(11.01 추가).
// 왼쪽 누름·뗌을 펌프로 보내 보류·변환하고, 폴링·가장자리 스크롤이 같은 변환 상태와 일치하게 한다.
// 근거: cpppj ClientMain.cpp 의 창 메시지 분배·UpdateLongPress·폴링 일치(CP1452, 계약 2.6절).
// 대상 조회(QueryFacts)는 2c·3·R6에서 잇는다. 기본 조회는 대상 없음이라 기존 사건열을 바꾸지 않는다.
// 2026-12-07 DN-LPRC-2b용으로 추가했다.
using Microsoft.Xna.Framework.Input;
using Netstorm.Client.Display;
using Netstorm.Client.Input;

namespace Netstorm.Client.Host;

/// <summary>길게 누르기 변환기의 호스트 결선이다.</summary>
public sealed partial class ClientHostGame
{
    // 왼쪽 버튼의 보류·변환을 맡는 펌프 장치다. 설정은 시작 설정에서 매 누름 읽는다.
    private readonly HostLongPressPump _longPressPump;

    // 직전 프레임의 논리 포인터다. 매 프레임 보류 이동 확인에 쓴다.
    private ScreenPoint _lastPumpLogical;

    // 현재 눌린 수정 키 비트다. 변환 사건에만 싣고 기존 큐 코드는 바꾸지 않는다.
    private uint CurrentMouseModifiers()
    {
        KeyboardState keyboard = Keyboard.GetState();
        uint modifiers = 0;
        if (keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift)) modifiers |= InputCode.Shift;
        if (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl)) modifiers |= InputCode.Control;
        if (keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt)) modifiers |= InputCode.Alt;
        return modifiers;
    }

    // 매 프레임 보류 이동과 시간 경과를 확인한다. 꺼짐·통과 상태에서는 아무 사건도 내지 않는다.
    private void PumpLongPressFrame()
    {
        _longPressPump.Move(_lastPumpLogical.X, _lastPumpLogical.Y, _driver.Input);
        _longPressPump.Tick(_clock.NowSeconds, _driver.Input);
    }
}
