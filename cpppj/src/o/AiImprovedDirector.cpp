// 20차 개선 AI의 수명·평가 주기·다리 경로 전환을 구현한다. 기존 전략으로 등록된 AI에는 어떤 hook도 호출하지 않는다.
// (2026-12-24 신규: CP-AI20)
#include "o/AiImprovedDirector.h"
#include <stdexcept>
#include <string>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 AiImprovedDirector 형식의 함수 본문이 있다.
namespace netstorm::o {
namespace { // 이 파일에서만 쓰는 도우미다.
// 개선 전략이 실제로 도달한 경계의 누락을 빈 성공으로 바꾸지 않는다.
template<class Function> const Function& Need(const Function& function) { if (!function) throw std::logic_error("개선 AI 실제 하위 미연결"); return function; }
}

// 생성은 게임 상태를 읽거나 바꾸지 않는다.
AiImprovedDirector::AiImprovedDirector(const double& now, AiImprovedDirectorHooks hooks, AiImprovedWeights weights) : now_(now), hooks_(std::move(hooks)), weights_(weights) {}

// 같은 token의 이전 계획을 통째로 버리고 새 상태로 시작한다.
void AiImprovedDirector::Register(std::uint32_t token, std::uint32_t owner, AiPolicy policy) {
    if (token == 0) return;
    Entry entry; entry.plan.policy = policy; entry.plan.owner = owner; entry.plan.nextEvaluation = now_; // 첫 Update에서 바로 평가한다.
    entries_[token] = std::move(entry);
}
// 본체가 사라진 AI의 계획이 다음 AI에 붙지 않게 지운다.
void AiImprovedDirector::Forget(std::uint32_t token) { entries_.erase(token); }
// 미션 전환 때 모든 계획을 버린다.
void AiImprovedDirector::Clear() { entries_.clear(); }
// 등록되지 않은 token은 기존 전략이다.
AiPolicy AiImprovedDirector::Policy(std::uint32_t token) const { const auto found = entries_.find(token); return found == entries_.end() ? AiPolicy::Legacy1078 : found->second.plan.policy; }
// 개선 전략 항목만 돌려주어 기존 전략 AI에는 이후 동작이 없게 한다.
AiImprovedDirector::Entry* AiImprovedDirector::Find(std::uint32_t token) {
    const auto found = entries_.find(token);
    return found == entries_.end() || found->second.plan.policy != AiPolicy::Improved20 ? nullptr : &found->second;
}
// 같은 결론·같은 거점을 프레임마다 되풀이해 적지 않는다.
void AiImprovedDirector::Log(std::uint32_t token, Entry& entry) {
    if (!hooks_.log || (entry.logged == entry.plan.reason && entry.loggedGeneration == entry.plan.generation)) return;
    entry.logged = entry.plan.reason; entry.loggedGeneration = entry.plan.generation;
    hooks_.log(token, "Improved " + DescribeAiImprovedPlan(entry.plan));
}
// 주기가 되기 전에는 스냅샷도 만들지 않는다.
void AiImprovedDirector::Update(std::uint32_t token) {
    auto* entry = Find(token);
    if (!entry || !(now_ >= entry->plan.nextEvaluation)) return;
    const auto world = Need(hooks_.world)(token);
    entry->bridgePeriod = static_cast<double>(world.bridgePeriod); entry->bridgeStock = world.bridgeStock;
    UpdateAiPriestPlan(entry->priest, world);
    EvaluateAiImprovedPlan(entry->plan, world, weights_);
    entry->plan.nextEvaluation = now_ + weights_.evaluationSeconds;
    Log(token, *entry);
}
// 거점이 생기거나 바뀌거나 없어질 때만 기존 다리 경로 상태를 초기화한다(원본의 목표 변경 때와 같은 초기화).
bool AiImprovedDirector::Bridges(std::uint32_t token) {
    auto* entry = Find(token);
    if (!entry) return false;
    auto& plan = entry->plan;
    if (!plan.foothold.valid) {
        if (plan.overriding) { Need(hooks_.resetPath)(token); plan.overriding = false; } // 원본 목표가 깨끗한 경로 상태에서 다시 시작한다.
        return false;
    }
    if (!plan.overriding || plan.pathGeneration != plan.generation) { Need(hooks_.resetPath)(token); plan.overriding = true; plan.pathGeneration = plan.generation; }
    const auto status = Need(hooks_.advance)(token, plan.foothold.wayX, plan.foothold.wayY); // 우회 중이면 경유점, 아니면 거점 자체다.
    float x{}, y{}; const bool valid = Need(hooks_.pathPoint)(token, x, y);
    NoteAiBridgeProgress(plan, status, valid, x, y, now_, entry->bridgePeriod, entry->bridgeStock, weights_);
    if (!plan.foothold.valid) { Need(hooks_.resetPath)(token); plan.overriding = false; Log(token, *entry); } // 도달/실패 뒤에는 다음 프레임부터 원본 목표가 이어받는다.
    return true;
}
// 기존 전략이면 입력 그대로다.
std::int32_t AiImprovedDirector::AdjustScore(std::uint32_t token, std::uint32_t target, std::int32_t score) { auto* entry = Find(token); return entry ? AdjustAiDropScore(entry->plan, target, score, weights_) : score; }
// 기존 전략이면 항상 허용이다.
bool AiImprovedDirector::AllowRepeat(std::uint32_t token, std::uint32_t target) { auto* entry = Find(token); return entry ? AllowAiRepeat(entry->plan, target) : true; }
// 기존 전략이면 기록하지 않는다.
void AiImprovedDirector::NoteDeployment(std::uint32_t token, std::uint32_t target, float dps) { if (auto* entry = Find(token)) NoteAiDeployment(entry->plan, target, dps, now_, weights_); }
// 기존 전략 항목도 돌려준다(관측에서 정책 이름을 적기 위해서다).
const AiImprovedPlan* AiImprovedDirector::Plan(std::uint32_t token) const { const auto found = entries_.find(token); return found == entries_.end() ? nullptr : &found->second.plan; }
// 개선 전략 항목의 사제 상태만 돌려준다.
AiPriestPlan* AiImprovedDirector::Priest(std::uint32_t token) { auto* entry = Find(token); return entry ? &entry->priest : nullptr; }
// 한 소유자에는 AI 본체가 하나뿐이다.
const AiPriestPlan* AiImprovedDirector::PriestOfOwner(std::uint32_t owner) const {
    // token 오름차순으로 찾는다.
    for (const auto& [token, entry] : entries_) if (entry.plan.owner == owner && entry.plan.policy == AiPolicy::Improved20) return &entry.priest;
    return nullptr;
}
// 소유자 번호가 같은 첫 항목을 돌려준다.
const AiImprovedPlan* AiImprovedDirector::PlanOfOwner(std::uint32_t owner) const {
    // token 오름차순으로 찾는다. 한 소유자에는 AI 본체가 하나뿐이다.
    for (const auto& [token, entry] : entries_) if (entry.plan.owner == owner) return &entry.plan;
    return nullptr;
}
// 등록 수를 돌려준다.
std::size_t AiImprovedDirector::Size() const { return entries_.size(); }
}
