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
    /// <summary>준비에 성공한 FSR 출력 장치다. 없으면 FSR 해상도를 고를 수 없다.</summary>
    private OpenGlFsrPresenter? _fsr;

    /// <summary>FSR 장치 준비를 시도했는지다. 그전에는 큰 표시 크기를 미지원으로 보지 않는다.</summary>
    private bool _fsrPrepared;

    /// <summary>창에 내보내는 표시 크기다.</summary>
    private Point _displaySize;

    /// <summary>현재 표시 크기다.</summary>
    internal Point NativeDisplaySize => _displaySize;

    /// <summary>지금 화면을 FSR로 확대해 내보내는지다.</summary>
    private bool FsrActive => _fsr is not null && (_displaySize.X != _driver.Screen.Width || _displaySize.Y != _driver.Screen.Height);

    /// <summary>Options의 Anti-Aliasing이 켜져 있고 GPU 출력 장치가 있는지다. 기본은 꺼짐이다.</summary>
    /// <remarks>2026-12-19 2.322에서 8차 AA용으로 추가했다. 그전에는 설정만 저장하고 화면에 적용하지 않았다.</remarks>
    private bool NativeAntiAliasing => _fsr is not null && _startup is not null
        && Netstorm.Assets.ConfigNumbers.ParseLong(_startup.Configuration.Configuration.Get("antiAliasing") ?? "") != 0;

    /// <summary>GL 문맥이 생긴 뒤 FSR 장치를 준비한다. 실패하면 큰 표시 크기를 같은 화면비의 논리 크기로 되돌린다.</summary>
    private void PrepareNativeFsr()
    {
        if (_fsr is not null) return;
        // cpppj처럼 NETSTORM_NO_GPU=1이면 후처리를 쓰지 않는 환경으로 본다(미지원 환경 확인에도 쓴다).
        string reason = "NETSTORM_NO_GPU=1";
        _fsr = Environment.GetEnvironmentVariable("NETSTORM_NO_GPU") == "1" ? null : OpenGlFsrPresenter.TryCreate(out reason);
        _fsrPrepared = true;
        if (_fsr is not null) return;
        ErrorLog.Note("FSR 1.0 사용 불가: " + reason);
        Console.Error.WriteLine("FSR 1.0 사용 불가: " + reason);
        if (_displaySize.X == _driver.Screen.Width && _displaySize.Y == _driver.Screen.Height) return;
        SaveDisplaySize(_driver.Screen.Width, _driver.Screen.Height);
        ApplyDisplaySize(_driver.Screen.Width, _driver.Screen.Height);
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
        if (!ScreenResolutions.IsSupported(width, height, _fsr is not null)) return true;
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
        foreach (string argument in HostRestartArguments.Filter(arguments.Skip(1))) start.ArgumentList.Add(argument);
        Process.Start(start);
        Exit();
    }
}
