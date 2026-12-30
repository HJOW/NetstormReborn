// 모드 경계의 검사와 입력 큐 변환을 webpj가 만든 공통 결과와 맞춰 본다. (2026-12-25 MOD-4b)
using Netstorm.Client.Host.Modding;
using Netstorm.Client.Input;
using static Netstorm.Client.Tests.ModTestSupport;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModInputBoundaryTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj <c>ModInputBoundaryTests.cpp</c>와 같은 자료로 큐의 사건까지 대조한다.</summary>
public sealed class ModInputBoundaryTests
{
    /// <summary>공통 첫 조회 사본이다.</summary>
    private static ModJson Snapshot() => FirstCase()["snapshot"].Clone();
    /// <summary>공개 명령 일곱 개가 든 공통 출력이다.</summary>
    private static ModJson Output() => Fixture("core-trace.json")["expected"].Items[0].Clone();
    /// <summary>webpj 기준 자료를 읽는다.</summary>
    /// <param name="name">파일 이름이다.</param>
    private static ModJson Web(string name) => ModJson.Parse(Read("cpppj/tests/fixtures/" + name)) ?? throw new InvalidDataException(name);
    /// <summary>state의 필드 하나만 바꾼 사본이다.</summary>
    private static ModJson State(string key, ModJson value) { ModJson copy = Snapshot(); copy["state"].Set(key, value); return copy; }
    /// <summary>큐를 끝까지 꺼내 기준 자료와 같은 모양으로 만든다.</summary>
    private static ModJson Drain(InputQueue queue)
    {
        ModJson events = ModJson.Array();
        while (!queue.Empty) { InputEvent item = queue.Pop(false); events.Push(ModJson.Object().Set("code", item.Code).Set("x", item.X).Set("y", item.Y)); } // 넣은 순서 그대로다.
        return events;
    }
    /// <summary>모든 명령이 같은 이유로 거절됐는지 확인한다.</summary>
    private static void Rejected(ModInputResult result, string code)
    {
        Assert.Null(result.Pointer);
        Assert.Equal(7, result.Results.Items.Count);
        Assert.All(result.Results.Items, item => { Assert.Equal("rejected", item["status"].AsString()); Assert.Equal(code, item["code"].AsString()); });
    }
    /// <summary>계약 위반으로 거절되는지 확인한다.</summary>
    private static void Invalid(Action action) => Assert.Throws<ModBoundaryException>(action);

    /// <summary>독립 구현의 경계 12가지에서 결과·커서·큐 사건이 모두 같다.</summary>
    [Fact]
    public void WebBoundaryVectorsMatch()
    {
        ModJson cases = Web("mod-input-web-20261129.json")["cases"];
        Assert.Equal(12, cases.Items.Count);
        // 정상·가득 참·일부 수용·나감·교체·막힘·크기·오른쪽 단추·키 17개다.
        foreach (ModJson item in cases.Items)
        {
            var queue = new InputQueue();
            for (int index = 0; index < item["prefill"].AsInt(); index++) queue.Push('h', index, -index); // 사람 입력이 먼저 있다.
            ModInputResult result = ModInputBoundary.Queue(item["output"], 1, "session-1", item["snapshot"], queue, item["blocked"].AsBool(), new((int)item["pointer"]["x"].AsInt(), (int)item["pointer"]["y"].AsInt()));
            ModJson pointer = result.Pointer is { } value ? ModJson.Object().Set("x", value.X).Set("y", value.Y) : new ModJson();
            Assert.Equal(item["expected"].Dump(), ModJson.Object().Set("results", result.Results).Set("pointer", pointer).Set("events", Drain(queue)).Dump());
        }
    }

    /// <summary>화면을 여는 사람 입력이 앞에 있어도 순서를 앞지르지 않는다.</summary>
    [Fact]
    public void HumanInputKeepsItsPlace()
    {
        ModJson cases = Web("mod-input-order-web-20261129.json")["cases"];
        Assert.Equal(2, cases.Items.Count);
        foreach (ModJson row in cases.Items) // 같은 묶음의 수용과 다음 묶음의 차단이다.
        {
            var queue = new InputQueue();
            // 자료의 사람 입력을 먼저 큐에 넣어 모드 입력과의 순서를 확인한다.
            foreach (ModJson human in row["human"].Items) queue.Push((uint)human["code"].AsInt(), (int)human["x"].AsInt(), (int)human["y"].AsInt());
            ModInputResult result = ModInputBoundary.Queue(row["output"], row["output"]["eventSequence"].AsInt(), row["snapshot"]["state"]["sessionId"].AsString(), row["snapshot"], queue, row["blocked"].AsBool(), new(100, 100));
            Assert.Equal(row["result"]["results"].Dump(), result.Results.Dump());
            Assert.Equal(row["events"].Dump(), Drain(queue).Dump());
        }
    }

    /// <summary>한 칸만 남으면 누름만 넣지 않고, 두 칸이면 첫 명령만 받는다.</summary>
    [Fact]
    public void FullQueueNeverKeepsHalfACommand()
    {
        var queue = new InputQueue();
        for (int index = 0; index < 38; index++) queue.Push('h', index, -index); // 39칸 중 38칸을 채운다.
        Rejected(ModInputBoundary.Queue(Output(), 1, "session-1", Snapshot(), queue), "queueFull");
        Assert.Equal(1, queue.FreeSlots());
        _ = queue.Pop(false);
        ModInputResult partial = ModInputBoundary.Queue(Output(), 1, "session-1", Snapshot(), queue);
        Assert.Equal("queued", partial.Results.Items[0]["status"].AsString());
        Assert.NotNull(partial.Pointer);
        Assert.All(partial.Results.Items.Skip(1), item => Assert.Equal("queueFull", item["code"].AsString()));
    }

    /// <summary>미션·일시 정지·열린 창을 넣기 직전에 다시 확인한다.</summary>
    [Fact]
    public void CurrentStateIsCheckedAgain()
    {
        var queue = new InputQueue();
        Rejected(ModInputBoundary.Queue(Output(), 1, "session-1", ModInputBoundary.EmptySnapshot(1024, 768), queue), "noSession");
        Rejected(ModInputBoundary.Queue(Output(), 1, "session-1", State("sessionId", "session-2"), queue), "staleSession");
        Rejected(ModInputBoundary.Queue(Output(), 1, "session-1", State("paused", true), queue), "inputBlocked");
        Rejected(ModInputBoundary.Queue(Output(), 1, "session-1", Snapshot(), queue, true), "inputBlocked");
        Assert.True(queue.Empty);
    }

    /// <summary>뒤 명령이 잘못되면 앞 명령도 넣지 않는다.</summary>
    [Fact]
    public void InvalidLaterCommandStopsAll()
    {
        // 번호 중복, 공개하지 않은 키, 모르는 보조 키, 공개하지 않은 명령이다.
        foreach (Action<ModJson> change in new Action<ModJson>[]
        {
            output => output["commands"].Items[1].Set("commandId", 1), output => output["commands"].Items[1]["args"].Set("key", "F5"),
            output => output["commands"].Items[1]["args"]["modifiers"].Set("alt", true), output => output["commands"].Items[0].Set("name", "rawCommand"), output => output.Set("extra", true),
        })
        {
            ModJson output = Output();
            change(output);
            var queue = new InputQueue();
            Invalid(() => ModInputBoundary.Queue(output, 1, "session-1", Snapshot(), queue));
            Assert.True(queue.Empty);
        }
        Invalid(() => ModInputBoundary.ValidateOutput(Output(), 2, "session-1"));
        Invalid(() => ModInputBoundary.ValidateOutput(Output(), 1, "session-2"));
        Invalid(() => ModInputBoundary.ValidateOutput(Output().Set("eventSequence", 0), 0, "session-1"));
    }

    /// <summary>로그 길이는 UTF-16 단위로 세고, 조회 사본은 서로 독립이다.</summary>
    [Fact]
    public void SchemaLimitsMatchJavaScript()
    {
        // 지정한 길이의 이모지 글을 담은 로그 하나짜리 모드 출력을 만든다.
        ModJson Log(int count) => ModJson.Object().Set("eventSequence", 0).Set("commands", ModJson.Array()).Set("logs", ModJson.Array().Push(ModJson.Object().Set("level", "info").Set("text", string.Concat(Enumerable.Repeat("🌩", count)))));
        ModInputBoundary.ValidateOutput(Log(512), 0, "");
        Invalid(() => ModInputBoundary.ValidateOutput(Log(513), 0, ""));
        ModJson original = Snapshot();
        ModInputBoundary.ValidateSnapshot(original).Set("selection", new ModJson());
        Assert.False(original["selection"].IsNull);
        Invalid(() => ModInputBoundary.ValidateSnapshot(State("sessionId", "session-01")));
        Invalid(() => ModInputBoundary.ValidateSnapshot(State("extra", true)));
        Invalid(() => ModInputBoundary.ValidateSnapshot(State("gameSeconds", -1)));
        ModJson reversed = Snapshot(), self = Snapshot();
        reversed.Set("players", ModJson.Array(reversed["players"].Items.Reverse()));
        Invalid(() => ModInputBoundary.ValidateSnapshot(reversed));
        self["players"].Items[0].Set("allies", ModJson.Array().Push(1));
        Invalid(() => ModInputBoundary.ValidateSnapshot(self));
        Invalid(() => ModInputBoundary.EmptySnapshot(0, 10));
    }

    /// <summary>공개 스톰 파워는 음수 0·소수 버림·32비트 상한이고, 비정상 값은 숨기지 않는다(DN-MODSP-1).</summary>
    [Fact]
    public void StormPowerCopyIsAWholeNumber()
    {
        (double Raw, uint Public)[] values = [(-1.5, 0), (-0.0, 0), (0.999, 0), (1.9, 1), (3000, 3000), (16777217, 16777217), (4294967294.5, 4294967294), (4294967295, uint.MaxValue), (1e30, uint.MaxValue)];
        // 실수 SP 값이 기대한 부호 없는 정수로 잘려 공개되는지 확인한다.
        foreach ((double raw, uint expected) in values) Assert.Equal(expected, ModInputBoundary.PublicStormPower(raw));
        // NaN과 무한대 SP 값은 거절되는지 확인한다.
        foreach (double raw in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity }) Invalid(() => ModInputBoundary.PublicStormPower(raw));
    }
}
