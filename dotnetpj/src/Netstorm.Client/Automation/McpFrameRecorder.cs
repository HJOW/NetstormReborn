using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Netstorm.Client.Display;

// 4차 MCP 영상 녹화기다. 게임 화면을 인덱스 PNG 순번 파일(frame_%06d.png)로 저장하고 manifest.json·frames.ffconcat을 만든다(cpppj platform/FrameRecorder와 같은 형식).
// 소리는 IMcpAudioCapture(Windows 프로세스 루프백, 2.426)로 함께 녹음하고 ffmpeg가 있으면 mp4로 합친다. (2026-12-24 DN 2.424 DN-MCP-01에서 추가, 2.426 DN-MCP-02 보강)
namespace Netstorm.Client.Automation;

/// <summary>게임 소리 캡처 장치다(Windows 프로세스 루프백, Game 프로젝트가 구현한다).</summary>
/// <remarks>2026-12-24 DN 2.426 DN-MCP-02에서 추가했다.</remarks>
public interface IMcpAudioCapture
{
    /// <summary>현재 프로세스 트리의 소리를 WAV에 녹음하기 시작한다. 실패하면 false와 이유다.</summary>
    bool Start(string wavPath, out string error);
    /// <summary>녹음을 끝내고 통계를 돌려준다.</summary>
    JsonObject Stop();
}

/// <summary>MCP 녹화기다. 사용법은 <see cref="Start"/>→매 프레임 <see cref="Offer"/>→<see cref="Stop"/> 순서로 게임 스레드에서 부른다.</summary>
/// <remarks>2026-12-24 DN 2.424에서 추가했다. 단순성을 위해 PNG 인코딩을 게임 스레드에서 한다(캡처 주기에만).</remarks>
public sealed class McpFrameRecorder
{
    /// <summary>녹화 시각 기준 시계다.</summary>
    private readonly Stopwatch _clock = new();
    /// <summary>저장한 프레임의 시작 시각(초)이다.</summary>
    private readonly List<double> _times = [];
    /// <summary>현재 녹화 폴더다.</summary>
    private string _directory = "";
    /// <summary>목표 캡처 속도다.</summary>
    private int _fps = 15;
    /// <summary>다음 캡처 시각(초)이다.</summary>
    private double _next;
    /// <summary>프레임 크기다.</summary>
    private int _width, _height;
    /// <summary>녹화 중인지다.</summary>
    public bool Running { get; private set; }
    /// <summary>소리 캡처 장치를 만드는 공장이다(없으면 소리 없이 녹화).</summary>
    private readonly Func<IMcpAudioCapture>? _audioFactory;
    /// <summary>현재 소리 캡처다.</summary>
    private IMcpAudioCapture? _audio;
    /// <summary>소리 캡처를 시작하지 못한 이유다.</summary>
    private string _audioError = "";
    /// <summary>소리 캡처 공장으로 녹화기를 만든다.</summary>
    /// <param name="audioFactory">소리 캡처 공장이다(없으면 영상만).</param>
    /// <remarks>2026-12-24 DN 2.426에서 추가했다.</remarks>
    public McpFrameRecorder(Func<IMcpAudioCapture>? audioFactory = null) => _audioFactory = audioFactory;

    /// <summary>폴더를 만들고 녹화를 시작한다. 결과 정보(directory/fps/audio)나 error를 돌려준다.</summary>
    /// <param name="root">사용자 Captures 상위 폴더다.</param>
    /// <param name="arguments">fps·audio·name 인자다.</param>
    public JsonObject Start(string root, JsonObject arguments)
    {
        if (Running) return new JsonObject { ["error"] = "이미 녹화 중입니다" };
        string name = arguments["name"] is JsonValue n && n.TryGetValue(out string? given) && given.Length > 0 ? given : "recording-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        // 영문/숫자/-/_만 허용한다.
        foreach (char ch in name) if (!(char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_')) return new JsonObject { ["error"] = "name은 영문/숫자/-/_만 허용합니다" };
        _fps = arguments["fps"] is JsonValue f && f.TryGetValue(out int fps) ? Math.Clamp(fps, 1, 60) : 15;
        _directory = Path.Combine(root, name);
        try { Directory.CreateDirectory(_directory); } catch (Exception error) { return new JsonObject { ["error"] = "폴더를 만들 수 없음: " + error.Message }; }
        _times.Clear(); _next = 0; _width = _height = 0; _clock.Restart(); Running = true;
        bool wantAudio = arguments["audio"] is not JsonValue a || !a.TryGetValue(out bool audio) || audio;
        _audio = null; _audioError = "";
        if (wantAudio)
        {
            // 소리는 실패해도 영상 녹화는 계속한다.
            if (_audioFactory is null) _audioError = "이 플랫폼은 게임 소리 캡처를 지원하지 않는다";
            else { IMcpAudioCapture capture = _audioFactory(); if (capture.Start(Path.Combine(_directory, "audio.wav"), out string error)) _audio = capture; else _audioError = error; }
        }
        var info = new JsonObject { ["directory"] = _directory, ["fps"] = _fps, ["audio"] = _audio is not null };
        if (_audioError.Length != 0) info["audio_error"] = _audioError;
        return info;
    }

    /// <summary>캡처 주기가 된 프레임만 화면을 PNG로 저장한다.</summary>
    /// <param name="screen">현재 논리 화면이다.</param>
    public void Offer(Screen screen)
    {
        if (!Running) return; double now = _clock.Elapsed.TotalSeconds; if (_times.Count != 0 && now < _next) return;
        File.WriteAllBytes(Path.Combine(_directory, $"frame_{_times.Count:D6}.png"), McpServer.ScreenPng(screen));
        _width = screen.Width; _height = screen.Height; _times.Add(now); _next = now + 1.0 / _fps;
    }

    /// <summary>녹화를 끝내고 manifest.json·frames.ffconcat을 쓴 뒤 요약을 돌려준다. mux는 ffmpeg가 있을 때 영상만 mp4로 합친다.</summary>
    /// <param name="mux">ffmpeg 합성 여부다.</param>
    public JsonObject Stop(bool mux)
    {
        if (!Running) return new JsonObject { ["error"] = "녹화 중이 아닙니다" };
        Running = false; double end = _clock.Elapsed.TotalSeconds; _clock.Stop();
        var concat = new StringBuilder("ffconcat version 1.0\n"); var stamps = new JsonArray();
        // 각 프레임 길이는 다음 프레임 시작까지다. 마지막 파일은 길이 없이 한 번 더 적는다.
        for (int index = 0; index < _times.Count; index++)
        {
            double finish = index + 1 < _times.Count ? _times[index + 1] : end;
            concat.Append($"file 'frame_{index:D6}.png'\n").Append(string.Create(CultureInfo.InvariantCulture, $"duration {Math.Max(finish - _times[index], 0.001):F6}\n")); stamps.Add((long)Math.Round(_times[index] * 1000));
        }
        if (_times.Count != 0) concat.Append($"file 'frame_{_times.Count - 1:D6}.png'\n");
        double seconds = _times.Count == 0 ? 0 : end - _times[0];
        File.WriteAllText(Path.Combine(_directory, "frames.ffconcat"), concat.ToString());
        var manifest = new JsonObject { ["fps"] = _fps, ["width"] = _width, ["height"] = _height, ["frames"] = _times.Count, ["dropped"] = 0, ["duration_seconds"] = seconds, ["frame_pattern"] = "frame_%06d.png", ["concat"] = "frames.ffconcat", ["timestamps_ms"] = stamps };
        File.WriteAllText(Path.Combine(_directory, "manifest.json"), manifest.ToJsonString());
        var info = new JsonObject { ["directory"] = _directory, ["frames"] = _times.Count, ["dropped"] = 0, ["duration_seconds"] = seconds, ["width"] = _width, ["height"] = _height };
        bool hadAudio = _audio is not null;
        if (_audio is not null) { info["audio"] = _audio.Stop(); _audio = null; }
        else if (_audioError.Length != 0) info["audio_error"] = _audioError;
        if (mux) Mux(info, hadAudio);
        return info;
    }

    /// <summary>PATH의 ffmpeg로 frames.ffconcat(와 audio.wav)을 recording.mp4로 합친다. 없거나 실패하면 mux_error다(cpppj와 같은 인자).</summary>
    private void Mux(JsonObject info, bool hadAudio)
    {
        string? ffmpeg = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Select(dir => Path.Combine(dir.Trim('"'), OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg")).FirstOrDefault(File.Exists);
        if (ffmpeg is null) { info["mux_error"] = "ffmpeg를 PATH에서 찾을 수 없음"; return; }
        string output = Path.Combine(_directory, "recording.mp4");
        var start = new ProcessStartInfo(ffmpeg) { WorkingDirectory = _directory, UseShellExecute = false, CreateNoWindow = true };
        // cpppj StopRecording과 같은 합성 인자를 차례로 넣는다.
        foreach (string arg in new[] { "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", Path.Combine(_directory, "frames.ffconcat") }) start.ArgumentList.Add(arg);
        if (hadAudio) { start.ArgumentList.Add("-i"); start.ArgumentList.Add(Path.Combine(_directory, "audio.wav")); }
        // ffmpeg에 넘길 영상 부호화 인수(15fps H.264, 짝수 크기)를 차례로 추가한다.
        foreach (string arg in new[] { "-r", "15", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-vf", "scale=trunc(iw/2)*2:trunc(ih/2)*2" }) start.ArgumentList.Add(arg);
        if (hadAudio) { start.ArgumentList.Add("-c:a"); start.ArgumentList.Add("aac"); }
        start.ArgumentList.Add(output);
        using Process? process = Process.Start(start);
        if (process is null) { info["mux_error"] = "ffmpeg 실행 실패"; return; }
        if (process.WaitForExit(180000) && process.ExitCode == 0 && File.Exists(output)) info["mp4"] = output; else info["mux_error"] = $"ffmpeg 합성 실패(종료코드 {(process.HasExited ? process.ExitCode : -1)})";
    }
}
