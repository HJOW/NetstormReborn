// 공통 API를 실제 QuickJS에서 실행해 결과 일치·격리·자원 한도·반납을 검사한다.
using System.Diagnostics;
using System.Globalization;
using Netstorm.Client.Host;
using Netstorm.Client.Host.Modding;
using static Netstorm.Client.Tests.ModTestSupport;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModRuntimeTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj <c>ModRuntimeTests</c>·<c>ModMathTests</c>와 같은 입력과 기대를 dotnetpj 실행기에 적용한다.</summary>
/// <remarks>2026-12-25 MOD-2b·3b·3c(2.454)에서 추가했다. 7차 로그 전역을 쓰므로 직렬 묶음에 둔다.</remarks>
[Collection("ErrorLogSerial")]
public sealed class ModRuntimeTests
{
    /// <summary>공통 패키지의 등록과 다섯 사건 출력이 webpj 기준 JSON과 같다.</summary>
    [Fact]
    public void CommonPackageMatchesWebReference()
    {
        ModJson trace = Fixture("core-trace.json");
        ModPackageResult package = Validator.Validate(Read("shared/modding/v0/conformance/core-probe.nsmod.json"));
        Assert.True(package.Succeeded, package.Message);
        using ModRuntime runtime = ModRuntime.FromPackage(package, (uint)trace["sessionSeed"].AsInt(), Trusted);
        Assert.Equal(trace["registration"].Dump(), Succeeded(runtime.Register()).Output.Dump());
        Assert.Equal(trace["cases"].Items.Count, trace["expected"].Items.Count);
        // 사건 순서대로 명령·로그 문자열까지 비교한다.
        for (int index = 0; index < trace["cases"].Items.Count; index++)
        {
            ModJson item = trace["cases"].Items[index];
            Assert.Equal(trace["expected"].Items[index].Dump(), Succeeded(runtime.Dispatch(item["event"], item["snapshot"])).Output.Dump());
        }
        Assert.True(runtime.Disabled);
        Assert.Equal(0, runtime.MemoryUsedBytes);
    }

    /// <summary>계약에 없는 조회 필드를 지워서 통과시키지 않는다.</summary>
    [Fact]
    public void InvalidSnapshotFieldIsRejected()
    {
        using ModRuntime runtime = Runtime("export default ns => {};");
        Succeeded(runtime.Register());
        ModJson item = FirstCase(), snapshot = item["snapshot"].Clone();
        snapshot["state"].Set("unexpected", true);
        Failed(runtime, runtime.Dispatch(item["event"], snapshot), "invalidArgument");
    }

    /// <summary>모드마다 전역과 난수가 따로이고 새 미션은 같은 첫 값에서 시작한다.</summary>
    [Fact]
    public void ContextsAndMissionRandomAreIndependent()
    {
        // 카운터와 난수를 로그로 남기는 시험용 모드 소스다.
        const string source = "let counter = 1; export default ns => { ns.log('info', String(counter++) + ':' + ns.randomInt(1000000)); ns.on('sessionStart', () => ns.log('info', String(ns.randomInt(1000000)))); };";
        ModJson item = FirstCase();
        string? registered = null, started = null;
        // 두 실행기를 겹쳐 두고, 세 번째는 앞의 둘을 반납한 뒤 만든다.
        using (ModRuntime first = Runtime(source), second = Runtime(source))
        {
            // 두 실행기를 각각 등록해 결과가 서로 같은지 확인한다.
            foreach (ModRuntime runtime in new[] { first, second }) registered = Same(registered, Succeeded(runtime.Register()));
            // 두 실행기에 세션 시작을 전달해 결과가 서로 같은지 확인한다.
            foreach (ModRuntime runtime in new[] { first, second }) started = Same(started, Succeeded(runtime.Dispatch(item["event"], item["snapshot"])));
        }
        using ModRuntime next = Runtime(source);
        registered = Same(registered, Succeeded(next.Register()));
        started = Same(started, Succeeded(next.Dispatch(item["event"], item["snapshot"])));
        Assert.Contains("1:", registered);

        // 실행 출력이 앞선 기대값과 같은지 확인하고 그 문자열을 돌려준다.
        static string Same(string? expected, ModExecution actual)
        {
            string text = actual.Output.Dump();
            if (expected is not null) Assert.Equal(expected, text);
            return text;
        }
    }

    /// <summary>50번 만들고 반납해도 구독·난수가 쌓이지 않고 힙이 한도 안이다.</summary>
    [Fact]
    public void RepeatedMissionsReleaseEverything()
    {
        ModJson item = FirstCase();
        string? expected = null;
        // 매번 새 미션처럼 만들고 끝까지 반납한다.
        for (int round = 0; round < 50; round++)
        {
            ModRuntime runtime = Runtime("export default ns => ns.on('sessionStart', () => ns.log('info', String(ns.randomInt(999))));");
            Succeeded(runtime.Register());
            string actual = Succeeded(runtime.Dispatch(item["event"], item["snapshot"])).Output.Dump();
            Assert.Equal(expected ??= actual, actual);
            Assert.InRange(runtime.MemoryUsedBytes, 1, ModContract.QuickJsMemoryBytes);
            runtime.Dispose(); runtime.Dispose();
            Assert.Equal(0, runtime.MemoryUsedBytes);
            Assert.Equal("disposed", runtime.Dispatch(item["event"], item["snapshot"]).Code);
        }
    }

    /// <summary>오류가 난 사건의 명령과 로그를 버리고 그 모드만 멈춘다.</summary>
    [Fact]
    public void ThrowDiscardsPendingOutputOfThatModOnly()
    {
        using ModRuntime bad = Runtime("export default ns => ns.on('sessionStart', () => { ns.commands.selectPriest(); ns.log('info','discard'); throw new Error('event failed'); });", "bad.mod");
        using ModRuntime good = Runtime("export default ns => ns.on('sessionStart', () => ns.commands.selectPriest());", "good.mod");
        Succeeded(bad.Register()); Succeeded(good.Register());
        ModJson item = FirstCase();
        ModExecution failed = bad.Dispatch(item["event"], item["snapshot"]);
        Failed(bad, failed, "scriptError");
        Assert.Contains("event failed", failed.Message);
        Assert.Same(failed, bad.LastFailure);
        Assert.Single(Succeeded(good.Dispatch(item["event"], item["snapshot"])).Output["commands"].Items);
        Assert.False(good.Disabled);
    }

    /// <summary>모듈·등록·문법·default 오류와 비동기 반환은 모두 실패하고 엔진을 반납한다. 뒤에 만든 모드는 정상이다.</summary>
    /// <param name="source">실패해야 하는 원문이다.</param>
    [Theory]
    [InlineData("throw new Error('module failed'); export default ns => {};")]
    [InlineData("export default ns => { throw new Error('register failed'); };")]
    [InlineData("export default => ;")]
    [InlineData("export default 42;")]
    [InlineData("export default ns => ({then(){}});")]
    [InlineData("export default ns => Promise.resolve();")]
    [InlineData("export default ns => { Promise.resolve().then(() => { for (;;) {} }); };")]
    public void RegistrationErrorsReleaseRuntime(string source)
    {
        using ModRuntime runtime = Runtime(source);
        Failed(runtime, runtime.Register());
        using ModRuntime alive = Runtime("export default ns => ns.log('info','alive');");
        Assert.Equal(["alive"], Logs(Succeeded(alive.Register())));
    }

    /// <summary>등록 전에 반납하면 원문을 실행하지 않는다.</summary>
    [Fact]
    public void DisposeBeforeRegistrationNeverRunsSource()
    {
        ModRuntime runtime = Runtime("for (;;) {} export default ns => {};");
        runtime.Dispose();
        Assert.Equal("disposed", runtime.Register().Code);
        Assert.Null(runtime.LastFailure);
    }

    /// <summary>메모리·스택 한도는 모드가 예외를 삼켜도 강제된다.</summary>
    [Fact]
    public void MemoryAndStackLimitsAreEnforced()
    {
        using ModRuntime memory = Runtime("export default ns => { try { const all=[]; for (;;) all.push(new Array(4096).fill(7)); } catch (_) {} };");
        Failed(memory, memory.Register(), "quotaExceeded");
        using ModRuntime stack = Runtime("function recurse(n) { return recurse(n+1)+1; } export default ns => recurse(0);");
        ModExecution overflow = stack.Register();
        Failed(stack, overflow);
        Assert.Contains("call stack", overflow.Message);
    }

    /// <summary>모듈 초기화·등록·사건의 무한 반복을 1초 한도에서 끊고 다른 모드는 계속된다.</summary>
    [Fact]
    public void TimeLimitStopsOnlyTheLoopingMod()
    {
        // 모듈 최상위와 default 함수 안의 무한 반복이다.
        foreach (string source in new[] { "for (;;) {} export default ns => {};", "export default ns => { for (;;) {} };" })
        {
            using ModRuntime runtime = Runtime(source);
            var elapsed = Stopwatch.StartNew();
            Failed(runtime, runtime.Register(), "timeLimit");
            Assert.InRange(elapsed.Elapsed.TotalSeconds, 0.9, 8);
        }
        using ModRuntime bad = Runtime("export default ns => ns.on('sessionStart', () => { for (;;) {} });", "bad.mod");
        using ModRuntime good = Runtime("export default ns => ns.on('sessionStart', () => ns.log('info','alive'));", "good.mod");
        Succeeded(bad.Register()); Succeeded(good.Register());
        ModJson item = FirstCase();
        Failed(bad, bad.Dispatch(item["event"], item["snapshot"]), "timeLimit");
        Assert.Equal(["alive"], Logs(Succeeded(good.Dispatch(item["event"], item["snapshot"]))));
    }

    /// <summary>패키지 안의 순환 모듈은 ES 모듈 의미대로 이어진다.</summary>
    [Fact]
    public void ModuleCyclesLoad()
    {
        using var runtime = new ModRuntime("cycle.mod", 1, Trusted,
        [
            new ScriptModule("main.js", "import {value} from './sub/value.js'; export const base = 3; export default ns => ns.log('info',String(value()));"),
            new ScriptModule("sub/value.js", "import {base} from '../main.js'; export function value() { return base + 4; }"),
        ], "main.js");
        Assert.Equal(["7"], Logs(Succeeded(runtime.Register())));
    }

    /// <summary>시계·비동기·파일·네트워크·컴파일 이름이 전역에 없고 Math.random은 권한 오류다.</summary>
    [Fact]
    public void GlobalsAreMinimal()
    {
        using ModRuntime runtime = Runtime("export default ns => { const names=['Date','performance','Promise','setTimeout','queueMicrotask','crypto','eval','Function','WebAssembly','Atomics','SharedArrayBuffer','WeakRef','FinalizationRegistry','Worker','fetch','std','os','process','require']; ns.log('info',String(names.every(name => typeof globalThis[name] === 'undefined'))); try { Math.random(); } catch(error) { ns.log('info',error.code); } };");
        Assert.Equal(["true", "permissionDenied"], Logs(Succeeded(runtime.Register())));
    }

    /// <summary>함수 생성자를 우회로 되찾아도 새 코드를 컴파일하지 못한다.</summary>
    /// <param name="expression">생성자를 되찾는 식이다.</param>
    [Theory]
    [InlineData("(()=>{}).constructor")]
    [InlineData("Object.constructor")]
    [InlineData("(function*(){}).constructor")]
    [InlineData("Object.getPrototypeOf(async function(){}).constructor")]
    [InlineData("Object.getPrototypeOf(async function*(){}).constructor")]
    [InlineData("Reflect.get(Array,'constructor').constructor")]
    public void RecoveredFunctionConstructorCannotCompile(string expression)
    {
        using ModRuntime runtime = Runtime("export default ns => { try { const constructor = " + expression + "; constructor('return 123')(); ns.log('info','escaped'); } catch(error) { ns.log('info', error.code); } };");
        Assert.Equal(["permissionDenied"], Logs(Succeeded(runtime.Register())));
    }

    /// <summary>내장 객체와 전역 객체를 바꿀 수 없다.</summary>
    [Fact]
    public void IntrinsicsAreFrozen()
    {
        using ModRuntime runtime = Runtime("export default ns => { ns.log('info', String(Object.isFrozen(globalThis) && Object.isFrozen(Object.prototype) && Object.isFrozen(Array.prototype) && Object.isFrozen(Object.getPrototypeOf(()=>{})) && Object.isFrozen(Math) && Object.isFrozen(console))); try { Object.prototype.polluted = 1; } catch (_) {} try { JSON.stringify = () => 'forged'; } catch (_) {} ns.log('info',JSON.stringify({polluted:Object.hasOwn(Object.prototype,'polluted')})); };");
        Assert.Equal(["true", "{\"polluted\":false}"], Logs(Succeeded(runtime.Register())));
    }

    /// <summary>console은 등록과 사건 안에서만 쓸 수 있고 print와 공개 log의 개수·길이 한도를 함께 쓴다.</summary>
    [Fact]
    public void ConsoleSharesLogRules()
    {
        using ModRuntime top = Runtime("console.log('outside'); export default ns => {};");
        Failed(top, top.Register(), "permissionDenied");
        using ModRuntime many = Runtime("export default ns => { for(let index=0;index<4;index++) console.log('console'); for(let index=0;index<4;index++) print('print'); ns.log('info','ninth'); };");
        Failed(many, many.Register(), "quotaExceeded");
        using ModRuntime longText = Runtime("export default ns => print('x'.repeat(1025));");
        Failed(longText, longText.Register(), "invalidArgument");
    }

    /// <summary>webpj가 따로 실행한 유니코드·한도 결과 네 건과 같다.</summary>
    [Fact]
    public void UnicodeOutputsMatchWebRuns()
    {
        IReadOnlyList<ModJson> rows = ModJson.ParseScript(Read("cpppj/tests/fixtures/mod-unicode-web-20261129.json"))!["cases"].Items;
        Assert.Equal(4, rows.Count);
        // 자료의 원문마다 새 실행기를 쓴다.
        foreach (ModJson row in rows)
        {
            using ModRuntime runtime = Runtime(row["source"].AsString(), "unicode.mod");
            ModExecution result = runtime.Register();
            Assert.Equal(row["succeeded"].AsBool(), result.Succeeded);
            if (result.Succeeded) Assert.Equal(row["output"].Dump(), result.Output.Dump());
            else Failed(runtime, result, row["code"].AsString());
        }
    }

    /// <summary>console·print는 모드 id와 사건 번호를 붙여 7차 로그에 순서대로 남고, 짝 없는 서로게이트는 표기로 바뀐다.</summary>
    [Fact]
    public void LogsGoToPlatformLogInOrder()
    {
        string root = Path.Combine(Path.GetTempPath(), "netstorm-mod-" + Path.GetRandomFileName());
        ErrorLog.ResetForTesting();
        try
        {
            ErrorLog.Configure(Path.Combine(root, "logs"), "11.01");
            using ModRuntime runtime = Runtime("export default ns => { console.log('alpha',42); print('beta',true); console.warn('gamma\\ud800'); ns.on('sessionStart', () => console.error('event message')); };");
            Succeeded(runtime.Register());
            ModJson item = FirstCase();
            Succeeded(runtime.Dispatch(item["event"], item["snapshot"]));
            string file = ErrorLog.CurrentFile();
            Assert.Matches("^[0-9]{14}\\.log$", Path.GetFileName(file));
            ErrorLog.ResetForTesting();
            string text = File.ReadAllText(file);
            int previous = -1;
            // 기록 순서가 실행 순서와 같은지 본다.
            foreach (string part in new[] { "alpha 42", "beta true", "gamma\\ud800", "event message" })
            {
                int at = text.IndexOf(part, StringComparison.Ordinal);
                Assert.True(at > previous, part);
                previous = at;
            }
            Assert.Contains("mod test.mod event=0", text);
            Assert.Contains("mod test.mod event=1", text);
        }
        finally
        {
            ErrorLog.ResetForTesting();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    /// <summary>sin·cos·atan2·pow 285벡터가 배정밀도 비트까지 같다.</summary>
    [Fact]
    public void All285MathVectorsMatchExactly()
    {
        ModJson[] vectors = [.. Fixture("math-vectors.json")["vectors"].Items, .. Fixture("math-grid.json")["vectors"].Items];
        Assert.Equal(285, vectors.Length);
        using ModRuntime runtime = Runtime("const vectors=" + ModJson.Array(vectors).Dump() + """
            ;
            function bits(value) {
                if (Number.isNaN(value)) return 'NaN';
                const view = new DataView(new ArrayBuffer(8)); view.setFloat64(0, value, false);
                return view.getBigUint64(0, false).toString(16).padStart(16, '0');
            }
            export default ns => {
                let group = [];
                for (const vector of vectors) {
                    group.push(bits(Math[vector.name](...vector.args.map(value => Number(value)))));
                    if (group.length === 36) { ns.log('info', JSON.stringify(group)); group = []; }
                }
                if (group.length) ns.log('info', JSON.stringify(group));
            };
            """, "math.probe");
        string[] actual = [.. Logs(Succeeded(runtime.Register())).SelectMany(log => ModJson.Parse(log)!.Items).Select(item => item.AsString())];
        Assert.Equal(vectors.Select(vector => vector["expected"].AsString()), actual);
    }

    /// <summary>공통 FNV/xorshift 표본과 같다. 기대 시작 값은 C# 정수 계산으로도 확인한다.</summary>
    [Fact]
    public void RandomSamplesMatchSharedVectors()
    {
        // 미션 난수 값과 모드 id의 조합마다 새 실행기로 뽑는다.
        foreach (ModJson vector in Fixture("rng-vectors.json")["vectors"].Items)
        {
            uint seed = (uint)vector["sessionSeed"].AsInt(), hash = 2166136261;
            string id = vector["modId"].AsString();
            // FNV-1a를 따로 계산해 자료의 시작 값부터 확인한다.
            foreach (byte value in System.Text.Encoding.UTF8.GetBytes(seed.ToString(CultureInfo.InvariantCulture) + "\n" + id)) hash = (hash ^ value) * 16777619;
            Assert.Equal(vector["initialState"].AsInt(), hash == 0 ? 1831565813 : hash);
            IReadOnlyList<ModJson> samples = vector["samples"].Items;
            using ModRuntime runtime = Runtime("export default ns => ns.log('info',JSON.stringify(" + ModJson.Array(samples.Select(sample => sample["limit"])).Dump() + ".map(limit => ns.randomInt(limit))));", id, seed);
            Assert.Equal([ModJson.Array(samples.Select(sample => sample["value"])).Dump()], Logs(Succeeded(runtime.Register())));
        }
    }

    /// <summary>인수 변환 규칙을 지키고 엔진 기본 cos와 다른 고정 값을 낸다. 고정 수학이 없으면 실행하지 않는다.</summary>
    [Fact]
    public void FixedMathIsRequiredAndUsed()
    {
        using ModRuntime runtime = Runtime("""
            export default ns => {
                let converted = 0;
                const x = { valueOf() { converted++; return 2; } }, y = { valueOf() { converted++; return 3; } };
                ns.log('info', JSON.stringify([Math.pow(x,y),converted,Math.sin('0'),Math.cos(null)]));
                for (const value of [1n, Symbol('x')]) { try { Math.sin(value); ns.log('info','accepted'); } catch(error) { ns.log('info',error.name); } }
                const view = new DataView(new ArrayBuffer(8)); view.setFloat64(0,Math.cos(0.1),false);
                ns.log('info',view.getBigUint64(0,false).toString(16));
            };
            """, "math.probe");
        Assert.Equal(["[8,2,0,1]", "TypeError", "TypeError", "3fefd712f9a817c1"], Logs(Succeeded(runtime.Register())));
        using var empty = new ModRuntime("math.missing", 1, new ModTrustedSources(Trusted.ApiBytes, [], Trusted.PackageBytes, Trusted.ParserBytes), [new ScriptModule("main.js", "export default ns => {};")], "main.js");
        Failed(empty, empty.Register());
    }
}
