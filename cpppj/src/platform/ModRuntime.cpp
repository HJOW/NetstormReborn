// WB 순수 API를 수정하지 않고 같은 메모리 모듈 그래프에 연결한다. QuickJS 원시 핸들은 ScriptEngine 밖에 나오지 않는다.
#include "platform/ModRuntime.h"
#include "platform/ScriptJson.h" // JS의 짝 없는 코드 단위를 출력/로그 경계에서 보존한다.
#include "platform/ModContract.h"
#include "platform/ModPrelude.h"
#include "platform/ModIsolation.h"
#include "platform/ErrorLog.h"
#include <algorithm>
#include <exception>
#include <stdexcept>

namespace netstorm::platform::modding { // 실제 Session/파일 기능을 소유하지 않는 독립 실행 계층이다.
namespace { // 신뢰 실행기 모듈과 UTF-8 변환 보조 원문이다.
// 호스트만 알고 있는 진입 모듈 이름이다. 콜론이 있는 이름은 공통 패키지 경로에 들어갈 수 없다.
constexpr std::string_view kBridgeEntry = "netstorm:entry";
// 공개 API 원문과 호스트 준비를 실행하는 모듈 이름이다.
constexpr std::string_view kApiModule = "netstorm:api";
}

// 원문을 보관할 뿐 실행하지 않는다. 실제 모듈 평가는 Register에서 한 번 일어난다.
ModRuntime::ModRuntime(std::string id, std::uint32_t sessionSeed, ModRuntimeSources trustedSources, std::vector<ScriptModuleSource> modules, std::string entry)
    : id_(std::move(id)), seed_(sessionSeed), trustedSources_(std::move(trustedSources)), modules_(std::move(modules)), entry_(std::move(entry)) {}

// 엔진/context가 살아 있는 동안에만 구독이 존재한다.
ModRuntime::~ModRuntime() { Dispose(); }

// 모드별 한도와 독립 모듈을 만들고 같은 WB ModRuntime의 register를 호출한다.
ModExecution ModRuntime::Register() {
    if (disabled_) return {false, {}, "disposed", "모드 실행 수명이 끝났습니다."};
    if (registered_) return Fail("invalidArgument", "모드 엔트리는 한 번만 등록할 수 있습니다.");
    registered_ = true;
    try {
        auto sources = std::move(modules_);
        sources.push_back({"netstorm:math", trustedSources_.math});
        sources.push_back({"netstorm:environment", "import {createModMath} from 'netstorm:math';\n" + std::string(kTextEncoderPrelude) + std::string(kModIsolationSource)});
        sources.push_back({std::string(kApiModule), trustedSources_.api});
        // 신뢰 bridge만 실제 runtime을 보유하고 guest에게는 동결된 공개 API만 전달한다.
        const std::string bridge = "import { withModLog } from 'netstorm:environment';\nimport { ModRuntime } from 'netstorm:api';\nimport registerMod from " + Json(entry_).Dump() + R"JS(;
// 이 모드 인스턴스의 구독/사본/독립 RNG를 호스트 closure 안에 보관한다.
let runtime = null;
// 현재 공개 log 함수도 호스트 closure 안에서만 보관한다.
let log = null;
// C++ Json의 키 정렬을 공개 레코드의 계약 순서로 되돌린다. 미지정 필드도 보존해 원래 검증이 거절하게 한다.
function ordered(value, names) {
    if (value === null || typeof value !== 'object' || Array.isArray(value)) return value;
    const result = Object.create(null);
    // 계약 필드의 누락을 메우지 않고 실제 있는 값만 옮긴다.
    for (const name of names) if (Object.hasOwn(value, name)) result[name] = value[name];
    // 부정한 추가 필드를 지워 검증을 우회하지 않는다.
    for (const name of Object.keys(value)) if (!Object.hasOwn(result, name)) result[name] = value[name];
    return result;
}
// 공개 조회 레코드의 JSON.stringify 순서를 WB의 실제 사본 생성 순서와 맞춘다.
function orderedSnapshot(input) {
    const result = ordered(input, ['state', 'players', 'selection']);
    if (result === null || typeof result !== 'object' || Array.isArray(result)) return result;
    if (Object.hasOwn(result, 'state')) {
        result.state = ordered(result.state, ['sessionId', 'mission', 'gameSeconds', 'localOwner', 'paused', 'logicalSize', 'mapRect']);
        if (result.state !== null && typeof result.state === 'object' && !Array.isArray(result.state)) {
            if (Object.hasOwn(result.state, 'logicalSize')) result.state.logicalSize = ordered(result.state.logicalSize, ['width', 'height']);
            if (Object.hasOwn(result.state, 'mapRect')) result.state.mapRect = ordered(result.state.mapRect, ['left', 'top', 'right', 'bottom']);
        }
    }
    if (Array.isArray(result.players)) result.players = result.players.map(player => ordered(player, ['owner', 'stormPower', 'allies']));
    if (Object.hasOwn(result, 'selection')) result.selection = ordered(result.selection, ['typeId', 'owner', 'health']);
    return result;
}
// 명령 결과의 원래 요청 번호·상태 필드 순서를 보존한다.
function orderedEvent(input) {
    const result = ordered(input, ['name', 'sequence', 'sessionId', 'mission', 'gameSeconds', 'results', 'reason']);
    if (result !== null && typeof result === 'object' && Array.isArray(result.results)) result.results = result.results.map(item => ordered(item, ['eventSequence', 'commandId', 'status', 'code']));
    return result;
}
// C++이 보관한 함수다. guest 전역에는 이름/참조를 내보내지 않는다.
export default function invoke(request) {
    if (request.op === 'register') {
        runtime = new ModRuntime({ modId: request.modId, sessionSeed: request.sessionSeed });
        return runtime.register(api => { log = api.log; return withModLog(log, () => registerMod(api)); });
    }
    if (request.op === 'dispatch' && runtime) return withModLog(log, () => runtime.dispatch(orderedEvent(request.event), orderedSnapshot(request.snapshot)));
    throw new Error('모드 실행 요청 순서 오류');
}
)JS";
        sources.push_back({std::string(kBridgeEntry), bridge});
        engine_ = std::make_unique<ScriptEngine>(ScriptEngineLimits{kQuickJsMemoryBytes, kQuickJsStackBytes, kTimeLimitMilliseconds});
        const auto request = Json::MakeObject().Set("op", "register").Set("modId", id_).Set("sessionSeed", seed_);
        auto result = engine_->LoadSynchronousModules(sources, kBridgeEntry, request.Dump());
        trustedSources_ = {}; modules_.clear();
        return Finish(std::move(result));
    } catch (const std::exception& error) { return Fail("scriptError", error.what()); }
}

// 현재 사건과 조회 사본은 JSON을 거쳐 엔진에 들어가므로 C++ 원본 참조를 공유하지 않는다.
ModExecution ModRuntime::Dispatch(const Json& event, const Json& snapshot) {
    if (disabled_) return {false, {}, "disposed", "모드 실행 수명이 끝났습니다."};
    if (!engine_) return Fail("invalidArgument", "모드를 먼저 등록해야 합니다.");
    try {
        const auto request = Json::MakeObject().Set("op", "dispatch").Set("event", event).Set("snapshot", snapshot);
        auto result = Finish(engine_->InvokeSynchronousJson(request.Dump()));
        if (event["name"].AsString() == "sessionEnd") Dispose();
        return result;
    } catch (const std::exception& error) { return Fail("scriptError", error.what()); }
}

// 실패 출력은 비우고 runtime/context를 반납한다. 다른 모드의 엔진에는 접근하지 않는다.
ModExecution ModRuntime::Finish(ScriptEvaluation result) {
    if (!result.succeeded || result.memoryLimitReached || result.timeLimitReached) {
        std::string code = result.timeLimitReached ? "timeLimit" : result.memoryLimitReached ? "quotaExceeded" : result.errorCode;
        if (std::find(kErrorCodes.begin(), kErrorCodes.end(), code) == kErrorCodes.end()) code = "scriptError";
        return Fail(std::move(code), std::move(result.text));
    }
    const auto json = ParseScriptJson(result.text);
    if (!json || !json->IsObject() || !(*json)["commands"].IsArray() || !(*json)["logs"].IsArray()) return Fail("scriptError", "모드 출력 JSON 형식 오류");
    if ((*json)["commands"].Items().size() > kMaxCommandsPerEvent || (*json)["logs"].Items().size() > kMaxLogsPerEvent) return Fail("quotaExceeded", "모드 출력 개수 한도 초과");
    // 실패 사건의 로그는 이 지점까지 오지 않는다. 성공한 로그만7차 장치에 전달한다.
    for (const auto& item : (*json)["logs"].Items()) {
        const auto level = item["level"].AsString();
        if (!item["text"].IsString() || (level != "info" && level != "warn" && level != "error")) return Fail("scriptError", "모드 로그 출력 형식 오류");
    }
    // 모든 로그의 형식을 확인한 뒤 순서대로 id/사건 번호와 함께 기록한다.
    for (const auto& item : (*json)["logs"].Items()) {
        const auto level = item["level"].AsString();
        ErrorLog::Record(level == "info" ? LogLevel::kInfo : level == "warn" ? LogLevel::kWarning : LogLevel::kError,
            "mod " + id_ + " event=" + std::to_string((*json)["eventSequence"].AsInt()), EscapeScriptSurrogates(item["text"].AsString()));
    }
    return {true, *json, {}, {}};
}

// 같은 id/미션 실행의 진단만 보관하며 저장소 변경은 관리 계층에 맡긴다.
ModExecution ModRuntime::Fail(std::string code, std::string message) {
    lastFailure_ = {false, {}, std::move(code), EscapeScriptSurrogates(message)};
    Dispose();
    ErrorLog::Record(LogLevel::kError, "mod " + id_, lastFailure_.code + ": " + lastFailure_.message);
    return lastFailure_;
}

// 독립 난수·구독·JS 참조는 runtime 파괴와 함께 반납된다. 재시작은 새 객체로만 한다.
void ModRuntime::Dispose() { disabled_ = true; engine_.reset(); modules_.clear(); trustedSources_ = {}; }
// 실패/종료 여부를 UI/Session 관리자가 읽는다.
bool ModRuntime::Disabled() const { return disabled_; }
// 해제 뒤0을 돌려 반복 미션 전환의 자원 반납을 검사할 수 있다.
std::size_t ModRuntime::MemoryUsedBytes() const { return engine_ ? engine_->MemoryUsedBytes() : 0; }
// 이미 비활성화된 실행의 오류 사본을 읽는다.
const ModExecution& ModRuntime::LastFailure() const { return lastFailure_; }

// 검증 뒤 사본이 바뀌지 않았는지도 확인해 같은 미션 패키지의 정적 소스만 로더에 넘긴다.
std::unique_ptr<ModRuntime> CreateValidatedModRuntime(const ModPackageResult& package, std::uint32_t sessionSeed, ModRuntimeSources trustedSources) {
    const auto normalized = Json::Parse(package.normalized);
    if (!package.succeeded || !normalized || normalized->Dump() != package.package.Dump()) throw std::invalid_argument("실행할 모드 패키지의 검증 결과가 없거나 변경되었습니다.");
    const auto& manifest = (*normalized)["manifest"];
    std::vector<ScriptModuleSource> modules;
    // 실제 파일을 다시 읽지 않고 검증할 때 고정한 원문만 복사한다.
    for (const auto& [name, source] : (*normalized)["modules"].Members()) modules.push_back({name, source.AsString()});
    return std::make_unique<ModRuntime>(manifest["id"].AsString(), sessionSeed, std::move(trustedSources), std::move(modules), manifest["entry"].AsString());
}
} // namespace netstorm::platform::modding
