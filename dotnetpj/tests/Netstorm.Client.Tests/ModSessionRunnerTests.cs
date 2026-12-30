// 모드의 사건 순서·미션 수명·시계 멈춤을 실제 엔진과 원래 입력 큐로 확인한다. (2026-12-25 MOD-4a·4c)
using Netstorm.Client.Host;
using Netstorm.Client.Host.Modding;
using Netstorm.Client.Input;
using static Netstorm.Client.Tests.ModTestSupport;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModSessionRunnerTests, Probe 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj <c>ModSessionRunnerTests.cpp</c>의 경우를 옮겼다. 로그 파일을 쓰므로 로그 시험과 같은 묶음이다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ModSessionRunnerTests
{
    /// <summary>게임 대신 값과 호출 횟수를 가진 장치다.</summary>
    private sealed class Probe
    {
        /// <summary>현재 조회 사본이다.</summary>
        public ModJson Snapshot = FirstCase()["snapshot"].Clone();
        /// <summary>실제 입력 큐다.</summary>
        public readonly InputQueue Queue = new();
        /// <summary>입력 단계에서 받은 출력이다.</summary>
        public readonly List<ModJson> Commits = [];
        /// <summary>꺼진 모드의 id·원문·설명이다.</summary>
        public readonly List<(string Id, string Package, string Message)> Faults = [];
        /// <summary>오류 알림 중에 할 일이다.</summary>
        public Action? OnFault;
        /// <summary>시계를 멈춘 깊이와 횟수, 조회·난수·입력 단계의 호출 횟수다.</summary>
        public int Depth, Holds, Snapshots, Seeds, Stages;
        /// <summary>현재 커서다.</summary>
        private ModPointer _pointer;
        /// <summary>게임 시각을 바꾼다.</summary>
        public void Time(double seconds) => Snapshot["state"].Set("gameSeconds", seconds);
        /// <summary>다른 미션으로 바꾼다.</summary>
        public void Session(string id) { Snapshot["state"].Set("sessionId", id); Time(0); }
        /// <summary>큐를 비운다.</summary>
        // 입력 큐에 남은 사건을 모두 꺼내 버린다.
        public void Drain() { while (!Queue.Empty) _ = Queue.Pop(false); }
        /// <summary>마지막으로 받은 출력의 첫 키다.</summary>
        public string LastKey => Key(Commits[^1]);
        /// <summary>실행기에 줄 장치다. 조회와 입력은 시계를 멈추지 않은 때만 와야 한다.</summary>
        public ModSessionHost Host(Func<ModJson, ModJson>? change = null) => new()
        {
            Snapshot = () => { Snapshots++; Assert.Equal(0, Depth); ModJson copy = Snapshot.Clone(); return change is null ? copy : change(copy); },
            SessionSeed = () => { Seeds++; return 1; },
            BeginInput = () => { Stages++; Assert.Equal(0, Depth); _pointer = new(11, 22); },
            Commit = (output, sequence, id) =>
            {
                Assert.Equal(0, Depth); Commits.Add(output);
                ModInputResult result = ModInputBoundary.Queue(output, sequence, id, Snapshot, Queue, false, _pointer);
                if (result.Pointer is { } pointer) _pointer = pointer;
                return result.Results;
            },
            HoldClock = () => { Assert.Equal(0, Depth); Depth++; Holds++; }, ReleaseClock = () => { Assert.Equal(1, Depth); Depth--; },
            Fault = (id, package, message) => { Faults.Add((id, package, message)); OnFault?.Invoke(); },
        };
    }
    /// <summary>검증한 모드 하나다.</summary>
    /// <param name="id">모드 id다.</param><param name="source">main.js 원문이다.</param>
    private static ModPackageResult Mod(string id, string source)
    {
        ModJson package = Package(source);
        package["manifest"].Set("id", id);
        ModPackageResult result = Validator.Validate(package.Dump());
        Assert.True(result.Succeeded, result.Message);
        return result;
    }
    /// <summary>출력의 첫 키 이름이다.</summary>
    private static string Key(ModJson output) => output["commands"].Items[0]["args"]["key"].AsString();
    /// <summary>한 프레임의 끝과 다음 프레임의 입력을 이어서 한다.</summary>
    private static void Step(ModSessionRunner runner) { runner.AfterFrame(); runner.BeforeInput(); }

    /// <summary>시작·결과·tick에서 낸 명령은 다음 입력 때 들어가고, 시계는 늘 되돌아온다.</summary>
    [Fact]
    public void CommandsWaitForTheNextInput()
    {
        var host = new Probe();
        using var runner = new ModSessionRunner(host.Host());
        runner.SetNextPackages([Mod("event.mod", "export default ns => { ns.on('sessionStart',()=>ns.commands.pressKey('p')); ns.on('commandResult',()=>ns.commands.pressKey('n')); ns.on('tick',()=>ns.commands.pressKey('h')); ns.on('sessionEnd',event=>ns.log('info',event.reason)); };")], Trusted);
        runner.AfterFrame();
        Assert.True(host.Queue.Empty);
        Assert.Equal((1, "session-1", 1, 1), (runner.ActiveCount, runner.SessionId, host.Holds, host.Seeds));
        runner.BeforeInput(); Assert.Equal("p", host.LastKey); host.Drain();
        host.Time(0.25); Step(runner);
        Assert.Equal((2, 2L, "n"), (host.Commits.Count, host.Commits[1]["eventSequence"].AsInt(), host.LastKey)); host.Drain();
        host.Time(1.25); Step(runner);
        Assert.Equal(["n", "h"], host.Commits.Skip(2).Select(Key));
        host.Drain(); runner.End("restart"); runner.BeforeInput();
        Assert.Equal((0, "", 4, 0, 0), (runner.ActiveCount, runner.SessionId, host.Commits.Count, host.Faults.Count, host.Depth));
    }

    /// <summary>모든 모드의 결과를 먼저 알리고 tick을 보내며, 같은 종류는 id 순서다.</summary>
    [Fact]
    public void ResultsComeBeforeTicksInIdOrder()
    {
        var host = new Probe();
        using var runner = new ModSessionRunner(host.Host());
        // 시작·명령 결과·틱마다 서로 다른 키를 누르는 모드 소스를 만든다.
        string Source(string start, string result, string tick) => $"export default ns => {{ ns.on('sessionStart',()=>ns.commands.pressKey('{start}'));ns.on('commandResult',()=>ns.commands.pressKey('{result}'));ns.on('tick',()=>ns.commands.pressKey('{tick}')); }};";
        runner.SetNextPackages([Mod("b.mod", Source("r", "s", "x")), Mod("a.mod", Source("p", "a", "z"))], Trusted);
        Step(runner); host.Drain(); host.Time(1.1); Step(runner);
        Assert.Equal(["p", "r", "a", "s", "z", "x"], host.Commits.Select(Key));
        Assert.Equal([1L, 1, 2, 2, 3, 3], host.Commits.Select(output => output["eventSequence"].AsInt()));
    }

    /// <summary>시각이 크게 뛰어도 tick은 한 번이고 다음 기한은 그때부터 1초다.</summary>
    [Fact]
    public void LargeTimeJumpGivesOneTick()
    {
        var host = new Probe();
        using var runner = new ModSessionRunner(host.Host());
        runner.SetNextPackages([Mod("tick.mod", "export default ns => ns.on('tick',()=>ns.commands.pressKey('h'));")], Trusted);
        runner.AfterFrame();
        // 시각과 그때까지 보낸 tick 수다.
        foreach ((double seconds, int ticks) in new[] { (0.9, 0), (5.8, 1), (6, 1), (6.79, 1), (6.8, 2) })
        {
            host.Time(seconds); Step(runner); host.Drain();
            Assert.Equal(ticks, host.Commits.Count);
        }
    }

    /// <summary>결과마다 명령을 계속 내도 결과 16개·명령 8개 한도를 넘지 않는다.</summary>
    [Fact]
    public void FeedbackStaysWithinLimits()
    {
        var host = new Probe();
        using var runner = new ModSessionRunner(host.Host());
        runner.SetNextPackages([Mod("bounded.mod", "export default ns => { const emit=()=>{for(let i=0;i<8;i++)ns.commands.selectPriest();}; ns.on('sessionStart',emit);ns.on('tick',emit);ns.on('commandResult',event=>{ns.log('info',String(event.results.length));emit();}); };")], Trusted);
        Step(runner); host.Drain();
        bool sixteen = false;
        // 프레임마다 결과와 tick이 한 번씩 온다.
        for (int frame = 1; frame <= 5; frame++)
        {
            host.Time(frame);
            int before = host.Commits.Count;
            Step(runner);
            Assert.Equal((before + 2, 7), (host.Commits.Count, host.Queue.FreeSlots()));
            sixteen |= host.Commits[before]["logs"].Items is [{ } log, ..] && log["text"].AsString() == "16";
            host.Drain();
        }
        Assert.True(sixteen);
        Assert.Equal((0, 1), (host.Faults.Count, runner.ActiveCount));
    }

    /// <summary>미션 도중 다른 판으로 바꿔도 현재 미션은 이전 판으로 돌고, 오류도 이전 판에 붙는다.</summary>
    [Fact]
    public void ReplacementStartsWithTheNextMission()
    {
        var host = new Probe();
        using var runner = new ModSessionRunner(host.Host());
        ModPackageResult old = Mod("replace.mod", "export default ns => {ns.on('sessionStart',()=>ns.commands.pressKey('p'));ns.on('tick',()=>{throw new Error('old failed');});};");
        runner.SetNextPackages([old], Trusted); Step(runner); host.Drain();
        runner.SetNextPackages([Mod("replace.mod", "export default ns => ns.on('sessionStart',()=>ns.commands.pressKey('r'));")], Trusted);
        host.Time(1.1); runner.AfterFrame();
        (string _, string package, string message) = Assert.Single(host.Faults);
        Assert.Equal(old.Normalized, package);
        Assert.Contains("event=3", message);
        Assert.Equal(0, runner.ActiveCount);
        host.Session("session-2"); Step(runner);
        Assert.Equal((1, "r"), (runner.ActiveCount, host.LastKey));
    }

    /// <summary>등록하다 실패한 모드가 설정을 비워도 나머지 모드는 이번 미션을 시작한다.</summary>
    [Fact]
    public void OneFaultDoesNotStopTheOthers()
    {
        var host = new Probe();
        using var runner = new ModSessionRunner(host.Host());
        host.OnFault = () => runner.SetNextPackages([], null);
        runner.SetNextPackages([Mod("a.bad", "export default ns => {throw new Error('register failed');};"), Mod("b.good", "export default ns => ns.on('sessionStart',()=>ns.commands.selectPriest());")], Trusted);
        Step(runner);
        Assert.Equal((1, 1, 1), (host.Faults.Count, runner.ActiveCount, host.Commits.Count));
        host.Drain(); host.Session("session-2"); runner.AfterFrame();
        Assert.Equal((0, 0), (runner.ActiveCount, host.Depth));
    }

    /// <summary>반납하면 미룬 명령을 버리고 게임을 다시 읽지 않는다. 강제로 끄면 처음부터 아무것도 하지 않는다.</summary>
    [Fact]
    public void DisposedAndForcedOffTouchNothing()
    {
        var host = new Probe();
        var runner = new ModSessionRunner(host.Host());
        ModPackageResult[] mods = [Mod("pending.mod", "export default ns => ns.on('sessionStart',()=>ns.commands.selectPriest());")];
        runner.SetNextPackages(mods, Trusted); runner.AfterFrame();
        runner.Dispose(); Step(runner); runner.Dispose();
        Assert.Equal((0, 1, 0, 0), (host.Commits.Count, host.Snapshots, host.Faults.Count, host.Depth));
        Assert.Throws<ObjectDisposedException>(() => runner.SetSessionPackages("late", [], null));
        var off = new Probe();
        using var stopped = new ModSessionRunner(off.Host(), true);
        stopped.SetNextPackages(mods, Trusted); Step(stopped);
        Assert.Equal((0, 0, 0, 0), (off.Snapshots, off.Seeds, off.Holds, off.Stages));
    }

    /// <summary>미션 하나에만 쓰는 설정은 그 미션에서만 쓰고, 비어 있으면 모드 없이 시작한다.</summary>
    [Fact]
    public void SessionPackagesApplyOnce()
    {
        // 세션 시작 때 지정한 키를 누르는 시험 모드를 만든다.
        ModPackageResult Start(string key) => Mod("test.mod", $"export default ns=>ns.on('sessionStart',()=>ns.commands.pressKey('{key}'));");
        var host = new Probe();
        using var runner = new ModSessionRunner(host.Host());
        runner.SetNextPackages([Start("p")], Trusted); runner.SetSessionPackages("session-1", [Start("n")], Trusted);
        Step(runner); Assert.Equal("n", host.LastKey); host.Drain();
        host.Session("session-2"); Step(runner); Assert.Equal("p", host.LastKey); host.Drain();
        runner.SetSessionPackages("session-3", [], null); host.Session("session-3"); runner.AfterFrame(); Assert.Equal(0, runner.ActiveCount);
        runner.SetSessionPackages("other", [], null); host.Session("session-4"); runner.AfterFrame(); Assert.Equal(1, runner.ActiveCount);
    }

    /// <summary>LAN 보정으로 게임 시각이 뒤로 가도 모드의 시각은 뒤로 가지 않고 오류도 나지 않는다.</summary>
    [Fact]
    public void ClockNeverGoesBackForMods()
    {
        var host = new Probe(); var clock = new ModGameClock();
        host.Time(10);
        using var runner = new ModSessionRunner(host.Host(copy => { copy["state"].Set("gameSeconds", clock.Observe(copy["state"]["gameSeconds"].AsDouble())); return copy; }));
        runner.SetNextPackages([Mod("clock.mod", "export default ns=>{ns.on('sessionStart',()=>ns.commands.pressKey('p'));ns.on('commandResult',()=>ns.commands.pressKey('n'));};")], Trusted);
        runner.AfterFrame(); host.Time(9.5); runner.BeforeInput(); host.Drain(); Step(runner);
        Assert.Equal((1, 0, 10.0, 1L, "n"), (runner.ActiveCount, host.Faults.Count, runner.SnapshotCopy()["state"]["gameSeconds"].AsDouble(), clock.HeldObservations, host.LastKey));
        clock.Reset(); host.Drain(); host.Session("session-2"); runner.AfterFrame();
        Assert.Equal(0.0, runner.SnapshotCopy()["state"]["gameSeconds"].AsDouble());
    }

    /// <summary>같은 패키지를 돌린 webpj의 출력·큐 사건·로그 순서와 같다(MOD-4c).</summary>
    [Fact]
    public void WebManagerTraceMatches()
    {
        ModJson reference = ModJson.Parse(Read("cpppj/tests/fixtures/mod-session-web-20261129.json"))!;
        ModPackageResult package = Validator.Validate(reference["package"].Dump());
        Assert.True(package.Succeeded, package.Message);
        string logs = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        ErrorLog.ResetForTesting(); ErrorLog.Configure(logs, "11.01");
        try
        {
            var host = new Probe();
            using (var runner = new ModSessionRunner(host.Host()))
            {
                runner.SetNextPackages([package], Trusted);
                // 시작 → 결과 → 결과와 tick → 큰 시각 점프다.
                foreach (ModJson frame in reference["frames"].Items)
                {
                    host.Snapshot = frame["snapshot"].Clone();
                    int before = host.Commits.Count;
                    Step(runner);
                    ModJson events = ModJson.Array();
                    while (!host.Queue.Empty) { InputEvent item = host.Queue.Pop(false); events.Push(ModJson.Object().Set("code", item.Code).Set("x", item.X).Set("y", item.Y)); } // 실제 큐의 순서다.
                    Assert.Equal(frame["outputs"].Dump(), ModJson.Array(host.Commits.Skip(before)).Dump());
                    Assert.Equal(frame["events"].Dump(), events.Dump());
                }
                runner.End("restart");
            }
            ErrorLog.Record(LogLevel.Warning, "fixture", "모드 로그 수집"); // 경고가 있어야 모아 둔 정보 로그를 파일에 쓴다.
            string text; using (var file = new StreamReader(new FileStream(ErrorLog.CurrentFile(), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))) text = file.ReadToEnd();
            int position = 0;
            // 종료 사건의 로그까지 같은 순서로 남는다.
            foreach (ModJson report in reference["reports"].Items)
            {
                string message = report["detail"]["text"].AsString();
                int found = text.IndexOf(message, position, StringComparison.Ordinal);
                Assert.True(found >= 0, message);
                position = found + message.Length;
            }
            Assert.Empty(host.Faults);
        }
        finally { ErrorLog.ResetForTesting(); if (Directory.Exists(logs)) Directory.Delete(logs, true); }
    }
}
