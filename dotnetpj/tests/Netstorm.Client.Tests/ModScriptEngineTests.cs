// QuickJS DLL의 C 경계와 공통 계약 상수를 검사한다.
using Netstorm.Client.Host.Modding;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModScriptEngineTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>실제 NetstormScript.dll을 불러 자체 검사·문자열 왕복·오류 뒤 생존·반복 생성과 계약 값을 확인한다.</summary>
/// <remarks>2026-12-25 MOD-1-CP·2a(2.454)에서 추가했다.</remarks>
public sealed class ModScriptEngineTests
{
    /// <summary>cpppj 자체 검사와 같은 6항목이 모두 통과하고 엔진 버전이 고정판이다.</summary>
    [Fact]
    public void SelfCheckRunsSixItems()
    {
        IReadOnlyList<ScriptSelfCheckItem> items = ScriptEngine.SelfCheck();
        Assert.Equal(6, items.Count);
        Assert.All(items, item => Assert.True(item.Passed, item.ToString()));
        Assert.Equal("QuickJS-ng 0.18.0", ScriptEngine.EngineVersion);
        // 항목 이름과 식이 cpppj 표와 같은지 원문으로 확인한다.
        string native = ModTestSupport.Read("cpppj/src/platform/ScriptEngine.cpp");
        Assert.All(items, item => Assert.Contains("{\"" + item.Name + "\", ", native));
    }

    /// <summary>한글·보조 평면·널 문자·짝 없는 서로게이트가 경계를 왕복한다.</summary>
    [Fact]
    public void StringsCrossTheBoundaryUnchanged()
    {
        using var engine = new ScriptEngine();
        Assert.Equal("사제\0𠀀끝", engine.Evaluate("'사제\\0𠀀끝'").Text);
        Assert.Equal("\ud800X\udc00", engine.Evaluate("'\\ud800X\\udc00'").Text);
        ScriptEvaluation loaded = engine.Load([new ScriptModule("a.js", "export default value => [value.text, value.text.length];")], "a.js");
        Assert.True(loaded.Succeeded, loaded.Text);
        string text = "\"\\\n\t\u0001한글\ud83d\ude00\ud800";
        ScriptEvaluation echoed = engine.Invoke(ModJson.Object().Set("text", text).Dump());
        Assert.True(echoed.Succeeded, echoed.Text);
        ModJson result = ModJson.ParseScript(echoed.Text)!;
        Assert.Equal(text, result.Items[0].AsString());
        Assert.Equal(text.Length, result.Items[1].AsInt());
        Assert.Null(ModJson.Parse(echoed.Text));
    }

    /// <summary>문법·실행·메모리 오류 뒤에도 같은 엔진을 계속 쓰고, 반납 뒤 호출은 거절한다.</summary>
    [Fact]
    public void EngineSurvivesErrorsAndRejectsUseAfterDispose()
    {
        var engine = new ScriptEngine(new ScriptEngineLimits(MemoryBytes: 2 * 1024 * 1024));
        Assert.Contains("SyntaxError", engine.Evaluate("let = ;").Text);
        Assert.Contains("TypeError", engine.Evaluate("null.x").Text);
        ScriptEvaluation memory = engine.Evaluate("const all=[]; for(;;) all.push(new Array(4096).fill(7));");
        Assert.True(!memory.Succeeded && memory.MemoryLimitReached);
        Assert.Equal("3", engine.Evaluate("1+2").Text);
        Assert.True(engine.MemoryUsedBytes > 0);
        engine.Dispose(); engine.Dispose();
        Assert.Equal(0, engine.MemoryUsedBytes);
        Assert.Throws<ObjectDisposedException>(() => engine.Evaluate("1"));
        Assert.Throws<ObjectDisposedException>(() => engine.Invoke("1"));
        Assert.Throws<InvalidOperationException>(() => new ScriptEngine(new ScriptEngineLimits(MemoryBytes: 1024)));
    }

    /// <summary>엔진을 200번 만들고 버려도 매번 같은 상태로 시작한다.</summary>
    [Fact]
    public void RepeatedCreationStartsFresh()
    {
        long expected = 0;
        // 앞선 엔진의 전역 값이 다음 엔진에 남지 않아야 한다.
        for (int round = 0; round < 200; round++)
        {
            using var engine = new ScriptEngine();
            Assert.Equal("undefined", engine.Evaluate("typeof globalThis.kept").Text);
            if (round == 0) expected = engine.MemoryUsedBytes;
            Assert.InRange(engine.MemoryUsedBytes, expected - 4096, expected + 4096);
            engine.Evaluate("globalThis.kept = 1");
        }
    }

    /// <summary>공개 이름·오류·한도·격리 방식이 공통 JSON과 순서까지 같고 cpppj의 전용 정보는 넣지 않는다.</summary>
    [Fact]
    public void ContractMatchesSharedJson()
    {
        ModJson contract = ModJson.Parse(ModTestSupport.Read("shared/modding/v0/contract.json"))!;
        // JSON 배열 항목을 문자열 배열로 바꾼다.
        static string[] Names(ModJson value) => [.. value.Items.Select(item => item.AsString())];
        Assert.Equal(ModContract.ApiVersion, contract["apiVersion"].AsString());
        Assert.Equal(Names(contract["rootNames"]), ModContract.RootNames);
        Assert.Equal(Names(contract["commandNames"]), ModContract.CommandNames);
        Assert.Equal(Names(contract["eventNames"]), ModContract.EventNames);
        Assert.Equal(Names(contract["keyNames"]), ModContract.KeyNames);
        Assert.Equal(Names(contract["errorCodes"]), ModContract.ErrorCodes);
        var limits = new Dictionary<string, long>
        {
            ["maxInstalledMods"] = ModContract.MaxInstalledMods, ["maxPackageBytes"] = ModContract.MaxPackageBytes, ["maxModuleBytes"] = ModContract.MaxModuleBytes,
            ["maxModules"] = ModContract.MaxModules, ["maxHandlers"] = ModContract.MaxHandlers, ["maxCommandsPerEvent"] = ModContract.MaxCommandsPerEvent,
            ["maxCommandResultsPerEvent"] = ModContract.MaxCommandResultsPerEvent, ["maxLogsPerEvent"] = ModContract.MaxLogsPerEvent, ["maxLogCharacters"] = ModContract.MaxLogCharacters,
            ["maxMessageBytes"] = ModContract.MaxMessageBytes, ["timeLimitMilliseconds"] = ModContract.TimeLimitMilliseconds, ["quickJsMemoryBytes"] = ModContract.QuickJsMemoryBytes,
            ["quickJsStackBytes"] = ModContract.QuickJsStackBytes, ["tickGameSeconds"] = ModContract.TickGameSeconds,
        };
        Assert.Equal(contract["limits"].Members.ToDictionary(item => item.Key, item => item.Value.AsInt()), limits);
        ModJson profile = contract["profiles"]["dotnet"];
        Assert.Equal("quickjs-runtime-per-mod", profile["isolation"].AsString());
        Assert.True(profile["hardMemoryLimit"].AsBool() && profile["hardStackLimit"].AsBool());
        // 기본 엔진 한도가 계약 값 그대로인지 확인한다.
        Assert.Equal(new ScriptEngineLimits(16777216, 262144, 1000, 65536), new ScriptEngineLimits());
    }

    /// <summary>내장한 신뢰 JS와 배포 폴더의 자료가 cpppj·webpj 기준 원문과 같다.</summary>
    [Fact]
    public void TrustedSourcesMatchReferences()
    {
        // C++ 파일의 원시 문자열 리터럴 가운데 index번째 JS 소스를 꺼낸다.
        static string Raw(string path, int index = 0)
        {
            string text = ModTestSupport.Read(path).Replace("\r\n", "\n");
            // R"JS( ... )JS" 구간만 꺼낸다.
            return System.Text.RegularExpressions.Regex.Matches(text, "R\"JS\\((.*?)\\)JS\"", System.Text.RegularExpressions.RegexOptions.Singleline)[index].Groups[1].Value;
        }
        Assert.Equal(Raw("cpppj/src/platform/ModPrelude.h"), "\n" + ModTrustedSources.TextEncoder);
        Assert.Equal(Raw("cpppj/src/platform/ModIsolation.h"), "\n" + ModTrustedSources.Isolation);
        Assert.Equal(Raw("cpppj/src/platform/ModRuntime.cpp"), ";\n" + ModTrustedSources.Bridge);
        Assert.Equal(ModTestSupport.Read("webpj/www/modding/mod-api.js"), ModTestSupport.Trusted.Api);
        Assert.Equal(ModTestSupport.Read("webpj/www/modding/mod-package.js"), ModTestSupport.Trusted.Package);
        Assert.Equal(ModTestSupport.Read("cpppj/assets/modding/v0/mod-math.js"), ModTestSupport.Trusted.Math);
        Assert.Equal(ModTestSupport.Read("cpppj/third_party/acorn/acorn.mjs"), ModTestSupport.Trusted.Parser);
    }

    /// <summary>JSON 값의 종류·정렬·이스케이프·거절 규칙을 확인한다.</summary>
    [Fact]
    public void JsonRulesMatchNative()
    {
        Assert.Equal("{\"a\":[1,-2.5,true,null],\"b\":\"\\u0001\\\"한\\ud800\"}", ModJson.Object().Set("b", "\u0001\"한\ud800").Set("a", ModJson.Array([1, -2.5, true, new ModJson()])).Dump());
        Assert.Equal(ModJsonKind.Integer, ModJson.Parse(" 9007199254740993 ")!.Kind);
        Assert.Equal(9007199254740993, ModJson.Parse("9007199254740993")!.AsInt());
        Assert.Equal(ModJsonKind.Real, ModJson.Parse("1e3")!.Kind);
        Assert.Equal("\ud83d\ude00/", ModJson.Parse("\"\\ud83d\\ude00\\/\"")!.AsString());
        // 문법 오류, 뒤따르는 글자, 짝 없는 이스케이프, 지나친 중첩이다.
        foreach (string text in new[] { "", "{", "[1,]", "{\"a\" 1}", "1 2", "tru", "\"\\x\"", "\"\n\"", "\"\\ud800\"", "\"\\udc00\"", "-", "1e999", new string('[', 80) + new string(']', 80) }) Assert.Null(ModJson.Parse(text));
        Assert.Equal("\ud800", ModJson.ParseScript("\"\\ud800\"")!.AsString());
        Assert.Throws<ArgumentOutOfRangeException>(() => { ModJson _ = double.NaN; });
        ModJson original = ModJson.Object().Set("list", ModJson.Array([1]));
        original.Clone()["list"].Push(2);
        Assert.Single(original["list"].Items);
        Assert.Equal("a\\ud800b\ud83d\ude00\\udc00", ModText.EscapeSurrogates("a\ud800b\ud83d\ude00\udc00"));
    }
}
