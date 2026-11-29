// 동일 정규화 사본/원래 FIFO로 모드 사건 phase·미션 수명·시계 보유와 다음 설정을 검사한다.
#include "TestSupport.h"
#include "client/ModSessionRunner.h"
#include "o/PacketExecutionLedger.h" // guest 생성/등록/시작의 실제 경계를 확인한다.
#include "client/ModGameClock.h"
#include "client/ModInputBoundary.h"
#include "platform/ModPackage.h"
#include "platform/ErrorLog.h"
#include <array>
#include <chrono>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <memory>
#include <string>

namespace { // 실제 Client 결선과 구별하는 순수 호스트 경계 입력이다.
using netstorm::platform::Json; // 게임 참조를 만들지 않는 공통 값 사본이다.
namespace api = netstorm::platform::modding; // 검증/QuickJS는 실제 제품 구현을 사용한다.
using namespace netstorm::client; // 실제 원문 InputQueue다.
using namespace netstorm::client::modding; // 같은 미션 실행기/입력 경계다.
// 신뢰 원문과 기존 fixture를 바이트 그대로 읽는다.
std::string Read(std::string_view name) {
    std::ifstream input(std::filesystem::path(NETSTORM_MOD_RUNNER_ROOT) / name, std::ios::binary);
    CHECK(input.good()); return {std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>()};
}
// 배포와 같은 API/수학 자료다.
api::ModRuntimeSources Sources() { return {Read("cpppj/assets/modding/v0/mod-api.js"), Read("cpppj/assets/modding/v0/mod-math.js")}; }
// 공통 첫 미션 사본을 소유 값으로 복사한다.
Json FirstSnapshot() {
    const auto json = Json::Parse(Read("shared/modding/v0/conformance/core-trace.json")); CHECK(json.has_value());
    return (*json)["cases"].Items().front()["snapshot"];
}
// 같은 비실행 AST 검증기를 통과한 작은 패키지다.
api::ModPackageResult Package(std::string id, std::string source) {
    api::ModPackageValidator validator({Sources().api, Read("cpppj/assets/modding/v0/mod-package.js"), Read("cpppj/third_party/acorn/acorn.mjs")});
    const auto input = Json::MakeObject().Set("format", "netstorm-mod-package").Set("formatVersion", 1)
        .Set("manifest", Json::MakeObject().Set("id", std::move(id)).Set("name", "사건 검사").Set("version", "1.0.0").Set("apiVersion", "0.1.0").Set("entry", "main.js"))
        .Set("modules", Json::MakeObject().Set("main.js", std::move(source)));
    const auto result = validator.Validate(input.Dump()); CHECK(result.succeeded); return result;
}
// 상태값을 바꾸는 것은 이 순수 경계 fixture뿐이며 실제 게임 상태 주입에 쓰지 않는다.
struct HostProbe {
    Json snapshot = FirstSnapshot(); // 이번 경계의 명시 입력이다.
    InputQueue queue; // 같은 원문 FIFO다.
    std::vector<Json> commits; // 실제 입력 직전 받은 출력 사본이다.
    std::vector<std::string> faults, faultPackages; // 저장 callback에 전달된 진단/원문이다.
    std::function<void()> onFault; // 다음 설정 변경 경합을 재현하는 검사 장치다.
    int holds = 0, releases = 0, depth = 0, snapshots = 0, seeds = 0, inputStages = 0; // 시계/호스트 호출을 별도로 센다.
    ModPointer pointer{}; // 한 입력 단계의 현재 포인터다.
    // 값형 fixture의 게임 시각만 새 입력으로 바꾼다.
    void Time(double seconds) { auto state = snapshot["state"]; state.Set("gameSeconds", seconds); snapshot.Set("state", state); }
    // 다른 공개 미션으로 전환하는 명시 경계 입력이다.
    void Session(const char* id) { auto state = snapshot["state"]; state.Set("sessionId", id); state.Set("gameSeconds", 0); snapshot.Set("state", state); }
    // 모의 입력 처리 단계는 실제 FIFO를 끝까지 Pop할 뿐 직접 게임 명령을 실행하지 않는다.
    void Drain() { while (!queue.Empty()) static_cast<void>(queue.Pop(false)); }
    // 실제 실행기와 실제 입력 어댑터 사이의 명시 호스트 장치다.
    ModSessionHost Host() {
        ModSessionHost host;
        host.snapshot = [this] { ++snapshots; CHECK(depth == 0); return snapshot; };
        host.sessionSeed = [this] { ++seeds; return 1U; };
        host.beginInput = [this] { ++inputStages; CHECK(depth == 0); pointer = {11, 22}; };
        host.commit = [this](const Json& output, auto sequence, const std::string& id) {
            CHECK(depth == 0); commits.push_back(output);
            const auto result = QueueModOutput(output, sequence, id, snapshot, queue, false, pointer);
            if (result.pointer) pointer = *result.pointer;
            return result.results;
        };
        host.holdClock = [this] { CHECK(depth == 0); ++depth; ++holds; };
        host.releaseClock = [this] { CHECK(depth == 1); --depth; ++releases; };
        host.fault = [this](const std::string& id, const std::string& package, const std::string& message) { faults.push_back(id + ':' + message); faultPackages.push_back(package); if (onFault) onFault(); };
        return host;
    }
};
// staged 출력의 정규화된 첫 키다.
std::string Key(const Json& output) { return output["commands"].Items().front()["args"]["key"].AsString(); }
}

// 실제 빈 미션/활성 미션/반납의 차이가 guest 생성·등록·시작 누계에 남는다.
TEST_CASE(PacketExecution_ModRunnerGuestEntriesSurviveEndAndDispose) {
    HostProbe host;const auto ledger=std::make_shared<netstorm::o::PacketExecutionLedger>();auto options=host.Host();options.execution=ledger;
    ModSessionRunner runner(std::move(options));runner.SetNextPackages({},Sources());runner.AfterFrame();CHECK(ledger->Read().guestCreateEntered==0&&ledger->Read().guestRegisterEntered==0&&ledger->Read().guestStartEntered==0);
    runner.SetNextPackages({Package("ledger.mod","export default ns => {};")},Sources());host.Session("session-2");runner.AfterFrame();CHECK(runner.ActiveCount()==1&&ledger->Read().guestCreateEntered==1&&ledger->Read().guestRegisterEntered==1&&ledger->Read().guestStartEntered==1);
    runner.End("leave");runner.Dispose();CHECK(runner.ActiveCount()==0&&ledger->Read().guestCreateEntered==1&&ledger->Read().guestRegisterEntered==1&&ledger->Read().guestStartEntered==1);
}

// 등록/시작 직후 오류로 active0이 돼도 이미 진입한 guest를 부재로 오인하지 않는다.
TEST_CASE(PacketExecution_ModRunnerFaultedRegistrationAndStartRemainVisible) {
    HostProbe host;const auto ledger=std::make_shared<netstorm::o::PacketExecutionLedger>();auto options=host.Host();options.execution=ledger;ModSessionRunner runner(std::move(options));
    runner.SetNextPackages({Package("register.mod","export default ns => { throw new Error('registration'); };")},Sources());runner.AfterFrame();CHECK(runner.ActiveCount()==0&&ledger->Read().guestCreateEntered==1&&ledger->Read().guestRegisterEntered==1&&ledger->Read().guestStartEntered==0);
    runner.SetNextPackages({Package("start.mod","export default ns => { ns.on('sessionStart',()=>{ throw new Error('start'); }); };")},Sources());host.Session("session-2");runner.AfterFrame();CHECK(runner.ActiveCount()==0&&ledger->Read().guestCreateEntered==2&&ledger->Read().guestRegisterEntered==2&&ledger->Read().guestStartEntered==1);
    runner.Dispose();CHECK(host.faults.size()==2&&ledger->Read().guestCreateEntered==2&&ledger->Read().guestRegisterEntered==2&&ledger->Read().guestStartEntered==1);
}

// 강제 꺼짐에서는 유효한 설치가 있어도 guest runtime 생성 자체에 진입하지 않는다.
TEST_CASE(PacketExecution_ModRunnerForcedOffCannotEnterGuestRuntime) {
    HostProbe host;const auto ledger=std::make_shared<netstorm::o::PacketExecutionLedger>();auto options=host.Host();options.execution=ledger;ModSessionRunner runner(std::move(options),true);
    runner.SetNextPackages({Package("off.mod","export default ns => {};")},Sources());runner.AfterFrame();runner.Dispose();CHECK(ledger->Read().guestCreateEntered==0&&ledger->Read().guestRegisterEntered==0&&ledger->Read().guestStartEntered==0);
}

// 시작/결과/tick은 직접 입력을 실행하지 않고 다음 원래 입력 단계에만 전달한다.
TEST_CASE(ModRunner_SessionEventsWaitForNextInputAndReleaseClock) {
    HostProbe host; ModSessionRunner runner(host.Host());
    runner.SetNextPackages({Package("event.mod", "export default ns => { ns.on('sessionStart',()=>ns.commands.pressKey('p')); ns.on('commandResult',()=>ns.commands.pressKey('n')); ns.on('tick',()=>ns.commands.pressKey('h')); ns.on('sessionEnd',event=>ns.log('info',event.reason)); };")}, Sources());
    runner.AfterFrame(); CHECK(runner.ActiveCount() == 1 && runner.SessionId() == "session-1" && host.queue.Empty() && host.depth == 0);
    CHECK(host.holds == 1 && host.releases == 1 && host.seeds == 1);
    runner.BeforeInput(); CHECK(host.commits.size() == 1 && Key(host.commits[0]) == "p"); host.Drain();
    host.Time(0.25); runner.AfterFrame(); CHECK(host.queue.Empty()); runner.BeforeInput();
    CHECK(host.commits.size() == 2 && host.commits[1]["eventSequence"].AsInt() == 2 && Key(host.commits[1]) == "n"); host.Drain();
    host.Time(1.25); runner.AfterFrame(); runner.BeforeInput();
    CHECK(host.commits.size() == 4 && Key(host.commits[2]) == "n" && Key(host.commits[3]) == "h");
    CHECK(host.commits[2]["eventSequence"].AsInt() == 3 && host.commits[3]["eventSequence"].AsInt() == 4);
    host.Drain(); runner.End("restart"); runner.BeforeInput();
    CHECK(runner.ActiveCount() == 0 && runner.SessionId().empty() && host.commits.size() == 4 && host.faults.empty());
    CHECK(host.holds == host.releases && host.depth == 0);
}

// 사건 phase가 id보다 우선이며 각 모드의 지역 sequence는 정확히1씩 증가한다.
TEST_CASE(ModRunner_ResultPhasePrecedesTickPhaseAcrossSortedModIds) {
    HostProbe host; ModSessionRunner runner(host.Host());
    const auto a = Package("a.mod", "export default ns => { ns.on('sessionStart',()=>ns.commands.pressKey('p'));ns.on('commandResult',()=>ns.commands.pressKey('a'));ns.on('tick',()=>ns.commands.pressKey('z')); };");
    const auto b = Package("b.mod", "export default ns => { ns.on('sessionStart',()=>ns.commands.pressKey('r'));ns.on('commandResult',()=>ns.commands.pressKey('s'));ns.on('tick',()=>ns.commands.pressKey('x')); };");
    runner.SetNextPackages({b, a}, Sources()); runner.AfterFrame(); runner.BeforeInput();
    CHECK(host.commits.size() == 2 && Key(host.commits[0]) == "p" && Key(host.commits[1]) == "r"); host.Drain();
    host.Time(1.1); runner.AfterFrame(); runner.BeforeInput(); CHECK(host.commits.size() == 6);
    const std::array<std::string, 4> keys{"a", "s", "z", "x"};
    // 결과A/B 뒤 tickA/B의 원래 순서를 확인한다.
    for (std::size_t index = 0; index < keys.size(); ++index) { CHECK(Key(host.commits[index + 2]) == keys[index]); CHECK(host.commits[index + 2]["eventSequence"].AsInt() == (index < 2 ? 2 : 3)); }
    CHECK(host.faults.empty());
}

// 큰 게임 시각 점프도 현재 상태로 한 번 통지하고 다음 기한을 현재+1로 잡는다.
TEST_CASE(ModRunner_TickCoalescesLargeTimeJumps) {
    HostProbe host; ModSessionRunner runner(host.Host());
    runner.SetNextPackages({Package("tick.mod", "export default ns => ns.on('tick',()=>ns.commands.pressKey('h'));")}, Sources());
    runner.AfterFrame(); host.Time(0.9); runner.AfterFrame(); runner.BeforeInput(); CHECK(host.commits.empty() && host.holds == 1);
    host.Time(5.8); runner.AfterFrame(); runner.BeforeInput(); CHECK(host.commits.size() == 1); host.Drain();
    host.Time(6); runner.AfterFrame(); runner.BeforeInput(); host.Time(6.79); runner.AfterFrame(); runner.BeforeInput(); CHECK(host.commits.size() == 1);
    host.Time(6.8); runner.AfterFrame(); runner.BeforeInput(); CHECK(host.commits.size() == 2 && host.faults.empty());
    CHECK(host.commits[0]["eventSequence"].AsInt() == 2 && host.commits[1]["eventSequence"].AsInt() == 4);
}

// 결과 사건의 새 명령은 다음 경계로 미뤄 결과16개/명령8개 상한을 유지한다.
TEST_CASE(ModRunner_ResultFeedbackRemainsBoundedAtSixteen) {
    HostProbe host; ModSessionRunner runner(host.Host());
    runner.SetNextPackages({Package("bounded.mod", "export default ns => { const emit=()=>{for(let i=0;i<8;i++)ns.commands.selectPriest();}; ns.on('sessionStart',emit);ns.on('tick',emit);ns.on('commandResult',event=>{ns.log('info',String(event.results.length));emit();}); };")}, Sources());
    runner.AfterFrame(); runner.BeforeInput(); host.Drain(); bool sixteen = false;
    // 각 입력 뒤 결과 phase와 tick phase를 한 번씩만 실행한다.
    for (int frame = 1; frame <= 5; ++frame) {
        host.Time(frame); const auto before = host.commits.size(); runner.AfterFrame(); runner.BeforeInput();
        CHECK(host.commits.size() == before + 2 && host.queue.FreeSlots() == 7);
        const auto& logs = host.commits[before]["logs"].Items(); if (!logs.empty() && logs.front()["text"].AsString() == "16") sixteen = true;
        host.Drain();
    }
    CHECK(sixteen && host.faults.empty() && runner.ActiveCount() == 1);
}

// 다음 설정을 바꾼 뒤 옛 실행이 실패해도 같은 실행 원문으로만 오류를 보고한다.
TEST_CASE(ModRunner_NextMissionPackagesAndOldFaultIdentityAreSeparated) {
    HostProbe host; ModSessionRunner runner(host.Host());
    const auto old = Package("replace.mod", "export default ns => {ns.on('sessionStart',()=>ns.commands.pressKey('p'));ns.on('tick',()=>{throw new Error('old failed');});};");
    const auto next = Package("replace.mod", "export default ns => ns.on('sessionStart',()=>ns.commands.pressKey('r'));");
    runner.SetNextPackages({old}, Sources()); runner.AfterFrame(); runner.BeforeInput(); host.Drain(); runner.SetNextPackages({next}, Sources());
    host.Time(1.1); runner.AfterFrame(); CHECK(runner.ActiveCount() == 0 && host.faultPackages.size() == 1 && host.faultPackages[0] == old.normalized);
    CHECK(host.faults.size() == 1 && host.faults[0].find("event=3") != std::string::npos);
    host.Session("session-2"); runner.AfterFrame(); runner.BeforeInput();
    CHECK(runner.ActiveCount() == 1 && host.commits.size() == 2 && Key(host.commits.back()) == "r");
}

// 등록 오류 callback이 다음 설정을 변경해도 이번 경계의 나머지 모드는 고정 사본을 사용한다.
TEST_CASE(ModRunner_RegistrationFaultCannotInvalidatePackageIteration) {
    HostProbe host; ModSessionRunner runner(host.Host());
    host.onFault = [&] { runner.SetNextPackages({}, {}); };
    const auto bad = Package("a.bad", "export default ns => {throw new Error('register failed');};");
    const auto good = Package("b.good", "export default ns => ns.on('sessionStart',()=>ns.commands.selectPriest());");
    runner.SetNextPackages({bad, good}, Sources()); runner.AfterFrame(); runner.BeforeInput();
    CHECK(host.faults.size() == 1 && runner.ActiveCount() == 1 && host.commits.size() == 1);
    host.Drain(); host.Session("session-2"); runner.AfterFrame(); CHECK(runner.ActiveCount() == 0 && host.depth == 0 && host.holds == host.releases);
}

// 이탈은 아직 미확정한 명령/결과를 새 미션이나 종료 뒤 입력에 넘기지 않는다.
TEST_CASE(ModRunner_DisposeDropsPendingCommandsAndStopsHostAccess) {
    HostProbe host; ModSessionRunner runner(host.Host());
    runner.SetNextPackages({Package("pending.mod", "export default ns => { ns.on('sessionStart',()=>ns.commands.selectPriest());ns.on('sessionEnd',event=>ns.log('info',event.reason)); };")}, Sources());
    runner.AfterFrame(); CHECK(host.queue.Empty() && host.snapshots == 1);
    runner.Dispose(); runner.BeforeInput(); runner.AfterFrame(); runner.Dispose();
    CHECK(host.queue.Empty() && host.commits.empty() && host.snapshots == 1 && host.faults.empty() && runner.ActiveCount() == 0);
    CHECK(host.holds == host.releases && host.depth == 0);
}

// 오라클/고정 입력 강제 꺼짐에서는 원래 호스트 조회/입력/시계를 모두 건드리지 않는다.
TEST_CASE(ModRunner_ForcedOffNeverReadsOrChangesHost) {
    HostProbe host; ModSessionRunner runner(host.Host(), true);
    runner.SetNextPackages({Package("off.mod", "export default ns => {throw new Error('must not execute');};")}, Sources());
    runner.AfterFrame(); runner.BeforeInput(); runner.Dispose();
    CHECK(host.snapshots == 0 && host.seeds == 0 && host.holds == 0 && host.inputStages == 0 && host.faults.empty() && host.commits.empty());
}

// 실제 WB 관리자/순수 API의 같은 패키지4경계 출력과 전체 로그를 독립 기준에 대조한다.
TEST_CASE(ModRunner_IndependentWebManagerTraceMatchesExactly) {
    using netstorm::platform::ErrorLog;
    const auto reference = Json::Parse(Read("cpppj/tests/fixtures/mod-session-web-20261129.json")); CHECK(reference.has_value());
    if (!reference) return;
    api::ModPackageValidator validator({Sources().api, Read("cpppj/assets/modding/v0/mod-package.js"), Read("cpppj/third_party/acorn/acorn.mjs")});
    const auto package = validator.Validate((*reference)["package"].Dump()); CHECK(package.succeeded);
    const auto stamp = std::chrono::steady_clock::now().time_since_epoch().count();
    const auto logs = (std::filesystem::path(NETSTORM_MOD_RUNNER_ROOT) / "cpppj/build/test-data" / ("mod-runner-log-" + std::to_string(stamp))).lexically_normal();
    ErrorLog::ResetForTesting(); ErrorLog::Configure(logs, "11.01");
    HostProbe host; ModSessionRunner runner(host.Host()); runner.SetNextPackages({package}, Sources());
    // 시작→결과→결과/tick→큰 시각 점프를 같은 순서의 사본으로 실행한다.
    for (const auto& frame : (*reference)["frames"].Items()) {
        host.snapshot = frame["snapshot"]; const auto before = host.commits.size();
        runner.AfterFrame(); runner.BeforeInput(); Json outputs = Json::MakeArray(), events = Json::MakeArray();
        // 이번 입력 경계에 확정한 출력만 비교한다.
        for (std::size_t index = before; index < host.commits.size(); ++index) outputs.Push(host.commits[index]);
        // 원래 네이티브 큐의 누름/뗌도 모두 비교한다.
        while (!host.queue.Empty()) { const auto event = host.queue.Pop(false); events.Push(Json::MakeObject().Set("code", event.code).Set("x", event.x).Set("y", event.y)); }
        CHECK(outputs.Dump() == frame["outputs"].Dump()); CHECK(events.Dump() == frame["events"].Dump());
    }
    runner.End("restart"); runner.Dispose();
    ErrorLog::Record(netstorm::platform::LogLevel::kWarning, "fixture", "모드 로그 수집");
    std::ifstream input(ErrorLog::CurrentFile(), std::ios::binary); const std::string text{std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>()};
    std::size_t position = 0, count = 0;
    // 종료 사건까지 실제 플랫폼 로그에 같은 문자열/순서로 남았는지 확인한다.
    for (const auto& report : (*reference)["reports"].Items()) {
        CHECK(report["kind"].AsString() == "log"); const auto message = report["detail"]["text"].AsString();
        const auto found = text.find(message, position); CHECK(found != std::string::npos);
        if (found != std::string::npos) position = found + message.size();
        ++count;
    }
    CHECK(count == 7 && host.faults.empty() && host.depth == 0 && host.holds == host.releases);
    ErrorLog::ResetForTesting();
}

// 현재 고정 원문은 다음 설정을 바꿔도 유지되고 다음 세션은 새 설정을 사용한다.
TEST_CASE(ModRunner_FrozenSessionOverrideKeepsNextConfigurationSeparate){
    HostProbe host;ModSessionRunner runner(host.Host());const auto p=Package("test.mod","export default ns=>{ns.on('sessionStart',()=>ns.commands.pressKey('p'));};"),n=Package("test.mod","export default ns=>{ns.on('sessionStart',()=>ns.commands.pressKey('n'));ns.on('tick',()=>ns.commands.pressKey('n'));};"),h=Package("test.mod","export default ns=>{ns.on('sessionStart',()=>ns.commands.pressKey('h'));};");
    runner.SetNextPackages({p},Sources());runner.SetSessionPackages("session-1",{n},Sources());runner.AfterFrame();runner.BeforeInput();CHECK(Key(host.commits.back())=="n");host.Drain();runner.SetNextPackages({h},Sources());host.Time(1.0);runner.AfterFrame();runner.BeforeInput();CHECK(Key(host.commits.back())=="n");host.Drain();
    host.Session("session-2");runner.AfterFrame();runner.BeforeInput();CHECK(Key(host.commits.back())=="h"&&host.faults.empty());
}
// 전체 오류 중지의 빈 고정 설정은 기본 설정으로 대체하지 않고 다음 세션에서만 돌아간다.
TEST_CASE(ModRunner_EmptyOrOtherSessionOverrideCannotLeakPackages){
    HostProbe host;ModSessionRunner runner(host.Host());runner.SetNextPackages({Package("test.mod","export default ns=>ns.on('sessionStart',()=>ns.commands.pressKey('p')); ")},Sources());runner.SetSessionPackages("session-1",{},{});runner.AfterFrame();CHECK(runner.ActiveCount()==0&&host.seeds==0);runner.BeforeInput();CHECK(host.queue.Empty());
    runner.SetSessionPackages("different-session",{},{});host.Session("session-2");runner.AfterFrame();runner.BeforeInput();CHECK(runner.ActiveCount()==1&&Key(host.commits.back())=="p");
}
// 새 관측의 설정을 준비한 뒤에도 이전 sessionEnd 오류는 이전 ID로 통지된다.
TEST_CASE(ModRunner_FrozenOverrideSurvivesOldEndFaultAndReportsOldSession){
    HostProbe host;auto hooks=host.Host();ModSessionRunner* current=nullptr;bool prepared=false;std::string faultSession;const auto frozen=Package("test.mod","export default ns=>ns.on('sessionStart',()=>ns.commands.pressKey('n')); ");
    const auto original=hooks.snapshot;hooks.snapshot=[&]{auto value=original();if(value["state"]["sessionId"].AsString()=="session-2"&&!prepared){prepared=true;current->SetSessionPackages("session-2",{frozen},Sources());}return value;};
    ModSessionRunner runner(std::move(hooks));current=&runner;runner.SetNextPackages({Package("test.mod","export default ns=>ns.on('sessionEnd',()=>{throw new Error('old end');});")},Sources());runner.AfterFrame();host.onFault=[&]{faultSession=runner.SessionId();runner.SetNextPackages({},{});};host.Session("session-2");runner.AfterFrame();runner.BeforeInput();CHECK(faultSession=="session-1"&&runner.ActiveCount()==1&&Key(host.commits.back())=="n");
}
// 보고용 값 복사는 새 관측/seed/시계/입력을 호출하거나 내부 값을 바꾸지 않는다.
TEST_CASE(ModRunner_CachedSnapshotCopyIsPureAndIndependent){
    HostProbe host;ModSessionRunner runner(host.Host());runner.SetNextPackages({Package("test.mod","export default ns=>{};")},Sources());runner.AfterFrame();const auto snapshots=host.snapshots,seeds=host.seeds,holds=host.holds;const auto original=runner.SnapshotCopy().Dump();
    for(unsigned n=0;n<20;++n){auto copy=runner.SnapshotCopy();copy.Set("state",Json{});CHECK(runner.SnapshotCopy().Dump()==original);} // 별도 사본만 바꾸고 실제 호스트는 호출하지 않는다.
    CHECK(host.snapshots==snapshots&&host.seeds==seeds&&host.holds==holds&&host.queue.Empty());runner.Dispose();bool failed=false;try{runner.SetSessionPackages("late",{},{});}catch(const std::logic_error&){failed=true;}CHECK(failed);
}

// 실제 JS 시각 검증/다음 입력 결과는 Native 역행 중에도 계속되고 새 세션은0부터 시작한다.
TEST_CASE(ModRunner_NativeClockRollbackDoesNotFaultOrMutateNativeTime){
    HostProbe host;host.Time(10);auto hooks=host.Host();const auto original=hooks.snapshot;ModGameClock clock;
    hooks.snapshot=[&]{auto value=original();auto state=value["state"];state.Set("gameSeconds",clock.Observe(state["gameSeconds"].AsDouble()));value.Set("state",std::move(state));return value;}; // Native fixture 값 대신 공개 사본만 보정한다.
    ModSessionRunner runner(std::move(hooks));runner.SetNextPackages({Package("clock.mod","export default ns=>{ns.on('sessionStart',()=>ns.commands.pressKey('p'));ns.on('commandResult',()=>ns.commands.pressKey('n'));};")},Sources());runner.AfterFrame();
    host.Time(9.5);runner.BeforeInput();CHECK(Key(host.commits.back())=="p");host.Drain();runner.AfterFrame();CHECK(runner.ActiveCount()==1&&host.faults.empty()&&host.snapshot["state"]["gameSeconds"].AsDouble()==9.5);CHECK(runner.SnapshotCopy()["state"]["gameSeconds"].AsDouble()==10&&clock.HeldObservations()>0);runner.BeforeInput();CHECK(Key(host.commits.back())=="n");host.Drain();
    host.Time(11);runner.AfterFrame();CHECK(runner.SnapshotCopy()["state"]["gameSeconds"].AsDouble()==11&&host.snapshot["state"]["gameSeconds"].AsDouble()==11);CHECK(host.faults.empty());
    clock.Reset();host.Session("session-2");runner.AfterFrame();CHECK(runner.ActiveCount()==1&&runner.SnapshotCopy()["state"]["gameSeconds"].AsDouble()==0&&clock.HeldObservations()==0&&host.depth==0&&host.holds==host.releases);
}
