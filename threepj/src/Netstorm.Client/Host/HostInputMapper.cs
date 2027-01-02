using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostMouseButton, HostInputMapper 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 호스트가 누르는 마우스 버튼. MonoGame 값에 묶이지 않도록 입력 코드 쪽에서 다시 정의한다.
/// </summary>
public enum HostMouseButton
{
    /// <summary>왼쪽 버튼.</summary>
    Left,

    /// <summary>오른쪽 버튼.</summary>
    Right,

    /// <summary>가운데 버튼.</summary>
    Middle,
}

/// <summary>
/// 실제 키·마우스 상태를 <see cref="InputQueue"/> 코드로 바꾸는 순수 변환. 창이 없어도 검사할 수 있다.
/// 글자는 WM_CHAR처럼 아래 코드에 그대로 넣고, 이름 키는 가상 키 번호를 위로 민다(<see cref="UiScriptRunner"/>의 key 단계와 같은 규칙).
/// 마우스 좌표는 호출자가 <see cref="Screen.ToLogicalPoint"/>로 논리 좌표로 바꾼 값을 넣는다.
/// 근거: cpppj/src/client/InputEvent.cpp 의 창 프로시저 넣기. (R1-2a, 2026-10-28)
/// </summary>
public static class HostInputMapper
{
    /// <summary>가상 키 번호의 상한. Win32 VK는 한 바이트다.</summary>
    private const int MaxVirtualKey = 255;

    /// <summary>
    /// 키 누름·뗌을 입력 코드로 바꾼다. F11(전체화면 전환)은 호스트가 먼저 가로채므로 여기서는 거부한다.
    /// </summary>
    /// <param name="virtualKey">Win32 가상 키 번호(0~255). MonoGame Keys 값과 같은 번호를 그대로 넘긴다.</param>
    /// <param name="released">뗌이면 참이다.</param>
    /// <param name="shift">Shift가 함께 눌렸는지.</param>
    /// <param name="control">Control이 함께 눌렸는지.</param>
    /// <param name="alt">Alt가 함께 눌렸는지.</param>
    public static uint KeyCode(int virtualKey, bool released, bool shift, bool control, bool alt)
    {
        if (virtualKey is 0x7A or 0x7B)
        {
            throw new ArgumentException("호스트 전환 키(F11·F12)는 입력 큐에 넣지 않는다", nameof(virtualKey));
        }
        if (virtualKey < 0 || virtualKey > MaxVirtualKey)
        {
            throw new ArgumentOutOfRangeException(nameof(virtualKey), virtualKey, "가상 키 번호는 0~255 이어야 합니다");
        }
        uint code = (uint)virtualKey << InputCode.VirtualKeyShift;
        if (shift)
        {
            code |= InputCode.Shift;
        }
        if (control)
        {
            code |= InputCode.Control;
        }
        if (alt)
        {
            code |= InputCode.Alt;
        }
        if (released)
        {
            code |= InputCode.Release;
        }
        return code;
    }

    /// <summary>키 누름을 가상 키 코드로 큐에 넣어야 하는지 정한다.</summary>
    /// <param name="virtualKey">Win32 가상 키 번호다.</param>
    /// <param name="first">첫 누름이면 참, 운영체제의 자동 반복이면 거짓이다.</param>
    /// <returns>넣어야 하면 참이다.</returns>
    /// <remarks>Tab은 글자 9로 이미 들어오므로 가상 키로 또 넣지 않는다(cpppj KeyEvent의 ToAscii 관문). 두 번 넣으면 최근 건설 위치가 두 칸씩 넘어갔다.
    /// 자동 반복은 화살표·페이지·Home/End·Insert/Delete만 넣는다. 글자의 반복은 글자 사건이 맡고, 기능 키·Pause는 한 번만 실행한다.
    /// 2026-12-27 DN 2.483(DN-EXP-I-03·I-10)에서 추가했다.</remarks>
    public static bool SendsKeyDown(int virtualKey, bool first) =>
        virtualKey != 9 && (first || virtualKey is >= 0x21 and <= 0x28 or 0x2d or 0x2e);

    /// <summary>
    /// 글자 입력을 입력 코드로 바꾼다. WM_CHAR처럼 글자를 아래 코드에 그대로 넣는다.
    /// </summary>
    /// <param name="character">받은 글자.</param>
    public static uint CharCode(char character) => character;

    /// <summary>글자 입력에 그때 눌린 수정키 비트를 더한 입력 코드를 만든다.</summary>
    /// <param name="character">받은 글자다.</param>
    /// <param name="shift">Shift가 눌렸으면 참이다.</param>
    /// <param name="control">Control이 눌렸으면 참이다.</param>
    /// <param name="alt">Alt가 눌렸으면 참이다.</param>
    /// <returns>글자 코드에 수정키 비트를 더한 값이다.</returns>
    /// <remarks>원본·cpppj의 WM_CHAR 경로는 ModifierBits를 함께 싣는다. 비트가 없으면 Shift+숫자 화면 저장과
    /// Shift+N 선택 추가가 동작하지 않는다. 2026-12-23 DN 2.389(DN-ZIP-02)에서 추가했다.</remarks>
    public static uint CharCode(char character, bool shift, bool control, bool alt) =>
        character | (shift ? InputCode.Shift : 0u) | (control ? InputCode.Control : 0u) | (alt ? InputCode.Alt : 0u);

    /// <summary>창이 받은 글자 하나를 게임 입력 코드로 바꾼다. 한글·일본어는 편집칸이 받는 확정 문자 태그를 붙인다.</summary>
    /// <param name="character">창이 받은 UTF-16 글자다.</param>
    /// <param name="shift">Shift가 눌렸으면 참이다.</param>
    /// <param name="control">Control이 눌렸으면 참이다.</param>
    /// <param name="alt">Alt가 눌렸으면 참이다.</param>
    /// <returns>입력 큐에 넣을 코드다. 게임 글자로 표현할 수 없으면 null이다.</returns>
    /// <remarks>근거: cpppj ClientMain.cpp의 WM_IME_COMPOSITION→QueueCommittedText다. 전에는 U+D55C 같은 값을 그대로 넣어
    /// 편집칸이 버렸고 자동화 text 명령만 한글을 넣을 수 있었다. 2026-12-25 DN 2.451에서 추가했다.</remarks>
    public static uint? TextCode(char character, bool shift, bool control, bool alt)
    {
        // 제어문자와 ASCII는 단축키가 함께 쓰므로 수정키 비트를 유지한다.
        if (character < 0x80) return CharCode(character, shift, control, alt);
        if (char.IsSurrogate(character)) return null;
        try { return DisplayTextInput.MakeCommittedTextEvents(character.ToString()) is [var item] ? item.Code : null; }
        catch (ArgumentException) { return null; } // 표시 부호화에 없는 글자는 cpppj처럼 넣지 않는다.
    }

    /// <summary>
    /// 마우스 버튼 누름·뗌을 입력 코드로 바꾼다.
    /// </summary>
    /// <param name="button">누른 버튼.</param>
    /// <param name="released">뗌이면 참이다.</param>
    public static uint ButtonCode(HostMouseButton button, bool released)
    {
        uint code = button switch
        {
            HostMouseButton.Left => InputCode.LeftButton,
            HostMouseButton.Right => InputCode.RightButton,
            HostMouseButton.Middle => InputCode.MiddleButton,
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, "마우스 버튼은 왼쪽·오른쪽·가운데뿐이다"),
        };
        if (released)
        {
            code |= InputCode.Release;
        }
        return code;
    }

    /// <summary>장치의 버튼 눌림을 게임이 받을 눌림으로 거른다. 게임 창 안에서 시작한 누름만 받고, 받은 누름은 뗄 때까지 유지한다.</summary>
    /// <remarks>MonoGame DesktopGL은 비활성 창이나 창 밖에서도 버튼 상태를 돌려주므로, 거르지 않으면 다른 프로그램을 누른 것이
    /// 화면 밖 채팅 구분선을 잡아 끌어낸다. 원본 창 메시지는 클라이언트 영역의 누름만 전달한다. 2026-12-20 2.331</remarks>
    /// <param name="down">지금 장치에서 눌려 있는지.</param>
    /// <param name="wasDown">직전 프레임에 장치에서 눌려 있었는지.</param>
    /// <param name="wasAccepted">직전 프레임에 게임이 눌림으로 받았는지.</param>
    /// <param name="canStart">지금 새 누름을 시작할 수 있는지. 창이 활성이고 포인터가 클라이언트 영역 안일 때 참이다.</param>
    /// <returns>게임이 눌림으로 받아야 하면 참이다.</returns>
    public static bool AcceptButton(bool down, bool wasDown, bool wasAccepted, bool canStart) =>
        down && (wasAccepted || (!wasDown && canStart));

    /// <summary>스크립트가 지정한 포인터를 cpppj 검사 폴링의 지원 코드에만 적용한다.</summary>
    /// <param name="code">호출자가 조회한 입력 코드.</param>
    /// <param name="pointer">스크립트가 지정한 코드와 좌표. 없으면 물리 장치를 쓴다.</param>
    /// <returns>스크립트 결과 또는 물리 폴링이 필요한 경우 null.</returns>
    public static InputEvent? ScriptPoll(uint code, InputEvent? pointer)
    {
        if (pointer is null || code is not (InputCode.LeftButton or InputCode.RightButton or InputCode.MiddleButton or
            0xffff or (0x12u << InputCode.VirtualKeyShift) or (0x11u << InputCode.VirtualKeyShift))) return null;
        InputEvent value = pointer.Value;
        uint result = (value.Code & (InputCode.Outside | InputCode.Release)) | code;
        if (code != (value.Code & 0x00ffffffu)) result |= InputCode.Release;
        return new InputEvent(result, value.X, value.Y);
    }

    /// <summary>물리 장치의 상태를 원본 폴링 코드와 화면 좌표로 바꾼다.</summary>
    /// <param name="code">조회할 원본 입력 코드.</param>
    /// <param name="down">현재 눌림 상태.</param>
    /// <param name="pressedSince">마지막 폴링 이후 눌린 적이 있는지.</param>
    /// <param name="active">게임 창 활성 여부.</param>
    /// <param name="point">창 클라이언트 좌표.</param>
    /// <param name="output">논리 화면이 표시되는 창 안 사각형.</param>
    /// <param name="width">논리 화면 폭.</param>
    /// <param name="height">논리 화면 높이.</param>
    public static InputEvent PhysicalPoll(uint code, bool down, bool pressedSince, bool active,
        ScreenPoint point, ScreenRect output, int width, int height)
    {
        uint result = code & 0x43ffffffu;
        if (!down) result |= InputCode.Release;
        if (pressedSince) result |= InputCode.PressedSince;
        if (!active || point.X < output.Left || point.X > output.Right || point.Y < output.Top || point.Y > output.Bottom)
            result |= InputCode.Outside;
        ScreenPoint logical = ScreenPresentation.MapScreenPresentationPoint(point, output, width, height);
        return new InputEvent(result, logical.X, logical.Y);
    }

    /// <summary>
    /// 전체화면 커서 제한: 창 밖이면 안쪽 가장자리로 모은 점을 돌려주고, 안이면 null이다. 호출자가 실제 커서를 그 위치로 옮긴다.
    /// 창 모드에서는 호출하지 않는다(사용자가 창 밖으로 나갈 수 있어야 한다).
    /// </summary>
    /// <param name="x">클라이언트 x.</param>
    /// <param name="y">클라이언트 y.</param>
    /// <param name="width">클라이언트 폭.</param>
    /// <param name="height">클라이언트 높이.</param>
    public static ScreenPoint? ConfinePoint(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentException("커서 제한의 클라이언트 크기는 양수여야 합니다");
        }
        // 창 안에 있으면 옮기지 않는다
        if (x >= 0 && x < width && y >= 0 && y < height)
        {
            return null;
        }
        return new ScreenPoint(Math.Clamp(x, 0, width - 1), Math.Clamp(y, 0, height - 1));
    }
}
