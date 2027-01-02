using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Netstorm.Client;
using Netstorm.Client.Display;

// 표시 크기·FSR 1.0 출력·해상도 변경(SETSIZE)을 맡는 실제 Game 부분이다. 2026-12-19 2.321에서 DN-RES용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>게임은 논리 크기로 그리고, 창은 표시 크기다. 둘이 다르면 FSR 1.0으로 확대한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>Vulkan 출력 장치다. 메뉴 화면과 3D 장면을 모두 내보낸다.</summary>
    private VulkanScreenPresenter? _vulkan;

    /// <summary>8비트 화면을 RGBA로 바꿀 때 매 프레임 다시 쓰는 자리다.</summary>
    private byte[]? _presentRgba;

    /// <summary>출력 장치 준비를 마쳤는지다. 그전에는 큰 표시 크기를 미지원으로 보지 않는다.</summary>
    private bool _fsrPrepared;

    /// <summary>창에 내보내는 표시 크기다.</summary>
    private Point _displaySize;

    /// <summary>현재 표시 크기다.</summary>
    internal Point NativeDisplaySize => _displaySize;

    /// <summary>출력 장치가 준비됐는지다. threepj는 Vulkan만 쓴다.</summary>
    private bool GpuScalingReady => _vulkan is not null;

    /// <summary>지금 화면을 FSR로 확대해 내보내는지다.</summary>
    private bool FsrActive => GpuScalingReady && (_displaySize.X != _driver.Screen.Width || _displaySize.Y != _driver.Screen.Height);

    /// <summary>Options의 Anti-Aliasing이 켜져 있고 GPU 출력 장치가 있는지다. 기본은 꺼짐이다.</summary>
    /// <remarks>2026-12-19 2.322에서 8차 AA용으로 추가했다. 그런데 2026-12-22 DN-GFX-2에서 DX12 출력 장치도 조건에 포함했다.</remarks>
    private bool NativeAntiAliasing => GpuScalingReady && _startup is not null
        && Netstorm.Assets.ConfigNumbers.ParseLong(_startup.Configuration.Configuration.Get("antiAliasing") ?? "") != 0;

    /// <summary>출력 장치에 넘길 창이다. Windows는 HWND, 그 밖은 SDL 창이다.</summary>
    /// <remarks>2026-12-27 R10-06(2.489)에서 추가했다.</remarks>
    private nint PresenterWindow => OperatingSystem.IsWindows() ? WindowsSdlWindow.NativeHandle(Window.Handle) : Window.Handle;

    /// <summary>창에 Vulkan 출력 장치를 만든다. 만들지 못하면 대신할 경로가 없으므로 원인을 알리고 끝낸다.</summary>
    /// <remarks>DirectX 12와 OpenGL 대체 경로는 threepj에서 지웠다(2027-01-02 TP-1).</remarks>
    private void PrepareNativeFsr()
    {
        if (_vulkan is not null) return;
        _vulkan = VulkanScreenPresenter.Create(PresenterWindow, out string reason)
            ?? throw new InvalidOperationException("Vulkan 출력 장치를 만들지 못했습니다. 그래픽 드라이버를 확인하세요: " + reason);
        _fsrPrepared = true;
        ErrorLog.Note("Vulkan 출력 장치 사용: " + _vulkan.DeviceName);
        GraphicsDiagnostic("출력 장치: " + _vulkan.DeviceName);
        // Vulkan이 최종 화면을 직접 올리므로 MonoGame GL 화면 텍스처의 프레임마다 갱신을 끊는다.
        _driver.Screen.Output = null;
    }

    /// <summary>숨김 진단 환경 변수 NETSTORM_GFX_DIAG=1에서만 선택 결과를 표준 오류에 남긴다.</summary>
    /// <param name="message">남길 문장이다.</param>
    private static void GraphicsDiagnostic(string message)
    {
        if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1") Console.Error.WriteLine(message);
    }

    /// <summary>한 장을 내보내고, 장치를 잃었으면 새 장치로 다시 시도한다.</summary>
    /// <param name="present">준비된 장치로 내보내는 일이다. 새 장치로 다시 부를 수 있다.</param>
    /// <remarks>새 장치를 만들면 3D 장면의 모델과 지형도 다음 장면에서 다시 올린다.</remarks>
    private void PresentWithRecovery(Action<VulkanScreenPresenter> present)
    {
        if (_vulkan is null) return;
        try { present(_vulkan); return; }
        catch (Exception error) when (error is TimeoutException or VulkanScreenPresenter.VulkanDeviceLostException)
        { ErrorLog.Note("Vulkan 장치 손실 복구: " + error.Message); GraphicsDiagnostic("Vulkan 장치 손실 복구: " + error.Message); }
        _vulkan.Dispose(); _vulkan = null;
        string reason = "";
        // 드라이버가 돌아올 시간을 주며 최대 네 번 다시 만든다
        for (int attempt = 0; attempt < 4 && _vulkan is null; attempt++)
        {
            if (attempt > 0) Thread.Sleep(100);
            _vulkan = VulkanScreenPresenter.Create(PresenterWindow, out reason);
        }
        if (_vulkan is null) throw new InvalidOperationException("Vulkan 장치를 다시 만들지 못했습니다: " + reason);
        ResetWorldView();
        present(_vulkan);
    }

    /// <summary>표시 크기와 FSR 설정을 options.cfg에 저장한다.</summary>
    /// <param name="width">표시 폭이다.</param>
    /// <param name="height">표시 높이다.</param>
    private void SaveDisplaySize(int width, int height)
    {
        if (_startup is null) return;
        var configuration = _startup.Configuration;
        configuration.SetInt("SCREENW", width);
        configuration.SetInt("SCREENH", height);
        configuration.SetInt("fsr1", ScreenResolutions.IsFsr(width, height) ? 1 : 0);
        _startup.SaveOptions();
    }

    /// <summary>논리 화면을 바꾸지 않고 창 크기만 새 표시 크기로 바꾼다. 전체화면에서는 창으로 돌아올 크기만 바꾼다.</summary>
    /// <param name="width">표시 폭이다.</param>
    /// <param name="height">표시 높이다.</param>
    private void ApplyDisplaySize(int width, int height)
    {
        _displaySize = new Point(width, height);
        _windowedSize = _displaySize;
        _nativeOptionGlobals.Window.PresentWidth = width;
        _nativeOptionGlobals.Window.PresentHeight = height;
        if ((_driver.Screen.Flags & ScreenMode.FullScreen) == 0) ApplyWindowed();
        _menuDirty = true;
    }

    /// <summary><c>SETSIZE(폭,높이)</c> Tell을 처리한다. 다른 대상이면 거짓이다.</summary>
    /// <param name="target">Tell 대상 문자열이다.</param>
    /// <returns>해상도 명령을 처리했으면 참이다.</returns>
    /// <remarks>
    /// 원문은 설정을 저장하고 종료한다. 여기서는 논리 크기가 같으면(1280 폭과 FSR 출력 사이) 창 크기만 바로 바꾸고,
    /// 논리 크기가 다르면 메인 메뉴에서는 저장 뒤 다시 실행하며 미션 중에는 저장만 하고 다음 실행에 적용한다.
    /// </remarks>
    private bool DispatchResolutionTell(string target)
    {
        if (!target.StartsWith("SETSIZE(", StringComparison.OrdinalIgnoreCase)) return false;
        string[] parts = target[8..].TrimEnd(')').Split(',');
        if (parts.Length != 2 || !int.TryParse(parts[0].Trim(), out int width) || !int.TryParse(parts[1].Trim(), out int height)) return true;
        // 지원하지 않는 크기와 FSR을 쓸 수 없는 큰 출력은 직접 Tell로도 고를 수 없다.
        if (!ScreenResolutions.IsSupported(width, height, GpuScalingReady)) return true;
        if (width == _displaySize.X && height == _displaySize.Y) return true;
        SaveDisplaySize(width, height);
        var logical = ScreenResolutions.LogicalSize(width, height);
        if (logical.Width == _driver.Screen.Width && logical.Height == _driver.Screen.Height)
        {
            ApplyDisplaySize(width, height);
            return true;
        }
        if (_missionSession is null) RestartForResolution();
        else (_menuInput ?? throw new InvalidOperationException("해상도 안내의 실제 메뉴 입력 없음")).ShowTell(ProductVersion.CreditsObject + ".ResolutionRestart");
        return true;
    }

    /// <summary>같은 인자로 게임을 다시 실행하고 지금 실행을 끝낸다. 크기와 자동 조작 인자는 넘기지 않는다.</summary>
    private void RestartForResolution()
    {
        string[] arguments = Environment.GetCommandLineArgs();
        string executable = Environment.ProcessPath ?? arguments[0];
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, WorkingDirectory = Environment.CurrentDirectory };
        // dotnet 명령으로 실행한 경우에는 게임 DLL 경로를 먼저 넘긴다.
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase)) start.ArgumentList.Add(arguments[0]);
        // 원래 실행 인수를 걸러 새 프로세스의 인수로 넘긴다.
        foreach (string argument in HostRestartArguments.Filter(arguments.Skip(1))) start.ArgumentList.Add(argument);
        Process.Start(start);
        Exit();
    }
}
