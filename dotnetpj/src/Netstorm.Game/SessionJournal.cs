// 처리기를 거치지 못하고 끝난 실행의 기록을 다음 실행이 로그로 옮기는 장치다.
// 네이티브 라이브러리의 접근 위반·스택 넘침·FailFast·abort는 .NET 처리되지 않은 예외 사건을 부르지 않아 7차 로그가 비어 있었다.
// 2026-12-25 DN 2.463에서 추가했다.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 SessionJournal 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>실행 중의 활동 기록을 임시 파일에도 남기고, 정상 종료면 지운다. 남아 있는 파일은 다음 실행이 로그로 옮긴다.</summary>
/// <remarks>사용법: 시작에서 <see cref="Recover"/> 뒤 <see cref="Start"/>를 부르고, 활동 한 줄마다 <see cref="Append"/>,
/// 정상 종료와 이미 로그를 남긴 종료에서 <see cref="Discard"/>를 부른다. 2026-12-25 DN 2.463에서 추가했다.</remarks>
public sealed class SessionJournal
{
    /// <summary>임시 파일 이름의 앞부분이다. 같은 사용자 폴더를 쓰는 다른 판본의 파일과 겹치지 않게 한다.</summary>
    private const string Prefix = "dotnet-session-";

    /// <summary>임시 파일 이름의 끝부분이다.</summary>
    private const string Suffix = ".tmp";

    /// <summary>임시 파일의 최대 크기다. 넘으면 더 쓰지 않는다. 마지막 원인은 표준 오류로 따로 붙는다.</summary>
    private const long SizeLimit = 8L * 1024 * 1024;

    /// <summary>Win32 표준 오류 번호다.</summary>
    private const int StandardError = -12;

    /// <summary>파일 끝에만 쓰는 접근 권한이다(FILE_APPEND_DATA와 SYNCHRONIZE).</summary>
    private const uint AppendAccess = 0x4u | 0x100000u;

    /// <summary>쓰기와 닫기를 보호한다.</summary>
    private readonly object _gate = new();

    /// <summary>임시 파일 경로다.</summary>
    private readonly string _path;

    /// <summary>열린 임시 파일이다. 버린 뒤에는 null이다.</summary>
    private FileStream? _stream;

    /// <summary>표준 오류를 이 파일로 돌렸는지다.</summary>
    private bool _errorRedirected;

    /// <summary>지금까지 쓴 바이트 수다.</summary>
    private long _written;

    /// <summary>경로와 열린 파일을 받는다.</summary>
    /// <param name="path">임시 파일 경로다.</param>
    /// <param name="stream">끝에만 쓰는 열린 파일이다.</param>
    private SessionJournal(string path, FileStream stream) { _path = path; _stream = stream; }

    /// <summary>표준 오류를 임시 파일로 돌렸는지다. 표준 오류가 이미 있는 실행(검사 도구 등)에서는 거짓이다.</summary>
    public bool ErrorRedirected => _errorRedirected;

    /// <summary>임시 파일을 만들고 머리말을 쓴다.</summary>
    /// <param name="cacheDirectory">임시 파일을 둘 폴더다.</param>
    /// <param name="header">로그에 옮길 때 앞에 올 머리말이다.</param>
    /// <returns>새 장치다.</returns>
    public static SessionJournal Start(string cacheDirectory, string header)
    {
        ArgumentNullException.ThrowIfNull(cacheDirectory); ArgumentNullException.ThrowIfNull(header);
        UserDataRoot.EnsureDirectory(cacheDirectory);
        string path = Path.Combine(cacheDirectory, Prefix + Environment.ProcessId + Suffix);
        FileStream stream = OperatingSystem.IsWindows() ? OpenAppend(path) : new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 1);
        var journal = new SessionJournal(path, stream);
        journal.Append(header.TrimEnd('\n'));
        if (OperatingSystem.IsWindows()) journal.RedirectMissingError();
        return journal;
    }

    /// <summary>한 줄을 바로 파일에 쓴다. 운영체제 버퍼에 들어가므로 프로세스가 갑자기 끝나도 남는다.</summary>
    /// <param name="line">쓸 줄이다.</param>
    public void Append(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        lock (_gate)
        {
            if (_stream is null || _written > SizeLimit) return;
            byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
            try { _stream.Write(bytes); _stream.Flush(); _written += bytes.Length; }
            catch (IOException) { /* 디스크가 가득 차도 게임은 계속한다. */ }
        }
    }

    /// <summary>표준 오류를 되돌리고 임시 파일을 지운다. 여러 번 불러도 된다.</summary>
    public void Discard()
    {
        lock (_gate)
        {
            if (_stream is null) return;
            if (_errorRedirected && OperatingSystem.IsWindows()) { _ = ReopenStream("NUL", "wb", StandardStream(2)); _errorRedirected = false; }
            _stream.Dispose(); _stream = null;
            try { File.Delete(_path); } catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* 다음 실행이 다시 본다. */ }
        }
    }

    /// <summary>끝난 실행이 남긴 임시 파일을 로그 폴더로 옮긴다. 아직 실행 중인 창의 파일은 건드리지 않는다.</summary>
    /// <param name="cacheDirectory">임시 파일이 있는 폴더다.</param>
    /// <param name="logsDirectory">옮길 로그 폴더다.</param>
    /// <returns>옮긴 로그 경로들이다.</returns>
    public static IReadOnlyList<string> Recover(string cacheDirectory, string logsDirectory)
    {
        ArgumentNullException.ThrowIfNull(cacheDirectory); ArgumentNullException.ThrowIfNull(logsDirectory);
        var moved = new List<string>();
        if (!Directory.Exists(cacheDirectory)) return moved;
        // 남은 파일마다 단독으로 열어 본다. 실행 중이면 열리지 않는다.
        foreach (string path in Directory.GetFiles(cacheDirectory, Prefix + "*" + Suffix))
        {
            try
            {
                byte[] body; DateTime ended = File.GetLastWriteTime(path);
                using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    body = new byte[checked((int)source.Length)]; source.ReadExactly(body);
                }

                UserDataRoot.EnsureDirectory(logsDirectory);
                string target = Path.Combine(logsDirectory, ErrorLog.FileNameFor(ended.Year, ended.Month, ended.Day, ended.Hour, ended.Minute, ended.Second));
                bool fresh = !File.Exists(target);
                using (var log = new FileStream(target, FileMode.Append, FileAccess.Write, FileShare.Read))
                {
                    if (fresh) log.Write(Encoding.UTF8.GetPreamble());
                    log.Write(body);
                    log.Write(Encoding.UTF8.GetBytes("\n[" + ended.ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture)
                        + "] [FATAL] [crash] 이 실행은 정상 종료 절차 없이 끝났습니다(네이티브 오류, 스택 넘침, 강제 종료 등). 위가 마지막 기록이며 다음 실행이 옮겨 적었습니다.\n"));
                }

                File.Delete(path); moved.Add(target);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or OverflowException) { /* 실행 중이거나 읽을 수 없는 파일은 둔다. */ }
        }

        return moved;
    }

    /// <summary>표준 오류가 없는 실행(탐색기에서 직접 실행)이면 .NET이 적는 종료 원인과 호출 사슬을 이 파일이 받게 한다.</summary>
    [SupportedOSPlatform("windows")]
    private void RedirectMissingError()
    {
        // 창 프로그램은 부모의 못 쓰는 핸들 값을 물려받기도 해서 값이 아니라 실제 종류로 가린다.
        IntPtr current = GetStdHandle(StandardError);
        if (current != IntPtr.Zero && current != new IntPtr(-1) && GetFileType(current) != 0) return;
        // .NET 종료 처리와 네이티브 라이브러리는 C 런타임의 표준 오류로 적는다.
        _errorRedirected = ReopenStream(_path, "ab", StandardStream(2)) != IntPtr.Zero;
    }

    /// <summary>두 필자(이 장치와 .NET 종료 처리)가 서로 덮어쓰지 않도록 끝에만 쓰는 파일을 새로 만든다.</summary>
    /// <param name="path">임시 파일 경로다.</param>
    /// <returns>열린 파일이다.</returns>
    [SupportedOSPlatform("windows")]
    private static FileStream OpenAppend(string path)
    {
        // CreateFileW에 넘기는 공유 방식, 생성 방식, 파일 속성 값이다.
        const uint ShareReadWrite = 3, CreateAlways = 2, Normal = 0x80;
        SafeFileHandle handle = CreateFileW(path, AppendAccess, ShareReadWrite, IntPtr.Zero, CreateAlways, Normal, IntPtr.Zero);
        if (handle.IsInvalid) { handle.Dispose(); throw new IOException("실행 기록 파일을 만들지 못했습니다: " + path, new Win32Exception()); }
        return new FileStream(handle, FileAccess.Write, 1);
    }

    /// <summary>파일을 연다.</summary>
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    /// <summary>표준 핸들을 읽는다.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int number);

    /// <summary>핸들이 가리키는 파일의 종류다. 쓸 수 없는 핸들은 0이다.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetFileType(IntPtr handle);

    /// <summary>C 런타임의 표준 스트림이다. 2가 표준 오류다.</summary>
    [DllImport("ucrtbase.dll", EntryPoint = "__acrt_iob_func", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr StandardStream(uint index);

    /// <summary>C 런타임 스트림을 파일로 바꾼다.</summary>
    [DllImport("ucrtbase.dll", EntryPoint = "_wfreopen", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    private static extern IntPtr ReopenStream(string path, string mode, IntPtr stream);
}
