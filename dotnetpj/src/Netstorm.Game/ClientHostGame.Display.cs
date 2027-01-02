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
    /// <summary>Windows Vulkan 우선 출력 장치다. 2026-12-22 DN-GFX-5에서 추가했다.</summary>
    private VulkanScreenPresenter? _vulkan;

    /// <summary>Windows DirectX 12 출력 장치다. Vulkan을 만들지 못한 환경의 다음 후보다.</summary>
    private Dx12ScreenPresenter? _dx12;

    /// <summary>GPU 출력 장치용 전체 화면 RGBA 변환 버퍼를 매 프레임 새로 할당하지 않도록 재사용한다. 2026-12-22 DN-GFX-2.</summary>
    private byte[]? _dx12Rgba;

    /// <summary>Vulkan·DirectX 12를 만들지 못한 환경의 기존 OpenGL FSR 출력 장치다.</summary>
    private OpenGlFsrPresenter? _fsr;

    /// <summary>FSR 장치 준비를 시도했는지다. 그전에는 큰 표시 크기를 미지원으로 보지 않는다.</summary>
    private bool _fsrPrepared;

    /// <summary>창에 내보내는 표시 크기다.</summary>
    private Point _displaySize;

    /// <summary>현재 표시 크기다.</summary>
    internal Point NativeDisplaySize => _displaySize;

    /// <summary>GPU 업스케일 장치(Vulkan·DX12 또는 기존 GL FSR)가 준비됐는지다.</summary>
    private bool GpuScalingReady => _vulkan is not null || _dx12 is not null || _fsr is not null;

    /// <summary>지금 화면을 FSR로 확대해 내보내는지다.</summary>
    private bool FsrActive => GpuScalingReady && (_displaySize.X != _driver.Screen.Width || _displaySize.Y != _driver.Screen.Height);

    /// <summary>Options의 Anti-Aliasing이 켜져 있고 GPU 출력 장치가 있는지다. 기본은 꺼짐이다.</summary>
    /// <remarks>2026-12-19 2.322에서 8차 AA용으로 추가했다. 그런데 2026-12-22 DN-GFX-2에서 DX12 출력 장치도 조건에 포함했다.</remarks>
    private bool NativeAntiAliasing => GpuScalingReady && _startup is not null
        && Netstorm.Assets.ConfigNumbers.ParseLong(_startup.Configuration.Configuration.Get("antiAliasing") ?? "") != 0;

    /// <summary>설정에서 요청한 그래픽 API와 지원 여부의 저장값이다. 메뉴를 열 때마다 장치를 다시 조사하지 않는다.</summary>
    private IReadOnlyList<(GraphicsApi Api, bool Supported)>? _graphicsApis;

    /// <summary>요청한 API를 쓰지 못했을 때 메인 메뉴에 한 번 띄울 안내 본문이다. 없으면 null이다.</summary>
    private string? _graphicsNotice;

    /// <summary>설정 options.cfg의 그래픽 API다. 누락·무효 값은 Vulkan이다.</summary>
    private GraphicsApi RequestedGraphicsApi => GraphicsApiOption.Parse(_startup?.Configuration.Configuration.Get(GraphicsApiOption.ConfigKey));

    /// <summary>옵션 메뉴가 보여 줄 API 목록과 지원 여부다.</summary>
    /// <remarks>2026-12-22 DN-GFX-7에서 추가했다.</remarks>
    private IReadOnlyList<(GraphicsApi Api, bool Supported)> AvailableGraphicsApis()
    {
        // 실제로 쓰고 있는 API는 다시 조사하지 않고, 나머지는 장치 생성 없이 지원만 확인한다.
        return _graphicsApis ??= GraphicsApiOption.Choices.Select(api => (api, api switch
        {
            GraphicsApi.Vulkan => _vulkan is not null || VulkanScreenPresenter.IsSupported(),
            GraphicsApi.DirectX12 => _dx12 is not null || Dx12ScreenPresenter.IsSupported(),
            _ => false,
        })).ToArray();
    }

    /// <summary>출력 장치에 넘길 창이다. Windows는 HWND, 그 밖은 SDL 창이다.</summary>
    /// <remarks>2026-12-27 R10-06(2.489)에서 추가했다.</remarks>
    private nint PresenterWindow => OperatingSystem.IsWindows() ? WindowsSdlWindow.NativeHandle(Window.Handle) : Window.Handle;

    /// <summary>요청한 API 순서대로 출력 장치를 만들고, 모두 실패하면 기존 OpenGL 경로를 쓴다.</summary>
    /// <remarks>2026-12-19 2.321의 FSR 장치 준비를 2026-12-22 DN-GFX-5~7에서 Vulkan·DirectX 12 선택으로 넓혔다.</remarks>
    private void PrepareNativeFsr()
    {
        if (GpuScalingReady) return;
        // cpppj처럼 NETSTORM_NO_GPU=1이면 후처리를 쓰지 않는 환경으로 본다(미지원 환경 확인에도 쓴다).
        string reason = "NETSTORM_NO_GPU=1";
        bool noGpu = Environment.GetEnvironmentVariable("NETSTORM_NO_GPU") == "1";
        GraphicsApi requested = RequestedGraphicsApi;
        if (!noGpu)
        {
            // 요청한 API부터 순서대로 시도한다. DirectX 12를 고른 경우에는 Vulkan으로 바꾸지 않는다.
            foreach (GraphicsApi api in GraphicsApiOption.Order(requested))
            {
                reason = CreateGraphicsPresenter(api);
                if (reason.Length == 0) break;
                ErrorLog.Note(GraphicsApiOption.Name(api) + " 출력 장치 사용 불가: " + reason);
                GraphicsDiagnostic(GraphicsApiOption.Name(api) + " 사용 불가: " + reason);
            }
        }
        if (_vulkan is null && _dx12 is null && !noGpu) _fsr = OpenGlFsrPresenter.TryCreate(out reason);
        _fsrPrepared = true;
        GraphicsApi? actual = _vulkan is not null ? GraphicsApi.Vulkan : _dx12 is not null ? GraphicsApi.DirectX12 : null;
        ErrorLog.Note("그래픽 API 요청 " + GraphicsApiOption.Name(requested) + ", 사용 " + (actual is { } used ? GraphicsApiOption.Name(used) : "OpenGL"));
        // 요청과 실제가 다르면 메인 메뉴에서 알린다. NETSTORM_NO_GPU 진단 실행은 알리지 않는다.
        if (!noGpu && actual != requested)
            _graphicsNotice = GraphicsApiOption.FallbackBody(
                ClientSurfaceGlobals.RootLanguageNumber(_startup?.Configuration.Configuration.Get("currentLanguage")), requested, actual);
        // Vulkan·DX12가 최종 화면을 직접 올리므로 MonoGame GL 화면 텍스처의 프레임마다 갱신을 끊는다.
        if (_vulkan is not null || _dx12 is not null) _driver.Screen.Output = null;
        if (GpuScalingReady) return;
        ErrorLog.Note("FSR 1.0 사용 불가: " + reason);
        Console.Error.WriteLine("FSR 1.0 사용 불가: " + reason);
        if (_displaySize.X == _driver.Screen.Width && _displaySize.Y == _driver.Screen.Height) return;
        SaveDisplaySize(_driver.Screen.Width, _driver.Screen.Height);
        ApplyDisplaySize(_driver.Screen.Width, _driver.Screen.Height);
    }

    /// <summary>지정한 API의 출력 장치를 만든다.</summary>
    /// <param name="api">만들 API다.</param>
    /// <returns>성공하면 빈 문자열, 실패하면 원인이다.</returns>
    /// <remarks>시험용 환경 변수 NETSTORM_GFX_FAIL에 적은 설정 값(vulkan,directx12)은 초기화 실패로 처리해 복구 경로를 확인한다. 2026-12-22 DN-GFX-7</remarks>
    private string CreateGraphicsPresenter(GraphicsApi api)
    {
        if (!OperatingSystem.IsWindows() && api == GraphicsApi.DirectX12) return "Windows 전용";
        string? forced = Environment.GetEnvironmentVariable("NETSTORM_GFX_FAIL");
        if (forced is not null && forced.Split(',').Contains(GraphicsApiOption.ToConfig(api), StringComparer.OrdinalIgnoreCase))
            return "NETSTORM_GFX_FAIL 시험 실패";
        string reason;
        try
        {
            if (api == GraphicsApi.Vulkan)
            {
                _vulkan = VulkanScreenPresenter.Create(PresenterWindow, out reason);
                // 창을 실제로 쓸 수 있는지 여기서 확인한다. 첫 화면에서 실패하면 다음 API로 넘어가지 못하고 게임이 끝난다. 2027-01-02 2.526
                if (_vulkan?.TryPrepareSwapChain(Window.ClientBounds.Width, Window.ClientBounds.Height, out reason) == false) { _vulkan.Dispose(); _vulkan = null; }
            }
            else _dx12 = Dx12ScreenPresenter.Create(PresenterWindow, out reason);
        }
        catch (Exception error) when (error is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or NotSupportedException)
        { return error.Message; }
        if (api == GraphicsApi.Vulkan ? _vulkan is null : _dx12 is null) return reason.Length == 0 ? "장치를 만들지 못했다" : reason;
        ErrorLog.Note(GraphicsApiOption.Name(api) + " 출력 장치 사용");
        GraphicsDiagnostic("출력 장치: " + GraphicsApiOption.Name(api));
        return "";
    }

    /// <summary>숨김 진단 환경 변수 NETSTORM_GFX_DIAG=1에서만 선택 결과를 표준 오류에 남긴다.</summary>
    /// <param name="message">남길 문장이다.</param>
    private static void GraphicsDiagnostic(string message)
    {
        if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1") Console.Error.WriteLine(message);
    }

    /// <summary>메인 메뉴가 처음 표시될 때 그래픽 API 대체 안내를 한 번 연다.</summary>
    private void ShowGraphicsNotice()
    {
        if (_graphicsNotice is not { } body || _menuInput is null) return;
        _graphicsNotice = null;
        _menuInput.ShowNotice(body);
    }

    /// <summary><c>Patch1101.SetGraphicsApi(vulkan|directx12)</c> Tell을 처리한다. 다른 대상이면 거짓이다.</summary>
    /// <param name="target">Tell 대상 문자열이다.</param>
    /// <returns>그래픽 API 명령을 처리했으면 참이다.</returns>
    /// <remarks>
    /// 설정을 저장하고, 지금 쓰는 API와 다르면 메인 메뉴에서 다시 실행해 적용한다. 미션 중에는 저장만 하고 다음 실행에 적용한다.
    /// 지원하지 않는 API는 저장하지 않는다. 2026-12-22 DN-GFX-7에서 추가했다.
    /// </remarks>
    private bool DispatchGraphicsApiTell(string target)
    {
        if (GraphicsApiOption.ParseTarget(target) is not { } api) return false;
        if (_startup is null || !AvailableGraphicsApis().Any(entry => entry.Api == api && entry.Supported)) return true;
        _htmlWindows?.RequestCloseAll(); _menuDirty = true;
        GraphicsApi? active = _vulkan is not null ? GraphicsApi.Vulkan : _dx12 is not null ? GraphicsApi.DirectX12 : null;
        bool unchanged = api == RequestedGraphicsApi;
        _startup.Configuration.Set(GraphicsApiOption.ConfigKey, GraphicsApiOption.ToConfig(api));
        _startup.SaveOptions();
        if (unchanged && active == api) return true;
        if (_missionSession is null && active != api) RestartForResolution();
        return true;
    }

    /// <summary>Vulkan 표시를 수행하고 장치 손실이면 새 장치로 한 번 다시 시도한다. 재생성도 실패하면 DirectX 12 또는 OpenGL 경로로 내려간다.</summary>
    /// <param name="pixels">이번 프레임의 RGBA 픽셀이다.</param>
    /// <param name="sourceWidth">원본 폭이다.</param>
    /// <param name="sourceHeight">원본 높이다.</param>
    /// <param name="output">클라이언트 좌표의 표시 사각형이다.</param>
    /// <param name="clientWidth">현재 클라이언트 폭이다.</param>
    /// <param name="clientHeight">현재 클라이언트 높이다.</param>
    /// <param name="antiAlias">AA 적용 여부다.</param>
    private void PresentNativeVulkan(byte[] pixels, int sourceWidth, int sourceHeight, ScreenRect output,
        int clientWidth, int clientHeight, bool antiAlias)
    {
        VulkanScreenPresenter? presenter = _vulkan;
        if (presenter is null) return;
        try
        {
            presenter.Present(pixels, sourceWidth, sourceHeight, output, clientWidth, clientHeight, antiAlias, SourceUpscale(sourceWidth, output), _temporalPresent, _temporalElapsed, SelectedUpscaler);
            return;
        }
        catch (Exception error) when (IsVulkanDeviceLost(error))
        {
            ErrorLog.Note("Vulkan 장치 손실 복구: " + error.Message);
            if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1")
                Console.Error.WriteLine("Vulkan 장치 손실 복구: " + error.Message);
            // 손실된 presenter의 자원을 반납하고 같은 API로 제한적으로 다시 만든다.
            _vulkan?.Dispose(); _vulkan = null;
            string reason = "";
            // Vulkan 표시 장치를 짧게 쉬어 가며 최대 네 번 만들어 본다.
            for (int attempt = 0; attempt < 4 && _vulkan is null; attempt++)
                {
                    if (attempt > 0) Thread.Sleep(100);
                    try { _vulkan = VulkanScreenPresenter.Create(PresenterWindow, out reason); }
                    catch (Exception createError) { reason = createError.Message; _vulkan = null; }
                }
            if (_vulkan is not null)
            {
                if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1") Console.Error.WriteLine("Vulkan 장치 재생성 완료");
                _vulkan.Present(pixels, sourceWidth, sourceHeight, output, clientWidth, clientHeight, antiAlias, SourceUpscale(sourceWidth, output), _temporalPresent, _temporalElapsed, SelectedUpscaler);
                return;
            }
            ErrorLog.Note("Vulkan 장치 재생성 실패: " + reason);
            if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1")
                Console.Error.WriteLine("Vulkan 장치 재생성 실패: " + reason);
            // Vulkan 재생성도 실패하면 같은 프레임을 기존 DirectX 12 경로로 넘겨 본다.
            if (OperatingSystem.IsWindows())
            {
                try { _dx12 ??= Dx12ScreenPresenter.Create(PresenterWindow, out reason); }
                catch (Exception createError) when (createError is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or NotSupportedException)
                { reason = createError.Message; _dx12 = null; }
            }
            if (_dx12 is not null)
            {
                try
                {
                    _dx12.Present(pixels, sourceWidth, sourceHeight, output, clientWidth, clientHeight, antiAlias, SourceUpscale(sourceWidth, output), _temporalPresent, _temporalElapsed, SelectedUpscaler);
                    _driver.Screen.Output = null;
                    return;
                }
                catch (Exception fallbackError) when (IsDx12DeviceLost(fallbackError))
                {
                    ErrorLog.Note("DirectX 12 폴백 실패: " + fallbackError.Message);
                    _dx12.Dispose(); _dx12 = null;
                }
            }
            // 두 GPU API가 모두 실패하면 기존 OpenGL FSR/출력 경로로 내려간다.
            _fsr ??= OpenGlFsrPresenter.TryCreate(out reason);
            _driver.Screen.Output = _output;
            if (_output is not null)
            {
                try { _output.Present(_driver.Screen, new ScreenRect(0, 0, _driver.Screen.Width, _driver.Screen.Height)); }
                catch (Exception) { /* GL 폴백 화면 동기화 실패는 다음 프레임 갱신에 맡긴다. */ }
            }
            _dx12Rgba = null;
        }
    }

    /// <summary>Vulkan 예외가 장치 손실로 볼 수 있는지 판정한다.</summary>
    private static bool IsVulkanDeviceLost(Exception error) => error is TimeoutException
        || error is VulkanScreenPresenter.VulkanDeviceLostException;

    /// <summary>DX12 표시를 수행하고 장치 손실이면 새 장치로 한 번 다시 시도한다. 재생성도 실패하면 OpenGL 경로를 복원한다.</summary>
    /// <param name="pixels">이번 프레임의 RGBA 픽셀이다.</param>
    /// <param name="sourceWidth">원본 폭이다.</param>
    /// <param name="sourceHeight">원본 높이다.</param>
    /// <param name="output">클라이언트 좌표의 표시 사각형이다.</param>
    /// <param name="clientWidth">현재 클라이언트 폭이다.</param>
    /// <param name="clientHeight">현재 클라이언트 높이다.</param>
    /// <param name="antiAlias">AA 적용 여부다.</param>
    /// <remarks>2026-12-22 DN-GFX-2에서 장치 제거·손실·정지 뒤 최소한의 프레임을 이어 가도록 추가했다.</remarks>
    private void PresentNativeDx12(byte[] pixels, int sourceWidth, int sourceHeight, ScreenRect output,
        int clientWidth, int clientHeight, bool antiAlias)
    {
        Dx12ScreenPresenter? presenter = _dx12;
        if (presenter is null) return;
        try
        {
            presenter.Present(pixels, sourceWidth, sourceHeight, output, clientWidth, clientHeight, antiAlias, SourceUpscale(sourceWidth, output), _temporalPresent, _temporalElapsed, SelectedUpscaler);
            return;
        }
        catch (Exception error) when (IsDx12DeviceLost(error))
        {
            ErrorLog.Note("DirectX 12 장치 손실 복구: " + error.Message);
            if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1")
                Console.Error.WriteLine("DirectX 12 장치 손실 복구: " + error.Message);
            // 손실된 장치의 자원을 반납한다. 대기는 시간 제한이 있어 장치가 응답하지 않아도 계속 정리한다.
            _dx12?.Dispose(); _dx12 = null;
            string reason = "Windows 전용";
            // 이전 스왑체인이 DWM에서 완전히 떨어질 시간을 주며 몇 번 재시도한다.
            if (OperatingSystem.IsWindows())
                // DirectX 12 표시 장치를 최대 네 번 만들어 본다.
                for (int attempt = 0; attempt < 4 && _dx12 is null; attempt++)
                {
                    if (attempt > 0) Thread.Sleep(100);
                    try { _dx12 = Dx12ScreenPresenter.Create(PresenterWindow, out reason); }
                    catch (Exception createError) when (createError is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or NotSupportedException)
                    { reason = createError.Message; _dx12 = null; }
                }
            if (_dx12 is not null)
            {
                if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1") Console.Error.WriteLine("DirectX 12 장치 재생성 완료");
                _dx12.Present(pixels, sourceWidth, sourceHeight, output, clientWidth, clientHeight, antiAlias, SourceUpscale(sourceWidth, output), _temporalPresent, _temporalElapsed, SelectedUpscaler);
                return;
            }
            // 새 DX12 장치도 만들지 못하면 기존 OpenGL FSR/출력 경로로 내려간다. 2026-12-22 DN-GFX-2
            ErrorLog.Note("DirectX 12 장치 재생성 실패: " + reason);
            if (Environment.GetEnvironmentVariable("NETSTORM_GFX_DIAG") == "1")
                Console.Error.WriteLine("DirectX 12 장치 재생성 실패: " + reason);
            _fsr ??= OpenGlFsrPresenter.TryCreate(out reason);
            _driver.Screen.Output = _output;
            if (_output is not null)
            {
                try { _output.Present(_driver.Screen, new ScreenRect(0, 0, _driver.Screen.Width, _driver.Screen.Height)); }
                catch (Exception) { /* GL 폴백 화면 동기화 실패는 다음 프레임 갱신에 맡긴다. */ }
            }
            _dx12Rgba = null;
        }
    }

    /// <summary>DX12 예외나 타임아웃이 장치 손실로 볼 수 있는지 판정한다.</summary>
    /// <param name="error">표시 중 난 예외다.</param>
    /// <returns>장치 손실이면 참이다.</returns>
    /// <remarks>2026-12-22 DN-GFX-2에서 장치 손실 복구 분기용으로 추가했다.</remarks>
    private static bool IsDx12DeviceLost(Exception error) => error is TimeoutException
        || (error is SharpGen.Runtime.SharpGenException sharp && Dx12ScreenPresenter.IsDeviceLost(sharp));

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
