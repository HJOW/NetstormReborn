using System.Runtime.InteropServices;
using Vortice.Vulkan;

// 게임 창을 다른 그래픽 API가 이미 쓰고 있을 때 Vulkan 전용 자식 창으로 표시한다.
namespace Netstorm.Client.Host;

/// <summary>Vulkan 출력의 자식 창 경로다. 게임 창에 직접 스왑체인을 만들 수 있으면 쓰지 않는다.</summary>
/// <remarks>MonoGame은 게임 창에 OpenGL 콘텍스트를 만든다. NVIDIA 드라이버가 OpenGL을 DXGI 스왑체인으로 표시하면 그 창은 이미 쓰는 중이어서
/// Vulkan 스왑체인 생성이 ErrorNativeWindowInUseKHR로 실패한다. 2027-01-02 DN 2.526에서 HJOW-X3D(RTX 5080, 드라이버 596.36)의 시작 직후 종료를 고치려고 추가했다.</remarks>
public sealed unsafe partial class VulkanScreenPresenter
{
    /// <summary>자식 창 모양이다. WS_CHILD, WS_DISABLED, SS_OWNERDRAW를 합쳤다. 사용 불가 창의 마우스 입력은 Windows가 부모 창에 넘긴다.</summary>
    private const uint ChildStyle = 0x40000000 | 0x08000000 | 0x0000000D;
    /// <summary>자식 창 확장 모양 WS_EX_NOPARENTNOTIFY다. 생성과 해제를 부모 창에 알리지 않는다.</summary>
    private const uint ChildExtendedStyle = 0x00000004;
    /// <summary>SetWindowPos의 SWP_NOACTIVATE와 SWP_SHOWWINDOW다. 초점을 옮기지 않고 보인다.</summary>
    private const uint ShowWithoutActivation = 0x0010 | 0x0040;

    /// <summary>Vulkan 전용 자식 창이다. 0이면 게임 창에 직접 표시한다.</summary>
    private nint _childWindow;

    /// <summary>표면을 묶을 창이다. 자식 창이 있으면 자식 창, 없으면 게임 창이다.</summary>
    private nint SurfaceWindow => _childWindow != 0 ? _childWindow : _windowHandle;

    /// <summary>첫 화면을 내보내기 전에 스왑체인을 만들어 표시할 수 있는지 확인한다.</summary>
    /// <param name="width">창 클라이언트 폭이다.</param>
    /// <param name="height">창 클라이언트 높이다. 폭이나 높이가 0이면 만들지 않고 첫 Present로 미룬다.</param>
    /// <param name="reason">성공하면 빈 문자열, 실패하면 원인이다.</param>
    /// <returns>실패하면 거짓이다. 호출자는 이 장치를 해제하고 다음 그래픽 API를 시도한다.</returns>
    public bool TryPrepareSwapChain(int width, int height, out string reason)
    {
        reason = "";
        try { ResizeSwapChain(width, height); return true; }
        catch (Exception error) when (error is InvalidOperationException or VulkanDeviceLostException) { reason = error.Message; return false; }
    }

    /// <summary>게임 창의 표면을 버리고 자식 창에 새 표면을 만든다.</summary>
    /// <returns>새 표면으로 스왑체인을 다시 만들어 볼 수 있으면 참이다. 이미 자식 창을 쓰고 있거나 Windows가 아니면 거짓이다.</returns>
    private bool MoveSurfaceToChildWindow()
    {
        if (!OperatingSystem.IsWindows() || _childWindow != 0) return false;
        nint child = CreateWindowExW(ChildExtendedStyle, "STATIC", "", ChildStyle, 0, 0, 1, 1, _windowHandle, 0, GetModuleHandleW(0), 0);
        if (child == 0) return false;
        _childWindow = child;
        _instanceApi.vkDestroySurfaceKHR(_surface);
        _surface = VkSurfaceKHR.Null;
        CreateSurface();
        // 새 표면도 이미 고른 장치와 큐로 표시할 수 있어야 한다.
        VkBool32 supported = false;
        Check(_instanceApi.vkGetPhysicalDeviceSurfaceSupportKHR(_physicalDevice, _queueFamily, _surface, &supported), "Vulkan 자식 창 표시 지원 조회");
        if (supported == false) return false;
        ErrorLog.Note("Vulkan 전용 자식 창 사용: 게임 창을 다른 그래픽 API가 쓰고 있다");
        return true;
    }

    /// <summary>자식 창을 게임 창의 현재 클라이언트 영역에 맞추고 보인다. 자식 창을 쓰지 않으면 아무 일도 하지 않는다.</summary>
    private void FitChildWindow()
    {
        if (_childWindow == 0 || !GetClientRect(_windowHandle, out ClientArea area)) return;
        _ = SetWindowPos(_childWindow, 0, 0, 0, area.Right - area.Left, area.Bottom - area.Top, ShowWithoutActivation);
    }

    /// <summary>자식 창을 없앤다. 표면을 해제한 뒤에 부른다.</summary>
    private void DestroyChildWindow()
    {
        if (_childWindow == 0) return;
        _ = DestroyWindow(_childWindow);
        _childWindow = 0;
    }

    /// <summary>Win32 RECT와 같은 배치의 클라이언트 영역이다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct ClientArea
    {
        /// <summary>왼쪽, 위, 오른쪽, 아래 좌표다.</summary>
        public int Left, Top, Right, Bottom;
    }

    /// <summary>지정한 창 클래스와 모양으로 창을 만드는 Win32 함수다.</summary>
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreateWindowExW(uint extendedStyle, string className, string title, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint parameter);
    /// <summary>창을 없애는 Win32 함수다.</summary>
    [DllImport("user32.dll")] private static extern int DestroyWindow(nint window);
    /// <summary>창의 클라이언트 영역 크기를 얻는 Win32 함수다.</summary>
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetClientRect(nint window, out ClientArea area);
    /// <summary>창의 위치, 크기, 표시 상태를 바꾸는 Win32 함수다.</summary>
    [DllImport("user32.dll")] private static extern int SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
}
