// WB ModManager의 동기 네이티브 대응이다. 입력 실행은 AfterFrame 안에서 하지 않는다.
#include "client/ModSessionRunner.h"
#include "o/PacketExecutionLedger.h" // guest 호출 직전의 실제 시도만 고정 메모리에 기록한다.
#include "client/ModInputBoundary.h"
#include "platform/ModContract.h"
#include "platform/ErrorLog.h"
#include <algorithm>
#include <optional>
#include <stdexcept>
#include <utility>

namespace netstorm::client::modding { // 실제 Client 시계/입력 호출 순서를 빌리는 호스트 전용 수명이다.
namespace { // JS 처리 시간을 게임 경과로 세지 않는 범위 장치다.
using platform::Json; // 게임 객체와 분리한 값 사본이다.
namespace api = platform::modding; // 공통 실행기/한도다.
// 정상/예외 경로에서 자기 게임 시계 보유 깊이를 돌려준다.
class ClockScope {
public:
    explicit ClockScope(ModSessionHost& host) : host_(host) { host_.holdClock(); } // 원래 정지 상태와 별도 깊이를 갖는다.
    ~ClockScope() { host_.releaseClock(); } // 게임 시계만 복원하며 Kernel/RNG를 진행하지 않는다.
    ClockScope(const ClockScope&) = delete; // 한 보유를 두 번 반납하지 않는다.
    ClockScope& operator=(const ClockScope&) = delete; // 같은 장치 참조를 바꾸지 않는다.
private:
    ModSessionHost& host_; // 현재 실제 Client의 보유/반납 장치다.
};
// 다음 미션과 고정 전투 설정이 같은 비실행 원문/순서 검사를 사용한다.
void PreparePackages(std::vector<api::ModPackageResult>& packages){
    if (packages.size() > api::kMaxInstalledMods) throw std::invalid_argument("설치 모드 수 한도 초과");
    // 실제 검증을 통과한 정규화 원문만 설정으로 받는다.
    for (const auto& package : packages) {
        const auto normalized = Json::Parse(package.normalized);
        if (!package.succeeded || !normalized || normalized->Dump() != package.package.Dump()) throw std::invalid_argument("검증되지 않았거나 변경된 모드 설정");
    }
    std::sort(packages.begin(), packages.end(), [](const auto& left, const auto& right) { return left.package["manifest"]["id"].AsString() < right.package["manifest"]["id"].AsString(); }); // 공통 ASCII id 순서로 고정한다.
    // 중복 id는 모듈 평가/상태 변경 전에 거절한다.
    for (std::size_t index = 1; index < packages.size(); ++index) if (packages[index - 1].package["manifest"]["id"].AsString() == packages[index].package["manifest"]["id"].AsString()) throw std::invalid_argument("중복 모드 id");
}

}

// 앱 수명의 설정과 한 미션의 실행 사본을 분리한다.
struct ModSessionRunner::State {
    // 모드마다 독립한 번호/VM/직전 입력 결과다.
    struct Item {
        std::string id; // ASCII 정렬에 쓰는 공개 id다.
        std::string package; // 이 실행이 사용한 정규화 원문이다. 늦은 오류 저장의 비교 기준이다.
        std::unique_ptr<api::ModRuntime> runtime; // 이 미션/모드만의 VM이다.
        std::uint64_t sequence = 0; // 다른 모드 번호와 섞지 않는다.
        Json results = Json::MakeArray(); // 다음 경계에 최대16개를 한 번 통지한다.
        bool disabled = false; // 현재 실행을 먼저 끄며 설정 저장 실패와 구별한다.
    };
    // 경계/사건 phase/id/호출 순서로 쌓인 다음 입력 요청이다.
    struct Staged {
        std::size_t item; // 현재 미션 items의 안정된 인덱스다.
        Json output; // 요청 사건 번호와 값 사본이다.
    };
    ModSessionHost host; // 실제 호스트의 제한된 장치다.
    bool forcedOff = false; // 오라클/고정 입력 강제 꺼짐이다.
    bool closing = false; // 종료 뒤 오류 저장이나 새 scope를 만들지 않는다.
    std::vector<api::ModPackageResult> nextPackages; // 다음 미션용 설정이며 현재 실행과 별도다.
    api::ModRuntimeSources sources; // 다음 미션의 신뢰 API/수학이다.
    // LAN/복구의 특정 새 세션만 사용하는 일회성 고정 설정이다.
    struct SessionSettings {
        std::string id; // 이 사본을 소비할 정확한 새 세션이다.
        std::vector<api::ModPackageResult> packages; // 현재 설치/다음 설정과 독립인 원문이다.
        api::ModRuntimeSources sources; // 같은 원문과 함께 합의한 신뢰 자료다.
    };
    std::optional<SessionSettings> sessionSettings; // 새 세션 시작 때만 소비하고 기본 next 설정은 바꾸지 않는다.
    std::string id; // 현재 공개 세션이다. 빈 문자열이면 미션이 없다.
    Json snapshot; // 같은 경계의 마지막 실제 값 사본이다.
    double nextTick = 0; // 현재 시각+1 방식의 다음 게임 시각이다.
    std::vector<Item> items; // id ASCII 순서다.
    std::vector<Staged> staged; // 다음 원래 입력 단계까지 보류한다.

    // 해당 모드만 먼저 반납하고 관리 계층에 같은 패키지 오류를 전달한다.
    void Fault(Item& item, const std::string& message) {
        item.disabled = true; item.runtime.reset(); item.results = Json::MakeArray();
        const auto detail = "event=" + std::to_string(item.sequence) + ": " + message; // 등록0/실제 사건 번호를 오류 문맥에 보존한다.
        platform::ErrorLog::Record(platform::LogLevel::kError, "mod " + item.id, detail);
        if (closing || !host.fault) return;
        try { host.fault(item.id, item.package, detail); }
        catch (const std::exception& error) { platform::ErrorLog::Record(platform::LogLevel::kError, "mod storage " + item.id, error.what()); }
    }
    // 성공 출력도 호스트 검증을 통과한 뒤에만 입력 예약으로 보관한다.
    void Output(std::size_t index, const api::ModExecution& result, bool ending = false) {
        auto& item = items[index];
        if (!result.succeeded) { Fault(item, result.code + ": " + result.message); return; }
        try {
            const auto output = ValidateModOutput(result.output, item.sequence, id);
            if (!ending && !output["commands"].Items().empty()) staged.push_back({index, output});
        } catch (const std::exception& error) { Fault(item, error.what()); }
    }
    // 생존 모드만 자기 번호를 정확히1 올려 같은 상태 사본으로 호출한다.
    void Dispatch(std::size_t index, const char* name, Json extra = Json::MakeObject(), bool ending = false) {
        auto& item = items[index];
        if (item.disabled || !item.runtime) return;
        auto event = Json::MakeObject().Set("name", name).Set("sequence", ++item.sequence).Set("sessionId", id);
        if (std::string_view(name) != "commandResult") event.Set("gameSeconds", snapshot["state"]["gameSeconds"]);
        if (std::string_view(name) == "sessionStart" || std::string_view(name) == "sessionEnd") event.Set("mission", snapshot["state"]["mission"]);
        // 사건별 추가 값도 내부 Raw 참조 없이 복사한다.
        for (const auto& [key, value] : extra.Members()) event.Set(key, value);
        if(std::string_view(name)=="sessionStart"&&host.execution)host.execution->GuestStart(); // 종료/오류가 나도 실제 dispatch 진입은 남는다.
        const auto result = item.runtime->Dispatch(event, snapshot);
        Output(index, result, ending);
    }
};

// 현재 실제 장치가 빠진 호스트를 성공한 빈 callback으로 대신하지 않는다.
ModSessionRunner::ModSessionRunner(ModSessionHost host, bool forcedOff) : state_(std::make_unique<State>()) {
    if (!host.snapshot || !host.sessionSeed || !host.beginInput || !host.commit || !host.holdClock || !host.releaseClock) throw std::invalid_argument("모드 Session 호스트 장치 누락");
    state_->host = std::move(host); state_->forcedOff = forcedOff;
}
// 앱이 먼저 명시 반납하지 않았으면 같은 안전한 종료 경로를 사용한다.
ModSessionRunner::~ModSessionRunner() { Dispose(); }

// 설치/교체 설정은 다음 미션부터 적용하고 현재 scope의 원문/VM은 그대로 둔다.
void ModSessionRunner::SetNextPackages(std::vector<api::ModPackageResult> packages, api::ModRuntimeSources sources) {
    if (state_->closing) throw std::logic_error("모드 Session 실행기 수명이 끝났습니다.");
    PreparePackages(packages);
    state_->nextPackages = std::move(packages); state_->sources = std::move(sources);
}

// 지정 세션의 일회성 사본은 현재 실행이나 다음 미션 설정을 덮어쓰지 않는다.
void ModSessionRunner::SetSessionPackages(std::string sessionId,std::vector<api::ModPackageResult> packages,api::ModRuntimeSources sources){
    if(state_->closing||sessionId.empty())throw std::logic_error("Invalid/disposed frozen MOD session");PreparePackages(packages);
    state_->sessionSettings=State::SessionSettings{std::move(sessionId),std::move(packages),std::move(sources)};
}

// 실제 프레임 완료 뒤 단일 상태 사본으로 네이티브 동기 사건 경계를 실행한다.
void ModSessionRunner::AfterFrame() {
    auto& state = *state_; if (state.closing || state.forcedOff) return;
    const auto snapshot = ValidateModSnapshot(state.host.snapshot());
    const auto id = snapshot["state"]["sessionId"].AsString();
    if (state.id != id) {
        End("replace");
        if (id.empty()) return;
        state.id = id; state.snapshot = snapshot; state.nextTick = snapshot["state"]["gameSeconds"].AsDouble() + api::kTickGameSeconds;
        auto packages=state.nextPackages;auto sources=state.sources;
        if(state.sessionSettings&&state.sessionSettings->id==id){packages=std::move(state.sessionSettings->packages);sources=std::move(state.sessionSettings->sources);state.sessionSettings.reset();} // 같은 전투의 고정 원문만 한 번 소비한다.
        else state.sessionSettings.reset(); // 다른 세션에 남은 사본은 이월하지 않는다.
        if(packages.empty())return; // 오류 callback이 다음 설정을 바꿔도 아래의 현재 값 사본은 고정한다.
        const auto seed = state.host.sessionSeed();
        ClockScope pause(state.host);
        // 모든 등록을 id 순서로 끝낸 뒤에만 sessionStart phase를 시작한다.
        for (const auto& package : packages) {
            State::Item item; item.id = package.package["manifest"]["id"].AsString(); item.package = package.normalized;
            state.items.push_back(std::move(item)); const auto index = state.items.size() - 1;
            try { if(state.host.execution)state.host.execution->GuestCreate();state.items[index].runtime = api::CreateValidatedModRuntime(package, seed, sources);if(state.host.execution)state.host.execution->GuestRegister();const auto result = state.items[index].runtime->Register(); state.Output(index, result); } // 생성/등록 시도는 각각 실제 경계 직전에 기록한다.
            catch (const std::exception& error) { state.Fault(state.items[index], error.what()); }
        }
        // 같은 경계의 시작 사건은 모든 모드에 같은 값 사본을 보낸다.
        for (std::size_t index = 0; index < state.items.size(); ++index) state.Dispatch(index, "sessionStart");
        return;
    }
    if (state.id.empty()) return;
    state.snapshot = snapshot;
    const bool tick = snapshot["state"]["gameSeconds"].AsDouble() >= state.nextTick;
    const bool results = std::any_of(state.items.begin(), state.items.end(), [](const auto& item) { return !item.disabled && !item.results.Items().empty(); }); // 직전 입력 결과가 있는 모드만 결과 사건을 받는다.
    if ((!tick && !results) || !ActiveCount()) return;
    if (tick) state.nextTick = snapshot["state"]["gameSeconds"].AsDouble() + api::kTickGameSeconds;
    ClockScope pause(state.host);
    // 결과는 모드당 경계당 한 번만 떼어 내고 그 결과의 새 요청은 다음 입력까지 기다린다.
    for (std::size_t index = 0; index < state.items.size(); ++index) {
        auto& item = state.items[index]; if (item.disabled || item.results.Items().empty()) continue;
        auto pending = std::move(item.results); item.results = Json::MakeArray();
        state.Dispatch(index, "commandResult", Json::MakeObject().Set("results", pending));
    }
    // 큰 시각 점프도 tick 한 번으로 합치고 다음 기한을 현재+1로 잡는다.
    if (tick) for (std::size_t index = 0; index < state.items.size(); ++index) state.Dispatch(index, "tick");
}

// 원래 입력 직전에만 확정한다. 같은 경계의 요청 순서와 기존 사람 입력을 보존한다.
void ModSessionRunner::BeforeInput() {
    auto& state = *state_; if (state.closing || state.forcedOff || state.id.empty() || state.staged.empty()) return;
    auto staged = std::move(state.staged); state.staged.clear(); state.host.beginInput();
    // 모드별 sequence를 서로 섞어 정렬하지 않고 원래 phase/id 순서를 따른다.
    for (const auto& pending : staged) {
        auto& item = state.items[pending.item]; if (item.disabled) continue;
        try {
            const auto results = state.host.commit(pending.output, static_cast<std::uint64_t>(pending.output["eventSequence"].AsInt()), state.id);
            if (!results.IsArray() || item.results.Items().size() + results.Items().size() > api::kMaxCommandResultsPerEvent) throw ModBoundaryError("모드 명령 결과 개수 오류");
            // 확정된 원래 요청 사건/명령 번호 순서를 유지한다.
            for (const auto& result : results.Items()) item.results.Push(result);
        } catch (const std::exception& error) { state.Fault(item, error.what()); }
    }
}

// 마지막 사본으로 종료하며 남은 요청/늦은 결과를 새 미션에 넘기지 않는다.
void ModSessionRunner::End(std::string reason) {
    auto& state = *state_; if (state.id.empty()) return;
    if (reason != "leave" && reason != "restart" && reason != "replace" && reason != "destroy") throw std::invalid_argument("모드 Session 종료 사유 오류");
    state.staged.clear();
    if (ActiveCount()) {
        ClockScope pause(state.host);
        // 마지막 사본을 사용하므로 이미 반납 중인 World를 다시 빌리지 않는다.
        for (std::size_t index = 0; index < state.items.size(); ++index) if (state.items[index].sequence) state.Dispatch(index, "sessionEnd", Json::MakeObject().Set("reason", reason), true);
    }
    state.items.clear(); state.id.clear(); state.snapshot = {}; state.nextTick = 0;
}

// 종료 뒤 오류를 저장해 Reset All/삭제한 모드를 되살리지 않는다.
void ModSessionRunner::Dispose() { if (!state_ || state_->closing) return; state_->closing = true; End("destroy"); state_->nextPackages.clear(); state_->sources = {}; state_->sessionSettings.reset();state_->host = {}; }
// 현재 VM을 소유한 생존 모드만 센다.
std::size_t ModSessionRunner::ActiveCount() const { return static_cast<std::size_t>(std::count_if(state_->items.begin(), state_->items.end(), [](const auto& item) { return !item.disabled && item.runtime; })); }
// 호스트/UI의 읽기 전용 진단 값이다.
std::string ModSessionRunner::SessionId() const { return state_->id; }
platform::Json ModSessionRunner::SnapshotCopy()const{return state_->snapshot;} // 보고는 host.snapshot/게임 RNG/시계를 호출하지 않는다.
} // namespace netstorm::client::modding
