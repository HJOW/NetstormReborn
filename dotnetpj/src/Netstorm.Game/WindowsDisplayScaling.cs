using System.Runtime.InteropServices;
using System.Runtime.Versioning;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 WindowsDisplayScaling 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>게임이 Windows 화면 배율을 스스로 처리한다고 알려, 창과 마우스 좌표를 실제 화소로 쓰게 한다.</summary>
/// <remarks>
/// 알리지 않으면 Windows가 배율만큼 줄인 가짜 좌표를 주고 완성된 화면을 늘려 보여 준다. 배율 125%의 4K 전체 화면이 3072×1728로만 그려졌다.
/// 근거: cpppj ClientMain.cpp의 EnableModernScreenDpi. 2027-01-03 DN-DPI-1(2.531)에서 추가했다.
/// </remarks>
public static class WindowsDisplayScaling
{
    /// <summary>DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2의 값이다. 창이 놓인 모니터마다 실제 화소를 쓴다.</summary>
    private const nint PerMonitorV2 = -4;

    /// <summary>프로세스의 배율 처리 방식을 알린다. 창이나 그래픽 장치를 만들기 전에 한 번 호출한다.</summary>
    /// <returns>로그에 남길 결과 문장이다. Windows가 아니면 아무 일도 하지 않고 null을 돌려준다.</returns>
    /// <remarks>사용자가 실행 파일의 호환성 설정에서 배율 방식을 정해 두었으면 Windows가 거절하며, 그때는 그 설정을 따른다.</remarks>
    public static string? Declare()
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            if (SetProcessDpiAwarenessContext(PerMonitorV2)) return "화면 배율: 모니터별 실제 화소";
        }
        catch (EntryPointNotFoundException) { /* Windows 10 1703보다 오래된 판에는 이 함수가 없다. */ }
        return SetProcessDPIAware() ? "화면 배율: 시스템 공통 실제 화소" : "화면 배율: Windows 설정을 따름";
    }

    /// <summary>프로세스의 배율 처리 방식을 정한다. 이미 정해졌으면 거짓이다.</summary>
    /// <param name="context">DPI_AWARENESS_CONTEXT 값이다.</param>
    [DllImport("user32.dll", ExactSpelling = true)]
    [SupportedOSPlatform("windows")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessDpiAwarenessContext(nint context);

    /// <summary>주 모니터의 배율을 기준으로 실제 화소를 쓰는 옛 방식이다.</summary>
    [DllImport("user32.dll", ExactSpelling = true)]
    [SupportedOSPlatform("windows")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessDPIAware();
}
