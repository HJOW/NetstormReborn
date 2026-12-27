// 20차 개선 AI(CP-AI20): 전략 판본 선택·표적 분류·중복 화력 감점·핵심 표적 가산·전진 거점 선택·자기 사제 구출·정체 복구와
// Session 연결 계층(AiImprovedDirector)의 수명/경로 전환을 게임 실행 없이 검사한다. (2026-12-24 신규)
#include "TestSupport.h"
#include "o/AiImprovedDirector.h"
#include "o/AiImprovedStrategy.h"
#include "o/RawAiBridgeStrategies.h"
#include "RawSceneSupport.h"
#include <string>
#include <vector>

using namespace netstorm::o;

namespace { // 이 파일의 검사 도우미다.
// 자기 소유자 1, 주 적 2, 다른 적 3으로 고정한 작은 월드를 만든다. 본진은 (40,128)이고 다리 표본 하나가 (60,128)에 있다.
AiImprovedWorld BaseWorld() {
    AiImprovedWorld world; world.owner = 1; world.enemy = 2; world.hostile[2] = true; world.hostile[3] = true; world.templeAlive[2] = true; world.templeAlive[3] = true;
    world.homeX = 40; world.homeY = 128; world.anchors.push_back({60.0F, 128.0F}); world.reach = 20; world.bridgePeriod = 6; world.bridgeStock = 4; world.mapLimit = 256;
    world.now = 100; world.mayAdvance = true; world.resourcesReady = true;
    return world;
}
// 스냅샷 객체 하나를 번호 순서를 유지하며 넣는다.
void Add(AiImprovedWorld& world, std::uint32_t sid, std::uint32_t owner, AiTargetKind kind, float x, float y, std::int32_t hp, float dps = 0, float range = 0, bool holds = false) {
    AiImprovedUnit unit; unit.sid = sid; unit.owner = owner; unit.kind = kind; unit.x = x; unit.y = y; unit.hp = hp; unit.maxHp = hp; unit.dps = dps; unit.range = range; unit.holdsOwnPriest = holds;
    auto at = world.units.begin();
    // 번호가 더 큰 첫 항목 앞에 넣는다.
    while (at != world.units.end() && at->sid < sid) ++at;
    world.units.insert(at, unit);
}
// 개선 전략으로 시작하는 빈 계획이다.
AiImprovedPlan ImprovedPlan() { AiImprovedPlan plan; plan.policy = AiPolicy::Improved20; plan.owner = 1; return plan; }
// 메모에서 표적을 찾는다. 없으면 nullptr이다.
const AiImprovedTargetNote* Note(const AiImprovedPlan& plan, std::uint32_t sid) {
    // 번호가 같은 첫 메모를 돌려준다.
    for (const auto& note : plan.targets) if (note.sid == sid) return &note;
    return nullptr;
}
}

// 난이도 다섯 단계 × 적/동맹과 데모·편집·멀티플레이·테스트 아군·명시 지정의 분배를 확인한다. 아주 쉬움(4)은 일반 동맹만 개선이다.
TEST_CASE(AiImproved_PolicySelection) {
    const auto pick = [](AiDifficulty level, bool enemy) { AiPolicyQuery query; query.level = level; query.enemyOfLocal = enemy; return SelectAiPolicy(query); }; // 일반 미션의 판정이다.
    CHECK(pick(AiDifficulty::Hard, true) == AiPolicy::Improved20 && pick(AiDifficulty::VeryHard, true) == AiPolicy::Improved20);
    // 보통 이하와 아주 쉬움은 적이어도 기존 전략이다.
    for (const auto level : {AiDifficulty::Easy, AiDifficulty::Normal, AiDifficulty::VeryEasy}) CHECK(pick(level, true) == AiPolicy::Legacy1078);
    // 일반 동맹은 메인 아주 쉬움에서만 개선 전략을 쓴다.
    for (const auto level : {AiDifficulty::Easy, AiDifficulty::Normal, AiDifficulty::Hard, AiDifficulty::VeryEasy, AiDifficulty::VeryHard}) CHECK(pick(level, false) == (level == AiDifficulty::VeryEasy ? AiPolicy::Improved20 : AiPolicy::Legacy1078));
    CHECK(AiDifficultyToValue(AiDifficulty::VeryEasy) == 4 && AiDifficultyToValue(AiDifficulty::Hard) == 3); // `>= 3` 비교가 틀리는 이유를 고정한다.
    AiPolicyQuery test; test.testAlly = true; test.level = AiDifficulty::VeryEasy; CHECK(SelectAiPolicy(test) == AiPolicy::Improved20); // 테스트 아군은 지정 난이도와 무관하게 개선이다.
    test.forced = AiPolicy::Legacy1078; CHECK(SelectAiPolicy(test) == AiPolicy::Legacy1078); // 비교 시험의 명시 지정이 우선한다.
    AiPolicyQuery forced; forced.enemyOfLocal = true; forced.level = AiDifficulty::Easy; forced.forced = AiPolicy::Improved20; CHECK(SelectAiPolicy(forced) == AiPolicy::Improved20);
    // 데모·편집·멀티플레이는 어려움 적·테스트 아군·명시 지정이어도 기존 전략이다.
    for (int mode = 0; mode < 3; ++mode) {
        AiPolicyQuery query; query.enemyOfLocal = true; query.level = AiDifficulty::VeryHard; query.testAlly = true; query.forced = AiPolicy::Improved20;
        query.demo = mode == 0; query.editor = mode == 1; query.multiplayer = mode == 2;
        CHECK(SelectAiPolicy(query) == AiPolicy::Legacy1078);
    }
    CHECK(std::string(AiPolicyName(AiPolicy::Legacy1078)) == "legacy" && std::string(AiPolicyName(AiPolicy::Improved20)) == "improved");
}

// 실제 TYPE flags2 값으로 표적 종류를 확인한다. 이름 문자열이나 언어를 쓰지 않는다.
TEST_CASE(AiImproved_ClassifiesRealTypeFlags) {
    CHECK(ClassifyAiTarget(0x08040010U) == AiTargetKind::Gun);      // sunCannon/sunArcher
    CHECK(ClassifyAiTarget(0x20040010U) == AiTargetKind::Gun);      // sunFence
    CHECK(ClassifyAiTarget(0x00004030U) == AiTargetKind::Workshop); // sunFactory/outpost
    CHECK(ClassifyAiTarget(0x00000230U) == AiTargetKind::Temple);   // windVortex(신전)
    CHECK(ClassifyAiTarget(0x00210000U) == AiTargetKind::Priest);   // priest는 walker 비트도 가진다.
    CHECK(ClassifyAiTarget(0x80000000U) == AiTargetKind::Altar);
    CHECK(ClassifyAiTarget(0x00010000U) == AiTargetKind::Carrier && ClassifyAiTarget(0x00020000U) == AiTargetKind::Carrier); // walker/balloon
    CHECK(ClassifyAiTarget(0x00040810U) == AiTargetKind::Supply);   // windBattery
    CHECK(ClassifyAiTarget(0x04040010U) == AiTargetKind::Blocker);  // sunBlocker
    CHECK(ClassifyAiTarget(0x00040010U) == AiTargetKind::Generic && ClassifyAiTarget(0x00040010U, 3) == AiTargetKind::Gun);  // sunAviary: group 3(aviary)을 알면 사격 시설이다.
    CHECK(AiUnitDps(3, 0.0F) == 8.0F && AiUnitDps(3, 12.0F) == 12.0F && AiUnitDps(1, 16.0F) == 16.0F && AiUnitDps(-1, 0.0F) == 0.0F); // 새집만 화력 대용값을 쓴다.
    // 다리·섬·간헐천·다이스·비행체·수정·가짜 객체·거주 구역·나무는 표적이 아니다.
    for (const auto flags : {0x00000004U, 0x00000002U, 0x01000002U, 0x10000010U, 0x00400000U, 0x00100000U, 0x00008000U, 0x02000000U, 0x40000010U, 0x00000030U, 0x00000100U}) CHECK(ClassifyAiTarget(flags) == AiTargetKind::Ignored);
    CHECK(IsAiCoreTarget(AiTargetKind::Workshop) && IsAiCoreTarget(AiTargetKind::Temple) && IsAiCoreTarget(AiTargetKind::Priest) && !IsAiCoreTarget(AiTargetKind::Gun) && !IsAiCoreTarget(AiTargetKind::Altar));
}

// 덮임은 "어느 시설이 누구를 쏠 것인가"의 추정이 아니라 표적 체력의 실제 감소율로 잰다. 자기 시설이 사거리 안에 있어도 체력이 줄지 않으면 덮임은 0이다.
TEST_CASE(AiImproved_ObservesActualDamageRate) {
    const auto& weights = DefaultAiImprovedWeights();
    AiImprovedDamageSample sample{20, 1000, 100.0, 1000, 100.0};
    CHECK(ObserveAiDamage(sample, 1000, 100.0, weights) == 0.0);
    CHECK(ObserveAiDamage(sample, 960, 102.0, weights) == 20.0 && sample.recentTime == 100.0); // 2초에 40: 초당 20이다. 창(6초) 전에는 표본을 유지한다.
    CHECK(ObserveAiDamage(sample, 880, 106.0, weights) == 20.0 && sample.olderTime == 100.0 && sample.recentTime == 106.0 && sample.recentHp == 880); // 6초가 지나면 최근 표본을 갱신한다.
    CHECK(ObserveAiDamage(sample, 880, 112.0, weights) == 10.0 && sample.olderTime == 106.0 && sample.olderHp == 880 && sample.recentTime == 112.0); // 12초 창의 평균이며 창을 한 칸 민다.
    CHECK(ObserveAiDamage(sample, 880, 114.0, weights) == 0.0); // 더는 줄지 않으면 0이다.
    CHECK(ObserveAiDamage(sample, 2000, 116.0, weights) == 0.0); // 체력이 늘었으면(회복·번호 재사용) 음수가 아니라 0이다.
    const std::vector<AiImprovedReservation> reservations{{20, 15.0F, 120.0}, {20, 15.0F, 90.0}, {21, 5.0F, 130.0}}; // 두 번째는 이미 기한이 지났다.
    CHECK(AiReservedDps(reservations, 20, 100.0) == 15.0 && AiReservedDps(reservations, 21, 100.0) == 5.0 && AiReservedDps(reservations, 22, 100.0) == 0.0);
    CHECK(AiCoverage(600, 16.0, 25.0) > 0.66 && AiCoverage(600, 16.0, 25.0) < 0.67 && AiCoverage(200, 16.0, 25.0) == 1.0 && AiCoverage(100, 0.0, 25.0) == 0.0 && AiCoverage(0, 1.0, 25.0) == 1.0);
    // 자기 캐논이 사거리 안에 있어도 표적 체력이 그대로면 덮였다고 보지 않는다(실제로는 다른 것을 쏘고 있을 수 있다).
    auto world = BaseWorld(); auto plan = ImprovedPlan();
    Add(world, 10, 1, AiTargetKind::Gun, 60, 128, 600, 16, 20); Add(world, 20, 2, AiTargetKind::Generic, 70, 128, 200); Add(world, 21, 2, AiTargetKind::Workshop, 75, 128, 3000);
    EvaluateAiImprovedPlan(plan, world, weights); world.now += 6; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(Note(plan, 20)->coverage == 0.0 && Note(plan, 21)->coverage == 0.0 && plan.samples.size() == 2 && plan.samples[0].sid == 20 && plan.samples[1].sid == 21);
    world.units.pop_back(); world.now += 2; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.samples.size() == 1); // 사라진 표적의 표본은 버린다.
}

// 회귀 2·3: 이미 충분한 피해를 받는 표적의 배치 점수는 크게 낮추고(과잉이면 최소), 부족하면 일부만 낮추며, 방금 배치한 시설의 예정 화력도 덮임에 반영한다.
TEST_CASE(AiImproved_RedundantFirepowerIsPenalized) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 20, 2, AiTargetKind::Generic, 70, 128, 1000);   // 곧 맞기 시작하는 표적
    Add(world, 21, 2, AiTargetKind::Generic, 200, 128, 1000);  // 아무도 쏘지 않는 표적
    Add(world, 22, 2, AiTargetKind::Generic, 200, 140, 10000); // 조금씩만 맞는 큰 표적
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(Note(plan, 20)->coverage == 0.0 && AdjustAiDropScore(plan, 20, 40, weights) == 40); // 아직 관측이 없으면 원본 점수 그대로다.
    world.now += 2; world.units[0].hp = 900; world.units[2].hp = 9900; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(Note(plan, 20)->coverage == 1.0 && !Note(plan, 20)->saturated && Note(plan, 21)->coverage == 0.0 && Note(plan, 22)->coverage > 0.12 && Note(plan, 22)->coverage < 0.13); // 초당 50: 25초에 1250 ≥ 900.
    CHECK(AdjustAiDropScore(plan, 20, 40, weights) == 10 && AdjustAiDropScore(plan, 21, 40, weights) == 40 && AdjustAiDropScore(plan, 22, 40, weights) == 36); // 충분하면 1/4, 부족하면 1 − 0.6×덮임 배다.
    CHECK(!AllowAiRepeat(plan, 20) && AllowAiRepeat(plan, 21) && AllowAiRepeat(plan, 22) && AllowAiRepeat(plan, 999)); // 충분히 맞고 있는 표적의 반복 배치만 막는다.
    CHECK(plan.counters.covered == 1 && plan.counters.vetoedRepeats == 1);
    // 과잉 피해: 초당 75면 25초에 1875로 체력 700의 2배를 넘는다. 이 표적을 노리는 추가 배치는 최소 점수 1이다.
    world.now += 2; world.units[0].hp = 700; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(Note(plan, 20)->saturated && AdjustAiDropScore(plan, 20, 40, weights) == 1 && plan.counters.covered == 2);
    // 예정 화력: 방금 배치한 시설의 400을 더하면 큰 표적도 충분해지고, 기한(20초)이 지나면 실제 피해율만 남는다.
    NoteAiDeployment(plan, 22, 400.0F, world.now, weights); world.now += 2; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(Note(plan, 22)->coverage == 1.0 && !Note(plan, 22)->saturated && AdjustAiDropScore(plan, 22, 40, weights) == 10 && plan.counters.deployments == 1);
    world.now += 21; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(Note(plan, 22)->coverage < 0.05 && plan.reservations.empty());
    // 기존 전략 계획과 0 이하 점수, 메모에 없는 표적은 그대로다.
    AiImprovedPlan legacy; legacy.targets = plan.targets; legacy.targets[0].coverage = 1.0;
    CHECK(AdjustAiDropScore(legacy, 20, 40, weights) == 40 && AllowAiRepeat(legacy, 20) && AdjustAiDropScore(plan, 20, 0, weights) == 0 && AdjustAiDropScore(plan, 999, 40, weights) == 40);
    NoteAiDeployment(legacy, 20, 16.0F, world.now, weights); CHECK(legacy.reservations.empty());
}

// 회귀 4: 같은 원본 점수면 워크샾·신전·취약한 사제를 일반 유닛보다 높게 평가한다. 신전이 살아 있는 사제는 가산하지 않는다.
TEST_CASE(AiImproved_CoreTargetsGetFiniteBonus) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 20, 2, AiTargetKind::Generic, 200, 100, 500);
    Add(world, 21, 2, AiTargetKind::Workshop, 200, 110, 3000);
    Add(world, 22, 2, AiTargetKind::Temple, 200, 120, 5000);
    Add(world, 23, 2, AiTargetKind::Priest, 200, 130, 100); // 소유자 2의 신전이 살아 있다.
    Add(world, 24, 3, AiTargetKind::Priest, 200, 140, 100);
    world.templeAlive[3] = false; // 소유자 3은 신전을 잃어 사제가 취약하다.
    EvaluateAiImprovedPlan(plan, world, weights);
    const auto generic = AdjustAiDropScore(plan, 20, 30, weights);
    CHECK(generic == 30 && AdjustAiDropScore(plan, 21, 30, weights) == 70 && AdjustAiDropScore(plan, 22, 30, weights) == 70);
    CHECK(AdjustAiDropScore(plan, 23, 30, weights) == 30 && AdjustAiDropScore(plan, 24, 30, weights) == 80);
    CHECK(AiTargetValue(world, world.units[1], weights) > AiTargetValue(world, world.units[0], weights) && AiTargetValue(world, world.units[2], weights) > AiTargetValue(world, world.units[0], weights));
    CHECK(AiTargetValue(world, world.units[3], weights) == weights.shieldedPriestValue && AiTargetValue(world, world.units[4], weights) == weights.priestValue / 2); // 주 적이 아닌 소유자는 절반이다.
}

// 회귀 1: 이미 공격 중인 일반 미끼가 있어도, 화력이 닿지 않는 워크샾 쪽으로 새 거점을 고른다. 미끼만 있으면 다리를 더 놓지 않는다.
TEST_CASE(AiImproved_AdvancesPastCoveredDecoy) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 20, 2, AiTargetKind::Generic, 72, 128, 1000); // 자기 다리에서 12칸: 이미 사격 위치의 미끼다.
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::InPosition); // 닿는 표적에는 다리 대신 배치가 맡는다.
    world.now += 2; world.units[0].hp = 900; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::AllCovered); // 미끼가 충분히 맞고 있으면 무조건 확장하지 않는다.
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    world.now += 2; world.units[0].hp = 800; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.foothold.target == 21 && plan.reason == AiImprovedReason::Selected && plan.generation == 1); // 미끼를 계속 쏘면서 워크샾 쪽으로 전진한다.
    CHECK(plan.foothold.x == 132.0F && plan.foothold.y == 128.0F); // 정면: 워크샾(150)에서 자기 다리 쪽으로 18칸(대표 사거리 20 − 여유 2) 물러난 곳이다. 더 안쪽(16·14칸) 후보보다 다리가 짧아 점수가 높다.
    world.now += 2; world.units[0].hp = 700; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.reason == AiImprovedReason::Kept && plan.generation == 1 && plan.counters.selections == 1); // 같은 거점을 다시 고르지 않고 유지한다.
}

// 회귀 5: 강한 적 화력 뒤의 핵심 표적은 정면 대신 안전한 측면을 고르고, 모든 방향이 위험하면 포기한다.
TEST_CASE(AiImproved_AvoidsHeavyFireAndFlanks) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    // 정면(서쪽) 거점 (132~136,128)을 모두 덮는 적 캐논 셋이다. 40*3=120 > 핵심 상한 70.
    for (std::uint32_t index = 0; index < 3; ++index) Add(world, 30 + index, 2, AiTargetKind::Gun, 137, 122.0F + index * 6, 1000, 40, 9);
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid);
    if (plan.foothold.valid) {
        double threat{};
        // 고른 거점을 사거리에 둔 적 화력을 다시 센다.
        for (const auto& unit : world.units) if (unit.kind == AiTargetKind::Gun && unit.owner == 2) { const double dx = plan.foothold.x - unit.x, dy = plan.foothold.y - unit.y; if (std::sqrt(dx * dx + dy * dy) <= unit.range + 1.0) threat += unit.dps; }
        CHECK(threat <= weights.coreThreatBudget && plan.foothold.y != 128.0F); // 정면(y=128)이 아닌 덜 위험한 측면 지점이다.
    }
    // 사거리가 아주 긴 포대가 표적 전체를 감싸면 어느 방향도 통과하지 못한다.
    auto guarded = BaseWorld(); auto second = ImprovedPlan();
    Add(guarded, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    Add(guarded, 30, 2, AiTargetKind::Gun, 150, 130, 1000, 80, 42);
    EvaluateAiImprovedPlan(second, guarded, weights);
    // 포대 자체는 본진 밖이고 위험해서 접근하지 않으며, 워크샾도 포기한다.
    CHECK(!second.foothold.valid && second.reason == AiImprovedReason::TooDangerous);
}

// 회귀 6: 이미 자기 지면에서 닿는 표적은 다리 대신 배치에 맡긴다(같은 위치에 다리를 더 놓지 않는다).
TEST_CASE(AiImproved_NoBridgeWhenAlreadyInPosition) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 75, 128, 3000); // 다리 표본 (60,128)에서 15칸: 사거리 여유(18칸) 안이라 이미 사격 위치다.
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::InPosition && Note(plan, 21) && Note(plan, 21)->coverage == 0.0);
    // 다리가 사거리 안에 닿으면 유지하던 거점도 도달로 끝낸다(거점 좌표까지 가지 못해도 된다).
    auto far = BaseWorld(); auto mover = ImprovedPlan(); Add(far, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    EvaluateAiImprovedPlan(mover, far, weights); CHECK(mover.foothold.valid);
    far.anchors.push_back({131.0F, 120.0F}); far.now += 2; EvaluateAiImprovedPlan(mover, far, weights); // (131,120)은 거점 (132,128)에서 8칸 떨어져 있지만 워크샾까지 20.6칸이라 아직이다.
    CHECK(mover.foothold.valid && mover.reason == AiImprovedReason::Kept);
    far.anchors.push_back({135.0F, 120.0F}); far.now += 2; EvaluateAiImprovedPlan(mover, far, weights); // (135,120)은 워크샾까지 17칸이다.
    CHECK(!mover.foothold.valid && mover.reason == AiImprovedReason::Reached && mover.counters.reached == 1);
}

// 거점은 열린 하늘에만 둔다: 섬·시설에 막힌 칸(둘레 한 칸 포함)은 후보에서 빼고, 열린 후보가 없으면 그 표적으로 다리를 보내지 않는다.
TEST_CASE(AiImproved_FootholdNeedsOpenSky) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    world.cell = [](std::int32_t x, std::int32_t) { return x >= 100 ? AiCell::Foreign : AiCell::Open; }; // 적 섬이 x=100부터 지도 끝까지 덮고 있다: 사거리 안의 모든 후보가 섬 위다.
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::Blocked);
    world.cell = [](std::int32_t x, std::int32_t) { return x >= 134 ? AiCell::Foreign : AiCell::Open; }; // 섬 가장자리가 x=134다: 정면 18칸 지점 (132,128)과 그 둘레(131~133)는 열려 있다.
    world.now += 2; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.foothold.x == 132.0F && plan.foothold.y == 128.0F);
    world.cell = [](std::int32_t x, std::int32_t y) { return x >= 133 && y >= 120 ? AiCell::Foreign : AiCell::Open; }; // 정면의 둘레 칸이 막히면 열려 있는 측면(북서 (137,115))으로 간다.
    auto flank = ImprovedPlan(); EvaluateAiImprovedPlan(flank, world, weights);
    CHECK(flank.foothold.valid && flank.foothold.x == 137.0F && flank.foothold.y == 115.0F);
    // 직선 경로: 자기 다리 (60,128)와 정면 지점 사이를 남의 섬(x 90~95, 모든 y)이 가로막으면 그 너머의 지점은 고르지 않는다. 자기 칸은 지나갈 수 있다.
    auto wall = BaseWorld(); auto walled = ImprovedPlan(); Add(wall, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    wall.cell = [](std::int32_t x, std::int32_t) { return x >= 90 && x <= 95 ? AiCell::Foreign : AiCell::Open; };
    EvaluateAiImprovedPlan(walled, wall, weights); CHECK(!walled.foothold.valid && walled.reason == AiImprovedReason::Blocked);
    wall.cell = [](std::int32_t x, std::int32_t) { return x >= 90 && x <= 95 ? AiCell::Own : AiCell::Open; };
    wall.now += 2; EvaluateAiImprovedPlan(walled, wall, weights); CHECK(walled.foothold.valid && walled.foothold.x == 132.0F);
}

// 우회(CP-AI20-T1): 직선이 남의 섬에 막혀도 거친 격자(4칸 블록)로 돌아가는 길이 있으면 거점을 고르고, 그 길 위에서 지금 직선으로 닿는 가장 먼 블록을 경유점으로 삼아 한 구간씩 나아간다.
TEST_CASE(AiImproved_DetoursAroundBlockedLine) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    world.cell = [](std::int32_t x, std::int32_t y) { return x >= 90 && x <= 95 && y >= 100 ? AiCell::Foreign : AiCell::Open; }; // 남의 섬이 x 90~95를 y 100부터 아래로 막고 위쪽(y < 100)만 열려 있다.
    const auto field = BuildAiRouteField(world);
    const auto at = [](std::int32_t bx, std::int32_t by) { return static_cast<std::size_t>(by * AiRouteField::kSize + bx); }; // 블록 번호다.
    CHECK(field.steps[at(15, 32)] == 0 && field.steps[at(10, 32)] == 0 && field.parent[at(15, 32)] == -1); // 자기 다리 (60,128)와 본진 (40,128)의 블록이 출발점이다.
    CHECK(field.steps[at(22, 30)] == -1 && field.steps[at(23, 25)] == -1 && field.steps[at(22, 24)] == 15 && field.steps[at(34, 28)] == 31); // 벽 블록은 못 지나고, 틈(by 24)을 돌아 (137,115) 블록까지 31걸음이다.
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.foothold.detour && plan.foothold.target == 21 && plan.foothold.x == 137.0F && plan.foothold.y == 115.0F); // 우회 걸음이 가장 짧은 북서 후보다.
    CHECK(plan.foothold.wayX == 90.0F && plan.foothold.wayY == 98.0F); // 벽 위쪽 모퉁이 블록 (22,24)의 중심: 자기 다리에서 직선으로 닿는 가장 먼 경로 블록이다.
    // 다리가 경유점 근처까지 가면(자기 다리 표본이 생기면) 경유점이 벽 너머로 옮겨 가고, 그 변화가 진척으로 기록된다.
    const auto before = plan.lastProgress; world.anchors.push_back({90.0F, 98.0F}); world.now += 10; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.reason == AiImprovedReason::Kept && plan.lastProgress == world.now && plan.lastProgress > before);
    CHECK(plan.foothold.detour && plan.foothold.wayX == 138.0F && plan.foothold.wayY == 114.0F); // 모퉁이에서 거점 (137,115)까지의 직선은 아직 벽 끝 칸 (95,100)에 걸리지만, 거점이 속한 블록의 중심 (138,114)까지는 열려 있어 그곳이 경유점이 된다.
    world.anchors.push_back({98.0F, 98.0F}); world.now += 10; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && !plan.foothold.detour && plan.foothold.wayX == 137.0F && plan.foothold.wayY == 115.0F && plan.lastProgress == world.now); // 벽을 넘어서면 거점까지 직선이 열려 우회가 끝난다.
    // 우회 걸음 한도(60걸음)를 넘는 먼 길은 고르지 않는다: 틈을 지도 위쪽 끝(y < 16)에만 두면 왕복이 너무 길다.
    auto far = BaseWorld(); auto giveUp = ImprovedPlan(); Add(far, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    far.cell = [](std::int32_t x, std::int32_t y) { return x >= 90 && x <= 95 && y >= 16 ? AiCell::Foreign : AiCell::Open; };
    EvaluateAiImprovedPlan(giveUp, far, weights); CHECK(!giveUp.foothold.valid && giveUp.reason == AiImprovedReason::Blocked);
    // 점유 조회가 없으면 모든 블록이 열려 있고 격자는 출발 블록에서의 맨해튼 걸음이다. 같은 입력은 같은 격자를 낸다.
    auto open = BaseWorld(); const auto first = BuildAiRouteField(open), second = BuildAiRouteField(open);
    CHECK(first.steps == second.steps && first.parent == second.parent && first.steps[at(20, 32)] == 5 && first.steps[at(15, 40)] == 8 && first.steps[at(0, 0)] == 42);
}

// 자원 연결이 먼저이고, 미션이 다리/접근 기능을 끄면 전진하지 않는다. 자원 다리가 오래 할 일이 없으면 공격 거점에 쓴다.
TEST_CASE(AiImproved_GatesEconomyAndAbilities) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    world.resourcesReady = false; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::EconomyFirst);
    world.geyserIdle = true; EvaluateAiImprovedPlan(plan, world, weights); CHECK(!plan.foothold.valid); // 방금 한가해졌을 뿐이다.
    world.now += weights.geyserIdleSeconds - 1; EvaluateAiImprovedPlan(plan, world, weights); CHECK(!plan.foothold.valid);
    world.now += 1; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.valid && plan.foothold.target == 21 && plan.idleGrantUntil == world.now + weights.idleSliceSeconds);
    // 거점용으로 경로 상태를 쓰는 동안(overriding)에는 간헐천 관측을 읽지 않고, 내준 시간(90초)이 끝나면 자원 다리에 차례를 돌려준다.
    plan.overriding = true; world.geyserIdle = false; world.now += weights.idleSliceSeconds - 1; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.valid && plan.reason == AiImprovedReason::Kept);
    world.now += 1; EvaluateAiImprovedPlan(plan, world, weights); CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::EconomyFirst && plan.geyserIdleSince < 0.0);
    // 자원 다리가 다시 20초 동안 한가하면 또 내주고, 시도할 간헐천이 생기면 내주지 않는다.
    plan.overriding = false; world.geyserIdle = true; world.now += 2; EvaluateAiImprovedPlan(plan, world, weights); CHECK(!plan.foothold.valid);
    world.now += weights.geyserIdleSeconds; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.valid);
    auto busy = BaseWorld(); auto waiter = ImprovedPlan(); Add(busy, 21, 2, AiTargetKind::Workshop, 150, 128, 3000); busy.resourcesReady = false; busy.geyserIdle = true;
    EvaluateAiImprovedPlan(waiter, busy, weights); busy.geyserIdle = false; busy.now += 30; EvaluateAiImprovedPlan(waiter, busy, weights); busy.geyserIdle = true; busy.now += 19; EvaluateAiImprovedPlan(waiter, busy, weights);
    CHECK(!waiter.foothold.valid && waiter.reason == AiImprovedReason::EconomyFirst); // 중간에 할 일이 생겼으므로 한가한 시간을 처음부터 다시 잰다.
    world.resourcesReady = true; world.geyserIdle = false; world.now += 2; EvaluateAiImprovedPlan(plan, world, weights);
    world.resourcesReady = true; world.mayAdvance = false; EvaluateAiImprovedPlan(plan, world, weights); CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::AbilityOff);
    world.mayAdvance = true; world.enemy = 0; EvaluateAiImprovedPlan(plan, world, weights); CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::NoEnemy);
    // 자원 연결이 덜 끝났어도 지갑이 기준 비용+1200을 넘으면 공격 거점을 열고, 거점이 있는 동안은 기준 비용을 넘는 한 유지한다(경계 진동 방지).
    auto rich = BaseWorld(); auto spender = ImprovedPlan(); Add(rich, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    rich.resourcesReady = false; rich.baseCost = 400; rich.wallet = 1600; EvaluateAiImprovedPlan(spender, rich, weights); CHECK(!spender.foothold.valid && spender.reason == AiImprovedReason::EconomyFirst);
    rich.wallet = 1601; rich.now += 2; EvaluateAiImprovedPlan(spender, rich, weights); CHECK(spender.foothold.valid && spender.foothold.target == 21);
    rich.wallet = 401; rich.now += 2; EvaluateAiImprovedPlan(spender, rich, weights); CHECK(spender.foothold.valid && spender.reason == AiImprovedReason::Kept);
    rich.wallet = 400; rich.now += 2; EvaluateAiImprovedPlan(spender, rich, weights); CHECK(!spender.foothold.valid && spender.reason == AiImprovedReason::EconomyFirst);
    auto empty = BaseWorld(); auto none = ImprovedPlan(); EvaluateAiImprovedPlan(none, empty, weights); CHECK(!none.foothold.valid && none.reason == AiImprovedReason::NoTarget);
}

// 회귀 10~13: 자기 사제를 붙잡은 운반체/제단만 구출 표적이 되고, 일반 공격·자원 관문보다 우선하며, 해방되면 가산과 거점이 사라진다.
TEST_CASE(AiImproved_RescuesOwnPriest) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    Add(world, 40, 3, AiTargetKind::Carrier, 120, 60, 100, 0, 0, true);  // 자기 사제를 싣고 있는 다른 적(3)의 운반체
    Add(world, 41, 2, AiTargetKind::Carrier, 150, 60, 100);              // 다른 것을 싣고 있거나 빈 운반체
    world.priestCaptured = true; world.resourcesReady = false; // 자원이 부족해도 구출은 평가한다.
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.foothold.target == 40 && plan.foothold.rescue);
    CHECK(Note(plan, 40)->rescue && !Note(plan, 41)->rescue && Note(plan, 40)->value == weights.carrierValue + weights.rescueValue && Note(plan, 41)->value == weights.carrierValue);
    CHECK(AdjustAiDropScore(plan, 40, 20, weights) == 620 && AdjustAiDropScore(plan, 41, 20, weights) == 20); // 다른 운반체에는 구출 가산이 없다.
    // 지금 받는 피해가 구출 시한(8초) 안에 처리하기에 충분하면 덮였다고 보되, 구출 표적은 중복 감점과 반복 금지를 받지 않는다.
    world.now += 2; world.units[1].hp = 60; EvaluateAiImprovedPlan(plan, world, weights); // 운반체가 초당 20씩 맞고 있다: 8초에 160 ≥ 60.
    CHECK(Note(plan, 40)->coverage == 1.0 && AdjustAiDropScore(plan, 40, 20, weights) == 620 && AllowAiRepeat(plan, 40));
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::AllCovered); // 이미 충분한 화력이 있으면 구출용 다리를 더 놓지 않고, 자원이 먼저라 통상 표적(워크샾)으로도 가지 않는다.
    // 운반체가 사제를 제단에 넘기면 표적을 제단으로 바꾼다.
    auto altar = BaseWorld(); auto second = ImprovedPlan(); altar.priestCaptured = true;
    Add(altar, 21, 2, AiTargetKind::Workshop, 150, 128, 3000); Add(altar, 40, 3, AiTargetKind::Carrier, 120, 60, 100, 0, 0, true);
    EvaluateAiImprovedPlan(second, altar, weights); CHECK(second.foothold.target == 40 && second.foothold.rescue);
    altar.units[1].holdsOwnPriest = false; Add(altar, 50, 2, AiTargetKind::Altar, 180, 200, 800, 0, 0, true); altar.now += 2;
    EvaluateAiImprovedPlan(second, altar, weights);
    CHECK(second.foothold.valid && second.foothold.target == 50 && second.foothold.rescue && second.generation == 2);
    // 해방(또는 사망)되어 붙잡은 객체가 없으면 구출 거점을 버리고 통상 표적으로 돌아간다.
    altar.units.back().holdsOwnPriest = false; altar.priestCaptured = false; altar.now += 2;
    EvaluateAiImprovedPlan(second, altar, weights);
    CHECK(second.foothold.valid && second.foothold.target == 21 && !second.foothold.rescue && AdjustAiDropScore(second, 50, 20, weights) == 20);
    // 구출도 손실 상한은 있다: 붙잡은 운반체가 압도적인 화력 안에 있으면 구출 거점을 만들지 않는다.
    auto deadly = BaseWorld(); auto third = ImprovedPlan(); deadly.priestCaptured = true;
    Add(deadly, 40, 2, AiTargetKind::Carrier, 150, 128, 100, 0, 0, true); Add(deadly, 30, 2, AiTargetKind::Gun, 150, 130, 1000, 200, 42);
    EvaluateAiImprovedPlan(third, deadly, weights); CHECK(!third.foothold.valid && third.reason == AiImprovedReason::TooDangerous);
}

// 회귀 7·8: 도달·실패·정체·손실·표적 소멸에서 거점을 해제하고 표적을 잠시 제외한 뒤 다른 표적을 고른다. 기다리는 동안은 정체로 보지 않는다.
TEST_CASE(AiImproved_ProgressStallAndReplan) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    Add(world, 22, 2, AiTargetKind::Temple, 150, 40, 5000);
    EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.target == 21);
    const auto fx = plan.foothold.x, fy = plan.foothold.y;
    // 시작점이 아직 없는 진행과 기한 대기는 진척이 아니지만 실패도 아니다.
    NoteAiBridgeProgress(plan, AiFootholdStatus::Advanced, false, -10000, -10000, world.now + 1, 6, 4, weights);
    NoteAiBridgeProgress(plan, AiFootholdStatus::Waiting, false, 0, 0, world.now + 2, 6, 4, weights);
    NoteAiBridgeProgress(plan, AiFootholdStatus::Gated, false, 0, 0, world.now + 3, 6, 4, weights);
    CHECK(plan.foothold.valid && plan.counters.bridgeTicks == 1 && plan.lastProgress == world.now);
    // 다리 끝이 가까워지면 진척이다.
    NoteAiBridgeProgress(plan, AiFootholdStatus::Advanced, true, fx - 40, fy, world.now + 30, 6, 4, weights);
    CHECK(plan.foothold.valid && plan.lastProgress == world.now + 30 && plan.bestDistance == 40.0);
    // 같은 자리에서 멈춰 있어도 재고 보충 기한(45 + 4*6*4 = 141초) 안에는 유지한다.
    NoteAiBridgeProgress(plan, AiFootholdStatus::Advanced, true, fx - 40, fy, world.now + 30 + 141, 6, 4, weights); CHECK(plan.foothold.valid);
    NoteAiBridgeProgress(plan, AiFootholdStatus::Advanced, true, fx - 40, fy, world.now + 30 + 142, 6, 4, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::Failed && plan.counters.failed == 1);
    // 실패한 표적은 120초 동안 빼고 다른 표적(신전)을 고른다.
    world.now += 200; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.foothold.target == 22 && plan.generation == 2);
    // 도달: 다리 끝이 4칸 안에 오면 해제하고 45초 동안 그 표적을 뺀다.
    NoteAiBridgeProgress(plan, AiFootholdStatus::Advanced, true, plan.foothold.x + 3, plan.foothold.y, world.now + 1, 6, 4, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::Reached && plan.counters.reached == 1);
    // 기존 다리 탐색의 실패는 두 번까지 다시 시도하고(진척이 있으면 횟수를 지운다) 세 번 연속이면 포기한다.
    world.now += 130; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.valid);
    const auto target = plan.foothold.target;
    NoteAiBridgeProgress(plan, AiFootholdStatus::Failed, false, 0, 0, world.now + 1, 6, 4, weights); NoteAiBridgeProgress(plan, AiFootholdStatus::Failed, false, 0, 0, world.now + 2, 6, 4, weights);
    CHECK(plan.foothold.valid && plan.searchFailures == 2);
    NoteAiBridgeProgress(plan, AiFootholdStatus::Advanced, true, plan.foothold.x - 30, plan.foothold.y, world.now + 3, 6, 4, weights); CHECK(plan.searchFailures == 0);
    // 연속 세 번 실패한다.
    for (int index = 0; index < 3; ++index) NoteAiBridgeProgress(plan, AiFootholdStatus::Failed, false, 0, 0, world.now + 4 + index, 6, 4, weights);
    CHECK(!plan.foothold.valid && plan.counters.failed == 2 && plan.reason == AiImprovedReason::Failed);
    world.now += 2; EvaluateAiImprovedPlan(plan, world, weights); CHECK(!plan.foothold.valid || plan.foothold.target != target);
    // 표적이 파괴되면 거점을 버리고 남은 표적으로 다시 계획한다.
    auto second = BaseWorld(); auto other = ImprovedPlan();
    Add(second, 21, 2, AiTargetKind::Workshop, 150, 128, 3000); Add(second, 22, 2, AiTargetKind::Temple, 150, 40, 5000);
    EvaluateAiImprovedPlan(other, second, weights); CHECK(other.foothold.target == 21);
    second.units.erase(second.units.begin()); second.now += 2; EvaluateAiImprovedPlan(other, second, weights);
    CHECK(other.foothold.valid && other.foothold.target == 22 && other.generation == 2);
    // 손실 한도: 120초 창 안에 자기 사격 시설을 셋 잃으면 거점을 포기하고 180초 동안 새 거점을 열지 않는다. 거점을 바꿔도 손실 기록은 이어진다.
    auto losing = BaseWorld(); auto third = ImprovedPlan();
    Add(losing, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    // 표적과 무관한 곳의 자기 시설 다섯이다.
    for (std::uint32_t index = 0; index < 5; ++index) Add(losing, 10 + index, 1, AiTargetKind::Gun, 40, 100.0F + index, 600, 16, 9);
    EvaluateAiImprovedPlan(third, losing, weights); CHECK(third.foothold.valid && third.lastGuns == 5);
    losing.units.erase(losing.units.begin()); losing.now += 2; EvaluateAiImprovedPlan(third, losing, weights); CHECK(third.foothold.valid && third.lossTimes.size() == 1);
    losing.units.erase(losing.units.begin()); losing.now += 130; EvaluateAiImprovedPlan(third, losing, weights); CHECK(third.foothold.valid && third.lossTimes.size() == 1); // 첫 손실은 창(120초)을 벗어났다.
    // 시설 둘을 더 지운다: 창 안의 손실이 셋이 된다.
    for (int index = 0; index < 2; ++index) losing.units.erase(losing.units.begin());
    losing.now += 2; EvaluateAiImprovedPlan(third, losing, weights);
    CHECK(!third.foothold.valid && third.reason == AiImprovedReason::Losses && third.counters.losses == 1 && third.retreatUntil == losing.now + weights.retreatSeconds && third.lossTimes.empty());
    losing.now += weights.retreatSeconds - 1; EvaluateAiImprovedPlan(third, losing, weights); CHECK(!third.foothold.valid && third.reason == AiImprovedReason::Losses);
    losing.now += 121; EvaluateAiImprovedPlan(third, losing, weights); CHECK(third.foothold.valid && third.counters.losses == 1); // 후퇴 시간과 표적 제외(120초)가 모두 끝나면 다시 계획한다.
}

// 거점 진동 방지: 유지 시간 안에는 더 좋은 후보가 생겨도 갈아타지 않고, 그 뒤에도 충분히 더 좋아야 갈아탄다.
TEST_CASE(AiImproved_Hysteresis) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 22, 2, AiTargetKind::Supply, 150, 128, 700);
    EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.target == 22);
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 120, 3000); // 훨씬 가치 높은 표적이 나타난다.
    world.now += weights.minimumHoldSeconds - 1; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.target == 22 && plan.reason == AiImprovedReason::Kept);
    world.now += 2; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.target == 21 && plan.generation == 2);
    // 비슷한 가치의 표적은 유지 시간이 지나도 갈아타지 않는다.
    Add(world, 23, 2, AiTargetKind::Workshop, 150, 136, 3000);
    world.now += weights.minimumHoldSeconds + 5; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.target == 21 && plan.generation == 2);
}

// 같은 입력은 같은 결과를 낸다(난수·벽시각을 쓰지 않는다). 관측 문자열의 형식도 고정한다.
TEST_CASE(AiImproved_DeterministicAndDescribed) {
    const auto& weights = DefaultAiImprovedWeights();
    const auto run = [&weights] { // 같은 순서의 입력으로 계획을 진행한다.
        auto world = BaseWorld(); auto plan = ImprovedPlan();
        Add(world, 10, 1, AiTargetKind::Gun, 60, 128, 600, 16, 20); Add(world, 20, 2, AiTargetKind::Generic, 72, 128, 200); Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000); Add(world, 22, 3, AiTargetKind::Temple, 100, 200, 5000);
        // 평가와 다리 진척을 번갈아 다섯 번 적용한다.
        for (int step = 0; step < 5; ++step) { EvaluateAiImprovedPlan(plan, world, weights); if (plan.foothold.valid) NoteAiBridgeProgress(plan, AiFootholdStatus::Advanced, true, 70.0 + step * 10, 128, world.now, 6, 4, weights); world.now += 2; }
        return DescribeAiImprovedPlan(plan);
    };
    const auto first = run();
    CHECK(first == run() && first.rfind("improved\t", 0) == 0);
    std::size_t tabs{};
    // 탭 수로 열 수(20칸)를 확인한다.
    for (const auto character : first) if (character == '\t') ++tabs;
    CHECK(tabs == 19);
    AiImprovedPlan legacy; CHECK(DescribeAiImprovedPlan(legacy).rfind("legacy\tnone\t0\t0", 0) == 0);
}

// 연결 계층: 등록/삭제 수명, 기존 전략 AI에는 hook을 부르지 않는 것, 평가 주기, 거점 전환 때의 경로 초기화를 확인한다.
TEST_CASE(AiImprovedDirector_LifetimeAndPathSwitch) {
    double now = 100; int worlds{}, resets{}, advances{}; AiFootholdStatus status = AiFootholdStatus::Advanced; float pathX = -10000, pathY = -10000; bool pathValid{};
    auto world = BaseWorld(); Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    std::vector<std::string> logs; float lastX{}, lastY{};
    AiImprovedDirectorHooks hooks;
    hooks.world = [&](std::uint32_t) { ++worlds; auto copy = world; copy.now = now; return copy; };
    hooks.advance = [&](std::uint32_t, float x, float y) { ++advances; lastX = x; lastY = y; return status; };
    hooks.resetPath = [&](std::uint32_t) { ++resets; };
    hooks.pathPoint = [&](std::uint32_t, float& x, float& y) { x = pathX; y = pathY; return pathValid; };
    hooks.log = [&](std::uint32_t, std::string_view text) { logs.emplace_back(text); };
    AiImprovedDirector director(now, hooks);
    director.Register(0x1000, 1, AiPolicy::Legacy1078); director.Register(0x2000, 2, AiPolicy::Improved20);
    CHECK(director.Size() == 2 && director.Policy(0x1000) == AiPolicy::Legacy1078 && director.Policy(0x2000) == AiPolicy::Improved20 && director.Policy(0x3000) == AiPolicy::Legacy1078);
    // 기존 전략 AI: 어떤 hook도 부르지 않고 입력을 그대로 돌려준다.
    director.Update(0x1000); CHECK(!director.Bridges(0x1000) && director.AdjustScore(0x1000, 21, 30) == 30 && director.AllowRepeat(0x1000, 21));
    director.NoteDeployment(0x1000, 21, 16.0F);
    CHECK(worlds == 0 && resets == 0 && advances == 0 && director.Plan(0x1000) && director.Plan(0x1000)->reservations.empty());
    // 개선 전략 AI: 첫 Update에서 평가하고 주기(2초) 전에는 다시 평가하지 않는다.
    director.Update(0x2000); director.Update(0x2000); CHECK(worlds == 1 && director.Plan(0x2000)->foothold.valid && logs.size() == 1);
    now += 1.9; director.Update(0x2000); CHECK(worlds == 1);
    now += 0.2; director.Update(0x2000); CHECK(worlds == 2 && logs.size() == 2); // 결론이 selected에서 kept로 바뀔 때만 한 줄 더 남긴다.
    CHECK(director.AdjustScore(0x2000, 21, 30) == 70 && director.PlanOfOwner(2) == director.Plan(0x2000) && director.PlanOfOwner(7) == nullptr);
    // 거점이 생기면 경로 상태를 한 번 초기화하고 그 좌표로 기존 다리 진행을 부른다.
    CHECK(director.Bridges(0x2000) && resets == 1 && advances == 1 && lastX == director.Plan(0x2000)->foothold.x && lastY == director.Plan(0x2000)->foothold.y);
    CHECK(director.Bridges(0x2000) && resets == 1 && advances == 2 && director.Plan(0x2000)->overriding);
    // 도달하면 경로 상태를 다시 초기화하고 다음 프레임부터 기존 다리 전략에 넘긴다.
    pathValid = true; pathX = lastX + 1; pathY = lastY;
    CHECK(director.Bridges(0x2000) && resets == 2 && !director.Plan(0x2000)->foothold.valid && !director.Plan(0x2000)->overriding);
    CHECK(!director.Bridges(0x2000) && resets == 2 && advances == 3);
    // 삭제하면 계획이 사라지고, 같은 token을 다시 등록해도 이전 계획이 붙지 않는다.
    director.NoteDeployment(0x2000, 21, 16.0F); CHECK(director.Plan(0x2000)->reservations.size() == 1);
    director.Forget(0x2000); CHECK(director.Plan(0x2000) == nullptr && director.Size() == 1 && director.AdjustScore(0x2000, 21, 30) == 30);
    director.Register(0x2000, 2, AiPolicy::Improved20);
    CHECK(director.Plan(0x2000)->reservations.empty() && director.Plan(0x2000)->holds.empty() && director.Plan(0x2000)->counters.evaluations == 0 && !director.Plan(0x2000)->foothold.valid);
    director.Register(0, 3, AiPolicy::Improved20); CHECK(director.Size() == 2); // 0 token은 등록하지 않는다.
    director.Clear(); CHECK(director.Size() == 0);
}

// 기존 다리 전략의 Foothold: Update와 같은 관문(신전·그래프·BUILD_BRIDGES·디버그 금지)과 재고 갱신·기한(+5b0)을 거친 뒤에만 지정 좌표로 기존 Advance를 부르고, 본체는 스스로 쓰지 않는다.
TEST_CASE(AiImproved_BridgeFootholdUsesNativeGatesAndAdvance) {
    using netstorm::test::rawscene::Put;
    RawAiBrainMemory memory{0x54000000, [](auto raw) { std::fill(raw.begin(), raw.end(), std::uint8_t{}); }};
    const auto token = memory.Allocate(RawAiBrainConstructor::kBytes);
    SidPool pool{OriginalEdition::Patch1078, 32768, false}; std::vector<RiftTypeRecord> types(188); GameRandom random{1};
    double now = 100; std::int32_t mapLimit = 256; std::uint32_t geyserLog = 29; bool checking{}, disabled{}, advanced = true; std::vector<std::string> trace;
    AiBridgeStrategyHooks hooks;
    hooks.technology = [&](auto owner) { trace.push_back("technology:" + std::to_string(owner)); return Sid{7}; };
    hooks.refresh = [&](auto, Sid parent) { trace.push_back("refresh:" + std::to_string(parent.value)); };
    hooks.advance = [&](auto, RawPathPoint point) { trace.push_back("advance:" + std::to_string(static_cast<int>(point.x)) + "," + std::to_string(static_cast<int>(point.y))); return advanced; };
    const RawAiBridgeStrategies strategies(memory, pool, types, random, AiBridgeStrategyGlobals{now, mapLimit, [] { return 255U; }, [&] { return checking; }, [&] { return disabled; }, geyserLog}, hooks);
    const auto field = [&](std::size_t at, std::uint32_t value) { Put(memory.Bytes(token), at, value); }; // 본체의 지정 DWORD만 쓴다.
    const auto deadline = [&](double value) { const auto bits = std::bit_cast<std::uint64_t>(value); field(0x5b0, static_cast<std::uint32_t>(bits)); field(0x5b4, static_cast<std::uint32_t>(bits >> 32)); }; // 다음 행동 기한(+5b0 QWORD)이다.
    field(0x260, 1); field(0x2d4, 2); field(0x3cc, 77); field(0xaf0, 0x41200000U); // 원본 목표·다리 표적·명시 좌표의 표식이다.
    CHECK(strategies.Foothold(token, {150, 120}) == AiFootholdStatus::Gated && trace.empty()); // 신전(+294)이 없다.
    field(0x294, 9); field(0x298, 255); CHECK(strategies.Foothold(token, {150, 120}) == AiFootholdStatus::Gated); // 그래프가 무효다.
    field(0x298, 3); CHECK(strategies.Foothold(token, {150, 120}) == AiFootholdStatus::Gated); // BUILD_BRIDGES(0x1000)가 꺼져 있다.
    field(0x248, 0x1000); checking = disabled = true; CHECK(strategies.Foothold(token, {150, 120}) == AiFootholdStatus::Gated && trace.empty()); // 디버그 다리 금지다.
    disabled = false; deadline(200); CHECK(strategies.Foothold(token, {150, 120}) == AiFootholdStatus::Waiting && trace == std::vector<std::string>({"technology:1", "refresh:7"})); // 재고는 갱신하되 기한 전에는 진행하지 않는다.
    deadline(100); trace.clear(); CHECK(strategies.Foothold(token, {0, 120}) == AiFootholdStatus::Failed && trace.size() == 2); // 지도 밖 좌표로는 Advance를 부르지 않는다.
    const std::vector<std::uint8_t> before(memory.Bytes(token).begin(), memory.Bytes(token).end());
    trace.clear(); CHECK(strategies.Foothold(token, {150, 120}) == AiFootholdStatus::Advanced && trace == std::vector<std::string>({"technology:1", "refresh:7", "advance:150,120"}));
    advanced = false; CHECK(strategies.Foothold(token, {150, 120}) == AiFootholdStatus::Failed); // 기존 Advance의 시간 초과다.
    CHECK(std::equal(before.begin(), before.end(), memory.Bytes(token).begin())); // 원본 목표(+2d4)·+af0/+af4를 포함해 본체를 스스로 바꾸지 않는다.
}

// 전력 비교: 적 사격 시설의 화력 합이 자기 화력의 1.5배(와 하한 150)를 넘으면 전진하지 않는다. 구출 표적은 예외이고, 작은 적 방어는 자기 화력이 없어도 막지 않는다.
TEST_CASE(AiImproved_DoesNotAdvanceWhenOutgunned) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    // 표적에서 멀리 떨어진 적 아처 열한 기다(화력 합 165). 거점 후보는 그 사거리 밖이다.
    for (std::uint32_t index = 0; index < 11; ++index) Add(world, 30 + index, 2, AiTargetKind::Gun, 200, 40.0F + index, 300, 15, 9);
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::Outgunned); // 자기 화력 0: 165 > max(150, 0)
    // 자기 캐논 일곱 기(112)면 165 ≤ 168이라 전진한다.
    for (std::uint32_t index = 0; index < 7; ++index) Add(world, 10 + index, 1, AiTargetKind::Gun, 40, 100.0F + index, 600, 16, 20);
    world.now += 2; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.foothold.target == 21);
    // 캐논 하나를 잃으면(96 → 144 < 165) 다시 열세라 거점을 버린다.
    world.units.erase(world.units.begin()); world.now += 2; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::Outgunned);
    // 적 화력이 하한(150) 이하면 자기 화력이 없어도 다리부터 보낸다.
    auto small = BaseWorld(); auto opener = ImprovedPlan(); Add(small, 21, 2, AiTargetKind::Workshop, 150, 128, 3000);
    // 아처 열 기(150)다.
    for (std::uint32_t index = 0; index < 10; ++index) Add(small, 30 + index, 2, AiTargetKind::Gun, 200, 40.0F + index, 300, 15, 9);
    EvaluateAiImprovedPlan(opener, small, weights); CHECK(opener.foothold.valid);
    // 열세여도 자기 사제 구출은 평가한다.
    auto rescue = BaseWorld(); auto saver = ImprovedPlan(); rescue.priestCaptured = true;
    Add(rescue, 21, 2, AiTargetKind::Workshop, 150, 128, 3000); Add(rescue, 40, 2, AiTargetKind::Carrier, 120, 60, 100, 0, 0, true);
    // 멀리 있는 아처 스무 기(300)다.
    for (std::uint32_t index = 0; index < 20; ++index) Add(rescue, 60 + index, 2, AiTargetKind::Gun, 220, 200.0F + index, 300, 15, 9);
    EvaluateAiImprovedPlan(saver, rescue, weights); CHECK(saver.foothold.valid && saver.foothold.target == 40 && saver.foothold.rescue);
}

// 마무리(연결 거점): 우세할 때는 통상 거점보다 먼저 적 신전(없으면 사제) 쪽으로 다리를 직접 잇고, 지면이 이어지면 끝낸다. 열세이거나 사격 시설이 없으면 잇지 않는다.
TEST_CASE(AiImproved_LinksToEnemyIslandWhenSuperior) {
    auto world = BaseWorld(); const auto& weights = DefaultAiImprovedWeights(); auto plan = ImprovedPlan();
    Add(world, 21, 2, AiTargetKind::Workshop, 150, 100, 3000); Add(world, 22, 2, AiTargetKind::Temple, 160, 128, 5000);
    world.linkTarget = 22; world.linkX = 160; world.linkY = 128;
    EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && !plan.foothold.link && plan.foothold.target == 21); // 자기 사격 시설이 없으면 통상 거점(워크샾)이다.
    Add(world, 10, 1, AiTargetKind::Gun, 40, 120, 600, 16, 20); Add(world, 11, 1, AiTargetKind::Gun, 40, 124, 600, 16, 20);
    world.now += 2; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && plan.foothold.link && plan.foothold.target == 22 && plan.foothold.x == 160.0F && plan.foothold.y == 128.0F && plan.foothold.wayX == 160.0F && !plan.foothold.detour && plan.generation == 2); // 우세(32 ≥ 0)하면 유지 시간과 무관하게 신전 중심으로 바로 갈아탄다.
    world.now += 2; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.link && plan.reason == AiImprovedReason::Kept && plan.generation == 2);
    // 적 화력(40)이 자기 화력(32)을 넘으면 연결을 그만두고 통상 거점으로 돌아간다.
    Add(world, 30, 2, AiTargetKind::Gun, 220, 220, 600, 40, 9);
    world.now += 2; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(plan.foothold.valid && !plan.foothold.link);
    world.units.pop_back(); world.now += 30; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.link && plan.foothold.target == 22);
    // 지면이 이어지면 도달로 끝내고 그 표적을 잠시 뺀 뒤 통상 거점을 본다.
    world.linked = true; world.now += 2; EvaluateAiImprovedPlan(plan, world, weights);
    CHECK(!plan.foothold.valid && plan.reason == AiImprovedReason::Reached && plan.counters.reached == 1);
    world.now += 2; EvaluateAiImprovedPlan(plan, world, weights); CHECK(plan.foothold.valid && !plan.foothold.link && plan.foothold.target == 21);
    // 구출 표적이 있으면 연결보다 구출이 먼저다. 자원이 먼저인 동안(구출만 허용)에도 연결하지 않는다.
    auto rescue = BaseWorld(); auto saver = ImprovedPlan(); rescue.priestCaptured = true; rescue.linkTarget = 22; rescue.linkX = 160; rescue.linkY = 128;
    Add(rescue, 10, 1, AiTargetKind::Gun, 40, 120, 600, 16, 20); Add(rescue, 22, 2, AiTargetKind::Temple, 160, 128, 5000); Add(rescue, 40, 2, AiTargetKind::Carrier, 120, 60, 100, 0, 0, true);
    EvaluateAiImprovedPlan(saver, rescue, weights); CHECK(saver.foothold.valid && saver.foothold.rescue && !saver.foothold.link && saver.foothold.target == 40);
    auto poor = BaseWorld(); auto waiter = ImprovedPlan(); poor.resourcesReady = false; poor.linkTarget = 22; poor.linkX = 160; poor.linkY = 128;
    Add(poor, 10, 1, AiTargetKind::Gun, 40, 120, 600, 16, 20); Add(poor, 22, 2, AiTargetKind::Temple, 160, 128, 5000);
    EvaluateAiImprovedPlan(waiter, poor, weights); CHECK(!waiter.foothold.valid && waiter.reason == AiImprovedReason::EconomyFirst);
}
