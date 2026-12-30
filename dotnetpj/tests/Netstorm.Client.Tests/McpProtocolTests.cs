using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Netstorm.Client.Automation;
using Xunit;

// 4차 로컬 MCP 프로토콜 처리기와 PNG 인코더·stdio 서버 대기열을 게임 없이 검사한다(DN-MCP-03 프로토콜 검사).
// (2026-12-24 DN 2.424에서 추가)
namespace Netstorm.Client.Tests;

/// <summary>cpppj McpProtocol과 같은 메시지 처리·도구 목록·오류 코드를 확인한다.</summary>
public sealed class McpProtocolTests
{
    /// <summary>initialize는 지원 버전을 고르고 serverInfo를 돌려주며, 모르는 버전은 기본 버전이다.</summary>
    [Fact]
    public void InitializeNegotiatesVersion()
    {
        JsonObject? reply = McpProtocol.Handle(JsonNode.Parse("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26"}}"""), _ => throw new InvalidOperationException());
        Assert.Equal("2025-03-26", reply!["result"]!["protocolVersion"]!.GetValue<string>()); Assert.Equal("netstorm-dotnet", reply["result"]!["serverInfo"]!["name"]!.GetValue<string>());
        JsonObject? old = McpProtocol.Handle(JsonNode.Parse("""{"jsonrpc":"2.0","id":"a","method":"initialize","params":{"protocolVersion":"1999-01-01"}}"""), _ => { });
        Assert.Equal(McpProtocol.DefaultProtocol, old!["result"]!["protocolVersion"]!.GetValue<string>()); Assert.Equal("a", old["id"]!.GetValue<string>());
    }

    /// <summary>tools/list는 cpppj 도구 이름을 모두 담고, tools/call은 유효한 이름만 대기열로 넘긴다.</summary>
    [Fact]
    public void ToolsListAndCallQueue()
    {
        JsonObject? list = McpProtocol.Handle(JsonNode.Parse("""{"jsonrpc":"2.0","id":2,"method":"tools/list"}"""), _ => { });
        var names = list!["result"]!["tools"]!.AsArray().Select(tool => tool!["name"]!.GetValue<string>()).ToHashSet();
        // 도구 목록 응답에 필요한 MCP 도구 이름이 모두 있는지 확인한다.
        foreach (string name in new[] { "netstorm_status", "netstorm_report", "netstorm_screenshot", "netstorm_input", "netstorm_wait_frames", "netstorm_record_start", "netstorm_record_stop", "netstorm_quit", "netstorm_watch_bridge", "netstorm_dialog", "netstorm_dialog_click", "netstorm_view", "netstorm_placement_candidates" }) Assert.Contains(name, names);
        Assert.Equal(McpProtocol.ToolNames.Order(), names.Order()); var queued = new List<McpToolCall>();
        Assert.Null(McpProtocol.Handle(JsonNode.Parse("""{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"netstorm_input","arguments":{"actions":[{"op":"esc"}]}}}"""), queued.Add));
        Assert.Single(queued); Assert.Equal("netstorm_input", queued[0].Name); Assert.Equal(3, queued[0].Id!.GetValue<int>());
        JsonObject? unknown = McpProtocol.Handle(JsonNode.Parse("""{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"nope"}}"""), queued.Add);
        Assert.Equal(-32602, unknown!["error"]!["code"]!.GetValue<int>()); Assert.Single(queued);
    }

    /// <summary>알림(id 없음)은 응답하지 않고, 객체가 아닌 메시지·모르는 메서드는 JSON-RPC 오류다. ping은 빈 결과다.</summary>
    [Fact]
    public void NotificationsErrorsAndPing()
    {
        Assert.Null(McpProtocol.Handle(JsonNode.Parse("""{"jsonrpc":"2.0","method":"notifications/initialized"}"""), _ => { }));
        Assert.Equal(-32600, McpProtocol.Handle(JsonNode.Parse("[1]")!.AsArray()[0], _ => { })!["error"]!["code"]!.GetValue<int>());
        Assert.Equal(-32601, McpProtocol.Handle(JsonNode.Parse("""{"jsonrpc":"2.0","id":5,"method":"resources/list"}"""), _ => { })!["error"]!["code"]!.GetValue<int>());
        Assert.Empty(McpProtocol.Handle(JsonNode.Parse("""{"jsonrpc":"2.0","id":6,"method":"ping"}"""), _ => { })!["result"]!.AsObject());
    }

    /// <summary>창 단추 고르기는 번호·글자·키 중 하나만 받고, 없는 창·없는 단추·같은 글자 둘·누를 수 없는 단추를 거부한다(cpppj McpProtocol_DialogButtonSelection과 같은 규칙).</summary>
    /// <remarks>2026-12-29 DN 2.502(DN-MCP-06)에서 추가했다.</remarks>
    [Fact]
    public void DialogButtonSelection()
    {
        var dialog = JsonNode.Parse("""{"dialogs":[{"id":7,"buttons":[{"index":0,"label":"예","key":"a","enabled":true,"x":10,"y":20},{"index":1,"label":"예","key":"b","enabled":true},{"index":2,"label":"","key":"","enabled":true}]},{"id":5,"buttons":[{"index":0,"label":"뒤","key":"c","enabled":false}]}]}""")!.AsObject();
        // 요청을 고르고 오류 문구를 돌려준다. 오류면 찾은 단추가 없어야 한다.
        string Pick(JsonObject target, string arguments, out JsonObject? found) { string problem = McpProtocol.FindDialogButton(target, JsonNode.Parse(arguments)!.AsObject(), out found); Assert.Equal(problem.Length == 0, found is not null); return problem; }
        Assert.Equal("", Pick(dialog, """{"key":"a"}""", out JsonObject? chosen)); Assert.Equal(7, McpProtocol.Number(chosen!["dialogId"], 0)); Assert.Equal(20, McpProtocol.Number(chosen["button"]!["y"], 0));
        Assert.Equal("", Pick(dialog, """{"index":1,"id":7}""", out chosen)); Assert.Equal("b", chosen!["button"]!["key"]!.GetValue<string>());
        // 하나씩 거부되는 요청이다.
        foreach (string wrong in new[] { "{}", """{"index":0,"key":"a"}""", """{"label":"예"}""", """{"label":"없음"}""", """{"key":""}""", """{"index":9}""", """{"index":0,"id":99}""", """{"key":"c","id":5}""" }) Assert.NotEqual("", Pick(dialog, wrong, out _));
        Assert.NotEqual("", Pick(new JsonObject { ["dialogs"] = new JsonArray() }, """{"index":0}""", out _));
        // 직접 만든 값은 해석한 값과 내부 형식이 달라도 같은 정수로 읽는다.
        Assert.Equal(7, McpProtocol.Number(JsonValue.Create(7u), 0)); Assert.Equal(7, McpProtocol.Number(JsonValue.Create(7.0), 0)); Assert.Equal(-1, McpProtocol.Number(JsonValue.Create("7"), -1)); Assert.Equal(-1, McpProtocol.Number(null, -1));
        Assert.Equal("""{"a":"창"}""", McpProtocol.Dump(new JsonObject { ["a"] = "창" }));
    }

    /// <summary>입력 허용 동작은 cpppj와 같고 검사 전용 동작은 빠진다.</summary>
    [Fact]
    public void AllowedOperationsMatchCpp()
    {
        Assert.Equal(new[] { "click", "click-if", "command", "down", "esc", "key", "keyup", "outside", "pointer", "right", "script-command", "text", "up", "up-if" }, McpProtocol.AllowedOperations.Order());
        Assert.DoesNotContain("test-local-server-search", McpProtocol.AllowedOperations); Assert.DoesNotContain("snapshot", McpProtocol.AllowedOperations);
    }

    /// <summary>PNG는 서명·IHDR(8비트 색 형식3)·PLTE·IDAT를 가지고 IDAT를 풀면 행마다 필터0과 픽셀이다.</summary>
    [Fact]
    public void IndexedPngRoundTrip()
    {
        byte[] pixels = [1, 2, 3, 9, 4, 5, 6, 9]; byte[] palette = new byte[768]; palette[3] = 255;
        byte[] png = McpPng.EncodeIndexed(3, 2, 4, pixels, palette);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png[..8]);
        Assert.Equal("IHDR", Encoding.ASCII.GetString(png, 12, 4)); Assert.Equal(8, png[24]); Assert.Equal(3, png[25]);
        int plte = IndexOf(png, "PLTE"), idat = IndexOf(png, "IDAT"); Assert.True(plte > 0 && idat > plte);
        int length = (png[idat - 4] << 24) | (png[idat - 3] << 16) | (png[idat - 2] << 8) | png[idat - 1];
        using var zlib = new ZLibStream(new MemoryStream(png, idat + 4, length), CompressionMode.Decompress); using var raw = new MemoryStream(); zlib.CopyTo(raw);
        Assert.Equal(new byte[] { 0, 1, 2, 3, 0, 4, 5, 6 }, raw.ToArray());
    }

    /// <summary>stdio 서버는 대체 스트림에서 읽은 즉답 메시지에 응답하고, EOF 뒤 남은 일이 없으면 종료를 요청한다.</summary>
    [Fact]
    public void ServerAnswersImmediateMessagesAndQuitsOnEof()
    {
        var input = new MemoryStream(Encoding.UTF8.GetBytes("""{"jsonrpc":"2.0","id":1,"method":"ping"}""" + "\nnot json\n"));
        var output = new MemoryStream(); using var server = new McpServer(() => Path.GetTempPath()); server.Start(input, output);
        // 읽기 스레드가 EOF까지 처리할 때까지 기다린다.
        for (int wait = 0; wait < 200 && !server.QuitRequested; wait++) Thread.Sleep(10);
        Assert.True(server.QuitRequested);
        string[] lines = Encoding.UTF8.GetString(output.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length); Assert.Contains("\"result\":{}", lines[0]); Assert.Contains("-32700", lines[1]);
    }

    /// <summary>바이트 배열에서 ASCII 문자열 위치를 찾는다.</summary>
    private static int IndexOf(byte[] bytes, string text)
    {
        byte[] needle = Encoding.ASCII.GetBytes(text);
        // 앞에서부터 일치하는 위치를 찾는다.
        for (int index = 0; index + needle.Length <= bytes.Length; index++) if (bytes.AsSpan(index, needle.Length).SequenceEqual(needle)) return index;
        return -1;
    }
}
