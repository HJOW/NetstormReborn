// 사제 위험 판단의 순수 계산과 기존 사제 행동을 감싸는 연결 계층이다. (2026-12-29 신규: CP1592 CP-AISAFE)
#include "o/AiPriestSafety.h"
#include <algorithm>
#include <cmath>
#include <stdexcept>
#include <string>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 AiPriestGuard 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: Distance, Need, OnLine.
namespace {
// 방향 0..7의 가로·세로 걸음이다(0은 위, 시계 방향). 원본 사격 방향 표와 같다.
constexpr std::array<int, 8> kStepX{0, 1, 1, 1, 0, -1, -1, -1}, kStepY{-1, -1, 0, 1, 1, 1, 0, -1};
// 같은 목적지로 보는 거리(칸)다. 실제 경로는 대상 옆이나 보정한 칸에서 끝난다.
constexpr double kSamePlace = 3.0;
// 건설하러 간 사제는 새 건물에 밀려 옆으로 옮겨지므로 이 거리까지 같은 일로 본다. 가장 큰 건물의 대각선 절반보다 넉넉하다.
constexpr double kBuildPlace = 8.0;
// 두 점의 직선거리다.
double Distance(double ax, double ay, double bx, double by) { const double dx = ax - bx, dy = ay - by; return std::sqrt(dx * dx + dy * dy); }
// 필요한 hook이 없으면 연결 누락을 알린다.
template<class Function> const Function& Need(const Function& function) { if (!function) throw std::logic_error("개선 AI 사제 안전의 연결 누락"); return function; }
// 직선 하나의 사선 안인지 본다. along은 쏘는 방향으로 나아간 거리, across는 옆으로 벗어난 거리다.
bool OnLine(double along, double across, double reach, double halfWidth) { return along >= -halfWidth && along <= reach && std::abs(across) <= halfWidth; }
}

// 사제 위험 판단에 쓰는 기본 가중치를 한 번만 만들어 돌려준다.
const AiPriestSafetyWeights& DefaultAiPriestSafetyWeights() { static const AiPriestSafetyWeights weights; return weights; }

// 까닭마다 정해 둔 시간을 돌려준다.
double AiPriestStaySeconds(AiPriestErrand errand, const AiPriestSafetyWeights& weights) {
    return errand == AiPriestErrand::Rebuild ? weights.workSeconds : errand == AiPriestErrand::Collect ? weights.collectSeconds : weights.buildSeconds;
}
// 다시 세우기만 더 큰 위험을 허용한다.
double AiPriestRiskRatio(AiPriestErrand errand, const AiPriestSafetyWeights& weights) {
    return errand == AiPriestErrand::Rebuild ? weights.urgentRatio : weights.enterRatio;
}
// 거리와 방향을 차례로 본다.
bool AiPriestInFire(const AiImprovedUnit& gun, double x, double y, const AiPriestSafetyWeights& weights) {
    const double reach = static_cast<double>(gun.range) + weights.rangeMargin, dx = x - gun.x, dy = y - gun.y, distance = std::sqrt(dx * dx + dy * dy);
    if (gun.arc == AiGunArc::Any) return distance <= reach;
    if (gun.arc == AiGunArc::Cross) return OnLine(dx, dy, reach, weights.lineHalfWidth) || OnLine(-dx, dy, reach, weights.lineHalfWidth) || OnLine(dy, dx, reach, weights.lineHalfWidth) || OnLine(-dy, dx, reach, weights.lineHalfWidth);
    const auto facing = static_cast<std::size_t>(gun.facing & 7); const double stepX = kStepX[facing], stepY = kStepY[facing], length = std::sqrt(stepX * stepX + stepY * stepY);
    const double along = (dx * stepX + dy * stepY) / length, across = (dx * stepY - dy * stepX) / length;
    if (gun.arc == AiGunArc::Line) return OnLine(along, across, reach, weights.lineHalfWidth);
    return distance <= reach && (distance <= weights.rangeMargin || along >= distance * weights.coneCosine); // 바로 옆은 방향과 관계없이 위험하다고 본다.
}
// 쏠 수 있는 시설의 피해율을 모두 더한다.
double AiPriestThreatAt(const std::vector<AiImprovedUnit>& guns, double x, double y, const AiPriestSafetyWeights& weights) {
    double threat{};
    // 번호 순서로 더해 네 판본의 합이 같게 한다.
    for (const auto& gun : guns) if (gun.hp > 0 && gun.dps > 0.0F && AiPriestInFire(gun, x, y, weights)) threat += static_cast<double>(gun.dps);
    return threat;
}
// 한 칸 간격의 가운데 점마다 위험도를 본다.
double AiPriestRouteDamage(const std::vector<AiImprovedUnit>& guns, const std::vector<AiPriestRoutePoint>& route, const AiPriestSafetyWeights& weights) {
    double damage{};
    // 이웃한 두 점씩 본다.
    for (std::size_t index = 1; index < route.size(); ++index) {
        const auto& from = route[index - 1]; const auto& to = route[index]; const double seconds = to.time - from.time;
        if (!(seconds > 0.0)) continue;
        const double length = Distance(from.x, from.y, to.x, to.y); const auto pieces = std::max(1, static_cast<int>(std::ceil(length)));
        // 나눈 조각마다 그 가운데의 위험도에 조각의 시간을 곱한다.
        for (int piece = 0; piece < pieces; ++piece) {
            const double part = (piece + 0.5) / pieces;
            damage += AiPriestThreatAt(guns, from.x + (static_cast<double>(to.x) - from.x) * part, from.y + (static_cast<double>(to.y) - from.y) * part, weights) * seconds / pieces;
        }
    }
    return damage;
}
// 체력이 낮을수록 같은 피해도 받아들이지 않는다.
bool AiPriestAccepts(double damage, std::int32_t hp, double ratio) { return damage <= 0.0 || (hp > 1 && damage <= static_cast<double>(hp) * ratio); }
// 기한이 남은 자리의 둘레만 뺀다.
bool AiPriestHeld(const AiPriestPlan& plan, double x, double y, double now, const AiPriestSafetyWeights& weights) {
    // 하나라도 가까우면 뺀 자리다.
    for (const auto& hold : plan.holds) if (now < hold.until && Distance(x, y, hold.x, hold.y) <= weights.holdRadius) return true;
    return false;
}
// 같은 자리를 다시 빼면 기한만 늘린다.
void HoldAiPriestSpot(AiPriestPlan& plan, double x, double y, double now, const AiPriestSafetyWeights& weights) {
    std::erase_if(plan.holds, [&](const AiPriestHold& hold) { return !(now < hold.until) || Distance(x, y, hold.x, hold.y) < 0.5; });
    plan.holds.push_back({static_cast<float>(x), static_cast<float>(y), now + weights.holdSeconds});
}
// 땅 위의 사제를 쏠 수 있는 적의 살아 있는 사격 시설만 남긴다.
void UpdateAiPriestPlan(AiPriestPlan& plan, const AiImprovedWorld& world) {
    plan.guns.clear();
    // 스냅샷의 번호 순서를 그대로 둔다.
    for (const auto& unit : world.units) if (unit.kind == AiTargetKind::Gun && unit.owner < world.hostile.size() && world.hostile[unit.owner] && unit.hitsGround && unit.hp > 0 && unit.dps > 0.0F) plan.guns.push_back(unit);
    plan.rebuilding = !world.templeAlive[world.owner] || world.ownWorkshops == 0;
}

// 로그와 관측이 같은 형식을 쓴다.
std::string DescribeAiPriestPlan(const AiPriestPlan& plan) { return "priest spots=" + std::to_string(plan.counters.refusedSpots) + " moves=" + std::to_string(plan.counters.refusedMoves) + " retreats=" + std::to_string(plan.counters.retreats) + " last=" + std::to_string(plan.counters.lastResorts); }

AiPriestGuard::AiPriestGuard(const double& now, AiPriestGuardHooks hooks, AiPriestSafetyWeights weights) : now_(now), hooks_(std::move(hooks)), weights_(weights) {}
// 계획이 없는 기존 전략 AI와 사제가 아닌 객체에는 관여하지 않는다.
AiPriestPlan* AiPriestGuard::Find(std::uint32_t token, std::uint32_t priest) const { auto* plan = Need(hooks_.plan)(token); return plan && priest && Need(hooks_.priest)(priest) ? plan : nullptr; }
// 앞선 탐색의 후보가 새 탐색에 남지 않게 한다.
void AiPriestGuard::BeginSearch(std::uint32_t token) const { if (auto* plan = Need(hooks_.plan)(token)) { plan->fallbackValid = false; plan->fallbackHeld = false; plan->lastResort = false; } }
// 안전한 자리는 원래 판정만 따르고, 위험한 자리는 더 나은 대안일 때만 원래 판정을 불러 기억한다.
bool AiPriestGuard::Candidate(std::uint32_t token, std::uint32_t priest, float x, float y, const std::function<bool()>& legal) const {
    auto* plan = Find(token, priest); if (!plan) return legal();
    const double threat = AiPriestThreatAt(plan->guns, x, y, weights_); const bool held = AiPriestHeld(*plan, x, y, now_, weights_);
    if (!held && AiPriestAccepts(threat * weights_.buildSeconds, Need(hooks_.hitPoints)(priest), AiPriestRiskRatio(AiPriestErrand::Build, weights_))) return legal(); // 다시 세울 때도 안전한 자리를 먼저 찾는다.
    if (plan->fallbackValid && (held > plan->fallbackHeld || (held == plan->fallbackHeld && threat >= plan->fallbackThreat))) return false;
    if (!legal()) return false;
    plan->fallbackValid = true; plan->fallbackHeld = held; plan->fallbackThreat = threat; plan->fallbackX = x; plan->fallbackY = y; ++plan->counters.refusedSpots; return false;
}
// 다시 세울 때만 더 큰 위험을 허용한다. required는 자리만 돌려주고 판단은 Build에 맡긴다.
bool AiPriestGuard::Settle(std::uint32_t token, bool required, float& x, float& y) const {
    auto* plan = Need(hooks_.plan)(token); if (!plan || !plan->fallbackValid || (!plan->rebuilding && !required)) return false;
    x = plan->fallbackX; y = plan->fallbackY; plan->fallbackValid = false; plan->lastResort = plan->rebuilding; if (plan->lastResort) ++plan->counters.lastResorts; return true;
}
// 목적지를 먼저 보고, 이동을 시작한 뒤 실제 경로까지 더해 다시 본다.
bool AiPriestGuard::Move(std::uint32_t token, AiPriestPlan& plan, std::uint32_t priest, float x, float y, AiPriestErrand errand, double ratio, const std::function<void()>& move) const {
    const double stay = AiPriestStaySeconds(errand, weights_); const auto hp = Need(hooks_.hitPoints)(priest);
    // 보내지 않을 때 자리를 빼고 이유를 남긴다.
    const auto refuse = [&](const char* reason) { HoldAiPriestSpot(plan, x, y, now_, weights_); ++plan.counters.refusedMoves; SendHome(token, plan, priest); if (hooks_.log) hooks_.log(token, "Priest refused " + std::string(reason) + " (" + std::to_string(static_cast<int>(x)) + "," + std::to_string(static_cast<int>(y)) + ")"); return false; };
    if (!AiPriestAccepts(AiPriestThreatAt(plan.guns, x, y, weights_) * stay, hp, ratio)) return refuse("spot");
    move(); const auto route = Need(hooks_.route)(priest);
    if (route.empty()) { plan.errand = errand; plan.errandX = x; plan.errandY = y; plan.workUntil = now_ + weights_.workSeconds; return true; } // 이미 도착했거나 원래 이동이 시작되지 않았다.
    const auto& last = route.back();
    if (!AiPriestAccepts(AiPriestRouteDamage(plan.guns, route, weights_) + AiPriestThreatAt(plan.guns, last.x, last.y, weights_) * stay, hp, ratio)) { Need(hooks_.stop)(priest); return refuse("route"); }
    plan.errand = errand; plan.errandX = last.x; plan.errandY = last.y; plan.workUntil = last.time + weights_.workSeconds; plan.nextCheck = now_ + weights_.checkSeconds; return true;
}
// 원래 신전 복귀는 신전 곁이면 아무 일도 하지 않는다. 신전이 위험해도 돌아간다.
void AiPriestGuard::SendHome(std::uint32_t token, AiPriestPlan& plan, std::uint32_t priest) const { plan.errand = AiPriestErrand::None; Need(hooks_.home)(token, priest); }
// 가장 덜 위험한 자리로 고른 목적지는 더 큰 비율을 쓴다.
bool AiPriestGuard::Build(std::uint32_t token, std::uint32_t priest, float x, float y, const std::function<void()>& move) const {
    auto* plan = Find(token, priest); if (!plan) { move(); return true; }
    const auto errand = plan->rebuilding ? AiPriestErrand::Rebuild : AiPriestErrand::Build;
    if (!plan->lastResort && AiPriestHeld(*plan, x, y, now_, weights_)) { SendHome(token, *plan, priest); return false; }
    return Move(token, *plan, priest, x, y, errand, plan->lastResort ? weights_.lastResortRatio : AiPriestRiskRatio(errand, weights_), move);
}
// 잠시 뺀 대상은 다시 묻지 않는다.
bool AiPriestGuard::Collect(std::uint32_t token, std::uint32_t priest, float x, float y, const std::function<void()>& move) const {
    auto* plan = Find(token, priest); if (!plan) { move(); return true; }
    if (AiPriestHeld(*plan, x, y, now_, weights_)) { SendHome(token, *plan, priest); return false; }
    return Move(token, *plan, priest, x, y, AiPriestErrand::Collect, weights_.enterRatio, move);
}
// 목적지만 본다. 경로는 실제로 보낼 때 본다.
bool AiPriestGuard::Allows(std::uint32_t token, std::uint32_t priest, float x, float y) const {
    const auto* plan = Find(token, priest); if (!plan) return true;
    return !AiPriestHeld(*plan, x, y, now_, weights_) && AiPriestAccepts(AiPriestThreatAt(plan->guns, x, y, weights_) * weights_.collectSeconds, Need(hooks_.hitPoints)(priest), weights_.enterRatio);
}
// 하러 간 일이 없으면 신전이 위험해도 건드리지 않는다. 의식과 건설 예약은 끊지 않는다.
bool AiPriestGuard::Watch(std::uint32_t token, std::uint32_t priest) const {
    auto* plan = Find(token, priest); if (!plan || plan->errand == AiPriestErrand::None || now_ < plan->nextCheck) return false;
    plan->nextCheck = now_ + weights_.checkSeconds; if (Need(hooks_.occupied)(priest)) return false;
    const auto at = Need(hooks_.position)(priest); const auto route = Need(hooks_.route)(priest); const bool moving = !route.empty(), collecting = plan->errand == AiPriestErrand::Collect;
    const double endX = moving ? route.back().x : at[0], endY = moving ? route.back().y : at[1];
    if (Distance(endX, endY, plan->errandX, plan->errandY) > (collecting ? kSamePlace : kBuildPlace)) { plan->errand = AiPriestErrand::None; return false; } // 원래 행동이나 미션 대본이 다른 곳으로 옮겼다. 하러 간 일은 끝난 것으로 본다.
    if (!moving && !collecting) { // 건설을 시작할 시간이 지나면 위험하지 않아도 신전으로 돌아간다.
        if (now_ <= plan->workUntil) return false;
        SendHome(token, *plan, priest); return !Need(hooks_.route)(priest).empty();
    }
    const double damage = AiPriestRouteDamage(plan->guns, route, weights_) + AiPriestThreatAt(plan->guns, endX, endY, weights_) * AiPriestStaySeconds(plan->errand, weights_), ratio = !collecting && plan->lastResort ? weights_.lastResortRatio : AiPriestRiskRatio(plan->errand, weights_);
    if (AiPriestAccepts(damage, Need(hooks_.hitPoints)(priest), ratio + weights_.leaveMargin)) return false;
    HoldAiPriestSpot(*plan, endX, endY, now_, weights_); ++plan->counters.retreats; if (moving) Need(hooks_.stop)(priest);
    if (hooks_.log) hooks_.log(token, "Priest returns to temple from (" + std::to_string(static_cast<int>(endX)) + "," + std::to_string(static_cast<int>(endY)) + ")");
    SendHome(token, *plan, priest); return true;
}
}
