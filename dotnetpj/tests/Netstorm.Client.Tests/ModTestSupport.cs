// 14차 모드 시험이 함께 쓰는 자료 읽기와 작은 모드 만들기다.
using System.Text;
using Netstorm.Client.Host.Modding;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModTestSupport 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>공통 적합성 자료와 배포할 신뢰 원문을 저장소에서 읽는다. 자료를 고치지 않는다.</summary>
/// <remarks>2026-12-25 MOD-2·3(2.454)에서 추가했다.</remarks>
internal static class ModTestSupport
{
    /// <summary>저장소 루트다.</summary>
    public static string Repository { get; } = FindRepository();
    /// <summary>시험 출력 폴더에 배포된 신뢰 원문이다. 실제 게임이 읽는 위치와 같다.</summary>
    public static ModTrustedSources Trusted { get; } = ModTrustedSources.Load();
    /// <summary>신뢰 원문을 쓰는 실제 검증기다.</summary>
    public static ModPackageValidator Validator { get; } = new(Trusted);

    /// <summary>시험 출력의 조상에서 공통 계약이 있는 폴더를 찾는다.</summary>
    private static string FindRepository()
    {
        // 위로 한 단계씩 올라간다.
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "shared", "modding", "v0", "contract.json"))) return directory.FullName;
        throw new DirectoryNotFoundException("공통 모드 계약이 있는 저장소를 찾지 못했다");
    }
    /// <summary>저장소 상대 경로의 텍스트를 읽는다.</summary>
    /// <param name="relative">'/' 구분 상대 경로다.</param>
    public static string Read(string relative) => File.ReadAllText(Path.Combine(Repository, relative), Encoding.UTF8);
    /// <summary>적합성 폴더의 JSON을 읽는다.</summary>
    /// <param name="name">파일 이름이다.</param>
    public static ModJson Fixture(string name) => ModJson.Parse(Read("shared/modding/v0/conformance/" + name)) ?? throw new InvalidDataException(name);
    /// <summary>모듈 하나짜리 모드 실행기를 만든다. 패키지 검증은 거치지 않아 실행기 자체의 격리를 시험할 수 있다.</summary>
    /// <param name="source">main.js 원문이다.</param><param name="id">모드 id다.</param><param name="seed">미션 난수 값이다.</param>
    public static ModRuntime Runtime(string source, string id = "test.mod", uint seed = 1) => new(id, seed, Trusted, [new ScriptModule("main.js", source)], "main.js");
    /// <summary>공통 추적 자료의 첫 사건이다.</summary>
    public static ModJson FirstCase() => Fixture("core-trace.json")["cases"].Items[0];
    /// <summary>성공 결과인지 확인하고 실패면 실제 오류를 보인다.</summary>
    /// <param name="result">확인할 결과다.</param>
    public static ModExecution Succeeded(ModExecution result)
    {
        Assert.True(result.Succeeded, result.Code + ": " + result.Message);
        return result;
    }
    /// <summary>실패하고 엔진까지 반납했는지 확인한다.</summary>
    /// <param name="runtime">실행기다.</param><param name="result">결과다.</param><param name="code">기대 코드다. null이면 코드를 보지 않는다.</param>
    public static void Failed(ModRuntime runtime, ModExecution result, string? code = null)
    {
        Assert.False(result.Succeeded);
        Assert.True(result.Output.IsNull);
        if (code is not null) Assert.Equal(code, result.Code);
        Assert.True(runtime.Disabled);
        Assert.Equal(0, runtime.MemoryUsedBytes);
    }
    /// <summary>결과 로그의 본문 목록이다.</summary>
    /// <param name="result">성공한 결과다.</param>
    public static string[] Logs(ModExecution result) => [.. result.Output["logs"].Items.Select(log => log["text"].AsString())];
    /// <summary>모듈 하나짜리 정상 패키지다.</summary>
    /// <param name="source">main.js 원문이다.</param>
    public static ModJson Package(string source = "export default ns => {};") => ModJson.Object().Set("format", "netstorm-mod-package").Set("formatVersion", 1)
        .Set("manifest", ModJson.Object().Set("id", "test.mod").Set("name", "모드 검사").Set("version", "1.0.0").Set("apiVersion", "0.1.0").Set("entry", "main.js"))
        .Set("modules", ModJson.Object().Set("main.js", source));
}
