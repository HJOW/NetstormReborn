using System.Text.Json.Nodes;

// 4차 로컬 MCP의 전송과 무관한 JSON-RPC 2.0 처리기다(cpppj app/McpServer.cpp의 McpProtocol과 같은 도구 이름·스키마·응답 형식).
// 게임·스레드를 모르므로 단위 검사할 수 있다. (2026-12-24 DN 2.424 DN-MCP-01에서 추가)
namespace Netstorm.Client.Automation;

/// <summary>tools/call 한 건이다. 게임 스레드가 처리한 뒤 같은 id로 응답한다.</summary>
/// <param name="Id">요청 id(숫자/문자열)다. 응답에 그대로 돌려준다.</param>
/// <param name="Name">호출할 도구 이름이다.</param>
/// <param name="Arguments">도구 인자 객체다(없으면 빈 객체).</param>
public sealed record McpToolCall(JsonNode? Id, string Name, JsonObject Arguments);

/// <summary>MCP 프로토콜 처리기다. 사용법은 읽기 스레드가 한 줄 메시지마다 <see cref="Handle"/>을 부르고, 돌려준 응답이 있으면 바로 보낸다.</summary>
/// <remarks>2026-12-24 DN 2.424에서 cpppj McpProtocol(Handle·ToolsList·TextResult·ImageResult·Error)을 옮겼다.</remarks>
public static class McpProtocol
{
    /// <summary>MCP serverInfo.name이다. cpppj는 netstorm-cpp이다.</summary>
    public const string ServerName = "netstorm-dotnet";
    /// <summary>클라이언트가 요청하지 않을 때 쓰는 프로토콜 버전이다.</summary>
    public const string DefaultProtocol = "2024-11-05";
    /// <summary>한 번의 대기 호출이 허용하는 최대 프레임 수다.</summary>
    public const long MaxWaitFrames = 36000;
    /// <summary>한 번의 입력 호출이 허용하는 최대 동작 수다.</summary>
    public const int MaxActions = 200;
    /// <summary>입력 도구가 허용하는 UI 스크립트 동작이다. 검사 전용(test-*)·상태 합성 동작은 노출하지 않는다.</summary>
    public static readonly IReadOnlySet<string> AllowedOperations = new HashSet<string> { "click", "click-if", "down", "up", "up-if", "right", "outside", "pointer", "esc", "key", "keyup", "text", "script-command", "command" };
    /// <summary>도구 이름 목록이다(tools/list와 tools/call 검증이 같은 표를 쓴다). 2.425부터 배치 가능 좌표 조회가 더해진다.</summary>
    public static readonly IReadOnlySet<string> ToolNames = new HashSet<string> { "netstorm_status", "netstorm_report", "netstorm_screenshot", "netstorm_input", "netstorm_wait_frames", "netstorm_record_start", "netstorm_record_stop", "netstorm_quit", "netstorm_watch_bridge", "netstorm_placement_candidates" };
    /// <summary>지원하는 프로토콜 버전이다.</summary>
    private static readonly HashSet<string> Supported = ["2024-11-05", "2025-03-26", "2025-06-18"];

    /// <summary>속성 하나의 JSON 스키마 조각이다.</summary>
    private static JsonObject Property(string type, string description) => new() { ["type"] = type, ["description"] = description };
    /// <summary>도구 하나의 설명자다.</summary>
    private static JsonObject Tool(string name, string description, JsonObject properties, params string[] required)
    {
        var requiredArray = new JsonArray(); foreach (string item in required) requiredArray.Add(item);
        return new() { ["name"] = name, ["description"] = description, ["inputSchema"] = new JsonObject { ["type"] = "object", ["properties"] = properties, ["required"] = requiredArray } };
    }
    /// <summary>응답 봉투(jsonrpc/id/result)다.</summary>
    private static JsonObject Envelope(JsonNode? id, JsonNode result) => new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["result"] = result };

    /// <summary>도구 목록(이름/설명/입력 스키마)이다. cpppj와 같은 이름·인자를 쓴다.</summary>
    public static JsonArray ToolsList()
    {
        var action = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = new JsonObject { ["op"] = Property("string", "동작: click, click-if, down, up, up-if, right, outside, pointer, esc, key, keyup, text, script-command, command"), ["arg"] = Property("string", "동작 인자. click은 컨트롤 라벨·#row:N 또는 screen:x,y, key는 글자/키 이름, text는 확정 문자열(최대 39자)") },
            ["required"] = new JsonArray("op"),
        };
        return
        [
            Tool("netstorm_status", "현재 게임 상태 요약(프레임 번호, 화면 크기, 단계)을 돌려준다.", []),
            Tool("netstorm_report", "게임 내부 관측 보고서(DN은 session-dump 형식의 탭 구분 텍스트)를 돌려준다.", new JsonObject { ["camera_only"] = Property("boolean", "true이면 큰 월드 덤프를 생략한 간결한 관측만 돌려준다.") }),
            Tool("netstorm_watch_bridge", "다리 실제 수명 변화 관측(cpppj 진단). DN은 지원하지 않아 오류로 알린다.", new JsonObject { ["sid"] = Property("integer", "관측할 SID1..65535, 0은 끄기.") }, "sid"),
            Tool("netstorm_screenshot", "현재 게임 화면을 PNG 이미지로 돌려준다(논리 화면 버퍼, 원본 팔레트 색 그대로).", new JsonObject { ["presented"] = Property("boolean", "후처리 표시 화면 요청. DN은 논리 화면을 돌려준다.") }),
            Tool("netstorm_input", "마우스/키보드/원문 명령 입력을 게임 입력 큐에 프레임마다 하나씩 넣고 완료 뒤 상태(와 화면)를 돌려준다.", new JsonObject
            {
                ["actions"] = new JsonObject { ["type"] = "array", ["items"] = action, ["description"] = "프레임마다 하나씩 순서대로 실행할 입력 동작 목록이다." },
                ["wait_frames"] = Property("integer", "마지막 동작 뒤 더 기다릴 프레임 수(기본 3)."),
                ["screenshot"] = Property("boolean", "true이면 완료 뒤 화면 PNG를 함께 돌려준다(기본 true)."),
            }, "actions"),
            Tool("netstorm_wait_frames", "지정한 프레임 수만큼 게임이 진행되길 기다린 뒤 상태를 돌려준다.", new JsonObject { ["frames"] = Property("integer", "기다릴 프레임 수(1..36000)."), ["screenshot"] = Property("boolean", "true이면 화면 PNG를 함께 돌려준다.") }, "frames"),
            Tool("netstorm_record_start", "화면 프레임(인덱스 PNG 순번 파일)과 게임 소리(WAV)를 사용자 Captures 폴더에 녹화하기 시작한다.", new JsonObject { ["fps"] = Property("integer", "영상 캡처 속도(1..60, 기본 15)."), ["audio"] = Property("boolean", "true이면 게임 소리를 audio.wav로 함께 녹음한다(기본 true)."), ["name"] = Property("string", "폴더 이름(영문/숫자/-/_). 생략하면 recording-날짜시각.") }),
            Tool("netstorm_record_stop", "녹화를 끝내고 폴더/프레임 수/소리 통계를 돌려준다. manifest.json과 frames.ffconcat도 만든다.", new JsonObject { ["mux"] = Property("boolean", "true이고 ffmpeg가 있으면 영상과 소리를 recording.mp4로 합친다.") }),
            Tool("netstorm_quit", "게임 창을 닫고 서버를 끝낸다.", []),
            Tool("netstorm_placement_candidates", "덱에서 고른 다리/유닛을 현재 커서 지도 위치 주변에 놓을 수 있는 화면 좌표 후보를 돌려준다(4차 둘째 이유).", new JsonObject { ["radius"] = Property("integer", "현재 Drop 칸 둘레 탐색 반경(칸, 1..24, 기본 8)."), ["limit"] = Property("integer", "돌려줄 최대 후보 수(1..200, 기본 40). x·y는 netstorm_input click 좌표다.") }),
        ];
    }

    /// <summary>성공/오류 도구 결과(텍스트)를 JSON-RPC 응답으로 만든다.</summary>
    public static JsonObject TextResult(JsonNode? id, string text, bool isError = false) => Envelope(id, new JsonObject { ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }), ["isError"] = isError });
    /// <summary>텍스트와 PNG 이미지를 함께 담은 도구 결과다.</summary>
    public static JsonObject ImageResult(JsonNode? id, string text, byte[] png) => Envelope(id, new JsonObject
    {
        ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }, new JsonObject { ["type"] = "image", ["data"] = Convert.ToBase64String(png), ["mimeType"] = "image/png" }),
        ["isError"] = false,
    });
    /// <summary>JSON-RPC 오류 응답이다.</summary>
    public static JsonObject Error(JsonNode? id, int code, string message) => new() { ["jsonrpc"] = "2.0", ["id"] = id?.DeepClone(), ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };

    /// <summary>메시지 하나를 처리한다. 즉시 보낼 응답이 있으면 돌려주고, 알림이거나 대기열로 넘긴 tools/call이면 null이다.</summary>
    /// <param name="message">해석한 JSON 메시지다.</param>
    /// <param name="enqueue">유효한 tools/call을 게임 스레드 대기열에 넣는 장치다.</param>
    public static JsonObject? Handle(JsonNode? message, Action<McpToolCall> enqueue)
    {
        ArgumentNullException.ThrowIfNull(enqueue);
        if (message is not JsonObject request) return Error(null, -32600, "Invalid Request");
        string method = request["method"] is JsonValue m && m.TryGetValue(out string? text) ? text : "";
        if (method.Length == 0 || !request.ContainsKey("id")) return null; // 알림이거나 클라이언트가 보낸 응답이다.
        JsonNode? id = request["id"];
        if (method == "initialize")
        {
            string requested = request["params"]?["protocolVersion"] is JsonValue v && v.TryGetValue(out string? version) ? version : DefaultProtocol;
            return Envelope(id, new JsonObject
            {
                ["protocolVersion"] = Supported.Contains(requested) ? requested : DefaultProtocol,
                ["capabilities"] = new JsonObject { ["tools"] = new JsonObject { ["listChanged"] = false } },
                ["serverInfo"] = new JsonObject { ["name"] = ServerName, ["version"] = "11.01" },
            });
        }
        if (method == "ping") return Envelope(id, new JsonObject());
        if (method == "tools/list") return Envelope(id, new JsonObject { ["tools"] = ToolsList() });
        if (method == "tools/call")
        {
            string name = request["params"]?["name"] is JsonValue n && n.TryGetValue(out string? tool) ? tool : "";
            if (!ToolNames.Contains(name)) return Error(id, -32602, "Unknown tool: " + name);
            JsonObject arguments = request["params"]?["arguments"] is JsonObject given ? (JsonObject)given.DeepClone() : [];
            enqueue(new McpToolCall(id?.DeepClone(), name, arguments));
            return null;
        }
        return Error(id, -32601, "Method not found: " + method);
    }
}
