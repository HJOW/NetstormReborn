// 호스트 시작의 오류 로그 구성과 최상위 실패 기록이다.
// 2026-11-11 0.361에서 cpppj app/main.cpp의 SetupErrorLog·RecordTopLevelFailure를 이식했다.
using Netstorm.Client;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostErrorLog 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 프로그램 시작에서 로그 폴더 구성·갈고리 설치·스트림 복제를 하고, 최상위 예외를 치명 기록으로 남긴다
/// (cpppj <c>app/main.cpp</c>의 시작·종료 직전 처리).
/// </summary>
/// <remarks>2026-11-11 0.361에서 이식했다. 게임 실행 없이 검사할 수 있게 진입(`Program`)과 분리했다.</remarks>
public static class HostErrorLog
{
    /// <summary>7차: 사용자 logs 폴더에 공통 오류 로그를 구성하고 비정상 종료 갈고리를 설치한다.</summary>
    /// <remarks>사용자 폴더를 정하지 못해도 시작은 계속하고 표준 오류에만 알린다.</remarks>
    public static void Setup()
    {
        try
        {
            ErrorLog.Configure(UserDataRoot.Resolve().Logs(), ProductVersion.Text);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("오류 로그 폴더를 정하지 못했습니다: " + error.Message);
        }
        ErrorLog.InstallCrashHandlers();
        ErrorLog.CaptureStandardStreams();
        ErrorLog.Note("시작: NetStorm " + ProductVersion.Text);
    }

    /// <summary>끝난 실행이 남긴 기록을 로그로 옮기고 이번 실행의 임시 기록을 시작한다.</summary>
    /// <remarks>사용법은 실제 프로그램 시작에서 Setup 뒤 한 번 호출한다. 실패해도 게임은 계속한다. 2026-12-25 DN 2.463에서 추가했다.</remarks>
    public static void StartJournal()
    {
        try
        {
            UserDataRoot root = UserDataRoot.Resolve();
            // 옮긴 로그의 위치를 이번 활동 기록에도 적는다.
            foreach (string moved in SessionJournal.Recover(root.Cache(), root.Logs())) ErrorLog.Note("이전 실행의 비정상 종료 기록: " + moved);
            ErrorLog.AttachJournal(SessionJournal.Start(root.Cache(), ErrorLog.HeaderText()));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            ErrorLog.Note("실행 기록을 시작하지 못했습니다: " + error.Message);
        }
    }

    /// <summary>직접 실행한 게임이 오류로 끝날 때 원인과 로그 경로를 창으로 알린다.</summary>
    /// <param name="message">보여줄 문구다.</param>
    /// <remarks>사용법은 명령줄 인자 없이 실행했을 때만 호출한다. 근거: cpppj PortableStartup.cpp의 ShowGuiStartupError다.
    /// 2026-12-25 DN 2.463에서 추가했다. 전에는 아무 표시 없이 꺼졌다.</remarks>
    public static void ShowGuiFailure(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (OperatingSystem.IsWindows()) _ = MessageBoxW(IntPtr.Zero, message, "Netstorm", 0x10);
    }

    /// <summary>오류 확인 창이다.</summary>
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint style);

    /// <summary>최상위 예외를 로그에 치명 기록으로 남기고 파일이 만들어졌으면 그 경로를 안내 문구에 더한다.</summary>
    /// <param name="error">최상위 예외다.</param>
    /// <returns>보여줄 메시지다.</returns>
    public static string RecordTopLevelFailure(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        // 7차: 종료 직전 판정을 자동 로그에 남긴다
        ErrorLog.RecordException("main 최상위", error, LogLevel.Fatal);
        string file = ErrorLog.CurrentFile();
        if (file.Length == 0)
        {
            return error.Message;
        }
        return error.Message + "\n\n상세: 로그 " + file;
    }

    /// <summary>형식을 알 수 없는 종료를 같은 로그에 남긴다.</summary>
    /// <returns>보여줄 메시지다.</returns>
    public static string RecordUnknownFailure()
    {
        // 형식을 알 수 없는 예외로 종료할 때 남기는 안내 문구다.
        const string what = "알 수 없는 형식의 예외로 종료합니다";
        ErrorLog.RecordException("main 최상위", new InvalidOperationException(what), LogLevel.Fatal);
        string file = ErrorLog.CurrentFile();
        if (file.Length == 0)
        {
            return what;
        }
        return what + "\n\n상세: 로그 " + file;
    }
}
