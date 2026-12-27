using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;

// R.exe가 없는 운영체제에서 elecpj의 단독 Node.js 서버로 로컬 방을 연다.
namespace Netstorm.Client.Host;

/// <summary>로컬 서버를 열 수 없는 이유다.</summary>
public enum NodeServerProblem
{
    /// <summary>열 수 있다.</summary>
    None,
    /// <summary>실행 파일 옆에 서버 파일이 없다.</summary>
    MissingServer,
    /// <summary>쓸 수 있는 Node.js가 없다.</summary>
    MissingNode,
}

/// <summary>실행 파일 옆 <c>lan-server</c>의 서버를 사용자가 설치한 Node.js로 실행하고, 게임이 끝나면 함께 끝낸다.</summary>
/// <remarks>
/// 사용: <c>Find</c>로 가능한지 보고 <c>new NodeLocalServerProcess(...).Start(...)</c>로 연 뒤 게임을 끝낼 때 <c>Dispose</c>한다.
/// 서버는 표준 입력이 닫히면 스스로 끝나므로 게임이 비정상 종료해도 남지 않는다(<c>--stop-with-stdin 1</c>).
/// 참가 범위는 Windows의 R.exe와 같은 로컬 네트워크다(<c>--allow-remote 0</c>). 2026-12-28 DN 2.492 R10-11에서 추가했다.
/// </remarks>
public sealed class NodeLocalServerProcess : IDisposable
{
    /// <summary>실행 파일 옆 서버 폴더 이름이다.</summary>
    public const string FolderName = "lan-server";
    /// <summary>서버가 준비될 때까지 기다리는 최대 시간이다.</summary>
    private static readonly TimeSpan ReadyLimit = TimeSpan.FromSeconds(15);
    /// <summary>시작 실패를 설명할 때 남기는 서버 출력의 최대 줄 수다.</summary>
    private const int KeptLines = 20;

    /// <summary>실행 파일 폴더다.</summary>
    private readonly string _baseDirectory;
    /// <summary>실행할 Node.js 명령이다.</summary>
    private readonly string _node;
    /// <summary>서버의 마지막 출력이다. 읽는 스레드와 함께 쓰므로 자기 자신으로 잠근다.</summary>
    private readonly Queue<string> _output = new();
    /// <summary>이 게임이 연 서버다. 없으면 열지 않은 것이다.</summary>
    private Process? _process;

    /// <summary>실행 위치와 Node.js 명령을 정한다. 만들기만 해서는 아무것도 실행하지 않는다.</summary>
    /// <param name="baseDirectory">게임 실행 파일 폴더다.</param>
    /// <param name="node">Node.js 명령이나 경로다.</param>
    public NodeLocalServerProcess(string baseDirectory, string node = "node") { _baseDirectory = baseDirectory; _node = node; }

    /// <summary>서버 시작 스크립트의 위치다.</summary>
    public static string ScriptPath(string baseDirectory) => Path.Combine(baseDirectory, FolderName, "server", "netstorm-server.cjs");

    /// <summary>서버 파일과 Node.js 버전을 확인한다.</summary>
    public NodeServerProblem Find()
    {
        if (!File.Exists(ScriptPath(_baseDirectory))) return NodeServerProblem.MissingServer;
        try
        {
            using Process? probe = Process.Start(new ProcessStartInfo(_node, "--version") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
            if (probe is null) return NodeServerProblem.MissingNode;
            string version = probe.StandardOutput.ReadToEnd(); probe.WaitForExit();
            return Supported(version) ? NodeServerProblem.None : NodeServerProblem.MissingNode;
        }
        catch (System.ComponentModel.Win32Exception) { return NodeServerProblem.MissingNode; }
    }

    /// <summary>서버가 요구하는 Node.js 22.13 이상인지 본다.</summary>
    /// <param name="version"><c>node --version</c>의 출력이다.</param>
    public static bool Supported(string version) =>
        Version.TryParse(version.Trim().TrimStart('v'), out Version? parsed) && parsed >= new Version(22, 13);

    /// <summary>지정한 TCP 포트를 이 컴퓨터에서 이미 듣고 있는지 본다. 창 제목으로 서버를 찾을 수 없는 운영체제에서 쓴다.</summary>
    public static bool PortInUse(int port) =>
        IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(listener => listener.Port == port);

    /// <summary>서버를 열고 접속을 받을 때까지 기다린다.</summary>
    /// <param name="port">루트 서버 TCP 포트다.</param>
    /// <param name="broadcastPort">검색 UDP 포트다.</param>
    /// <returns>준비되면 참이다. 거짓이면 <see cref="LastOutput"/>에 이유가 있다.</returns>
    public bool Start(int port, int broadcastPort)
    {
        Dispose();
        var start = new ProcessStartInfo(_node)
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true,
            WorkingDirectory = _baseDirectory,
        };
        // 공백이 있는 경로도 그대로 넘어가도록 인자를 하나씩 넣는다.
        foreach (string argument in new[]
        {
            ScriptPath(_baseDirectory), "--port", port.ToString(CultureInfo.InvariantCulture), "--broadcast-port", broadcastPort.ToString(CultureInfo.InvariantCulture),
            "--allow-remote", "0", "--stop-with-stdin", "1", "--setup", Path.Combine(_baseDirectory, "game-data", "d", "setup.cfg"),
            "--templates", Path.Combine(_baseDirectory, FolderName, "templates"),
        }) start.ArgumentList.Add(argument);
        try { _process = Process.Start(start); }
        catch (System.ComponentModel.Win32Exception error) { Keep(error.Message); return false; }
        if (_process is not { } process) return false;
        process.OutputDataReceived += (_, line) => Keep(line.Data); process.ErrorDataReceived += (_, line) => Keep(line.Data);
        process.BeginOutputReadLine(); process.BeginErrorReadLine();
        var clock = Stopwatch.StartNew();
        // 서버가 포트를 열거나 먼저 끝날 때까지 짧게 쉬며 본다. 보통 1초 안에 끝난다.
        while (clock.Elapsed < ReadyLimit && !process.HasExited)
        {
            if (PortInUse(port)) return true;
            Thread.Sleep(50);
        }
        Dispose(); return false;
    }

    /// <summary>서버의 마지막 출력을 한 문자열로 돌려준다.</summary>
    public string LastOutput() { lock (_output) return string.Join('\n', _output); }

    /// <summary>서버 출력 한 줄을 정해진 줄 수까지만 보관한다.</summary>
    private void Keep(string? line)
    {
        if (string.IsNullOrEmpty(line)) return;
        lock (_output) { _output.Enqueue(line); if (_output.Count > KeptLines) _ = _output.Dequeue(); }
    }

    /// <summary>표준 입력을 닫아 서버를 끝낸다. 서버가 작업 폴더를 스스로 치우므로 강제로 끝내지 않고 기다리지도 않는다.</summary>
    public void Dispose()
    {
        if (_process is not { } process) return;
        _process = null;
        try { process.StandardInput.Close(); } catch (IOException) { /* 서버가 먼저 끝나 관이 닫혔다. */ }
        process.Dispose();
    }

    /// <summary>방을 열 수 없을 때 메인 메뉴에 띄울 문장이다.</summary>
    /// <param name="problem">확인한 이유다.</param>
    /// <param name="language">원문 언어 번호다.</param>
    public static string Message(NodeServerProblem problem, uint language) => problem == NodeServerProblem.MissingNode ? language switch
    {
        ProductPresentation.KoreanLanguage => "이 컴퓨터에서 서버를 열려면 Node.js 22.13 이상을 설치해야 합니다.",
        ProductPresentation.JapaneseLanguage => "このコンピューターでサーバーを開くには Node.js 22.13 以降をインストールしてください。",
        ProductPresentation.FrenchLanguage => "Installez Node.js 22.13 ou une version ultérieure pour ouvrir un serveur sur cet ordinateur.",
        ProductPresentation.GermanLanguage => "Installieren Sie Node.js 22.13 oder neuer, um auf diesem Computer einen Server zu öffnen.",
        ProductPresentation.SpanishLanguage => "Instale Node.js 22.13 o posterior para abrir un servidor en este equipo.",
        _ => "Install Node.js 22.13 or later to open a server on this computer.",
    } : language switch
    {
        ProductPresentation.KoreanLanguage => "이 컴퓨터에서 서버를 열 수 없습니다. 다른 컴퓨터가 연 서버에는 접속할 수 있습니다.",
        ProductPresentation.JapaneseLanguage => "このコンピューターではサーバーを開けません。他のコンピューターのサーバーには接続できます。",
        ProductPresentation.FrenchLanguage => "Impossible d'ouvrir un serveur sur cet ordinateur. Vous pouvez rejoindre celui d'un autre ordinateur.",
        ProductPresentation.GermanLanguage => "Auf diesem Computer kann kein Server geöffnet werden. Sie können dem Server eines anderen Computers beitreten.",
        ProductPresentation.SpanishLanguage => "No se puede abrir un servidor en este equipo. Puede unirse al de otro equipo.",
        _ => "A server cannot be opened on this computer. You can still join one on another computer.",
    };
}
