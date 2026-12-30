// 20차 개선 AI의 순수 전략 계산이다. 난수·벽시각·전역 상태를 쓰지 않으며 삼각함수도 쓰지 않는다(판본 사이의 결과 차이를 없애려고 방위는 고정 표를 쓴다).
// (2026-12-24 신규: CP-AI20)
#include "o/AiImprovedStrategy.h"
#include <algorithm>
#include <cmath>
#include <limits>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 SelectAiPolicy, AiPolicyName, ClassifyAiTarget 등 함수가 있다.
namespace netstorm::o {
namespace { // 이 파일에서만 쓰는 상수와 도우미다.
// 공격 계획의 표적이 아닌 TYPE flags2 비트다(섬 2, 다리 4, 폭탄 0x100, guy 0x400, fringe 0x1000, 매장물 0x2000, 수정 0x8000, edgefarm 0x80000,
// 비행체 0x100000, 다이스 0x400000, 3x3 섬 0x1000000, 가짜 객체 0x2000000, 간헐천 0x10000000, 거주 구역 0x40000000).
constexpr std::uint32_t kIgnoredFlags = 0x2U | 0x4U | 0x100U | 0x400U | 0x1000U | 0x2000U | 0x8000U | 0x80000U | 0x100000U | 0x400000U | 0x1000000U | 0x2000000U | 0x10000000U | 0x40000000U;
// 거점 후보의 여덟 방위 단위 벡터다(동부터 45도 간격). 대각선 성분은 1/sqrt(2)의 고정 근삿값이다.
constexpr double kDiagonal = 0.7071067811865476;
// 거점 후보 위치를 만들 때 쓰는 여덟 방위의 단위 벡터 표이다.
constexpr std::array<std::array<double, 2>, 8> kDirections{{{1.0, 0.0}, {kDiagonal, kDiagonal}, {0.0, 1.0}, {-kDiagonal, kDiagonal}, {-1.0, 0.0}, {-kDiagonal, -kDiagonal}, {0.0, -1.0}, {kDiagonal, -kDiagonal}}};
// hpPerSec이 없는 새집(group 3)의 화력 대용값이다. 비행체 한 무리의 지속 피해를 낮게 잡은 값이다.
constexpr float kAviaryDps = 8.0F;
// TYPE group 번호 가운데 새집(aviary)이다.
constexpr std::int32_t kAviaryGroup = 3;
// 자기 기술의 대표 사거리를 모를 때 쓰는 기본값이다(썬 캐논 20과 아처 9 사이).
constexpr double kDefaultReach = 12.0;
// 대표 사거리의 상한, 사거리에서 빼는 여유, 물러날 거리 후보 사이의 간격과 개수, 물러날 거리의 하한이다.
constexpr double kReachCap = 20.0, kReachMargin = 2.0, kRadiusStep = 2.0, kMinimumStandoff = 3.0;
constexpr int kRadiusCount = 3;
// 예정 화력·제외 목록이 끝없이 자라지 않게 하는 상한이다.
constexpr std::size_t kMaximumReservations = 64, kMaximumHolds = 64;
// 아직 거점에 다가간 적이 없음을 뜻하는 거리다.
constexpr double kFar = 1.0e9;

// 두 점 사이의 거리다.
double Distance(double ax, double ay, double bx, double by) { const double dx = ax - bx, dy = ay - by; return std::sqrt(dx * dx + dy * dy); }
// 번호 오름차순 메모에서 표적을 찾는다. 없으면 nullptr이다.
template<class Notes> auto FindNote(Notes& notes, std::uint32_t sid) -> decltype(&notes[0]) {
    const auto found = std::lower_bound(notes.begin(), notes.end(), sid, [](const AiImprovedTargetNote& note, std::uint32_t value) { return note.sid < value; });
    return found != notes.end() && found->sid == sid ? &*found : nullptr;
}
// 번호 오름차순 스냅샷에서 객체를 찾는다. 없으면 nullptr이다.
const AiImprovedUnit* FindUnit(const AiImprovedWorld& world, std::uint32_t sid) {
    const auto found = std::lower_bound(world.units.begin(), world.units.end(), sid, [](const AiImprovedUnit& unit, std::uint32_t value) { return unit.sid < value; });
    return found != world.units.end() && found->sid == sid ? &*found : nullptr;
}
// 이 AI가 공격 대상으로 삼을 수 있는 살아 있는 적 객체인지 돌려준다.
bool IsHostileTarget(const AiImprovedWorld& world, const AiImprovedUnit& unit) {
    return unit.owner < world.hostile.size() && world.hostile[unit.owner] && unit.kind != AiTargetKind::Ignored && unit.hp > 0;
}
// 표적이 지금 제외 중인지 돌려준다.
bool IsHeld(const AiImprovedPlan& plan, std::uint32_t sid, double now) {
    // 제외 목록에서 아직 기한이 남은 같은 번호를 찾는다.
    for (const auto& hold : plan.holds) if (hold.sid == sid && hold.until > now) return true;
    return false;
}
// 표적을 지정 시간 동안 거점 후보에서 뺀다. 이미 있으면 기한만 늘린다.
void Hold(AiImprovedPlan& plan, std::uint32_t sid, double until) {
    // 같은 번호의 기존 항목을 먼저 찾는다.
    for (auto& hold : plan.holds) if (hold.sid == sid) { hold.until = std::max(hold.until, until); return; }
    if (plan.holds.size() >= kMaximumHolds) plan.holds.erase(plan.holds.begin()); // 가장 오래된 항목을 버려 상한을 지킨다.
    plan.holds.push_back({sid, until});
}
// 거점을 해제한다. 기존 다리 경로 상태의 초기화는 Session 쪽이 overriding 변화를 보고 수행한다.
void ClearFoothold(AiImprovedPlan& plan) { plan.foothold = {}; }
// 가장 가까운 자기 지면 표본(없으면 본진)까지의 거리와 그 위치를 돌려준다.
double NearestAnchor(const AiImprovedWorld& world, double x, double y, double& ax, double& ay) {
    double best = Distance(x, y, world.homeX, world.homeY); ax = world.homeX; ay = world.homeY;
    // 모든 자기 다리·신전 표본을 견준다. 같은 거리면 먼저 나온 표본을 유지한다.
    for (const auto& anchor : world.anchors) { const double current = Distance(x, y, anchor[0], anchor[1]); if (current < best) { best = current; ax = anchor[0]; ay = anchor[1]; } }
    return best;
}
// 거점에서 표적까지 허용하는 가장 먼 거리다. 자기 대표 사거리(없으면 기본값)에서 여유를 뺀다. 자기 다리가 이 거리 안에 있으면 이미 사격 위치다.
double Standoff(const AiImprovedWorld& world) {
    const double reach = world.reach > 0.0F ? static_cast<double>(world.reach) : kDefaultReach;
    return std::max(kMinimumStandoff, std::min(reach, kReachCap) - kReachMargin);
}
// 칸과 그 둘레 한 칸(3×3)이 모두 열린 하늘인지 돌려준다. 조회가 없으면 모두 열려 있다고 본다.
bool OpenSky(const AiImprovedWorld& world, double x, double y) {
    if (!world.cell) return true;
    const auto cx = static_cast<std::int32_t>(x), cy = static_cast<std::int32_t>(y);
    // 3×3 칸 가운데 하나라도 막혀 있으면 다리 끝을 둘 수 없다.
    for (std::int32_t dy = -1; dy <= 1; ++dy) for (std::int32_t dx = -1; dx <= 1; ++dx) if (world.cell(cx + dx, cy + dy) != AiCell::Open) return false;
    return true;
}
// 자기 지면 (ax,ay)에서 거점 (x,y)까지의 직선을 한 칸 간격으로 살펴 남의 섬·다리·시설에 가로막히는지 돌려준다.
// 기존 다리 탐색은 목표와의 거리만 줄여 가므로, 직선이 막힌 지점은 섬을 돌아가지 못하고 멈추기 쉽다. 자기 칸은 지나온 자리로 보고 허용한다.
bool ClearLine(const AiImprovedWorld& world, double ax, double ay, double x, double y) {
    if (!world.cell) return true;
    const double distance = Distance(ax, ay, x, y);
    const auto steps = static_cast<std::int32_t>(std::ceil(distance));
    // 양 끝을 뺀 사이 칸을 차례로 본다.
    for (std::int32_t index = 1; index < steps; ++index) {
        const double px = ax + (x - ax) * index / steps, py = ay + (y - ay) * index / steps;
        if (world.cell(static_cast<std::int32_t>(std::floor(px)), static_cast<std::int32_t>(std::floor(py))) == AiCell::Foreign) return false;
    }
    return true;
}
// 표적의 남은 필요 가치(전략 가치 × 아직 덮이지 않은 비율)다.
double Need(const AiImprovedTargetNote& note) { return static_cast<double>(note.value) * (1.0 - note.coverage); }
// 한 번의 평가 안에서 우회 격자를 필요할 때 한 번만 만든다.
struct RouteCache {
    bool built{};       // 격자를 이미 만들었으면 참이다.
    AiRouteField field; // 만들어 둔 격자다.
    // 처음 필요할 때 만들고 같은 격자를 돌려준다.
    const AiRouteField& Get(const AiImprovedWorld& world) { if (!built) { field = BuildAiRouteField(world); built = true; } return field; }
};
// 좌표가 속한 블록 번호다. 지도 밖이면 -1이다.
std::int32_t RouteBlock(double x, double y) {
    const auto bx = static_cast<std::int32_t>(std::floor(x)) / AiRouteField::kCell, by = static_cast<std::int32_t>(std::floor(y)) / AiRouteField::kCell;
    if (x < 0.0 || y < 0.0 || bx >= AiRouteField::kSize || by >= AiRouteField::kSize) return -1;
    return by * AiRouteField::kSize + bx;
}
// 거점 (x,y)로 가는 우회 경로 위에서 지금 다리를 보낼 경유점을 정한다. 거점 쪽에서부터 거슬러 오며, 가장 가까운 자기 지면에서 직선으로 닿는 첫 블록 중심을 고른다.
// 그런 블록이 없으면 출발 쪽에서 아직 자기 지면이 닿지 않은 첫 블록 중심을 쓴다(원본 탐색이 시도하고, 못 가면 정체 판단이 포기한다).
void RouteWaypoint(const AiImprovedWorld& world, const AiRouteField& field, double x, double y, const AiImprovedWeights& weights, double& wayX, double& wayY) {
    wayX = x; wayY = y;
    std::int32_t block = RouteBlock(x, y);
    double fallbackX = x, fallbackY = y;
    // 부모 사슬을 따라 출발 블록까지 거슬러 간다. 사슬 길이는 걸음 수를 넘지 않는다.
    for (std::int32_t guard = 0; block >= 0 && guard <= AiRouteField::kSize * AiRouteField::kSize; ++guard) {
        const double cx = (block % AiRouteField::kSize) * AiRouteField::kCell + AiRouteField::kCell / 2, cy = (block / AiRouteField::kSize) * AiRouteField::kCell + AiRouteField::kCell / 2;
        double ax{}, ay{}; const double distance = NearestAnchor(world, cx, cy, ax, ay);
        if (distance >= weights.arriveDistance) {
            if (ClearLine(world, ax, ay, cx, cy)) { wayX = cx; wayY = cy; return; }
            fallbackX = cx; fallbackY = cy; // 출발 쪽에 더 가까운 미도달 블록으로 계속 바꿔 간다.
        }
        block = field.parent[static_cast<std::size_t>(block)];
    }
    wayX = fallbackX; wayY = fallbackY;
}
// 거점 좌표 평가의 본체다. 우회가 필요하면 detour에 참을 적는다(경유점은 고른 뒤에 한 번만 계산한다).
std::optional<double> ScorePoint(const AiImprovedWorld& world, const AiImprovedTargetNote& note, double x, double y, const AiImprovedWeights& weights, AiImprovedReason& reason, RouteCache& route, bool& detour);
// 거점을 포기하고 표적을 실패 기한만큼 제외한다.
void FailFoothold(AiImprovedPlan& plan, double now, const AiImprovedWeights& weights) {
    Hold(plan, plan.foothold.target, now + weights.failedHoldSeconds); ClearFoothold(plan); ++plan.counters.failed; plan.reason = AiImprovedReason::Failed;
}
}

// 데모·편집·멀티플레이는 명시 지정보다 먼저 기존 전략으로 고정한다.
AiPolicy SelectAiPolicy(const AiPolicyQuery& query) {
    if (query.demo || query.editor || query.multiplayer) return AiPolicy::Legacy1078;
    if (query.forced) return *query.forced;
    if (query.testAlly) return AiPolicy::Improved20;
    if (!query.enemyOfLocal && query.level == AiDifficulty::VeryEasy) return AiPolicy::Improved20; // 아주 쉬움의 일반 동맹은 메인 Options 정책으로 개선 전략을 쓴다.
    if (query.enemyOfLocal && (query.level == AiDifficulty::Hard || query.level == AiDifficulty::VeryHard)) return AiPolicy::Improved20;
    return AiPolicy::Legacy1078;
}
// 테스트 인자와 덤프가 쓰는 이름이다.
const char* AiPolicyName(AiPolicy policy) { return policy == AiPolicy::Improved20 ? "improved" : "legacy"; }

// 제외 비트를 먼저 보고, 사제→신전→워크샾→제단→운반체→공급→방어벽→사격 시설→일반 시설 순으로 정한다.
AiTargetKind ClassifyAiTarget(std::uint32_t flags2, std::int32_t group) {
    if (flags2 & kIgnoredFlags) return AiTargetKind::Ignored;
    if (flags2 & 0x200000U) return AiTargetKind::Priest;
    if (flags2 & 0x200U) return AiTargetKind::Temple;
    if (flags2 & 0x4000U) return AiTargetKind::Workshop;
    if (flags2 & 0x80000000U) return AiTargetKind::Altar;
    if (flags2 & 0x30000U) return AiTargetKind::Carrier;
    if (flags2 & 0x800U) return AiTargetKind::Supply;
    if (flags2 & 0x4000000U) return AiTargetKind::Blocker;
    if (flags2 & 0x28000000U) return AiTargetKind::Gun;
    if (flags2 & 0x40000U) return group == kAviaryGroup ? AiTargetKind::Gun : AiTargetKind::Generic; // 새집은 비행체로 공격하므로 화력·위협 계산에 넣는다.
    return AiTargetKind::Ignored;
}
// 새집만 대용값을 쓰고 나머지는 TYPE 값 그대로다.
float AiUnitDps(std::int32_t group, float typeDps) { return group == kAviaryGroup && !(typeDps > 0.0F) ? kAviaryDps : typeDps; }
// 세 핵심 종류만 참이다.
bool IsAiCoreTarget(AiTargetKind kind) { return kind == AiTargetKind::Workshop || kind == AiTargetKind::Temple || kind == AiTargetKind::Priest; }
// 한 번 만든 기본값을 모든 호출이 공유한다.
const AiImprovedWeights& DefaultAiImprovedWeights() { static const AiImprovedWeights weights; return weights; }

// 결론 이름은 덤프와 반복 비교 도구가 그대로 읽는다.
const char* AiImprovedReasonName(AiImprovedReason reason) {
    switch (reason) {
    case AiImprovedReason::NoEnemy: return "no-enemy";
    case AiImprovedReason::AbilityOff: return "ability-off";
    case AiImprovedReason::EconomyFirst: return "economy-first";
    case AiImprovedReason::NoTarget: return "no-target";
    case AiImprovedReason::AllCovered: return "all-covered";
    case AiImprovedReason::TooDangerous: return "too-dangerous";
    case AiImprovedReason::Blocked: return "blocked";
    case AiImprovedReason::Outgunned: return "outgunned";
    case AiImprovedReason::InPosition: return "in-position";
    case AiImprovedReason::Selected: return "selected";
    case AiImprovedReason::Kept: return "kept";
    case AiImprovedReason::Reached: return "reached";
    case AiImprovedReason::Failed: return "failed";
    case AiImprovedReason::Losses: return "losses";
    default: return "none";
    }
}

// 종류별 기본 가치에 상황 가산을 더한다. 가산은 모두 유한하며 손실 상한과 함께 비교된다.
std::int32_t AiTargetValue(const AiImprovedWorld& world, const AiImprovedUnit& target, const AiImprovedWeights& weights) {
    std::int32_t value{};
    switch (target.kind) {
    case AiTargetKind::Workshop: value = weights.workshopValue; break;
    case AiTargetKind::Temple: value = weights.templeValue; break;
    case AiTargetKind::Priest: value = target.owner < world.templeAlive.size() && world.templeAlive[target.owner] ? weights.shieldedPriestValue : weights.priestValue; break;
    case AiTargetKind::Supply: value = weights.supplyValue; break;
    case AiTargetKind::Altar: value = weights.altarValue; break;
    case AiTargetKind::Carrier: value = weights.carrierValue; break;
    case AiTargetKind::Blocker: value = weights.blockerValue; break;
    case AiTargetKind::Gun: {
        value = weights.genericValue + static_cast<std::int32_t>(std::clamp(static_cast<double>(target.dps), 0.0, 1000.0)); // 위협이 큰 사격 시설일수록 가치가 높다.
        if (target.range > 0.0F && Distance(target.x, target.y, world.homeX, world.homeY) <= static_cast<double>(target.range)) value += weights.homeThreatValue; // 본진을 사거리에 둔 시설의 제거가 먼저다.
        break;
    }
    case AiTargetKind::Generic: value = weights.genericValue; break;
    default: return 0;
    }
    if (target.holdsOwnPriest) return value + weights.rescueValue; // 구출 표적은 주 적이 아니어도 줄이지 않는다.
    if (world.enemy != 0 && target.owner != world.enemy) value /= 2; // 기존 AI와 같이 주 적이 아닌 소유자의 표적은 절반이다.
    return value;
}

// 관측은 결과(체력 감소)만 본다. 어느 시설이 어느 표적을 쏘는지 추정하면 실제 사격 규칙과 어긋나 덮임을 과대평가하게 된다.
double ObserveAiDamage(AiImprovedDamageSample& sample, std::int32_t hp, double now, const AiImprovedWeights& weights) {
    double rate{};
    if (now > sample.olderTime && sample.olderHp > hp) rate = static_cast<double>(sample.olderHp - hp) / (now - sample.olderTime);
    if (now - sample.recentTime >= weights.damageWindowSeconds) { sample.olderHp = sample.recentHp; sample.olderTime = sample.recentTime; sample.recentHp = hp; sample.recentTime = now; } // 창을 한 칸 민다.
    return rate;
}
// 기한이 지난 예약은 세지 않는다.
double AiReservedDps(const std::vector<AiImprovedReservation>& reservations, std::uint32_t target, double now) {
    double total{};
    // 같은 표적의 유효한 예약을 모두 더한다.
    for (const auto& reservation : reservations) if (reservation.target == target && reservation.until > now && reservation.dps > 0.0F) total += static_cast<double>(reservation.dps);
    return total;
}

// 화력×시간을 체력으로 나눈 값을 1에서 자른다.
double AiCoverage(std::int32_t hp, double dps, double horizonSeconds) {
    if (!(dps > 0.0) || !(horizonSeconds > 0.0)) return 0.0;
    const double health = hp < 1 ? 1.0 : static_cast<double>(hp);
    return std::min(1.0, dps * horizonSeconds / health);
}

// 출발 블록(자기 다리·본진)에서 너비 우선으로 넓힌다. 블록 16칸 가운데 하나라도 남의 것이면 지날 수 없다.
AiRouteField BuildAiRouteField(const AiImprovedWorld& world) {
    AiRouteField field; field.steps.fill(-1); field.parent.fill(-1);
    constexpr std::int32_t size = AiRouteField::kSize, cell = AiRouteField::kCell;
    std::array<std::int8_t, size * size> passable{}; // 0 미확인, 1 지날 수 있음, 2 막힘이다. 필요한 블록만 점유를 읽는다.
    const auto open = [&world, &passable](std::int32_t block) { // 블록의 16칸을 처음 볼 때만 읽어 둔다.
        auto& state = passable[static_cast<std::size_t>(block)];
        if (state != 0) return state == 1;
        state = 1;
        if (world.cell) {
            const std::int32_t left = (block % size) * cell, top = (block / size) * cell;
            // 한 칸이라도 남의 섬·다리·시설이면 막힌 블록이다.
            for (std::int32_t dy = 0; dy < cell && state == 1; ++dy) for (std::int32_t dx = 0; dx < cell; ++dx) if (world.cell(left + dx, top + dy) == AiCell::Foreign) { state = 2; break; }
        }
        return state == 1;
    };
    std::vector<std::int32_t> queue; queue.reserve(size * size);
    const auto seed = [&field, &queue](double x, double y) { // 자기 지면이 있는 블록을 걸음 0의 출발점으로 넣는다.
        const auto block = RouteBlock(x, y);
        if (block >= 0 && field.steps[static_cast<std::size_t>(block)] < 0) { field.steps[static_cast<std::size_t>(block)] = 0; queue.push_back(block); }
    };
    seed(world.homeX, world.homeY);
    // 자기 다리 표본을 스냅샷 순서로 넣은 뒤 블록 번호 순서로 정렬해 출발 순서를 고정한다.
    for (const auto& anchor : world.anchors) seed(anchor[0], anchor[1]);
    std::sort(queue.begin(), queue.end());
    constexpr std::array<std::array<std::int32_t, 2>, 4> neighbors{{{1, 0}, {0, 1}, {-1, 0}, {0, -1}}}; // 동·남·서·북이다.
    // 들어간 순서대로 꺼내며 이웃을 넓힌다.
    for (std::size_t head = 0; head < queue.size(); ++head) {
        const auto block = queue[head]; const std::int32_t bx = block % size, by = block / size;
        // 네 이웃을 고정 순서로 본다.
        for (const auto& step : neighbors) {
            const std::int32_t nx = bx + step[0], ny = by + step[1];
            if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
            const std::int32_t next = ny * size + nx;
            if (field.steps[static_cast<std::size_t>(next)] >= 0 || !open(next)) continue;
            field.steps[static_cast<std::size_t>(next)] = static_cast<std::int16_t>(field.steps[static_cast<std::size_t>(block)] + 1);
            field.parent[static_cast<std::size_t>(next)] = static_cast<std::int16_t>(block);
            queue.push_back(next);
        }
    }
    return field;
}

// 공개 평가는 자기만의 우회 격자를 쓴다(여러 지점을 견주는 선택 함수는 격자 하나를 나눠 쓴다).
std::optional<double> ScoreAiFootholdPoint(const AiImprovedWorld& world, const AiImprovedTargetNote& note, const AiImprovedUnit& target, double x, double y, const AiImprovedWeights& weights, AiImprovedReason& reason) {
    static_cast<void>(target); RouteCache route; bool detour{};
    return ScorePoint(world, note, x, y, weights, reason, route, detour);
}
// 이 파일 안에서만 쓰는 도우미다: ScorePoint.
namespace {
// 지도 가장자리·이미 확보한 위치·손실 상한·경로를 차례로 걸러 낸 뒤 점수를 계산한다.
std::optional<double> ScorePoint(const AiImprovedWorld& world, const AiImprovedTargetNote& note, double x, double y, const AiImprovedWeights& weights, AiImprovedReason& reason, RouteCache& route, bool& detour) {
    detour = false;
    const double limit = static_cast<double>(world.mapLimit);
    if (!(x > weights.edgeMargin && y > weights.edgeMargin && x < limit - weights.edgeMargin && y < limit - weights.edgeMargin)) return std::nullopt;
    if (!OpenSky(world, x, y)) { reason = AiImprovedReason::Blocked; return std::nullopt; }
    double ax{}, ay{}; const double distance = NearestAnchor(world, x, y, ax, ay);
    if (distance < weights.arriveDistance) { reason = AiImprovedReason::InPosition; return std::nullopt; }
    double threat{};
    // 이 지점을 사거리(여유 1칸)에 둔 살아 있는 적 사격 시설의 화력을 모두 더한다.
    for (const auto& gun : world.units) {
        if (!IsHostileTarget(world, gun) || gun.kind != AiTargetKind::Gun || !(gun.dps > 0.0F)) continue;
        if (Distance(x, y, gun.x, gun.y) <= static_cast<double>(gun.range) + 1.0) threat += static_cast<double>(gun.dps);
    }
    const double budget = note.rescue ? weights.rescueThreatBudget : IsAiCoreTarget(note.kind) ? weights.coreThreatBudget : weights.threatBudget;
    if (threat > budget) { reason = AiImprovedReason::TooDangerous; return std::nullopt; }
    double travel = distance; // 다리로 가야 하는 거리다.
    if (!ClearLine(world, ax, ay, x, y)) { // 직선이 막혔으면 우회 격자로 닿는지 본다.
        const auto block = RouteBlock(x, y); const auto steps = block < 0 ? std::int16_t{-1} : route.Get(world).steps[static_cast<std::size_t>(block)];
        if (steps < 0 || steps > weights.detourLimitSteps) { reason = AiImprovedReason::Blocked; return std::nullopt; }
        travel = std::max(distance, static_cast<double>(steps) * AiRouteField::kCell); detour = true;
    }
    const double score = Need(note) * 100.0 / (100.0 + travel * weights.distanceScale) - threat * weights.threatWeight;
    if (!(score > 0.0)) { reason = AiImprovedReason::TooDangerous; return std::nullopt; }
    return score;
}
}

// 표적마다 정면(가장 가까운 자기 지면 쪽)과 여덟 방위의 물러난 지점을 평가해 최고 점수를 고른다.
AiImprovedFoothold ChooseAiFoothold(const AiImprovedWorld& world, const AiImprovedPlan& plan, const AiImprovedWeights& weights, AiImprovedReason& reason, bool rescueOnly) {
    AiImprovedFoothold best; bool anyTarget{}, anyNeed{}, anyDanger{}, anyInPosition{}, anyBlocked{};
    const double standoff = Standoff(world); RouteCache route;
    // 표적 메모를 번호 순서로 방문한다. 동점은 먼저 나온 후보가 유지된다.
    for (const auto& note : plan.targets) {
        if (rescueOnly && !note.rescue) continue; // 자원이 먼저일 때는 구출만 예외다.
        anyTarget = true;
        if (Need(note) < weights.minimumNeed) continue;
        anyNeed = true;
        if (IsHeld(plan, note.sid, world.now)) continue;
        const auto* target = FindUnit(world, note.sid);
        if (!target) continue;
        double ax{}, ay{}; const double anchorDistance = NearestAnchor(world, target->x, target->y, ax, ay);
        if (anchorDistance <= standoff) { anyInPosition = true; continue; } // 자기 다리가 이미 사거리 안에 닿은 표적은 다리 대신 배치가 맡는다.
        // 물러날 거리는 사거리 끝에서부터 안쪽으로 세 단계다. 바깥쪽 후보를 먼저 보므로 동점이면 더 안전한 바깥쪽이 남는다.
        for (int step = 0; step < kRadiusCount; ++step) {
            const double radius = std::max(kMinimumStandoff, standoff - kRadiusStep * step);
            if (step > 0 && radius >= standoff - kRadiusStep * (step - 1)) break; // 하한에 걸려 같은 거리를 되풀이하지 않는다.
            // 후보 0은 정면(자기 지면 방향), 1..8은 고정 방위다.
            for (std::size_t index = 0; index <= kDirections.size(); ++index) {
                double dx{}, dy{};
                if (index == 0) { dx = (ax - target->x) / anchorDistance; dy = (ay - target->y) / anchorDistance; }
                else { dx = kDirections[index - 1][0]; dy = kDirections[index - 1][1]; }
                const double x = std::floor(target->x + dx * radius), y = std::floor(target->y + dy * radius); // 칸 좌표로 내려 판본 사이의 소수 차이를 없앤다.
                AiImprovedReason local{AiImprovedReason::None}; bool detour{};
                const auto score = ScorePoint(world, note, x, y, weights, local, route, detour);
                if (!score) { if (local == AiImprovedReason::TooDangerous) anyDanger = true; else if (local == AiImprovedReason::InPosition) anyInPosition = true; else if (local == AiImprovedReason::Blocked) anyBlocked = true; continue; }
                if (!best.valid || *score > best.score) best = {true, note.sid, static_cast<float>(x), static_cast<float>(y), *score, note.rescue, static_cast<float>(x), static_cast<float>(y), detour};
            }
        }
    }
    if (best.valid && best.detour) { // 고른 거점이 우회 거점이면 지금 보낼 경유점을 한 번 계산한다.
        double wayX{}, wayY{}; RouteWaypoint(world, route.Get(world), best.x, best.y, weights, wayX, wayY);
        best.wayX = static_cast<float>(wayX); best.wayY = static_cast<float>(wayY);
    }
    if (best.valid) reason = AiImprovedReason::Selected;
    else if (anyDanger) reason = AiImprovedReason::TooDangerous;
    else if (anyBlocked) reason = AiImprovedReason::Blocked;
    else if (anyInPosition) reason = AiImprovedReason::InPosition;
    else if (anyTarget && !anyNeed) reason = AiImprovedReason::AllCovered;
    else if (anyTarget) reason = AiImprovedReason::AllCovered; // 필요는 있으나 모두 제외 중이면 기다린다.
    else reason = AiImprovedReason::NoTarget;
    return best;
}

// 표적 메모 갱신 → 관문 → 손실 한도 → 현재 거점 재평가 → 새 거점 선택 순서다.
void EvaluateAiImprovedPlan(AiImprovedPlan& plan, const AiImprovedWorld& world, const AiImprovedWeights& weights) {
    ++plan.counters.evaluations;
    const double now = world.now;
    std::erase_if(plan.holds, [now](const AiImprovedHold& hold) { return !(hold.until > now); });
    std::erase_if(plan.reservations, [now](const AiImprovedReservation& reservation) { return !(reservation.until > now); });
    std::int32_t guns{}; double ownPower{}, enemyPower{};
    // 살아 있는 자기 사격 시설 수(손실 추적용)와 양쪽의 화력 합(전력 비교용)을 센다.
    for (const auto& unit : world.units) {
        if (unit.kind != AiTargetKind::Gun || unit.hp <= 0) continue;
        if (unit.owner == world.owner) { ++guns; ownPower += unit.dps > 0.0F ? static_cast<double>(unit.dps) : 0.0; }
        else if (IsHostileTarget(world, unit)) enemyPower += unit.dps > 0.0F ? static_cast<double>(unit.dps) : 0.0;
    }
    // 지난 평가보다 줄어든 시설 하나마다 손실 시각을 적고, 창을 벗어난 기록은 버린다.
    for (std::int32_t lost = plan.lastGuns - guns; lost > 0; --lost) plan.lossTimes.push_back(now);
    std::erase_if(plan.lossTimes, [now, &weights](double time) { return now - time > weights.lossWindowSeconds; });
    plan.lastGuns = guns;
    std::vector<AiImprovedDamageSample> samples; samples.reserve(plan.samples.size()); // 이번 평가에 살아 있는 표적의 표본만 남긴다.
    plan.targets.clear(); bool rescueActive{};
    // 살아 있는 적 표적마다 가치와 덮임을 적는다. 스냅샷이 번호 순서이므로 메모도 번호 순서다.
    for (const auto& unit : world.units) {
        if (!IsHostileTarget(world, unit)) continue;
        AiImprovedTargetNote note; note.sid = unit.sid; note.kind = unit.kind; note.value = AiTargetValue(world, unit, weights); note.rescue = unit.holdsOwnPriest;
        note.vulnerablePriest = unit.kind == AiTargetKind::Priest && !(unit.owner < world.templeAlive.size() && world.templeAlive[unit.owner]);
        const auto found = std::lower_bound(plan.samples.begin(), plan.samples.end(), unit.sid, [](const AiImprovedDamageSample& item, std::uint32_t value) { return item.sid < value; });
        AiImprovedDamageSample sample = found != plan.samples.end() && found->sid == unit.sid ? *found : AiImprovedDamageSample{unit.sid, unit.hp, now, unit.hp, now};
        const double dps = ObserveAiDamage(sample, unit.hp, now, weights) + AiReservedDps(plan.reservations, unit.sid, now); // 실제 피해율 + 방금 배치한 시설의 예정 화력이다.
        samples.push_back(sample);
        const double horizon = note.rescue ? weights.rescueHorizonSeconds : weights.horizonSeconds;
        note.coverage = AiCoverage(unit.hp, dps, horizon);
        note.saturated = !note.rescue && dps * horizon >= weights.saturationRatio * (unit.hp < 1 ? 1.0 : static_cast<double>(unit.hp)); // 과잉 피해는 추가 이득이 아니다.
        rescueActive = rescueActive || note.rescue;
        plan.targets.push_back(note);
    }
    plan.samples = std::move(samples);
    if (plan.idleGrantUntil > 0.0 && now >= plan.idleGrantUntil) { plan.idleGrantUntil = 0.0; plan.geyserIdleSince = -1.0; } // 내준 시간이 끝나면 자원 다리가 다시 한가한지부터 새로 잰다.
    if (!plan.overriding) { // 거점용으로 경로 상태를 쓰는 동안에는 자원 다리의 한가함을 관측할 수 없다.
        if (world.geyserIdle) { if (plan.geyserIdleSince < 0.0) plan.geyserIdleSince = now; } else plan.geyserIdleSince = -1.0;
        if (plan.geyserIdleSince >= 0.0 && now - plan.geyserIdleSince >= weights.geyserIdleSeconds) plan.idleGrantUntil = now + weights.idleSliceSeconds;
    }
    if (world.enemy == 0) { ClearFoothold(plan); plan.reason = AiImprovedReason::NoEnemy; return; }
    if (!world.mayAdvance) { ClearFoothold(plan); plan.reason = AiImprovedReason::AbilityOff; return; }
    // 자원 연결이 끝났거나, 쓸 돈이 충분히 쌓였거나(거점이 이미 있으면 기준 비용만 넘어도 유지한다), 자원 다리가 오래 할 일이 없으면 공격 거점을 연다.
    const std::int64_t spare = static_cast<std::int64_t>(world.wallet) - world.baseCost;
    const bool rich = spare > weights.attackReserve || (plan.foothold.valid && !plan.foothold.rescue && spare > 0);
    const bool economyReady = world.resourcesReady || rich || now < plan.idleGrantUntil;
    if (!economyReady && !rescueActive) { ClearFoothold(plan); plan.reason = AiImprovedReason::EconomyFirst; return; }
    if (static_cast<std::int32_t>(plan.lossTimes.size()) >= weights.lossLimit) { // 손해가 이어지면 전진을 멈추고 한동안 본진을 지킨다.
        if (plan.foothold.valid && !plan.foothold.rescue) Hold(plan, plan.foothold.target, now + weights.failedHoldSeconds);
        plan.retreatUntil = now + weights.retreatSeconds; plan.lossTimes.clear(); ++plan.counters.losses;
    }
    const bool retreating = now < plan.retreatUntil;
    const bool outgunned = enemyPower > std::max(weights.forceFloor, ownPower * weights.forceRatio); // 훨씬 강한 적에게 다리를 대 주지 않는다.
    if ((retreating || outgunned) && !rescueActive) { ClearFoothold(plan); plan.reason = retreating ? AiImprovedReason::Losses : AiImprovedReason::Outgunned; return; }
    const bool rescueOnly = !economyReady || retreating || outgunned; // 자원이 먼저이거나 후퇴 중이거나 열세인 동안에는 구출 표적만 다리를 쓴다.
    AiImprovedReason chooseReason{AiImprovedReason::None};
    auto candidate = ChooseAiFoothold(world, plan, weights, chooseReason, rescueOnly);
    // 마무리: 사격 시설로 적을 깎아도 사제를 잡으려면 걷는 운반체가 건너갈 지면 연결이 필요하다. 우세할 때 적 신전(없으면 사제) 쪽으로 원본의 신전 연결 목표처럼 다리를 직접 잇는다.
    const bool linkPossible = !rescueOnly && world.linkTarget != 0 && !world.linked && guns > 0 && ownPower >= enemyPower * weights.linkForceRatio;
    const bool rescueCandidate = candidate.valid && candidate.rescue;
    if (plan.foothold.valid && plan.foothold.link) { // 연결 거점은 표적 메모·지점 평가 대신 연결 여부만 본다.
        if (world.linked && plan.foothold.target == world.linkTarget) { Hold(plan, plan.foothold.target, now + weights.reachedHoldSeconds); ClearFoothold(plan); ++plan.counters.reached; plan.reason = AiImprovedReason::Reached; return; }
        if (linkPossible && plan.foothold.target == world.linkTarget && !rescueCandidate) { // 표적이 움직였으면(사제) 좌표만 따라간다.
            plan.foothold.x = plan.foothold.wayX = world.linkX; plan.foothold.y = plan.foothold.wayY = world.linkY; plan.reason = AiImprovedReason::Kept; return;
        }
        ClearFoothold(plan); // 우세를 잃었거나 표적이 사라졌다.
    }
    if (linkPossible && !rescueCandidate && !IsHeld(plan, world.linkTarget, now)) candidate = {true, world.linkTarget, world.linkX, world.linkY, weights.linkScore, false, world.linkX, world.linkY, false, true};
    if (plan.foothold.valid) {
        const auto* note = FindNote(plan.targets, plan.foothold.target); const auto* target = FindUnit(world, plan.foothold.target);
        if (!note || !target || Need(*note) < weights.minimumNeed) ClearFoothold(plan); // 표적이 사라졌거나 이제 충분히 덮였다.
        else if (plan.foothold.rescue != note->rescue || (rescueOnly && !note->rescue)) ClearFoothold(plan); // 사제가 풀려났거나 넘겨졌으면(또는 자원이 다시 먼저가 되면) 새로 고른다.
        else {
            AiImprovedReason local{AiImprovedReason::None}; RouteCache route; bool detour{};
            auto rescored = ScorePoint(world, *note, plan.foothold.x, plan.foothold.y, weights, local, route, detour);
            double nearX{}, nearY{};
            if (NearestAnchor(world, target->x, target->y, nearX, nearY) <= Standoff(world)) { rescored.reset(); local = AiImprovedReason::InPosition; } // 자기 다리가 표적을 사거리 안에 두었다.
            if (!rescored && local == AiImprovedReason::InPosition) { // 자기 지면이 거점 가까이(또는 표적 사거리 안)에 닿았다.
                Hold(plan, plan.foothold.target, now + weights.reachedHoldSeconds); ClearFoothold(plan); ++plan.counters.reached; plan.reason = AiImprovedReason::Reached; return;
            }
            if (!rescored) ClearFoothold(plan); // 거점이 너무 위험해졌다.
            else {
                const bool rescueSwitch = candidate.valid && candidate.rescue && !plan.foothold.rescue; // 구출은 유지 시간과 무관하게 바로 갈아탄다.
                const bool betterSwitch = candidate.valid && (candidate.link || (candidate.target != plan.foothold.target && now - plan.footholdSince >= weights.minimumHoldSeconds && candidate.score > *rescored * weights.switchRatio)); // 연결 거점은 바로 갈아탄다.
                if (!rescueSwitch && !betterSwitch) {
                    double wayX = plan.foothold.x, wayY = plan.foothold.y;
                    if (detour) RouteWaypoint(world, route.Get(world), plan.foothold.x, plan.foothold.y, weights, wayX, wayY);
                    if (static_cast<float>(wayX) != plan.foothold.wayX || static_cast<float>(wayY) != plan.foothold.wayY) { plan.lastProgress = now; plan.searchFailures = 0; } // 경유점이 앞으로 옮겨 갔으면 다리가 우회로를 따라 나아간 것이다.
                    plan.foothold.wayX = static_cast<float>(wayX); plan.foothold.wayY = static_cast<float>(wayY); plan.foothold.detour = detour;
                    plan.foothold.score = *rescored; plan.reason = AiImprovedReason::Kept; return;
                }
            }
        }
    }
    if (candidate.valid) {
        plan.foothold = candidate; plan.footholdSince = now; plan.lastProgress = now; plan.bestDistance = kFar; plan.searchFailures = 0;
        ++plan.generation; ++plan.counters.selections; plan.reason = AiImprovedReason::Selected; return;
    }
    ClearFoothold(plan);
    plan.reason = rescueOnly && chooseReason == AiImprovedReason::NoTarget ? (retreating ? AiImprovedReason::Losses : outgunned ? AiImprovedReason::Outgunned : AiImprovedReason::EconomyFirst) : chooseReason;
}

// 구출 → 핵심 가산 → 중복 화력 감점 순서다.
std::int32_t AdjustAiDropScore(AiImprovedPlan& plan, std::uint32_t target, std::int32_t score, const AiImprovedWeights& weights) {
    if (plan.policy != AiPolicy::Improved20 || score <= 0) return score;
    const auto* note = FindNote(plan.targets, target);
    if (!note) return score;
    const auto clamp = [](std::int64_t value) { return static_cast<std::int32_t>(std::clamp<std::int64_t>(value, 1, std::numeric_limits<std::int32_t>::max())); }; // 넘침 없이 양수 범위로 자른다.
    if (note->rescue) { ++plan.counters.adjusted; return clamp(static_cast<std::int64_t>(score) + weights.rescueDropBonus); }
    std::int64_t value = score;
    if (note->kind == AiTargetKind::Workshop) value += weights.workshopDropBonus;
    else if (note->kind == AiTargetKind::Temple) value += weights.templeDropBonus;
    else if (note->kind == AiTargetKind::Priest && note->vulnerablePriest) value += weights.priestDropBonus;
    else if (note->kind == AiTargetKind::Supply) value += weights.supplyDropBonus;
    if (note->saturated) { ++plan.counters.covered; ++plan.counters.adjusted; return 1; } // 이미 넘치게 피해를 받는 표적을 노리는 후보는 최소 점수다(다른 후보가 있으면 그쪽이 남는다).
    if (note->coverage >= 1.0) { value /= std::max(1, weights.coveredDivisor); ++plan.counters.covered; } // 이미 처리 가능한 표적에 대한 추가 건설은 낮게 본다.
    else if (note->coverage > 0.0) value = static_cast<std::int64_t>(std::floor(static_cast<double>(value) * (1.0 - weights.partialPenalty * note->coverage))); // 부족한 화력의 보강은 일부만 깎는다.
    const auto result = clamp(value);
    if (result != score) ++plan.counters.adjusted;
    return result;
}

// 충분히 덮인 표적에 같은 배치를 되풀이하지 않는다.
bool AllowAiRepeat(AiImprovedPlan& plan, std::uint32_t target) {
    if (plan.policy != AiPolicy::Improved20) return true;
    const auto* note = FindNote(plan.targets, target);
    if (note && !note->rescue && note->coverage >= 1.0) { ++plan.counters.vetoedRepeats; return false; }
    return true;
}

// 함수의 성공 반환이 아니라 다리 끝이 실제로 거점에 가까워졌는지를 진척으로 센다.
void NoteAiBridgeProgress(AiImprovedPlan& plan, AiFootholdStatus status, bool pathValid, double pathX, double pathY, double now, double bridgePeriod, std::int32_t bridgeStock, const AiImprovedWeights& weights) {
    if (!plan.foothold.valid) return;
    if (status == AiFootholdStatus::Advanced) ++plan.counters.bridgeTicks;
    if (status == AiFootholdStatus::Failed) { // 기존 탐색의 한 번 실패는 다음 호출이 시작점부터 다시 시도한다. 연속 실패가 쌓일 때만 포기한다.
        if (++plan.searchFailures >= weights.searchFailureLimit) FailFoothold(plan, now, weights);
        return;
    }
    if (status == AiFootholdStatus::Advanced && pathValid) {
        const double distance = Distance(pathX, pathY, plan.foothold.x, plan.foothold.y);
        if (distance <= weights.arriveDistance) { Hold(plan, plan.foothold.target, now + weights.reachedHoldSeconds); ClearFoothold(plan); ++plan.counters.reached; plan.reason = AiImprovedReason::Reached; return; }
        if (distance < plan.bestDistance - 0.5) { plan.bestDistance = distance; plan.lastProgress = now; plan.searchFailures = 0; }
    }
    const double period = bridgePeriod > 1.0 ? bridgePeriod : 1.0;
    const double stock = bridgeStock > 1 ? static_cast<double>(bridgeStock) : 1.0;
    if (now - plan.lastProgress > weights.stallBaseSeconds + weights.stallPerPiece * period * stock) FailFoothold(plan, now, weights); // 재고 보충을 기다리는 시간보다 길게 멈추면 정체다.
}

// 상한을 넘으면 가장 오래된 예약부터 버린다.
void NoteAiDeployment(AiImprovedPlan& plan, std::uint32_t target, float dps, double now, const AiImprovedWeights& weights) {
    if (plan.policy != AiPolicy::Improved20 || target == 0 || !(dps > 0.0F)) return;
    if (plan.reservations.size() >= kMaximumReservations) plan.reservations.erase(plan.reservations.begin());
    plan.reservations.push_back({target, dps, now + weights.reservationSeconds}); ++plan.counters.deployments;
}

// 소수는 내림한 정수로만 적어 판본·플랫폼의 서식 차이를 피한다.
std::string DescribeAiImprovedPlan(const AiImprovedPlan& plan) {
    std::string text = AiPolicyName(plan.policy);
    const auto add = [&text](std::int64_t value) { text += '\t'; text += std::to_string(value); }; // 탭과 십진 정수 한 칸을 붙인다.
    text += '\t'; text += AiImprovedReasonName(plan.reason);
    add(plan.foothold.valid ? 1 : 0); add(plan.foothold.target); add(static_cast<std::int64_t>(std::floor(plan.foothold.x))); add(static_cast<std::int64_t>(std::floor(plan.foothold.y)));
    add(static_cast<std::int64_t>(std::floor(plan.foothold.score))); add(plan.foothold.rescue ? 1 : 0);
    add(plan.counters.evaluations); add(plan.counters.selections); add(plan.counters.reached); add(plan.counters.failed); add(plan.counters.losses); add(plan.counters.bridgeTicks);
    add(plan.counters.adjusted); add(plan.counters.covered); add(plan.counters.vetoedRepeats); add(plan.counters.deployments);
    add(static_cast<std::int64_t>(plan.targets.size())); add(static_cast<std::int64_t>(plan.holds.size()));
    return text;
}
}
