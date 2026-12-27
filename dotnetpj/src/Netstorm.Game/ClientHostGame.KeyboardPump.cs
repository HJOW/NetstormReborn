using Microsoft.Xna.Framework.Input;
using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 창이 받은 키 사건을 원문 입력 큐로 옮긴다.
namespace Netstorm.Client.Host;

/// <summary>키보드 사건의 제품 결선이다. 근거: cpppj ClientMain.cpp의 WM_KEYDOWN/WM_KEYUP(KeyEvent)이다.</summary>
/// <remarks>2026-12-27 DN 2.483(DN-EXP-I-03·I-10)에서 상태 폴링을 사건 순서로 바꾸고 이 파일로 옮겼다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>아직 큐로 옮기지 않은 키 사건이다. 운영체제의 자동 반복도 누름으로 다시 들어온다.</summary>
    private readonly Queue<(Keys Key, bool Down)> _keyEvents = new();

    /// <summary>게임이 눌린 것으로 아는 키다. 첫 누름과 자동 반복을 구별한다.</summary>
    private readonly HashSet<Keys> _heldKeys = [];

    /// <summary>아직 키 사건과 짝을 맞추지 않은 Enter 글자 수다. 숫자판 Enter는 MonoGame이 글자를 보내지 않아 짝이 없다.</summary>
    private int _enterCharacters;

    /// <summary>창의 키 누름·뗌 사건을 구독한다.</summary>
    private void BindKeyboardEvents()
    {
        Window.KeyDown += (_, arguments) => _keyEvents.Enqueue((arguments.Key, true));
        Window.KeyUp += (_, arguments) => _keyEvents.Enqueue((arguments.Key, false));
    }

    /// <summary>모은 키 사건을 순서대로 입력 큐에 넣는다. F11·F12·Alt+Enter는 화면 전환에 쓰고 큐에는 넣지 않는다.</summary>
    private void PumpKeyboard()
    {
        KeyboardState current = Keyboard.GetState();
        bool shift = current.IsKeyDown(Keys.LeftShift) || current.IsKeyDown(Keys.RightShift);
        bool control = current.IsKeyDown(Keys.LeftControl) || current.IsKeyDown(Keys.RightControl);
        bool alt = current.IsKeyDown(Keys.LeftAlt) || current.IsKeyDown(Keys.RightAlt);
        if (_keyEvents.Count == 0) _enterCharacters = 0; // 사건 없이 남은 글자 수는 다음 프레임의 짝이 아니다.
        // 한 프레임 안에서 누르고 뗀 키도 사건 순서대로 모두 처리한다.
        while (_keyEvents.TryDequeue(out var item))
        {
            Keys key = item.Key;
            if (!item.Down)
            {
                if (_heldKeys.Remove(key) && key is not (FullscreenKey or ScreenModeKey) && !(key == Keys.Enter && alt))
                    _driver.Input.Push(HostInputMapper.KeyCode((int)key, released: true, shift, control, alt), 0, 0);
                continue;
            }
            bool first = _heldKeys.Add(key);
            // 전환 키는 뗌까지 기다리지 않고 누르는 순간 바꾼다.
            if (key == FullscreenKey) { if (first) ToggleFullscreen(); continue; }
            if (key == ScreenModeKey)
            {
                if (first && (_driver.Screen.Flags & ScreenMode.FullScreen) != 0) ChangeScreenMode(_driver.Screen.Flags ^ ScreenMode.SoftwareMouse);
                continue;
            }
            // 원본과 cpppj의 Alt+Enter 전체화면 전환이다. Enter는 게임 입력(채팅 열기)으로 보내지 않는다.
            if (key == Keys.Enter && alt) { if (first) ToggleFullscreen(); continue; }
            if (first)
            {
                _pressedSince.Add((int)key);
                if (key is Keys.LeftAlt or Keys.RightAlt) _pressedSince.Add(0x12);
                if (key is Keys.LeftControl or Keys.RightControl) _pressedSince.Add(0x11);
            }
            // 숫자판 Enter도 원본의 WM_CHAR처럼 글자 13으로 넣는다.
            if (key == Keys.Enter) { if (_enterCharacters > 0) _enterCharacters--; else _driver.Input.Push(HostInputMapper.CharCode('\r', shift, control, alt), 0, 0); }
            if (HostInputMapper.SendsKeyDown((int)key, first))
                _driver.Input.Push(HostInputMapper.KeyCode((int)key, released: false, shift, control, alt), 0, 0);
        }
    }
}
