// 공통 모드 패키지를 실제 구문 분석기로 검증한다. 검증 중에 사용자 모듈은 실행하지 않는다.
using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModPackageResult, ModPackageValidator 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>검증한 패키지 또는 실패 이유다. 실패에는 부분 패키지를 남기지 않는다.</summary>
/// <param name="Succeeded">선언·경로·구문 검사를 모두 통과했는지다.</param><param name="Package">manifest와 modules의 값이다.</param>
/// <param name="Normalized">WB와 같은 정규화 원문이다. 내용 비교와 해시에 쓴다.</param><param name="Code">실패의 공통 오류 코드다.</param><param name="Message">실패 이유와 구문 위치다.</param>
public sealed record ModPackageResult(bool Succeeded, ModJson Package, string Normalized, string Code, string Message)
{
    /// <summary>실패 결과를 만든다.</summary>
    /// <param name="code">공통 오류 코드다.</param><param name="message">이유다.</param>
    public static ModPackageResult Failure(string code, string message) => new(false, new ModJson(), "", code, message);
    /// <summary>검증한 모드 id다. 실패면 빈 문자열이다.</summary>
    public string Id => Package["manifest"]["id"].AsString();
}

/// <summary>신뢰 분석기와 규칙만 QuickJS에서 실행해 패키지를 검사한다. 모드의 최상위 코드와 entry는 평가하지 않는다.</summary>
/// <param name="sources">배포에서 읽은 신뢰 원문이다.</param>
/// <remarks>2026-12-25 MOD-3a(2.454)에서 cpppj <c>platform/ModPackage</c>를 옮겼다.</remarks>
public sealed class ModPackageValidator(ModTrustedSources sources)
{
    /// <summary>Acorn의 깊은 호출에 쓰는 전용 스레드 스택이다. 모드 실행의 256KiB 한도와 별개다.</summary>
    private const int WorkerStackBytes = 4 * 1024 * 1024;
    /// <summary>검증 엔진 안의 JS 스택 한도다.</summary>
    private const int ParserStackBytes = 2 * 1024 * 1024;

    /// <summary>UTF-8 바이트를 엄격히 읽어 검사한다.</summary>
    /// <param name="utf8">패키지 파일 내용이다.</param>
    public ModPackageResult Validate(ReadOnlySpan<byte> utf8)
    {
        string? text = utf8.Length > ModContract.MaxPackageBytes ? null : ModText.DecodeStrict(utf8);
        return text is null ? ModPackageResult.Failure("invalidPackage", "패키지 크기 또는 UTF-8 오류") : Run(text);
    }

    /// <summary>이미 읽은 원문을 검사한다. UTF-8로 쓸 수 없는 문자열은 거절한다.</summary>
    /// <param name="text">패키지 원문이다.</param>
    public ModPackageResult Validate(string text)
    {
        bool allowed = text.Length <= ModContract.MaxPackageBytes && ModText.EscapeSurrogates(text).Length == text.Length && Encoding.UTF8.GetByteCount(text) <= ModContract.MaxPackageBytes;
        return allowed ? Run(text) : ModPackageResult.Failure("invalidPackage", "패키지 크기 또는 UTF-8 오류");
    }

    /// <summary>큰 스택을 가진 전용 스레드에서 검증하고 끝날 때까지 기다린다.</summary>
    /// <param name="text">크기와 UTF-8 검사를 마친 원문이다.</param>
    private ModPackageResult Run(string text)
    {
        ModPackageResult result = ModPackageResult.Failure("scriptError", "모드 패키지 검증 스레드 실패");
        var worker = new Thread(() => result = ValidateOnWorker(text), WorkerStackBytes) { IsBackground = true, Name = "Netstorm mod package" };
        worker.Start();
        worker.Join();
        return result;
    }

    /// <summary>새 엔진에 신뢰 모듈만 적재하고 원문을 JSON 문자열로 넘긴다.</summary>
    private ModPackageResult ValidateOnWorker(string text)
    {
        try
        {
            // 문자열로 감싸면 제어 문자 하나가 최대 6바이트로 늘어나므로 그만큼 입출력 한도를 넓힌다.
            using var engine = new ScriptEngine(new ScriptEngineLimits(StackBytes: ParserStackBytes, JsonBytes: ModContract.MaxPackageBytes * 6 + 2));
            ScriptModule[] modules =
            [
                new("host/mod-api.js", ModTrustedSources.TextEncoder + sources.Api),
                new("host/mod-package.js", sources.Package),
                new("host/acorn.js", sources.Parser),
                new("host/validate.js", "import {readModPackage} from './mod-package.js'; import {parse} from './acorn.js'; export default text => readModPackage(text, {parse});"),
            ];
            ScriptEvaluation result = engine.Load(modules, "host/validate.js", ((ModJson)text).Dump());
            if (!result.Succeeded)
            {
                string code = result.TimeLimitReached ? "timeLimit" : result.MemoryLimitReached ? "quotaExceeded" : result.Code;
                return ModPackageResult.Failure(ModContract.ErrorCodes.Contains(code) ? code : "invalidPackage", result.Text);
            }
            ModJson? package = ModJson.Parse(result.Text);
            return package is { IsObject: true } ? new ModPackageResult(true, package, result.Text, "", "") : ModPackageResult.Failure("invalidPackage", "검증기 출력 JSON 오류");
        }
        catch (Exception error) when (error is InvalidOperationException or DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            return ModPackageResult.Failure("scriptError", error.Message);
        }
    }
}
