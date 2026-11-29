// 실제 WB 순수 API/공통 패키지를 QuickJS에서 실행해 수명·격리·자원 한도와 오류 반납을 검사한다.
#include "TestSupport.h"
#include "platform/ModRuntime.h"
#include "platform/ScriptJson.h" // 독립 WB 결과의 UTF-16 로그를 값 그대로 읽는다.
#include "platform/ModContract.h"
#include "platform/ErrorLog.h"
#include <chrono>
#include <fstream>
#include <filesystem>
#include <iterator>
#include <memory>
#include <string>

namespace { // 파일 읽기는 검사 호스트만 수행하며 모드에는 파일 기능을 제공하지 않는다.
using netstorm::platform::Json; // 같은 제품 JSON 값으로 입력/출력을 비교한다.
using netstorm::platform::ScriptModuleSource; // 메모리 안 ES 모듈 원문이다.
using netstorm::platform::modding::ModRuntime; // 제품과 같은 모드별 실행기를 사용한다.
// 원문을 바이너리로 읽어 WB 코드와 공통 fixture를 바꾸지 않는다.
std::string ReadText(const std::filesystem::path& path) {
    std::ifstream input(path, std::ios::binary);
    CHECK(input.good());
    return {std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>()};
}
// JSON 자료의 문법 실패를 검사 실패로 남긴다.
Json ReadFixture(const char* name) {
    const auto json = Json::Parse(ReadText(std::string(NETSTORM_MOD_RUNTIME_ROOT) + "/shared/modding/v0/conformance/" + name));
    CHECK(json.has_value());
    return json.value_or(Json{});
}
// API는 WB 기준 구현 원문 그대로다. 검사가 이를 복제하거나 문자열 치환하지 않는다.
netstorm::platform::modding::ModRuntimeSources TrustedSources() {
    const auto root = std::string(NETSTORM_MOD_RUNTIME_ROOT) + "/cpppj/assets/modding/v0/";
    return {ReadText(root + "mod-api.js"), ReadText(root + "mod-math.js")};
}
// 작은 모드도 실제 모듈 평가/default 등록/공통 구독을 거친다.
std::unique_ptr<ModRuntime> Runtime(std::string source, std::string id = "test.mod") {
    return std::make_unique<ModRuntime>(std::move(id), 1, TrustedSources(), std::vector<ScriptModuleSource>{{"main.js", std::move(source)}}, "main.js");
}
// 공통 첫 미션 경계를 별도 상태 주입 없이 같은 정규화 입력으로 공급한다.
Json FirstCase() { return ReadFixture("core-trace.json")["cases"].Items().front(); }
// 등록/사건 결과가 실패하면 실제 오류를 검사 출력에 남긴다.
void CheckSuccess(const netstorm::platform::modding::ModExecution& result) {
    if (!result.succeeded) netstorm::test::ReportFailure(__FILE__, __LINE__, (result.code + ": " + result.message).c_str());
}
}

// 공통 패키지/5경계 출력이 WB 기준 JSON과 일치한다. 실제 Session 결선 검증과 구별한다.
TEST_CASE(ModRuntime_CommonPackageAndFiveBoundariesMatchWebReference) {
    const auto package = ReadFixture("core-probe.nsmod.json"), trace = ReadFixture("core-trace.json");
    std::vector<ScriptModuleSource> modules;
    // 패키지의 모든 원문을 이름/내용 그대로 공급한다.
    for (const auto& [name, source] : package["modules"].Members()) modules.push_back({name, source.AsString()});
    ModRuntime runtime(package["manifest"]["id"].AsString(), static_cast<std::uint32_t>(trace["sessionSeed"].AsInt()), TrustedSources(), std::move(modules), package["manifest"]["entry"].AsString());
    const auto registered = runtime.Register();
    CheckSuccess(registered);
    CHECK(registered.output.Dump() == trace["registration"].Dump());
    CHECK(trace["cases"].Items().size() == trace["expected"].Items().size());
    // 사건/배열과 로그 문자열 순서도 WB 원문 기대값에 대조한다.
    for (std::size_t index = 0; index < trace["cases"].Items().size(); ++index) {
        const auto& item = trace["cases"].Items()[index];
        const auto result = runtime.Dispatch(item["event"], item["snapshot"]);
        CheckSuccess(result);
        if (result.output.Dump() != trace["expected"].Items()[index].Dump()) {
            std::printf("actual: %s\nexpected: %s\n", result.output.Dump().c_str(), trace["expected"].Items()[index].Dump().c_str());
            CHECK(false);
        }
    }
    CHECK(runtime.Disabled() && runtime.MemoryUsedBytes() == 0);
}

// 속성 순서 정렬이 부정한 추가 필드까지 지워서 검증을 우회해서는 안 된다.
TEST_CASE(ModRuntime_RecordOrderingPreservesInvalidFieldsForValidation) {
    auto runtime = Runtime("export default ns => {}; ");
    CheckSuccess(runtime->Register());
    const auto item = FirstCase();
    auto snapshot = item["snapshot"];
    auto state = snapshot["state"];
    state.Set("unexpected", true); snapshot.Set("state", state);
    const auto result = runtime->Dispatch(item["event"], snapshot);
    CHECK(!result.succeeded && result.code == "invalidArgument" && runtime->Disabled());
}

// 두 runtime의 전역 상태는 섞이지 않으며 새 미션은 같은 최초 seed/RNG에서 시작한다.
TEST_CASE(ModRuntime_ContextsAndFreshMissionRandomAreIndependent) {
    const std::string source = "let counter = 1; export default ns => { ns.log('info', String(counter++) + ':' + ns.randomInt(1000000)); ns.on('sessionStart', () => ns.log('info', String(ns.randomInt(1000000)))); };";
    auto first = Runtime(source), second = Runtime(source);
    const auto a = first->Register(), b = second->Register();
    CheckSuccess(a); CheckSuccess(b);
    CHECK(a.output.Dump() == b.output.Dump());
    const auto item = FirstCase();
    const auto aEvent = first->Dispatch(item["event"], item["snapshot"]), bEvent = second->Dispatch(item["event"], item["snapshot"]);
    CheckSuccess(aEvent); CheckSuccess(bEvent);
    CHECK(aEvent.output.Dump() == bEvent.output.Dump());
    first->Dispose();
    CHECK(first->Disabled() && first->MemoryUsedBytes() == 0);
    auto next = Runtime(source);
    CHECK(next->Register().output.Dump() == a.output.Dump());
    CHECK(next->Dispatch(item["event"], item["snapshot"]).output.Dump() == aEvent.output.Dump());
}

// 반복 미션마다 구독/난수/전역/엔진을 새로 만들고 완전히 반납한다.
TEST_CASE(ModRuntime_RepeatedMissionCreationAndRelease) {
    const auto item = FirstCase();
    std::string expected;
    // 50개 미션에서 같은 입력을 주며 이전 구독이나 난수 상태가 누적되지 않는지 확인한다.
    for (int round = 0; round < 50; ++round) {
        auto runtime = Runtime("export default ns => ns.on('sessionStart', () => ns.log('info', String(ns.randomInt(999))));");
        CheckSuccess(runtime->Register());
        const auto result = runtime->Dispatch(item["event"], item["snapshot"]);
        CheckSuccess(result);
        if (round == 0) expected = result.output.Dump();
        CHECK(result.output.Dump() == expected);
        CHECK(runtime->MemoryUsedBytes() > 0 && runtime->MemoryUsedBytes() <= netstorm::platform::modding::kQuickJsMemoryBytes);
        runtime->Dispose(); runtime->Dispose();
        CHECK(runtime->MemoryUsedBytes() == 0 && runtime->Disabled());
        CHECK(runtime->Dispatch(item["event"], item["snapshot"]).code == "disposed");
    }
}

// 오류 사건의 아직 반영하지 않은 명령/로그를 버리고 다른 모드는 계속 실행한다.
TEST_CASE(ModRuntime_ThrowDiscardsPendingOutputAndOnlyFailedMod) {
    auto bad = Runtime("export default ns => ns.on('sessionStart', () => { ns.commands.selectPriest(); ns.log('info','discard'); throw new Error('event failed'); });", "bad.mod");
    auto good = Runtime("export default ns => ns.on('sessionStart', () => ns.commands.selectPriest());", "good.mod");
    CheckSuccess(bad->Register()); CheckSuccess(good->Register());
    const auto item = FirstCase();
    const auto failed = bad->Dispatch(item["event"], item["snapshot"]);
    CHECK(!failed.succeeded && failed.code == "scriptError" && failed.output.IsNull());
    CHECK(failed.message.find("event failed") != std::string::npos);
    CHECK(bad->Disabled() && bad->MemoryUsedBytes() == 0);
    const auto success = good->Dispatch(item["event"], item["snapshot"]);
    CheckSuccess(success);
    CHECK(!good->Disabled() && success.output["commands"].Items().size() == 1);
}

// 모듈 초기화·등록·문법 오류 모두 엔진을 반납하며 새 인스턴스는 계속 사용할 수 있다.
TEST_CASE(ModRuntime_RegistrationAndModuleErrorsReleaseRuntime) {
    // 각각 다른 초기화 경계를 실패시킨다.
    for (const std::string source : {"throw new Error('module failed'); export default ns => {};", "export default ns => { throw new Error('register failed'); };", "export default => ;", "export default 42;"}) {
        auto runtime = Runtime(source);
        const auto result = runtime->Register();
        CHECK(!result.succeeded && runtime->Disabled() && runtime->MemoryUsedBytes() == 0);
    }
    auto alive = Runtime("export default ns => ns.log('info','alive');");
    CheckSuccess(alive->Register());
}

// 생성만 한 실행기를 반납하면 사용자 원문이 실행되지 않는다.
TEST_CASE(ModRuntime_DisposeBeforeRegistrationDoesNotExecuteEntry) {
    auto runtime = Runtime("for (;;) {} export default ns => {}; ");
    runtime->Dispose();
    CHECK(runtime->Register().code == "disposed" && runtime->MemoryUsedBytes() == 0);
}

// 메모리 부족을 JS가 잡더라도 실제 할당 거절 사실로 해당 모드를 종료한다.
TEST_CASE(ModRuntime_HardMemoryLimitCannotBeSwallowed) {
    auto runtime = Runtime("export default ns => { try { const all=[]; for (;;) all.push(new Array(4096).fill(7)); } catch (_) {} }; ");
    const auto result = runtime->Register();
    CHECK(!result.succeeded && result.code == "quotaExceeded" && result.output.IsNull());
    CHECK(runtime->Disabled() && runtime->MemoryUsedBytes() == 0);
}

// JS 스택 한도는 게임 스레드 스택을 넘기 전에 재귀를 끊고 엔진을 반납한다.
TEST_CASE(ModRuntime_HardStackLimitReleasesRuntime) {
    auto runtime = Runtime("function recurse(n) { return recurse(n+1)+1; } export default ns => recurse(0);");
    const auto result = runtime->Register();
    CHECK(!result.succeeded && result.message.find("call stack") != std::string::npos);
    CHECK(runtime->Disabled() && runtime->MemoryUsedBytes() == 0);
}

// 실제1000ms 제한은 등록과 모듈 초기화 전체에 적용된다. 임의 시간 한도 확대를 하지 않는다.
TEST_CASE(ModRuntime_RegistrationAndModuleInitializationTimeLimits) {
    // 모듈 평가와 default 등록의 서로 다른 무한 실행 경계를 확인한다.
    for (const std::string source : {"for (;;) {} export default ns => {};", "export default ns => { for (;;) {} };"}) {
        auto runtime = Runtime(source);
        const auto started = std::chrono::steady_clock::now();
        const auto result = runtime->Register();
        CHECK(!result.succeeded && result.code == "timeLimit");
        CHECK(std::chrono::steady_clock::now() - started < std::chrono::seconds(8));
        CHECK(runtime->Disabled() && runtime->MemoryUsedBytes() == 0);
    }
}

// 사건의 무한 실행도 같은 제한으로 종료되고 다른 모드의 호출은 계속된다.
TEST_CASE(ModRuntime_EventTimeLimitPreservesOtherRuntime) {
    auto bad = Runtime("export default ns => ns.on('sessionStart', () => { for (;;) {} });", "bad.mod");
    auto good = Runtime("export default ns => ns.on('sessionStart', () => ns.log('info','alive'));", "good.mod");
    CheckSuccess(bad->Register()); CheckSuccess(good->Register());
    const auto item = FirstCase();
    const auto result = bad->Dispatch(item["event"], item["snapshot"]);
    CHECK(!result.succeeded && result.code == "timeLimit" && bad->MemoryUsedBytes() == 0);
    CheckSuccess(good->Dispatch(item["event"], item["snapshot"]));
}

// 반환 thenable과 숨은 Promise 작업을 이어 실행하지 않는다.
TEST_CASE(ModRuntime_RejectsThenablesAndPendingJobs) {
    // 명시 반환과 반환 없는 예약 작업 양쪽을 실패시키며 guest 작업을 drain하지 않는다.
    for (const std::string source : {"export default ns => ({then(){}});", "export default ns => Promise.resolve();", "export default ns => { Promise.resolve().then(() => { for (;;) {} }); };"}) {
        auto runtime = Runtime(source);
        const auto result = runtime->Register();
        CHECK(!result.succeeded && runtime->Disabled() && runtime->MemoryUsedBytes() == 0);
    }
}

// 동기 ES 모듈 순환은 엔진이 본래 정적 연결 의미로 처리한다.
TEST_CASE(ModRuntime_SynchronousModuleCyclesUseNativeModuleSemantics) {
    std::vector<ScriptModuleSource> modules{
        {"main.js", "import {value} from './sub/value.js'; export const base = 3; export default ns => ns.log('info',String(value()));"},
        {"sub/value.js", "import {base} from '../main.js'; export function value() { return base + 4; }"}
    };
    ModRuntime runtime("cycle.mod", 1, TrustedSources(), std::move(modules), "main.js");
    const auto result = runtime.Register();
    CheckSuccess(result);
    CHECK(result.output["logs"].Items().size() == 1 && result.output["logs"].Items().front()["text"].AsString() == "7");
}

// 시계·비동기·호스트 기능이 이름이나 다른 표준 전역으로 노출되지 않는다.
TEST_CASE(ModRuntime_MinimalGlobalsAndRandomAreBlocked) {
    auto runtime = Runtime("export default ns => { const names=['Date','performance','Promise','setTimeout','queueMicrotask','crypto','eval','Function','WebAssembly','Atomics','SharedArrayBuffer','WeakRef','FinalizationRegistry','Worker','fetch','std','os','process','require']; ns.log('info',String(names.every(name => typeof globalThis[name] === 'undefined'))); try { Math.random(); } catch(error) { ns.log('info',error.code); } };");
    const auto result = runtime->Register(); CheckSuccess(result);
    CHECK(result.output["logs"].Items().size() == 2);
    CHECK(result.output["logs"].Items()[0]["text"].AsString() == "true");
    CHECK(result.output["logs"].Items()[1]["text"].AsString() == "permissionDenied");
}

// Function 이름을 지우는 것뿐 아니라 함수/제너레이터/비동기 생성자 체인도 실제로 컴파일을 거절한다.
TEST_CASE(ModRuntime_FunctionConstructorRecoveryCannotCompile) {
    // 비동기 구문은 공개 패키지에서 먼저 거절되지만 실행기 자체의 우회 생성자도 별도로 검사한다.
    for (const std::string expression : {"(()=>{}).constructor", "Object.constructor", "(function*(){}).constructor", "Object.getPrototypeOf(async function(){}).constructor", "Object.getPrototypeOf(async function*(){}).constructor", "Reflect.get(Array,'constructor').constructor"}) {
        auto runtime = Runtime("export default ns => { try { const constructor = " + expression + "; constructor('return 123')(); ns.log('info','escaped'); } catch(error) { ns.log('info', error.code); } };");
        const auto result = runtime->Register(); CheckSuccess(result);
        CHECK(result.output["logs"].Items().size() == 1 && result.output["logs"].Items().front()["text"].AsString() == "permissionDenied");
    }
}

// guest가 원래 공통 API가 쓰는 내장 객체/프로토타입을 바꾸지 못한다.
TEST_CASE(ModRuntime_IntrinsicsAndGlobalObjectAreFrozen) {
    // Function 전역은 의도적으로 없으므로 실제 함수 프로토타입을 통해 고정 상태를 조회한다.
    auto runtime = Runtime("export default ns => { ns.log('info', String(Object.isFrozen(globalThis) && Object.isFrozen(Object.prototype) && Object.isFrozen(Array.prototype) && Object.isFrozen(Object.getPrototypeOf(()=>{})) && Object.isFrozen(Math) && Object.isFrozen(console))); try { Object.prototype.polluted = 1; } catch (_) {} try { JSON.stringify = () => 'forged'; } catch (_) {} ns.log('info',JSON.stringify({polluted:Object.hasOwn(Object.prototype,'polluted')})); };");
    const auto result = runtime->Register(); CheckSuccess(result);
    CHECK(result.output["logs"].Items().size() == 2);
    CHECK(result.output["logs"].Items()[0]["text"].AsString() == "true");
    CHECK(result.output["logs"].Items()[1]["text"].AsString() == "{\"polluted\":false}");
}

// 전역 console은 등록/사건 안에서만 쓸 수 있다. 모듈 최상위 실행에서의 호출은 허용하지 않는다.
TEST_CASE(ModRuntime_TopLevelConsoleCannotBorrowFutureEventPermission) {
    auto runtime = Runtime("console.log('outside'); export default ns => {}; ");
    const auto result = runtime->Register();
    CHECK(!result.succeeded && result.code == "permissionDenied" && runtime->Disabled());
}

// print/console/공개 log는 하나의 사건 로그8회 한도를 공유한다.
TEST_CASE(ModRuntime_ConsoleAndPrintSharePublicLogQuota) {
    auto runtime = Runtime("export default ns => { for(let index=0;index<4;index++) console.log('console'); for(let index=0;index<4;index++) print('print'); ns.log('info','ninth'); }; ");
    const auto result = runtime->Register();
    CHECK(!result.succeeded && result.code == "quotaExceeded" && result.output.IsNull() && runtime->Disabled());
    runtime = Runtime("export default ns => print('x'.repeat(1025));");
    const auto longResult = runtime->Register();
    CHECK(!longResult.succeeded && longResult.code == "invalidArgument");
}

// 짝 없는 코드 단위는 공통 JSON에 남고 사용자 로그 파일은 유효 UTF-8로 쓴다.
TEST_CASE(ModRuntime_LoneSurrogatesArePreservedAndLoggedSafely) {
    using netstorm::platform::ErrorLog;
    const auto root = std::filesystem::path(NETSTORM_MOD_RUNTIME_ROOT) / "cpppj/build/test-data" / ("mod-surrogates-" + std::to_string(std::chrono::steady_clock::now().time_since_epoch().count()));
    ErrorLog::ResetForTesting(); ErrorLog::Configure(root / "logs", "11.01");
    auto runtime = Runtime("export default ns => ns.log('warn','\\ud800X\\udc00\\ud83d\\ude00');");
    const auto result = runtime->Register(); CHECK(result.succeeded && !runtime->Disabled());
    CHECK(result.output["logs"].Items().front()["text"].AsString() == std::string("\xed\xa0\x80X\xed\xb0\x80\xf0\x9f\x98\x80"));
    const auto text = ReadText(ErrorLog::CurrentFile()); CHECK(text.find("\\ud800X\\udc00") != std::string::npos && text.find("\xed\xa0\x80") == std::string::npos);
    runtime = Runtime("export default ns => ns.log('info','\\ud800'.repeat(1024));"); CHECK(runtime->Register().succeeded);
    runtime = Runtime("export default ns => ns.log('info','\\ud800'.repeat(1025));"); const auto over = runtime->Register(); CHECK(!over.succeeded && over.code == "invalidArgument");
    runtime = Runtime("export default ns => { throw new Error('\\ud800'); };"); const auto failed = runtime->Register();
    CHECK(!failed.succeeded && failed.message.find("\\ud800") != std::string::npos && failed.message.find("\xed\xa0\x80") == std::string::npos);
    ErrorLog::ResetForTesting();
}

// 실제 WB API의 독립 실행4경계와 코드 단위/한도 결과를 대조한다.
TEST_CASE(ModRuntime_IndependentWebUnicodeOutputsMatch) {
    const auto fixture = netstorm::platform::ParseScriptJson(ReadText(std::filesystem::path(NETSTORM_MOD_RUNTIME_ROOT) / "cpppj/tests/fixtures/mod-unicode-web-20261129.json")); CHECK(fixture);
    CHECK((*fixture)["cases"].Items().size() == 4);
    // 서로 다른 VM에서 같은 원문을 실행하며 이전 문자열/실패 상태를 넘기지 않는다.
    for (const auto& row : (*fixture)["cases"].Items()) {
        auto runtime = Runtime(row["source"].AsString(), "unicode.mod"); const auto result = runtime->Register();
        CHECK(result.succeeded == row["succeeded"].AsBool());
        if (result.succeeded) CHECK(result.output.Dump() == row["output"].Dump());
        else CHECK(result.code == row["code"].AsString() && result.output.IsNull());
    }
}

// 성공한 console/print만7차 로그에 id/사건 번호와 순서대로 기록한다.
TEST_CASE(ModRuntime_ConsoleAndPrintUseOnlyPlatformLog) {
    using netstorm::platform::ErrorLog;
    const auto stamp = std::chrono::steady_clock::now().time_since_epoch().count();
    const auto root = (std::filesystem::path(NETSTORM_MOD_RUNTIME_ROOT) / "cpppj/build/test-data" / ("mod-logs-" + std::to_string(stamp))).lexically_normal();
    ErrorLog::ResetForTesting(); ErrorLog::Configure(root / "logs", "11.01");
    auto runtime = Runtime("export default ns => { console.log('alpha',42); print('beta',true); console.warn('gamma'); ns.on('sessionStart', () => console.error('event message')); }; ");
    const auto registered = runtime->Register(); CheckSuccess(registered);
    CHECK(registered.output["logs"].Items().size() == 3);
    const auto item = FirstCase(); CheckSuccess(runtime->Dispatch(item["event"], item["snapshot"]));
    const auto path = ErrorLog::CurrentFile(); CHECK(path.parent_path() == root / "logs" && path.extension() == ".log");
    const auto stem = path.stem().string();
    CHECK(stem.size() == 14 && stem.find_first_not_of("0123456789") == std::string::npos);
    const auto text = ReadText(path);
    CHECK(text.find("mod test.mod event=0") != std::string::npos && text.find("mod test.mod event=1") != std::string::npos);
    CHECK(text.find("alpha 42") < text.find("beta true") && text.find("beta true") < text.find("gamma"));
    CHECK(text.find("event message") != std::string::npos);
    ErrorLog::ResetForTesting();
}
