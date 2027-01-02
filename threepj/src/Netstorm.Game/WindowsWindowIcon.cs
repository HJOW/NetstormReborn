using System.Runtime.InteropServices;
using System.Runtime.Versioning;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 WindowsWindowIcon 형식이 있다.
namespace Netstorm.Client.Host;

// DesktopGL 창의 타이틀 바·작업 표시줄에 실행 파일과 같은 Netstorm 아이콘을 붙이는 경계다.
public static class WindowsWindowIcon
{
    // Win32 창 아이콘 지정 메시지다.
    private const uint SetIconMessage = 0x0080;
    // 작은 아이콘(타이틀 바)과 큰 아이콘(작업 표시줄·Alt+Tab) 구분이다.
    private static readonly nint SmallIcon = 0;
    private static readonly nint BigIcon = 1;
    // 실행 파일의 첫 아이콘(ID 32512, IDI_APPLICATION)을 가리킨다. ApplicationIcon 지정으로 Netstorm 아이콘이 들어간다.
    private static readonly nint ApplicationIconId = 32512;

    // 현재 모듈 핸들을 읽는다. null이면 실행 파일 자신이다.
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? moduleName);
    // 모듈의 아이콘 리소스를 읽는다. 공유 아이콘이라 파기하지 않는다.
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint LoadIcon(nint instance, nint iconName);
    // 창에 메시지를 보내 아이콘을 지정한다.
    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, uint message, nint wParam, nint lParam);

    /// <summary>실행 파일의 Netstorm 아이콘을 SDL 창의 Win32 아이콘으로 지정한다. 실패해도 게임을 멈추지 않는다.</summary>
    /// <param name="sdlWindow">MonoGame DesktopGL 창의 SDL 포인터다.</param>
    /// <remarks>2026-12-13 2.050에서 추가했다. cpppj는 Win32 창 클래스에 Netstorm 아이콘을 직접 넣고(`ClientMain.cpp` 355~357행) DN은 csproj ApplicationIcon만 지정해 exe·탐색기 아이콘은 맞았으나(0.807) SDL 창의 타이틀 바·작업 표시줄은 기본 아이콘이었다. 실행 파일의 첫 아이콘을 Win32 HWND에 붙여 cpppj와 같게 한다. Linux·Mac과 창 미생성·조회 실패는 조용히 건너뛴다.</remarks>
    [SupportedOSPlatform("windows")]
    public static void TryApply(nint sdlWindow)
    {
        // Windows가 아니면 시도하지 않는다.
        if (!OperatingSystem.IsWindows()) return;
        // SDL 포인터가 없으면 창이 아직 없는 것이므로 건너뛴다.
        if (sdlWindow == 0) return;
        try
        {
            nint hwnd = WindowsSdlWindow.NativeHandle(sdlWindow);
            nint module = GetModuleHandle(null);
            nint icon = LoadIcon(module, ApplicationIconId);
            // 아이콘이 없으면 기본 아이콘을 유지한다.
            if (icon == 0) return;
            SendMessage(hwnd, SetIconMessage, SmallIcon, icon);
            SendMessage(hwnd, SetIconMessage, BigIcon, icon);
        }
        catch (Exception)
        {
            // 아이콘 지정 실패는 게임 실행을 막지 않는다. 탐색기 사람 확인은 사용자에게 남긴다.
        }
    }
}
