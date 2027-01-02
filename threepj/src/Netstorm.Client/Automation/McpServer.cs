using System.Text;
using System.Text.Json.Nodes;
using Netstorm.Client.Display;

// 4차 로컬 MCP stdio 서버다. 읽기 스레드가 메시지를 해석하고, 게임 스레드가 프레임 훅에서 도구를 실행한다(cpppj app/McpServer.cpp의 McpServer).
// 검사 전용 옵션 --mcp로만 켜며 일반 실행에는 노출되지 않는다. (2026-12-24 DN 2.424 DN-MCP-01에서 추가)
namespace Netstorm.Client.Automation;

/// <summary>MCP 도구가 게임 상태를 읽는 보기다. 게임 스레드에서만 부른다.</summary>
/// <remarks>2026-12-24 DN 2.424에서 추가했다.</remarks>
public interface IMcpGameView
{
    /// <summary>3D 월드가 떠 있으면 메뉴까지 합친 창 그림(PNG)이다. 2D 화면이면 null이다. 2027-01-02 TP-2</summary>
    byte[]? ScenePng() => null;

    /// <summary>현재 논리 화면이다.</summary>
    Screen Screen { get; }
    /// <summary>상태 요약에 더할 항목(단계 등)이다.</summary>
    JsonObject StatusExtras();
    /// <summary>관측 보고서 본문이다.</summary>
    /// <param name="cameraOnly">참이면 간결한 관측만이다.</param>
    string Report(bool cameraOnly);
    /// <summary>덱에서 고른 다리/유닛의 커서 주변 배치 가능 화면 좌표다(DN-MCP-04).</summary>
    /// <param name="radius">탐색 반경(화면 픽셀)이다.</param>
    /// <param name="limit">최대 후보 수다.</param>
    JsonObject PlacementCandidates(int radius, int limit);
    /// <summary>떠 있는 메시지 창과 정지 여부다(DN-MCP-05). 2026-12-29 DN 2.502에서 추가했다.</summary>
    JsonObject Dialog();
    /// <summary>플레이에 필요한 상태다(DN-MCP-07). 2026-12-29 DN 2.502에서 추가했다.</summary>
    /// <param name="arguments">객체를 거르는 요청 인자다.</param>
    JsonObject View(JsonObject arguments);
    /// <summary>3D 카메라를 돌리고 현재 값을 돌려준다. 2027-01-02 threepj TP-2에서 추가했다.</summary>
    /// <param name="arguments">yaw, pitch(도), height(칸)다. 없는 값은 그대로 둔다.</param>
    JsonObject Camera(JsonObject arguments) => new() { ["error"] = "3D 월드가 없습니다" };
}

/// <summary>응답을 미룬 도구 호출 하나의 진행 상태다(cpppj McpPending).</summary>
internal sealed class McpPending
{
    /// <summary>원래 요청이다.</summary>
    public required McpToolCall Call { get; init; }
    /// <summary>아직 실행하지 않은 입력 동작(op, arg)이다.</summary>
    public Queue<(string Op, string Arg)> Actions { get; } = new();
    /// <summary>다음 입력 동작을 실행할 프레임이다.</summary>
    public ulong NextActionFrame { get; set; }
    /// <summary>이 프레임 이후(AfterFrame)에 응답한다.</summary>
    public ulong CompleteFrame { get; set; }
    /// <summary>마지막 동작 뒤 더 기다릴 프레임 수다.</summary>
    public ulong ExtraFrames { get; set; }
    /// <summary>응답에 화면 PNG를 포함할지다.</summary>
    public bool Screenshot { get; set; }
    /// <summary>마지막으로 입력 동작을 내보낸 프레임이다(입력 오류를 그 호출에 귀속).</summary>
    public ulong ActedFrame { get; set; } = ulong.MaxValue;
    /// <summary>입력 실행 중 오류 메시지다.</summary>
    public string? Error { get; set; }
    /// <summary>창 클릭 호출이 누른 창 번호와 단추다. 있으면 응답에 그 뒤의 창 상태를 함께 싣는다. 2026-12-29 DN 2.502에서 추가했다.</summary>
    public JsonObject? Clicked { get; init; }
}

/// <summary>stdio MCP 서버다. 사용법은 <see cref="Start"/> 뒤 매 프레임 입력 직전 <see cref="BeforeInput"/>, 그리기 뒤 <see cref="AfterFrame"/>을 게임 스레드에서 부른다.</summary>
/// <remarks>2026-12-24 DN 2.424에서 추가했다.</remarks>
public sealed class McpServer : IDisposable
{
    /// <summary>요청 대기열 보호다.</summary>
    private readonly object _queueLock = new();
    /// <summary>stdout 쓰기 직렬화다.</summary>
    private readonly object _writeLock = new();
    /// <summary>게임 스레드가 처리할 호출 목록이다.</summary>
    private readonly Queue<McpToolCall> _queue = new();
    /// <summary>응답을 미룬 호출이다(게임 스레드 전용).</summary>
    private readonly List<McpPending> _pending = [];
    /// <summary>MCP 전용 출력 스트림이다.</summary>
    private Stream? _output;
    /// <summary>입력 스트림이다(시험은 대체 스트림을 준다).</summary>
    private Stream? _input;
    /// <summary>stdin 읽기 스레드다.</summary>
    private Thread? _reader;
    /// <summary>quit 도구가 호출되었는지다.</summary>
    private bool _quitCalled;
    /// <summary>stdin이 닫혔는지다(읽기 스레드가 쓰고 잠금으로 보호).</summary>
    private bool _inputClosed;
    /// <summary>영상 녹화기다(게임 스레드 전용).</summary>
    private readonly McpFrameRecorder _recorder;
    /// <summary>녹화 폴더의 기본 상위 경로를 정하는 장치다.</summary>
    private readonly Func<string> _capturesRoot;

    /// <summary>녹화 상위 폴더 장치로 서버를 만든다.</summary>
    /// <param name="capturesRoot">사용자 Captures 폴더를 돌려주는 장치다.</param>
    /// <param name="audioFactory">녹화 소리 캡처 공장이다(없으면 영상만). 2026-12-24 DN 2.426에서 추가했다.</param>
    public McpServer(Func<string> capturesRoot, Func<IMcpAudioCapture>? audioFactory = null)
    {
        _capturesRoot = capturesRoot ?? throw new ArgumentNullException(nameof(capturesRoot)); _recorder = new McpFrameRecorder(audioFactory);
    }

    /// <summary>stdin이 닫혔거나 quit 도구가 호출되어 게임을 끝내야 하는지다.</summary>
    public bool QuitRequested { get { lock (_queueLock) return _quitCalled || (_inputClosed && _queue.Count == 0 && _pending.Count == 0); } }

    /// <summary>stdout을 MCP 전용으로 쓰고(일반 Console 출력은 stderr로) stdin 읽기 스레드를 시작한다. 시험은 두 스트림을 넘긴다.</summary>
    /// <param name="input">대체 입력 스트림이다(없으면 표준 입력).</param>
    /// <param name="output">대체 출력 스트림이다(없으면 표준 출력).</param>
    public void Start(Stream? input = null, Stream? output = null)
    {
        if (_reader is not null) throw new InvalidOperationException("MCP 서버 중복 시작");
        _output = output ?? Console.OpenStandardOutput();
        if (output is null) Console.SetOut(Console.Error); // 게임 로그가 MCP 스트림을 오염시키지 않게 한다.
        _input = input ?? Console.OpenStandardInput();
        _reader = new Thread(ReadLoop) { IsBackground = true, Name = "netstorm-mcp" }; _reader.Start();
    }

    /// <summary>한 줄 JSON을 출력한다(스레드 안전). 파이프가 끊기면 조용히 포기한다.</summary>
    private void Send(JsonNode message)
    {
        byte[] line = Encoding.UTF8.GetBytes(message.ToJsonString() + "\n");
        lock (_writeLock) { try { _output!.Write(line); _output.Flush(); } catch (IOException) { } }
    }

    /// <summary>stdin을 한 줄씩 읽어 처리하는 스레드 본문이다. 배치(배열)도 받는다.</summary>
    private void ReadLoop()
    {
        using var reader = new StreamReader(_input!, new UTF8Encoding(false));
        // 받은 도구 호출을 잠금을 건 채 대기열에 넣는다.
        void Enqueue(McpToolCall call) { lock (_queueLock) _queue.Enqueue(call); }
        // 입력이 끝날 때까지 줄 단위로 읽는다.
        while (reader.ReadLine() is { } line)
        {
            line = line.TrimEnd('\r'); if (line.Length == 0) continue;
            JsonNode? parsed;
            try { parsed = JsonNode.Parse(line); } catch (System.Text.Json.JsonException) { Send(McpProtocol.Error(null, -32700, "Parse error")); continue; }
            // 배치 요청이면 항목을 하나씩 처리해 응답이 있는 것만 보낸다.
            if (parsed is JsonArray batch) { foreach (JsonNode? item in batch) if (McpProtocol.Handle(item, Enqueue) is { } reply) Send(reply); continue; }
            if (McpProtocol.Handle(parsed, Enqueue) is { } single) Send(single);
        }
        lock (_queueLock) _inputClosed = true; // EOF이면 남은 일을 마친 뒤 게임을 끝낸다.
    }

    /// <summary>게임 상태 요약 객체다.</summary>
    private static JsonObject Status(ulong frame, IMcpGameView view)
    {
        var status = new JsonObject { ["frame"] = frame, ["screen"] = new JsonObject { ["width"] = view.Screen.Width, ["height"] = view.Screen.Height } };
        // 게임 쪽 추가 항목을 덧붙인다.
        foreach ((string key, JsonNode? value) in view.StatusExtras()) status[key] = value?.DeepClone();
        return status;
    }

    /// <summary>현재 논리 화면의 인덱스 PNG다.</summary>
    public static byte[] ScreenPng(Screen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        byte[] palette = new byte[768]; ReadOnlySpan<ScreenColor> colors = screen.Palette;
        // 256색 RGB를 차례로 옮긴다.
        for (int index = 0; index < 256 && index < colors.Length; index++) { palette[index * 3] = colors[index].Red; palette[index * 3 + 1] = colors[index].Green; palette[index * 3 + 2] = colors[index].Blue; }
        byte[] pixels = screen.Lock(); try { return McpPng.EncodeIndexed(screen.Width, screen.Height, screen.Pitch, pixels, palette); } finally { screen.Unlock(); }
    }

    /// <summary>이번 프레임에 동작을 내보낸 호출을 입력 오류로 끝낸다(남은 동작은 버린다).</summary>
    /// <param name="frame">현재 프레임이다.</param>
    /// <param name="message">오류 내용이다.</param>
    public void ReportInputError(ulong frame, string message)
    {
        // 이번 프레임에 동작을 낸 호출만 실패시킨다.
        foreach (McpPending pending in _pending)
        {
            if (pending.ActedFrame != frame) continue; pending.Error = message; pending.Actions.Clear(); pending.CompleteFrame = frame;
        }
    }

    /// <summary>대기 중인 호출에 최종 응답을 보낸다.</summary>
    private void Finish(McpPending pending, ulong frame, IMcpGameView view)
    {
        string status = Status(frame, view).ToJsonString();
        if (pending.Error is not null) { Send(McpProtocol.TextResult(pending.Call.Id, "입력 실행 오류: " + pending.Error + "\n" + status, true)); return; }
        if (pending.Clicked is { } clicked) { Send(McpProtocol.TextResult(pending.Call.Id, McpProtocol.Dump(new JsonObject { ["clicked"] = clicked, ["dialog"] = view.Dialog() }))); return; } // 누른 단추와 그 뒤의 창이다.
        if (pending.Screenshot) Send(McpProtocol.ImageResult(pending.Call.Id, status, view.ScenePng() ?? ScreenPng(view.Screen))); else Send(McpProtocol.TextResult(pending.Call.Id, status));
    }

    /// <summary>정수 인자를 읽는다. 없거나 정수가 아니면 기본값이다.</summary>
    private static long Int(JsonObject arguments, string name, long fallback) => arguments[name] is JsonValue value && value.TryGetValue(out long number) ? number : arguments[name] is JsonValue d && d.TryGetValue(out double real) && real == Math.Floor(real) ? (long)real : fallback;
    /// <summary>논리 인자를 읽는다.</summary>
    private static bool Bool(JsonObject arguments, string name, bool fallback) => arguments[name] is JsonValue value && value.TryGetValue(out bool flag) ? flag : fallback;
    /// <summary>문자열 인자를 읽는다.</summary>
    private static string Text(JsonNode? node) => node is JsonValue value && value.TryGetValue(out string? text) ? text : "";

    /// <summary>게임 스레드, 프레임 입력 직전: 새 요청의 즉답 도구를 처리하고 이번 프레임에 실행할 입력 동작을 돌려준다.</summary>
    /// <param name="frame">현재 프레임이다.</param>
    /// <param name="view">게임 보기다.</param>
    public List<(string Op, string Arg)> BeforeInput(ulong frame, IMcpGameView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        McpToolCall[] calls; lock (_queueLock) { calls = [.. _queue]; _queue.Clear(); }
        // 이번 프레임에 도착한 호출을 도구별로 시작한다.
        foreach (McpToolCall call in calls)
        {
            try
            {
                switch (call.Name)
                {
                    case "netstorm_status": Send(McpProtocol.TextResult(call.Id, Status(frame, view).ToJsonString())); break;
                    case "netstorm_report": Send(McpProtocol.TextResult(call.Id, view.Report(Bool(call.Arguments, "camera_only", false)))); break;
                    case "netstorm_watch_bridge": Send(McpProtocol.TextResult(call.Id, "DN은 다리 수명 관측(cpppj 진단)을 지원하지 않는다", true)); break;
                    case "netstorm_placement_candidates": Send(McpProtocol.TextResult(call.Id, view.PlacementCandidates((int)Int(call.Arguments, "radius", 8), (int)Int(call.Arguments, "limit", 40)).ToJsonString())); break;
                    case "netstorm_dialog": Send(McpProtocol.TextResult(call.Id, McpProtocol.Dump(view.Dialog()))); break;
                    case "netstorm_view": Send(McpProtocol.TextResult(call.Id, McpProtocol.Dump(view.View(call.Arguments)))); break;
                    case "netstorm_camera": Send(McpProtocol.TextResult(call.Id, McpProtocol.Dump(view.Camera(call.Arguments)))); break;
                    case "netstorm_dialog_click":
                    {
                        JsonObject dialog = view.Dialog(); string problem = McpProtocol.FindDialogButton(dialog, call.Arguments, out JsonObject? found);
                        if (found is null) { Send(McpProtocol.TextResult(call.Id, McpProtocol.Dump(new JsonObject { ["error"] = problem, ["dialog"] = dialog }), true)); break; }
                        var pending = new McpPending { Call = call, Clicked = found, NextActionFrame = frame, ExtraFrames = (ulong)Math.Clamp(Int(call.Arguments, "wait_frames", 3), 0, McpProtocol.MaxWaitFrames) };
                        pending.Actions.Enqueue(("click", $"screen:{McpProtocol.Number(found["button"]!["x"], 0)},{McpProtocol.Number(found["button"]!["y"], 0)}")); _pending.Add(pending); break; // 사람이 누를 때와 같은 입력 경로다.
                    }
                    case "netstorm_screenshot": _pending.Add(new McpPending { Call = call, Screenshot = true, CompleteFrame = frame }); break;
                    case "netstorm_wait_frames":
                    {
                        long frames = Int(call.Arguments, "frames", 0);
                        if (frames < 1 || frames > McpProtocol.MaxWaitFrames) { Send(McpProtocol.TextResult(call.Id, "frames는 1..36000이어야 합니다", true)); break; }
                        _pending.Add(new McpPending { Call = call, Screenshot = Bool(call.Arguments, "screenshot", false), CompleteFrame = frame + (ulong)frames });
                        break;
                    }
                    case "netstorm_input":
                    {
                        JsonArray? list = call.Arguments["actions"] as JsonArray;
                        if (list is null || list.Count == 0 || list.Count > McpProtocol.MaxActions) { Send(McpProtocol.TextResult(call.Id, "actions는 1..200개여야 합니다", true)); break; }
                        var pending = new McpPending { Call = call, NextActionFrame = frame, ExtraFrames = (ulong)Math.Clamp(Int(call.Arguments, "wait_frames", 3), 0, McpProtocol.MaxWaitFrames), Screenshot = Bool(call.Arguments, "screenshot", true) };
                        bool valid = true;
                        // 허용된 동작만 받는다.
                        foreach (JsonNode? item in list)
                        {
                            string op = Text(item?["op"]);
                            if (!McpProtocol.AllowedOperations.Contains(op)) { Send(McpProtocol.TextResult(call.Id, "허용되지 않는 동작: " + op, true)); valid = false; break; }
                            pending.Actions.Enqueue((op, Text(item?["arg"])));
                        }
                        if (valid) _pending.Add(pending);
                        break;
                    }
                    case "netstorm_record_start": { JsonObject info = _recorder.Start(_capturesRoot(), call.Arguments); Send(McpProtocol.TextResult(call.Id, info.ToJsonString(), info.ContainsKey("error"))); break; }
                    case "netstorm_record_stop": { JsonObject info = _recorder.Stop(Bool(call.Arguments, "mux", false)); Send(McpProtocol.TextResult(call.Id, info.ToJsonString(), info.ContainsKey("error"))); break; }
                    case "netstorm_quit": Send(McpProtocol.TextResult(call.Id, "게임을 닫습니다")); lock (_queueLock) _quitCalled = true; break;
                }
            }
            catch (Exception error) { Send(McpProtocol.TextResult(call.Id, "도구 실행 오류: " + error.Message, true)); }
        }
        var actions = new List<(string, string)>();
        // 입력 호출은 프레임마다 동작 하나를 내보낸다.
        foreach (McpPending pending in _pending)
        {
            if (pending.Actions.Count == 0 || pending.NextActionFrame > frame) continue;
            actions.Add(pending.Actions.Dequeue()); pending.ActedFrame = frame; pending.NextActionFrame = frame + 1;
            if (pending.Actions.Count == 0) pending.CompleteFrame = frame + pending.ExtraFrames;
        }
        return actions;
    }

    /// <summary>게임 스레드, 그리기 뒤: 녹화 프레임을 내고 완료 조건을 채운 호출에 응답한다.</summary>
    /// <param name="frame">현재 프레임이다.</param>
    /// <param name="view">게임 보기다.</param>
    public void AfterFrame(ulong frame, IMcpGameView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (_recorder.Running) _recorder.Offer(view.Screen);
        // 끝난 호출에 응답하고 목록에서 뺀다.
        for (int index = 0; index < _pending.Count;)
        {
            McpPending pending = _pending[index];
            if (pending.Actions.Count == 0 && frame >= pending.CompleteFrame)
            {
                try { Finish(pending, frame, view); } catch (Exception error) { Send(McpProtocol.TextResult(pending.Call.Id, "응답 생성 오류: " + error.Message, true)); }
                _pending.RemoveAt(index);
            }
            else index++;
        }
    }

    /// <summary>녹화 중이면 끝내고 정리한다.</summary>
    public void Dispose() { if (_recorder.Running) _ = _recorder.Stop(false); }
}
