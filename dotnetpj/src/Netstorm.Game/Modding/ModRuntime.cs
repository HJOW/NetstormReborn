// 모드 하나를 미션 한 번 동안 실행하는 수명이다. 게임 객체 대신 JSON 사본만 주고받는다.
namespace Netstorm.Client.Host.Modding;

/// <summary>등록 또는 사건 한 번의 결과다. 실패한 사건의 명령과 로그는 남기지 않는다.</summary>
/// <param name="Succeeded">예외와 한도 초과 없이 출력 검사까지 마쳤는지다.</param><param name="Output">성공 시 <c>{eventSequence, commands, logs}</c>다.</param>
/// <param name="Code">실패의 공통 오류 코드다.</param><param name="Message">오류 문맥과 JS 스택이다.</param>
public sealed record ModExecution(bool Succeeded, ModJson Output, string Code, string Message);

/// <summary>
/// 공통 API를 모드마다 따로 만든 QuickJS에서 실행한다. 사용 순서: 생성 → <see cref="Register"/> 한 번 → <see cref="Dispatch"/> 여러 번 → <see cref="Dispose"/>.
/// 미션마다 새 객체를 만든다. 오류가 나면 이 모드만 반납하고 다른 모드에는 영향을 주지 않는다.
/// </summary>
/// <remarks>2026-12-25 MOD-2b·3b(2.454)에서 cpppj <c>platform/ModRuntime</c>을 옮겼다.</remarks>
public sealed class ModRuntime : IDisposable
{
    /// <summary>모드 식별자다.</summary>
    private readonly string _id;
    /// <summary>미션 시작 때의 게임 난수 값 사본이다. 게임 난수를 소비하지 않는다.</summary>
    private readonly uint _seed;
    /// <summary>배포에서 읽은 신뢰 원문이다. 등록 뒤에는 놓는다.</summary>
    private ModTrustedSources? _trusted;
    /// <summary>미션 동안 고정한 모드 모듈이다. 등록 뒤에는 놓는다.</summary>
    private IReadOnlyList<ScriptModule> _modules;
    /// <summary>모드 진입 모듈의 상대 경로다.</summary>
    private readonly string _entry;
    /// <summary>이 모드만의 엔진이다.</summary>
    private ScriptEngine? _engine;
    /// <summary>등록을 이미 시도했는지다.</summary>
    private bool _registered;

    /// <summary>원문을 보관만 하고 실행하지 않는다.</summary>
    /// <param name="id">모드 id다.</param><param name="sessionSeed">미션 시작 난수 값이다.</param><param name="trusted">신뢰 원문이다.</param><param name="modules">검증한 모듈이다.</param><param name="entry">진입 모듈이다.</param>
    public ModRuntime(string id, uint sessionSeed, ModTrustedSources trusted, IReadOnlyList<ScriptModule> modules, string entry)
    {
        _id = id; _seed = sessionSeed; _trusted = trusted; _modules = modules; _entry = entry;
    }

    /// <summary>검증을 통과했고 그 뒤 바뀌지 않은 패키지로만 실행기를 만든다. 아직 실행하지 않는다.</summary>
    /// <param name="package">검증 결과다.</param><param name="sessionSeed">미션 시작 난수 값이다.</param><param name="trusted">신뢰 원문이다.</param>
    /// <exception cref="ArgumentException">검증하지 않았거나 내용이 달라졌다.</exception>
    public static ModRuntime FromPackage(ModPackageResult package, uint sessionSeed, ModTrustedSources trusted)
    {
        ModJson? normalized = package.Succeeded ? ModJson.Parse(package.Normalized) : null;
        if (normalized is null || normalized.Dump() != package.Package.Dump()) throw new ArgumentException("실행할 모드 패키지의 검증 결과가 없거나 변경되었습니다.", nameof(package));
        ModJson manifest = normalized["manifest"];
        return new ModRuntime(manifest["id"].AsString(), sessionSeed, trusted, [.. normalized["modules"].Members.Select(item => new ScriptModule(item.Key, item.Value.AsString()))], manifest["entry"].AsString());
    }

    /// <summary>모드 id다.</summary>
    public string Id => _id;
    /// <summary>반납했거나 실패해 더는 실행하지 않는지다.</summary>
    public bool Disabled { get; private set; }
    /// <summary>현재 JS 힙 사용량이다. 반납 뒤에는 0이다.</summary>
    public long MemoryUsedBytes => _engine?.MemoryUsedBytes ?? 0;
    /// <summary>마지막 실패다. 실패한 적이 없으면 null이다.</summary>
    public ModExecution? LastFailure { get; private set; }

    /// <summary>모듈을 평가하고 default 함수로 등록한다. 둘을 합쳐 시간 한도 하나를 쓴다.</summary>
    public ModExecution Register()
    {
        if (Disabled) return Ended();
        if (_registered) return Fail("invalidArgument", "모드 엔트리는 한 번만 등록할 수 있습니다.");
        _registered = true;
        try
        {
            ModTrustedSources trusted = _trusted!;
            List<ScriptModule> modules =
            [
                .. _modules,
                new("netstorm:math", trusted.Math),
                new("netstorm:environment", "import {createModMath} from 'netstorm:math';\n" + ModTrustedSources.TextEncoder + ModTrustedSources.Isolation),
                new("netstorm:api", trusted.Api),
                // 환경을 먼저 가져와 모드 모듈보다 앞서 전역을 줄이고 고정한다.
                new("netstorm:entry", "import { withModLog } from 'netstorm:environment';\nimport { ModRuntime } from 'netstorm:api';\nimport registerMod from " + ((ModJson)_entry).Dump() + ";\n" + ModTrustedSources.Bridge),
            ];
            _engine = new ScriptEngine();
            ScriptEvaluation result = _engine.Load(modules, "netstorm:entry", ModJson.Object().Set("op", "register").Set("modId", _id).Set("sessionSeed", _seed).Dump());
            _trusted = null; _modules = [];
            return Finish(result);
        }
        catch (Exception error) when (error is InvalidOperationException or DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            return Fail("scriptError", error.Message);
        }
    }

    /// <summary>사건 하나와 조회 사본을 넘긴다. sessionEnd 뒤에는 바로 반납한다.</summary>
    /// <param name="gameEvent">공통 사건이다.</param><param name="snapshot">state·players·selection 사본이다.</param>
    public ModExecution Dispatch(ModJson gameEvent, ModJson snapshot)
    {
        if (Disabled) return Ended();
        if (_engine is null) return Fail("invalidArgument", "모드를 먼저 등록해야 합니다.");
        ModExecution result = Finish(_engine.Invoke(ModJson.Object().Set("op", "dispatch").Set("event", gameEvent).Set("snapshot", snapshot).Dump()));
        if (gameEvent["name"].AsString() == "sessionEnd") Dispose();
        return result;
    }

    /// <summary>엔진 결과의 형식과 개수를 확인하고 성공한 로그를 7차 기록에 남긴다.</summary>
    private ModExecution Finish(ScriptEvaluation result)
    {
        if (!result.Succeeded || result.MemoryLimitReached || result.TimeLimitReached)
        {
            string code = result.TimeLimitReached ? "timeLimit" : result.MemoryLimitReached ? "quotaExceeded" : result.Code;
            return Fail(ModContract.ErrorCodes.Contains(code) ? code : "scriptError", result.Text);
        }
        ModJson? output = ModJson.ParseScript(result.Text);
        if (output is null || !output["commands"].IsArray || !output["logs"].IsArray) return Fail("scriptError", "모드 출력 JSON 형식 오류");
        IReadOnlyList<ModJson> logs = output["logs"].Items;
        if (output["commands"].Items.Count > ModContract.MaxCommandsPerEvent || logs.Count > ModContract.MaxLogsPerEvent) return Fail("quotaExceeded", "모드 출력 개수 한도 초과");
        if (logs.Any(log => !log["text"].IsString || log["level"].AsString() is not ("info" or "warn" or "error"))) return Fail("scriptError", "모드 로그 출력 형식 오류");
        // 모든 로그의 형식을 확인한 뒤 모드 id와 사건 번호를 붙여 순서대로 남긴다.
        foreach (ModJson log in logs)
        {
            LogLevel level = log["level"].AsString() switch { "info" => LogLevel.Info, "warn" => LogLevel.Warning, _ => LogLevel.Error };
            ErrorLog.Record(level, $"mod {_id} event={output["eventSequence"].AsInt()}", ModText.EscapeSurrogates(log["text"].AsString()));
        }
        return new ModExecution(true, output, "", "");
    }

    /// <summary>오류를 기록하고 이 모드의 엔진과 구독을 모두 반납한다.</summary>
    private ModExecution Fail(string code, string message)
    {
        LastFailure = new ModExecution(false, new ModJson(), code, ModText.EscapeSurrogates(message));
        Dispose();
        ErrorLog.Record(LogLevel.Error, "mod " + _id, LastFailure.Code + ": " + LastFailure.Message);
        return LastFailure;
    }

    /// <summary>끝난 실행기를 부른 결과다. 새 실패로 기록하지 않는다.</summary>
    private static ModExecution Ended() => new(false, new ModJson(), "disposed", "모드 실행 수명이 끝났습니다.");

    /// <summary>엔진·구독·모드 난수를 함께 반납한다. 여러 번 불러도 된다.</summary>
    public void Dispose()
    {
        Disabled = true;
        _engine?.Dispose(); _engine = null;
        _modules = []; _trusted = null;
    }
}
