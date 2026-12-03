using System.Runtime.InteropServices;

// monitor alert의 실제 Windows 입력 포커스를 현재 SDL 창에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 게임 창의 포커스 확인과 복귀를 원본 Win32 호출로 수행한다.</summary>
public static class WindowsMonitorFocus
{
    /// <summary>현재 UI 스레드의 포커스 HWND를 읽는다.</summary>
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetFocus();
    /// <summary>현재 UI 스레드의 선택된 HWND에 포커스를 돌린다.</summary>
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint SetFocus(nint window);

    /// <summary>실제 현재 SDL 창을 Windows HWND로 변환해 현재 포커스와 비교한다.</summary>
    public static bool IsFocused(Func<nint> currentWindow)
    {
        ArgumentNullException.ThrowIfNull(currentWindow);
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("참가자 monitor 포커스는 Windows 전용입니다");
        nint focused = GetFocus(); return focused == WindowsSdlWindow.NativeHandle(currentWindow());
    }

    /// <summary>실제 현재 SDL 창을 Windows HWND로 변환해 포커스를 요청한다.</summary>
    public static void Focus(Func<nint> currentWindow)
    {
        ArgumentNullException.ThrowIfNull(currentWindow);
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("참가자 monitor 포커스는 Windows 전용입니다");
        _ = SetFocus(WindowsSdlWindow.NativeHandle(currentWindow()));
    }
}
