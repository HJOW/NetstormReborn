// 20차 개선 AI의 사제 안전 판단(CP-AISAFE): 위험도·경로·허용 기준·신전 복귀와 기존 이동 요청을 감싸는 연결 계층을 게임 실행 없이 검사한다.
// 항목은 docs/ai-priest-safety-contract-20261229.md의 단위 시험 목록을 따른다. (2026-12-29 CP1592 신규)
#include "TestSupport.h"
#include "o/AiPriestSafety.h"
#include <string>
#include <vector>

using namespace netstorm::o;

namespace { // 이 파일의 검사 도우미다.
// 적 시설 하나를 만든다. 기본은 사거리 안이면 어느 쪽이든 쏘는 시설이다.
AiImprovedUnit Gun(float x, float y, float dps, float range, AiGunArc arc = AiGunArc::Any, std::int32_t facing = 0) {
    AiImprovedUnit unit; unit.sid = 100; unit.owner = 2; unit.x = x; unit.y = y; unit.hp = 500; unit.maxHp = 500; unit.dps = dps; unit.range = range; unit.kind = AiTargetKind::Gun; unit.arc = arc; unit.facing = facing; return unit;
}
// 사제 한 명과 이동 경계를 흉내 낸 장면이다. 이동은 직선이고 한 칸에 0.5초가 걸린다.
struct Scene {
    static constexpr std::uint32_t kToken = 0x1000, kPriest = 50; // AI 본체와 사제의 번호다.
    double now{100}; bool improved{true}, occupied{}, reachable{true}; // 개선 AI인지, 움직이면 안 되는지, 갈 수 있는지다.
    float x{40}, y{40}; std::int32_t hp{100}; // 사제의 위치와 체력이다.
    AiPriestPlan plan; std::vector<AiPriestRoutePoint> route; std::vector<std::string> trace; // 안전 상태, 진행 중인 경로, 호출 순서다.
    // 목적지까지의 직선 경로를 만든다.
    void Walk(float toX, float toY) { if (!reachable) { route.clear(); return; } const double length = std::sqrt((toX - x) * (toX - x) + (toY - y) * (toY - y)); route = {{x, y, now}, {toX, toY, now + length * 0.5}}; }
    // 현재 장면을 빌린 판단기를 만든다.
    AiPriestGuard Guard() {
        AiPriestGuardHooks hooks; hooks.plan = [this](std::uint32_t token) { return improved && token == kToken ? &plan : nullptr; }; hooks.priest = [](std::uint32_t sid) { return sid == kPriest; };
        hooks.position = [this](std::uint32_t) { return std::array<float, 2>{x, y}; }; hooks.hitPoints = [this](std::uint32_t) { return hp; }; hooks.occupied = [this](std::uint32_t) { return occupied; };
        hooks.route = [this](std::uint32_t) { return route; }; hooks.stop = [this](std::uint32_t) { route.clear(); trace.push_back("stop"); };
        hooks.home = [this](std::uint32_t, std::uint32_t) { trace.push_back("home"); if (std::sqrt((x - 40) * (x - 40) + (y - 40) * (y - 40)) > 3) Walk(40, 40); }; // 신전은 (40,40)이고 곁이면 원래 복귀가 아무 일도 하지 않는다.
        return AiPriestGuard(now, std::move(hooks));
    }
    // 원래 이동 하나를 흉내 낸다.
    std::function<void()> To(float toX, float toY) { return [this, toX, toY] { trace.push_back("move"); Walk(toX, toY); }; }
};
const AiPriestSafetyWeights& W() { return DefaultAiPriestSafetyWeights(); } // 기본 수치다.
}

// 사거리 여유, 죽은 시설, 방향이 제한된 시설을 구별한다.
TEST_CASE(AiPriestSafety_ThreatFollowsRangeAndArc) {
    std::vector<AiImprovedUnit> guns{Gun(100, 100, 10, 12)};
    CHECK(AiPriestThreatAt(guns, 110, 100, W()) == 10); CHECK(AiPriestThreatAt(guns, 113.5, 100, W()) == 10); CHECK(AiPriestThreatAt(guns, 113.6, 100, W()) == 0); // 사거리 12에 여유 1.5칸이다.
    guns.push_back(Gun(120, 100, 6, 12)); CHECK(AiPriestThreatAt(guns, 110, 100, W()) == 16); guns[1].hp = 0; CHECK(AiPriestThreatAt(guns, 110, 100, W()) == 10);
    const auto cross = Gun(100, 100, 8, 12, AiGunArc::Cross); CHECK(AiPriestInFire(cross, 110, 101, W()) && AiPriestInFire(cross, 100, 90, W()) && AiPriestInFire(cross, 90, 98, W()) && AiPriestInFire(cross, 101, 112, W()));
    CHECK(!AiPriestInFire(cross, 107, 107, W()) && !AiPriestInFire(cross, 114, 100, W())); // 대각선과 사거리 밖은 쏘지 못한다.
    // 놓인 방향 0..6(위·오른쪽·아래·왼쪽)마다 앞만 위험하고 뒤와 옆은 안전하다.
    const double front[4][2]{{100, 90}, {110, 100}, {100, 110}, {90, 100}};
    // 발사기가 놓인 네 방향마다 네 지점을 검사해 정면만 위험한지 확인한다.
    for (int side = 0; side < 4; ++side) { const auto line = Gun(100, 100, 8, 12, AiGunArc::Line, side * 2); for (int other = 0; other < 4; ++other) CHECK(AiPriestInFire(line, front[other][0], front[other][1], W()) == (side == other)); }
    const auto cone = Gun(100, 100, 8, 12, AiGunArc::Cone, 1); CHECK(AiPriestInFire(cone, 106, 94, W()) && !AiPriestInFire(cone, 94, 106, W()) && !AiPriestInFire(cone, 110, 100, W()) && AiPriestInFire(cone, 99, 100, W())); // 오른쪽 위를 본다. 바로 옆은 방향과 관계없다.
}
// 경로 피해는 위험한 구간에 머무는 시간만 센다.
TEST_CASE(AiPriestSafety_RouteDamageCountsTimeInFire) {
    const std::vector<AiImprovedUnit> guns{Gun(50, 40, 10, 3.5F)}; // 45..55칸이 위험하다.
    const double damage = AiPriestRouteDamage(guns, {{40, 40, 100}, {60, 40, 110}}, W()); CHECK(damage > 49 && damage < 51); // 20칸을 10초에 지나며 절반이 위험하다.
    CHECK(AiPriestRouteDamage(guns, {{40, 60, 100}, {60, 60, 110}}, W()) == 0); CHECK(AiPriestRouteDamage(guns, {{50, 40, 100}}, W()) == 0); CHECK(AiPriestRouteDamage(guns, {{50, 40, 100}, {50, 40, 100}}, W()) == 0);
}
// 체력이 낮을수록 엄격하고, 다시 세우기는 더 허용한다.
TEST_CASE(AiPriestSafety_AcceptanceDependsOnHealthAndErrand) {
    CHECK(AiPriestAccepts(25, 100, W().enterRatio) && !AiPriestAccepts(25, 99, W().enterRatio) && !AiPriestAccepts(25, 40, W().enterRatio)); CHECK(AiPriestAccepts(0, 1, 0.25) && !AiPriestAccepts(0.1, 1, 0.25));
    CHECK(AiPriestRiskRatio(AiPriestErrand::Rebuild, W()) > AiPriestRiskRatio(AiPriestErrand::Build, W()));
}
// 건설 후보: 안전한 다른 자리가 남고, 위험한 합법 자리는 가장 덜 위험한 것만 기억한다.
TEST_CASE(AiPriestSafety_CandidatesKeepSafeAlternative) {
    Scene scene; scene.plan.guns = {Gun(100, 100, 20, 10), Gun(104, 100, 5, 40)}; const auto guard = scene.Guard(); int asked{}; const auto legal = [&] { ++asked; return true; };
    guard.BeginSearch(Scene::kToken); CHECK(guard.Candidate(Scene::kToken, Scene::kPriest, 40, 40, legal) && asked == 1);
    CHECK(!guard.Candidate(Scene::kToken, Scene::kPriest, 100, 95, legal) && asked == 2 && scene.plan.fallbackThreat == 25); CHECK(!guard.Candidate(Scene::kToken, Scene::kPriest, 101, 95, legal) && asked == 2); // 더 낫지 않으면 원래 판정도 부르지 않는다.
    CHECK(!guard.Candidate(Scene::kToken, Scene::kPriest, 120, 100, legal) && asked == 3 && scene.plan.fallbackThreat == 5); CHECK(!guard.Candidate(Scene::kToken, Scene::kPriest, 121, 100, [] { return false; }) && scene.plan.fallbackX == 120);
    float x{}, y{}; CHECK(!guard.Settle(Scene::kToken, false, x, y)); // 급하지 않으면 위험한 자리를 쓰지 않는다.
    CHECK(guard.Settle(Scene::kToken, true, x, y) && x == 120 && !scene.plan.lastResort && !guard.Settle(Scene::kToken, true, x, y)); // 다이스는 자리만 돌려주어 자기 건물을 팔지 않게 한다. 한 탐색에 한 번이다.
}
// 다시 세울 때: 안전한 곳이 없으면 가장 덜 위험한 자리로 가되, 쓰러질 만큼 위험하면 가지 않는다.
TEST_CASE(AiPriestSafety_RebuildUsesLeastDangerousSpot) {
    Scene scene; scene.plan.rebuilding = true; scene.plan.guns = {Gun(60, 40, 36, 40)}; const auto guard = scene.Guard(); float x{}, y{}; // 드러나는 2초에 72, 가는 동안 18의 피해다.
    guard.BeginSearch(Scene::kToken); CHECK(!guard.Candidate(Scene::kToken, Scene::kPriest, 41, 40, [] { return true; })); CHECK(guard.Settle(Scene::kToken, false, x, y) && scene.plan.lastResort && scene.plan.counters.lastResorts == 1);
    CHECK(guard.Build(Scene::kToken, Scene::kPriest, x, y, scene.To(x, y)) && scene.trace == std::vector<std::string>{"move"});
    scene.x = 41; scene.route.clear(); scene.now += 1; CHECK(!guard.Watch(Scene::kToken, Scene::kPriest)); // 도착한 뒤 곧바로 물러나지 않아 실제로 지을 수 있다.
    scene.x = 44; scene.plan.errandX = 44; scene.now += 2; CHECK(guard.Watch(Scene::kToken, Scene::kPriest) && scene.trace.back() == "home" && scene.plan.counters.retreats == 0); // 건설을 시작할 시간이 지나면 신전으로 돌아간다.
    Scene deadly; deadly.plan.rebuilding = true; deadly.plan.guns = {Gun(60, 40, 37, 40)}; const auto careful = deadly.Guard(); careful.BeginSearch(Scene::kToken); CHECK(!careful.Candidate(Scene::kToken, Scene::kPriest, 42, 40, [] { return true; }));
    CHECK(careful.Settle(Scene::kToken, false, x, y) && !careful.Build(Scene::kToken, Scene::kPriest, x, y, deadly.To(x, y)) && deadly.trace == std::vector<std::string>({"move", "stop", "home"})); // 자리의 74는 견디지만 가는 동안의 37을 더하면 허용 비율을 넘는다.
}
// 목적지와 경로를 따로 거부하고, 거부한 자리는 잠시 뺀다. 거부하면 신전으로 돌아간다.
TEST_CASE(AiPriestSafety_RefusesDangerousSpotAndRoute) {
    Scene scene; scene.plan.guns = {Gun(60, 40, 10, 5)}; const auto guard = scene.Guard();
    CHECK(!guard.Build(Scene::kToken, Scene::kPriest, 62, 40, scene.To(62, 40)) && scene.trace == std::vector<std::string>{"home"} && scene.route.empty() && scene.plan.counters.refusedMoves == 1); // 목적지가 위험하면 이동을 시작하지도 않는다.
    CHECK(!guard.Build(Scene::kToken, Scene::kPriest, 80, 40, scene.To(80, 40)) && scene.trace == std::vector<std::string>({"home", "move", "stop", "home"}) && scene.route.empty()); // 목적지는 안전하지만 가는 길이 위험하다.
    CHECK(!guard.Build(Scene::kToken, Scene::kPriest, 81, 40, scene.To(81, 40)) && scene.trace.size() == 5 && scene.plan.counters.refusedMoves == 2); // 잠시 뺀 자리 근처라 다시 계산하지 않는다.
    CHECK(guard.Build(Scene::kToken, Scene::kPriest, 40, 80, scene.To(40, 80)) && scene.plan.errandY == 80); scene.route.clear(); scene.now += 31; CHECK(!AiPriestHeld(scene.plan, 80, 40, scene.now, W()));
    Scene collect; collect.plan.guns = {Gun(60, 40, 10, 5)}; const auto miner = collect.Guard(); CHECK(!miner.Allows(Scene::kToken, Scene::kPriest, 62, 40) && miner.Allows(Scene::kToken, Scene::kPriest, 40, 60)); // 채집도 같은 규칙이다.
    CHECK(!miner.Collect(Scene::kToken, Scene::kPriest, 62, 40, collect.To(62, 40)) && !miner.Collect(Scene::kToken, Scene::kPriest, 80, 40, collect.To(80, 40)) && miner.Collect(Scene::kToken, Scene::kPriest, 40, 60, collect.To(40, 60)) && collect.plan.errand == AiPriestErrand::Collect);
}
// 하러 가는 길이 위험해지면 멈추고 신전으로 돌아간다. 돌아가는 동안에는 다시 끼어들지 않는다.
TEST_CASE(AiPriestSafety_ReturnsWhenRouteBecomesDangerous) {
    Scene scene; const auto guard = scene.Guard(); CHECK(guard.Build(Scene::kToken, Scene::kPriest, 80, 40, scene.To(80, 40))); scene.trace.clear(); scene.x = 60; scene.route = {{60, 40, 110}, {80, 40, 120}}; scene.now = 110;
    CHECK(!guard.Watch(Scene::kToken, Scene::kPriest)); scene.plan.guns = {Gun(80, 40, 10, 8)}; CHECK(!guard.Watch(Scene::kToken, Scene::kPriest)); // 아직 살필 때가 아니다.
    scene.now += 0.5; CHECK(guard.Watch(Scene::kToken, Scene::kPriest) && scene.trace == std::vector<std::string>({"stop", "home"}) && scene.plan.errand == AiPriestErrand::None && scene.plan.counters.retreats == 1); CHECK(AiPriestHeld(scene.plan, 80, 40, scene.now, W()));
    scene.plan.guns = {Gun(40, 40, 50, 60)}; scene.now += 0.5; CHECK(!guard.Watch(Scene::kToken, Scene::kPriest) && scene.trace.size() == 2); // 신전 쪽이 더 위험해도 계속 돌아간다.
    // 건설 예약이나 의식 중이면 끊지 않는다.
    Scene busy; const auto worker = busy.Guard(); CHECK(worker.Build(Scene::kToken, Scene::kPriest, 80, 40, busy.To(80, 40))); busy.trace.clear(); busy.plan.guns = {Gun(80, 40, 50, 8)}; busy.occupied = true; busy.now += 1; CHECK(!worker.Watch(Scene::kToken, Scene::kPriest) && busy.trace.empty());
}
// 신전 곁의 사제는 신전이 공격받아도 떠나지 않는다. 건설을 마치면 위험하지 않아도 신전으로 돌아온다.
TEST_CASE(AiPriestSafety_StaysAtTempleUnderFire) {
    Scene scene; scene.x = 42; scene.plan.guns = {Gun(45, 40, 90, 40)}; const auto guard = scene.Guard();
    // 살피는 간격을 여러 번 지나도 움직이지 않는다.
    for (int turn = 0; turn < 5; ++turn) { scene.now += 1; CHECK(!guard.Watch(Scene::kToken, Scene::kPriest) && scene.trace.empty() && scene.route.empty()); }
    Scene done; const auto builder = done.Guard(); CHECK(builder.Build(Scene::kToken, Scene::kPriest, 60, 40, done.To(60, 40))); done.x = 60; done.route.clear(); done.trace.clear(); done.now = 111; CHECK(!builder.Watch(Scene::kToken, Scene::kPriest) && done.trace.empty()); // 도착은 110초이며 2초 동안 건설을 시작하게 둔다.
    done.now = 112.5; CHECK(builder.Watch(Scene::kToken, Scene::kPriest) && done.trace == std::vector<std::string>{"home"} && done.route.back().x == 40 && done.plan.counters.retreats == 0);
    Scene pushed; const auto mason = pushed.Guard(); CHECK(mason.Build(Scene::kToken, Scene::kPriest, 60, 40, pushed.To(60, 40))); pushed.x = 57; pushed.y = 44; pushed.route.clear(); pushed.trace.clear(); pushed.now = 112.5; CHECK(mason.Watch(Scene::kToken, Scene::kPriest) && pushed.trace == std::vector<std::string>{"home"}); // 새 건물이 옆으로 밀어낸 자리에서도 돌아온다.
}
// 채집을 그만두는 기준은 시작하는 기준보다 느슨하다. 안전한 채집은 끊지 않는다.
TEST_CASE(AiPriestSafety_LeavingNeedsMoreDangerThanEntering) {
    Scene scene; const auto guard = scene.Guard(); CHECK(guard.Collect(Scene::kToken, Scene::kPriest, 70, 40, scene.To(70, 40))); scene.x = 70; scene.route.clear(); scene.trace.clear(); scene.now = 130; CHECK(!guard.Watch(Scene::kToken, Scene::kPriest));
    scene.plan.guns = {Gun(72, 40, 10, 10)}; CHECK(!guard.Allows(Scene::kToken, Scene::kPriest, 70, 40)); scene.now += 1; CHECK(!guard.Watch(Scene::kToken, Scene::kPriest) && scene.trace.empty()); // 4초에 40의 피해다. 시작하는 기준 25는 넘고 그만두는 기준 50은 넘지 않는다.
    scene.now += 1; scene.plan.guns[0].dps = 15; CHECK(guard.Watch(Scene::kToken, Scene::kPriest) && scene.trace == std::vector<std::string>{"home"} && scene.plan.counters.retreats == 1);
}
// 미션 대본이 다른 곳으로 옮기는 중이면 위험해도 막지 않는다.
TEST_CASE(AiPriestSafety_ScriptedMoveIsNotStopped) {
    Scene scene; scene.plan.guns = {Gun(80, 80, 50, 10)}; scene.route = {{40, 40, 100}, {80, 80, 130}}; CHECK(!scene.Guard().Watch(Scene::kToken, Scene::kPriest) && scene.trace.empty() && scene.route.size() == 2);
    Scene taken; const auto guard = taken.Guard(); CHECK(guard.Build(Scene::kToken, Scene::kPriest, 60, 40, taken.To(60, 40))); taken.trace.clear(); taken.route = {{50, 40, 105}, {80, 80, 130}}; taken.now = 105; CHECK(!guard.Watch(Scene::kToken, Scene::kPriest) && taken.plan.errand == AiPriestErrand::None && taken.trace.empty()); // 건설하러 가던 중에 대본이 옮겨도 막지 않는다.
}
// 기존 전략 AI와 사제가 아닌 운반체는 원래 이동만 하고 아무것도 묻지 않는다.
TEST_CASE(AiPriestSafety_LegacyAndCarriersAreUntouched) {
    Scene scene; scene.plan.guns = {Gun(40, 40, 90, 90)}; const auto guard = scene.Guard(); int legal{}; float x{}, y{};
    // 첫 바퀴는 개선 AI의 골렘, 둘째 바퀴는 기존 전략 AI의 사제다.
    for (const std::uint32_t actor : {77U, Scene::kPriest}) {
        scene.improved = actor == 77U; scene.trace.clear(); CHECK(guard.Build(Scene::kToken, actor, 60, 40, scene.To(60, 40)) && guard.Collect(Scene::kToken, actor, 60, 40, scene.To(60, 40)));
        CHECK(scene.trace == std::vector<std::string>({"move", "move"}) && guard.Allows(Scene::kToken, actor, 60, 40) && guard.Candidate(Scene::kToken, actor, 60, 40, [&] { ++legal; return true; }) && !guard.Watch(Scene::kToken, actor));
    }
    CHECK(legal == 2 && !guard.Settle(Scene::kToken, true, x, y) && scene.plan.holds.empty() && scene.plan.counters.refusedMoves == 0);
}
// 스냅샷에서는 적의 살아 있는 사격 시설만 옮기고, 신전이나 워크샾이 없으면 다시 세우는 중으로 본다.
TEST_CASE(AiPriestSafety_PlanUpdateFromSnapshot) {
    AiImprovedWorld world; world.owner = 1; world.hostile[2] = true; world.templeAlive[1] = true; world.ownWorkshops = 1;
    auto own = Gun(10, 10, 5, 5); own.owner = 1; auto ally = Gun(11, 10, 5, 5); ally.owner = 3; auto dead = Gun(12, 10, 5, 5); dead.hp = 0; auto wall = Gun(13, 10, 0, 0); wall.kind = AiTargetKind::Blocker; world.units = {own, Gun(9, 10, 5, 5), ally, dead, wall};
    auto tower = Gun(14, 10, 35, 15); tower.hitsGround = false; world.units.push_back(tower); // 공중만 쏘는 시설은 사제에게 위험하지 않다.
    AiPriestPlan plan; plan.holds.push_back({1, 2, 500}); UpdateAiPriestPlan(plan, world); CHECK(plan.guns.size() == 1 && plan.guns[0].x == 9 && !plan.rebuilding && plan.holds.size() == 1);
    world.ownWorkshops = 0; UpdateAiPriestPlan(plan, world); CHECK(plan.rebuilding); world.ownWorkshops = 2; world.templeAlive[1] = false; UpdateAiPriestPlan(plan, world); CHECK(plan.rebuilding);
}
