// 글자 입력칸의 표시 상태를 실제 창의 IME에 잇는다.
namespace Netstorm.Client.Host;

/// <summary>한글 입력 상태에서도 글자 단축키가 듣게 하는 호스트 부분이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>한 번 조회한 실제 HWND다. 창은 게임 수명 동안 바뀌지 않는다.</summary>
    private nint _inputMethodWindow;

    /// <summary>입력칸이 없으면 창에서 IME를 떼고, 입력칸이 보이면 되돌린다.</summary>
    /// <remarks>사용법: 창이 활성일 때 프레임마다 한 번 부른다. Windows가 아니면 아무것도 하지 않는다. 2026-12-25 DN 2.451에서 추가했다.</remarks>
    private void UpdateNativeInputMethod()
    {
        if (!OperatingSystem.IsWindows() || !IsActive || _textEntry is not { } entry) return;
        if (_inputMethodWindow == 0) _inputMethodWindow = WindowsSdlWindow.NativeHandle(Window.Handle);
        _ = WindowsInputMethod.Apply(_inputMethodWindow, entry.AcceptsCharacters());
    }
}
