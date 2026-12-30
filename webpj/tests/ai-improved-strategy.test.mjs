// 20차 개선 AI(cpppj CP-AI20)의 순수 전략 계산 ai-improved-strategy.js 와 연결 계층 ai-improved-director.js 를 cpppj 시험(cpppj/tests/AiImprovedStrategyTests.cpp)과 같은 입력·기대값으로 검사한다.
//  - 전략 판본 선택·표적 분류·실제 피해율 관측·중복 화력 감점·핵심 표적 가산·전진 거점 선택·자기 사제 구출·정체 복구·손실 창·전력 열세와 연결 계층의 수명/경로 전환, 다리 거점 진행을 게임 실행 없이 확인한다.
//  - 가중치는 cpppj 헤더(AiImprovedStrategy.h)의 AiImprovedWeights 를 읽어 이름·순서·값까지 대조한다(cpppj 값이 바뀌면 이 시험이 실패해 웹 값을 함께 고치게 한다).
// 실제 게임·브라우저 실행이 아니다. (2026-12-24 E3011: cpppj CP-AI20 이식과 함께 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { REPO_ROOT } from './helpers.mjs';
import { AiDifficulty, aiDifficultyToValue } from '../www/core/ai-difficulty.js';
import {
    AiPolicy, AiTargetKind, AiCell, AiImprovedReason, AiFootholdStatus, createAiPolicyQuery, createAiImprovedUnit, createAiImprovedWorld, createAiImprovedPlan,
    selectAiPolicy, aiPolicyName, classifyAiTarget, aiUnitDps, isAiCoreTarget, defaultAiImprovedWeights, aiTargetValue, observeAiDamage, aiReservedDps, aiCoverage,
    AiRouteField, buildAiRouteField,
    evaluateAiImprovedPlan, adjustAiDropScore, allowAiRepeat, noteAiBridgeProgress, noteAiDeployment, describeAiImprovedPlan,
} from '../www/core/ai-improved-strategy.js';
import { AiImprovedDirector } from '../www/core/ai-improved-director.js';
import { SidPool } from '../www/core/sid-pool.js';
import { GameRandom } from '../www/core/random.js';
import { AI_BRAIN_BYTES, RawAiBrainMemory } from '../www/core/raw-ai-brain.js';
import { RawAiBridgeStrategies } from '../www/core/raw-ai-bridge-strategies.js';
import { put } from './raw-support.mjs';

// 자기 소유자 1, 주 적 2, 다른 적 3으로 고정한 작은 월드를 만든다. 본진은 (40,128)이고 다리 표본 하나가 (60,128)에 있다. (2026-12-24 E3011)
function baseWorld() {
    const world = createAiImprovedWorld(); world.owner = 1; world.enemy = 2; world.hostile[2] = true; world.hostile[3] = true; world.templeAlive[2] = true; world.templeAlive[3] = true;
    world.homeX = 40; world.homeY = 128; world.anchors.push([60, 128]); world.reach = 20; world.bridgePeriod = 6; world.bridgeStock = 4; world.mapLimit = 256;
    world.now = 100; world.mayAdvance = true; world.resourcesReady = true;
    return world;
}
// 스냅샷 객체 하나를 번호 순서를 유지하며 넣는다(위치·화력·사거리는 cpppj 처럼 단정도로 저장한다). (2026-12-24 E3011)
function add(world, sid, owner, kind, x, y, hp, dps = 0, range = 0, holds = false) {
    const unit = createAiImprovedUnit(); unit.sid = sid; unit.owner = owner; unit.kind = kind; unit.x = Math.fround(x); unit.y = Math.fround(y); unit.hp = hp; unit.maxHp = hp;
    unit.dps = Math.fround(dps); unit.range = Math.fround(range); unit.holdsOwnPriest = holds;
    let at = 0;
    // 번호가 더 큰 첫 항목 앞에 넣는다.
    while (at !== world.units.length && world.units[at].sid < sid) at += 1;
    world.units.splice(at, 0, unit);
}
// 개선 전략으로 시작하는 빈 계획이다. (2026-12-24 E3011)
function improvedPlan() { const plan = createAiImprovedPlan(); plan.policy = AiPolicy.Improved20; plan.owner = 1; return plan; }
// 메모에서 표적을 찾는다. 없으면 null 이다. (2026-12-24 E3011)
function noteOf(plan, sid) { return plan.targets.find((note) => note.sid === sid) ?? null; }

// 난이도 다섯 단계 × 적/아군과 데모·편집·멀티플레이·테스트 아군·명시 지정의 분배를 확인한다. 아주 쉬움(4)을 개선으로 잘못 켜지 않는다.
test('개선 AI: 전략 판본 선택(AiImproved_PolicySelection)', () => {
    // 일반 미션의 판정이다.
    const pick = (level, enemy) => { const query = createAiPolicyQuery(); query.level = level; query.enemyOfLocal = enemy; return selectAiPolicy(query); };
    assert.ok(pick(AiDifficulty.Hard, true) === AiPolicy.Improved20 && pick(AiDifficulty.VeryHard, true) === AiPolicy.Improved20);
    // 보통 이하와 아주 쉬움은 적이어도 기존 전략이다.
    for (const level of [AiDifficulty.Easy, AiDifficulty.Normal, AiDifficulty.VeryEasy]) assert.equal(pick(level, true), AiPolicy.Legacy1078);
    // 일반 동맹 AI는 아주 쉬움에서만 개선 전략이다. (2026-12-27 E3038: AGENTS.md 11차 변경)
    assert.equal(pick(AiDifficulty.VeryEasy, false), AiPolicy.Improved20);
    // 아주 쉬움을 뺀 네 난이도에서 일반 동맹 AI가 기존 전략을 쓰는지 확인한다.
    for (const level of [AiDifficulty.Easy, AiDifficulty.Normal, AiDifficulty.Hard, AiDifficulty.VeryHard]) assert.equal(pick(level, false), AiPolicy.Legacy1078);
    assert.ok(aiDifficultyToValue(AiDifficulty.VeryEasy) === 4 && aiDifficultyToValue(AiDifficulty.Hard) === 3); // `>= 3` 비교가 틀리는 이유를 고정한다.
    const tested = createAiPolicyQuery(); tested.testAlly = true; tested.level = AiDifficulty.VeryEasy; assert.equal(selectAiPolicy(tested), AiPolicy.Improved20); // 테스트 아군은 지정 난이도와 무관하게 개선이다.
    tested.forced = AiPolicy.Legacy1078; assert.equal(selectAiPolicy(tested), AiPolicy.Legacy1078); // 비교 시험의 명시 지정이 우선한다.
    const forced = createAiPolicyQuery(); forced.enemyOfLocal = true; forced.level = AiDifficulty.Easy; forced.forced = AiPolicy.Improved20; assert.equal(selectAiPolicy(forced), AiPolicy.Improved20);
    // 데모·편집·멀티플레이는 어려움 적·테스트 아군·명시 지정이어도 기존 전략이다.
    for (let mode = 0; mode < 3; mode += 1) {
        const query = createAiPolicyQuery(); query.enemyOfLocal = true; query.level = AiDifficulty.VeryHard; query.testAlly = true; query.forced = AiPolicy.Improved20;
        query.demo = mode === 0; query.editor = mode === 1; query.multiplayer = mode === 2;
        assert.equal(selectAiPolicy(query), AiPolicy.Legacy1078);
    }
    assert.ok(aiPolicyName(AiPolicy.Legacy1078) === 'legacy' && aiPolicyName(AiPolicy.Improved20) === 'improved');
});

// 실제 TYPE flags2 값으로 표적 종류를 확인한다. 이름 문자열이나 언어를 쓰지 않는다.
test('개선 AI: 실제 TYPE flags2 분류(AiImproved_ClassifiesRealTypeFlags)', () => {
    assert.equal(classifyAiTarget(0x08040010), AiTargetKind.Gun);      // sunCannon/sunArcher
    assert.equal(classifyAiTarget(0x20040010), AiTargetKind.Gun);      // sunFence
    assert.equal(classifyAiTarget(0x00004030), AiTargetKind.Workshop); // sunFactory/outpost
    assert.equal(classifyAiTarget(0x00000230), AiTargetKind.Temple);   // windVortex(신전)
    assert.equal(classifyAiTarget(0x00210000), AiTargetKind.Priest);   // priest는 walker 비트도 가진다.
    assert.equal(classifyAiTarget(0x80000000), AiTargetKind.Altar);
    assert.ok(classifyAiTarget(0x00010000) === AiTargetKind.Carrier && classifyAiTarget(0x00020000) === AiTargetKind.Carrier); // walker/balloon
    assert.equal(classifyAiTarget(0x00040810), AiTargetKind.Supply);   // windBattery
    assert.equal(classifyAiTarget(0x04040010), AiTargetKind.Blocker);  // sunBlocker
    assert.ok(classifyAiTarget(0x00040010) === AiTargetKind.Generic && classifyAiTarget(0x00040010, 3) === AiTargetKind.Gun); // sunAviary: group 3(aviary)을 알면 사격 시설이다.
    assert.ok(aiUnitDps(3, 0.0) === 8.0 && aiUnitDps(3, 12.0) === 12.0 && aiUnitDps(1, 16.0) === 16.0 && aiUnitDps(-1, 0.0) === 0.0); // 새집만 화력 대용값을 쓴다.
    // 다리·섬·간헐천·다이스·비행체·수정·가짜 객체·거주 구역·나무는 표적이 아니다.
    for (const flags of [0x00000004, 0x00000002, 0x01000002, 0x10000010, 0x00400000, 0x00100000, 0x00008000, 0x02000000, 0x40000010, 0x00000030, 0x00000100]) assert.equal(classifyAiTarget(flags), AiTargetKind.Ignored);
    assert.ok(isAiCoreTarget(AiTargetKind.Workshop) && isAiCoreTarget(AiTargetKind.Temple) && isAiCoreTarget(AiTargetKind.Priest) && !isAiCoreTarget(AiTargetKind.Gun) && !isAiCoreTarget(AiTargetKind.Altar));
});

// 덮임은 "어느 시설이 누구를 쏠 것인가"의 추정이 아니라 표적 체력의 실제 감소율로 잰다. 자기 시설이 사거리 안에 있어도 체력이 줄지 않으면 덮임은 0이다.
test('개선 AI: 실제 피해율을 관측한다(AiImproved_ObservesActualDamageRate)', () => {
    const weights = defaultAiImprovedWeights();
    const sample = { sid: 20, olderHp: 1000, olderTime: 100.0, recentHp: 1000, recentTime: 100.0 };
    assert.equal(observeAiDamage(sample, 1000, 100.0, weights), 0.0);
    assert.ok(observeAiDamage(sample, 960, 102.0, weights) === 20.0 && sample.recentTime === 100.0); // 2초에 40: 초당 20이다. 창(6초) 전에는 표본을 유지한다.
    assert.ok(observeAiDamage(sample, 880, 106.0, weights) === 20.0 && sample.olderTime === 100.0 && sample.recentTime === 106.0 && sample.recentHp === 880); // 6초가 지나면 최근 표본을 갱신한다.
    assert.ok(observeAiDamage(sample, 880, 112.0, weights) === 10.0 && sample.olderTime === 106.0 && sample.olderHp === 880 && sample.recentTime === 112.0); // 12초 창의 평균이며 창을 한 칸 민다.
    assert.equal(observeAiDamage(sample, 880, 114.0, weights), 0.0); // 더는 줄지 않으면 0이다.
    assert.equal(observeAiDamage(sample, 2000, 116.0, weights), 0.0); // 체력이 늘었으면(회복·번호 재사용) 음수가 아니라 0이다.
    const reservations = [{ target: 20, dps: 15.0, until: 120.0 }, { target: 20, dps: 15.0, until: 90.0 }, { target: 21, dps: 5.0, until: 130.0 }]; // 두 번째는 이미 기한이 지났다.
    assert.ok(aiReservedDps(reservations, 20, 100.0) === 15.0 && aiReservedDps(reservations, 21, 100.0) === 5.0 && aiReservedDps(reservations, 22, 100.0) === 0.0);
    assert.ok(aiCoverage(600, 16.0, 25.0) > 0.66 && aiCoverage(600, 16.0, 25.0) < 0.67 && aiCoverage(200, 16.0, 25.0) === 1.0 && aiCoverage(100, 0.0, 25.0) === 0.0 && aiCoverage(0, 1.0, 25.0) === 1.0);
    // 자기 캐논이 사거리 안에 있어도 표적 체력이 그대로면 덮였다고 보지 않는다(실제로는 다른 것을 쏘고 있을 수 있다).
    const world = baseWorld(), plan = improvedPlan();
    add(world, 10, 1, AiTargetKind.Gun, 60, 128, 600, 16, 20); add(world, 20, 2, AiTargetKind.Generic, 70, 128, 200); add(world, 21, 2, AiTargetKind.Workshop, 75, 128, 3000);
    evaluateAiImprovedPlan(plan, world, weights); world.now += 6; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(noteOf(plan, 20).coverage === 0.0 && noteOf(plan, 21).coverage === 0.0 && plan.samples.length === 2 && plan.samples[0].sid === 20 && plan.samples[1].sid === 21);
    world.units.pop(); world.now += 2; evaluateAiImprovedPlan(plan, world, weights); assert.equal(plan.samples.length, 1); // 사라진 표적의 표본은 버린다.
});

// 회귀 2·3: 이미 충분한 피해를 받는 표적의 배치 점수는 크게 낮추고(과잉이면 최소), 부족하면 일부만 낮추며, 방금 배치한 시설의 예정 화력도 덮임에 반영한다.
test('개선 AI: 중복 화력 감점(AiImproved_RedundantFirepowerIsPenalized)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 20, 2, AiTargetKind.Generic, 70, 128, 1000);   // 곧 맞기 시작하는 표적
    add(world, 21, 2, AiTargetKind.Generic, 200, 128, 1000);  // 아무도 쏘지 않는 표적
    add(world, 22, 2, AiTargetKind.Generic, 200, 140, 10000); // 조금씩만 맞는 큰 표적
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(noteOf(plan, 20).coverage === 0.0 && adjustAiDropScore(plan, 20, 40, weights) === 40); // 아직 관측이 없으면 원본 점수 그대로다.
    world.now += 2; world.units[0].hp = 900; world.units[2].hp = 9900; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(noteOf(plan, 20).coverage === 1.0 && !noteOf(plan, 20).saturated && noteOf(plan, 21).coverage === 0.0 && noteOf(plan, 22).coverage > 0.12 && noteOf(plan, 22).coverage < 0.13); // 초당 50: 25초에 1250 ≥ 900.
    assert.ok(adjustAiDropScore(plan, 20, 40, weights) === 10 && adjustAiDropScore(plan, 21, 40, weights) === 40 && adjustAiDropScore(plan, 22, 40, weights) === 36); // 충분하면 1/4, 부족하면 1 − 0.6×덮임 배다.
    assert.ok(!allowAiRepeat(plan, 20) && allowAiRepeat(plan, 21) && allowAiRepeat(plan, 22) && allowAiRepeat(plan, 999)); // 충분히 맞고 있는 표적의 반복 배치만 막는다.
    assert.ok(plan.counters.covered === 1 && plan.counters.vetoedRepeats === 1);
    // 과잉 피해: 초당 75면 25초에 1875로 체력 700의 2배를 넘는다. 이 표적을 노리는 추가 배치는 최소 점수 1이다.
    world.now += 2; world.units[0].hp = 700; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(noteOf(plan, 20).saturated && adjustAiDropScore(plan, 20, 40, weights) === 1 && plan.counters.covered === 2);
    // 예정 화력: 방금 배치한 시설의 400을 더하면 큰 표적도 충분해지고, 기한(20초)이 지나면 실제 피해율만 남는다.
    noteAiDeployment(plan, 22, 400.0, world.now, weights); world.now += 2; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(noteOf(plan, 22).coverage === 1.0 && !noteOf(plan, 22).saturated && adjustAiDropScore(plan, 22, 40, weights) === 10 && plan.counters.deployments === 1);
    world.now += 21; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(noteOf(plan, 22).coverage < 0.05 && plan.reservations.length === 0);
    // 기존 전략 계획과 0 이하 점수, 메모에 없는 표적은 그대로다.
    const legacy = createAiImprovedPlan(); legacy.targets = plan.targets.map((note) => ({ ...note })); legacy.targets[0].coverage = 1.0;
    assert.ok(adjustAiDropScore(legacy, 20, 40, weights) === 40 && allowAiRepeat(legacy, 20) && adjustAiDropScore(plan, 20, 0, weights) === 0 && adjustAiDropScore(plan, 999, 40, weights) === 40);
    noteAiDeployment(legacy, 20, 16.0, world.now, weights); assert.equal(legacy.reservations.length, 0);
});

// 회귀 4: 같은 원본 점수면 워크샾·신전·취약한 사제를 일반 유닛보다 높게 평가한다. 신전이 살아 있는 사제는 가산하지 않는다.
test('개선 AI: 핵심 표적의 유한한 가산(AiImproved_CoreTargetsGetFiniteBonus)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 20, 2, AiTargetKind.Generic, 200, 100, 500);
    add(world, 21, 2, AiTargetKind.Workshop, 200, 110, 3000);
    add(world, 22, 2, AiTargetKind.Temple, 200, 120, 5000);
    add(world, 23, 2, AiTargetKind.Priest, 200, 130, 100); // 소유자 2의 신전이 살아 있다.
    add(world, 24, 3, AiTargetKind.Priest, 200, 140, 100);
    world.templeAlive[3] = false; // 소유자 3은 신전을 잃어 사제가 취약하다.
    evaluateAiImprovedPlan(plan, world, weights);
    const generic = adjustAiDropScore(plan, 20, 30, weights);
    assert.ok(generic === 30 && adjustAiDropScore(plan, 21, 30, weights) === 70 && adjustAiDropScore(plan, 22, 30, weights) === 70);
    assert.ok(adjustAiDropScore(plan, 23, 30, weights) === 30 && adjustAiDropScore(plan, 24, 30, weights) === 80);
    assert.ok(aiTargetValue(world, world.units[1], weights) > aiTargetValue(world, world.units[0], weights) && aiTargetValue(world, world.units[2], weights) > aiTargetValue(world, world.units[0], weights));
    assert.ok(aiTargetValue(world, world.units[3], weights) === weights.shieldedPriestValue && aiTargetValue(world, world.units[4], weights) === Math.trunc(weights.priestValue / 2)); // 주 적이 아닌 소유자는 절반이다.
});

// 회귀 1: 이미 공격 중인 일반 미끼가 있어도, 화력이 닿지 않는 워크샾 쪽으로 새 거점을 고른다. 미끼만 있으면 다리를 더 놓지 않는다.
test('개선 AI: 덮인 미끼를 지나 전진한다(AiImproved_AdvancesPastCoveredDecoy)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 20, 2, AiTargetKind.Generic, 72, 128, 1000); // 자기 다리에서 12칸: 이미 사격 위치의 미끼다.
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.InPosition); // 닿는 표적에는 다리 대신 배치가 맡는다.
    world.now += 2; world.units[0].hp = 900; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.AllCovered); // 미끼가 충분히 맞고 있으면 무조건 확장하지 않는다.
    add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    world.now += 2; world.units[0].hp = 800; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.foothold.target === 21 && plan.reason === AiImprovedReason.Selected && plan.generation === 1); // 미끼를 계속 쏘면서 워크샾 쪽으로 전진한다.
    assert.ok(plan.foothold.x === 132.0 && plan.foothold.y === 128.0); // 정면: 워크샾(150)에서 자기 다리 쪽으로 18칸(대표 사거리 20 − 여유 2) 물러난 곳이다. 더 안쪽(16·14칸) 후보보다 다리가 짧아 점수가 높다.
    world.now += 2; world.units[0].hp = 700; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.reason === AiImprovedReason.Kept && plan.generation === 1 && plan.counters.selections === 1); // 같은 거점을 다시 고르지 않고 유지한다.
});

// 회귀 5: 강한 적 화력 뒤의 핵심 표적은 정면 대신 안전한 측면을 고르고, 모든 방향이 위험하면 포기한다.
test('개선 AI: 강한 화력을 피해 측면을 고른다(AiImproved_AvoidsHeavyFireAndFlanks)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    // 정면(서쪽) 거점 (132~136,128)을 모두 덮는 적 캐논 셋이다. 40*3=120 > 핵심 상한 70.
    for (let index = 0; index < 3; index += 1) add(world, 30 + index, 2, AiTargetKind.Gun, 137, 122.0 + index * 6, 1000, 40, 9);
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid);
    let threat = 0;
    // 고른 거점을 사거리에 둔 적 화력을 다시 센다.
    for (const unit of world.units) if (unit.kind === AiTargetKind.Gun && unit.owner === 2) { const dx = plan.foothold.x - unit.x, dy = plan.foothold.y - unit.y; if (Math.sqrt(dx * dx + dy * dy) <= unit.range + 1.0) threat += unit.dps; }
    assert.ok(threat <= weights.coreThreatBudget && plan.foothold.y !== 128.0); // 정면(y=128)이 아닌 덜 위험한 측면 지점이다.
    // 사거리가 아주 긴 포대가 표적 전체를 감싸면 어느 방향도 통과하지 못한다.
    const guarded = baseWorld(), second = improvedPlan();
    add(guarded, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    add(guarded, 30, 2, AiTargetKind.Gun, 150, 130, 1000, 80, 42);
    evaluateAiImprovedPlan(second, guarded, weights);
    // 포대 자체는 본진 밖이고 위험해서 접근하지 않으며, 워크샾도 포기한다.
    assert.ok(!second.foothold.valid && second.reason === AiImprovedReason.TooDangerous);
});

// 회귀 6: 이미 자기 지면에서 닿는 표적은 다리 대신 배치에 맡긴다(같은 위치에 다리를 더 놓지 않는다).
test('개선 AI: 이미 사격 위치면 다리를 놓지 않는다(AiImproved_NoBridgeWhenAlreadyInPosition)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 75, 128, 3000); // 다리 표본 (60,128)에서 15칸: 사거리 여유(18칸) 안이라 이미 사격 위치다.
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.InPosition && noteOf(plan, 21) && noteOf(plan, 21).coverage === 0.0);
    // 다리가 사거리 안에 닿으면 유지하던 거점도 도달로 끝낸다(거점 좌표까지 가지 못해도 된다).
    const far = baseWorld(), mover = improvedPlan(); add(far, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    evaluateAiImprovedPlan(mover, far, weights); assert.ok(mover.foothold.valid);
    far.anchors.push([131.0, 120.0]); far.now += 2; evaluateAiImprovedPlan(mover, far, weights); // (131,120)은 거점 (132,128)에서 8칸 떨어져 있지만 워크샾까지 20.6칸이라 아직이다.
    assert.ok(mover.foothold.valid && mover.reason === AiImprovedReason.Kept);
    far.anchors.push([135.0, 120.0]); far.now += 2; evaluateAiImprovedPlan(mover, far, weights); // (135,120)은 워크샾까지 17칸이다.
    assert.ok(!mover.foothold.valid && mover.reason === AiImprovedReason.Reached && mover.counters.reached === 1);
});

// 거점은 열린 하늘에만 둔다: 섬·시설에 막힌 칸(둘레 한 칸 포함)은 후보에서 빼고, 열린 후보가 없으면 그 표적으로 다리를 보내지 않는다.
test('개선 AI: 거점은 열린 하늘과 막히지 않은 직선이 필요하다(AiImproved_FootholdNeedsOpenSky)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    world.cell = (x) => (x >= 100 ? AiCell.Foreign : AiCell.Open); // 적 섬이 x=100부터 지도 끝까지 덮고 있다: 사거리 안의 모든 후보가 섬 위다.
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.Blocked);
    world.cell = (x) => (x >= 134 ? AiCell.Foreign : AiCell.Open); // 섬 가장자리가 x=134다: 정면 18칸 지점 (132,128)과 그 둘레(131~133)는 열려 있다.
    world.now += 2; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.foothold.x === 132.0 && plan.foothold.y === 128.0);
    world.cell = (x, y) => (x >= 133 && y >= 120 ? AiCell.Foreign : AiCell.Open); // 정면의 둘레 칸이 막히면 열려 있는 측면(북서 (137,115))으로 간다.
    const flank = improvedPlan(); evaluateAiImprovedPlan(flank, world, weights);
    assert.ok(flank.foothold.valid && flank.foothold.x === 137.0 && flank.foothold.y === 115.0);
    // 직선 경로: 자기 다리 (60,128)와 정면 지점 사이를 남의 섬(x 90~95, 모든 y)이 가로막으면 그 너머의 지점은 고르지 않는다. 자기 칸은 지나갈 수 있다.
    const wall = baseWorld(), walled = improvedPlan(); add(wall, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    wall.cell = (x) => (x >= 90 && x <= 95 ? AiCell.Foreign : AiCell.Open);
    evaluateAiImprovedPlan(walled, wall, weights); assert.ok(!walled.foothold.valid && walled.reason === AiImprovedReason.Blocked);
    wall.cell = (x) => (x >= 90 && x <= 95 ? AiCell.Own : AiCell.Open);
    wall.now += 2; evaluateAiImprovedPlan(walled, wall, weights); assert.ok(walled.foothold.valid && walled.foothold.x === 132.0);
});

// 우회(CP-AI20-T1): 직선이 남의 섬에 막혀도 거친 격자(4칸 블록)로 돌아가는 길이 있으면 거점을 고르고, 그 길 위에서 지금 직선으로 닿는 가장 먼 블록을 경유점으로 삼아 한 구간씩 나아간다. (2026-12-24 E3012)
test('개선 AI: 막힌 직선은 우회 격자로 돌아간다(AiImproved_DetoursAroundBlockedLine)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    world.cell = (x, y) => (x >= 90 && x <= 95 && y >= 100 ? AiCell.Foreign : AiCell.Open); // 남의 섬이 x 90~95를 y 100부터 아래로 막고 위쪽(y < 100)만 열려 있다.
    const field = buildAiRouteField(world);
    const at = (bx, by) => by * AiRouteField.kSize + bx; // 블록 번호다.
    assert.ok(field.steps[at(15, 32)] === 0 && field.steps[at(10, 32)] === 0 && field.parent[at(15, 32)] === -1); // 자기 다리 (60,128)와 본진 (40,128)의 블록이 출발점이다.
    assert.ok(field.steps[at(22, 30)] === -1 && field.steps[at(23, 25)] === -1 && field.steps[at(22, 24)] === 15 && field.steps[at(34, 28)] === 31); // 벽 블록은 못 지나고, 틈(by 24)을 돌아 (137,115) 블록까지 31걸음이다.
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.foothold.detour && plan.foothold.target === 21 && plan.foothold.x === 137.0 && plan.foothold.y === 115.0); // 우회 걸음이 가장 짧은 북서 후보다.
    assert.ok(plan.foothold.wayX === 90.0 && plan.foothold.wayY === 98.0); // 벽 위쪽 모퉁이 블록 (22,24)의 중심: 자기 다리에서 직선으로 닿는 가장 먼 경로 블록이다.
    // 다리가 경유점 근처까지 가면(자기 다리 표본이 생기면) 경유점이 벽 너머로 옮겨 가고, 그 변화가 진척으로 기록된다.
    const before = plan.lastProgress; world.anchors.push([90.0, 98.0]); world.now += 10; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.reason === AiImprovedReason.Kept && plan.lastProgress === world.now && plan.lastProgress > before);
    assert.ok(plan.foothold.detour && plan.foothold.wayX === 138.0 && plan.foothold.wayY === 114.0); // 모퉁이에서 거점 (137,115)까지의 직선은 아직 벽 끝 칸 (95,100)에 걸리지만, 거점이 속한 블록의 중심 (138,114)까지는 열려 있어 그곳이 경유점이 된다.
    world.anchors.push([98.0, 98.0]); world.now += 10; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && !plan.foothold.detour && plan.foothold.wayX === 137.0 && plan.foothold.wayY === 115.0 && plan.lastProgress === world.now); // 벽을 넘어서면 거점까지 직선이 열려 우회가 끝난다.
    // 우회 걸음 한도(60걸음)를 넘는 먼 길은 고르지 않는다: 틈을 지도 위쪽 끝(y < 16)에만 두면 왕복이 너무 길다.
    const far = baseWorld(), giveUp = improvedPlan(); add(far, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    far.cell = (x, y) => (x >= 90 && x <= 95 && y >= 16 ? AiCell.Foreign : AiCell.Open);
    evaluateAiImprovedPlan(giveUp, far, weights); assert.ok(!giveUp.foothold.valid && giveUp.reason === AiImprovedReason.Blocked);
    // 점유 조회가 없으면 모든 블록이 열려 있고 격자는 출발 블록에서의 맨해튼 걸음이다. 같은 입력은 같은 격자를 낸다.
    const open = baseWorld(), first = buildAiRouteField(open), second = buildAiRouteField(open);
    assert.deepEqual(first.steps, second.steps); assert.deepEqual(first.parent, second.parent);
    assert.ok(first.steps[at(20, 32)] === 5 && first.steps[at(15, 40)] === 8 && first.steps[at(0, 0)] === 42);
});

// 자원 연결이 먼저이고, 미션이 다리/접근 기능을 끄면 전진하지 않는다. 자원 다리가 오래 할 일이 없으면 공격 거점에 쓴다.
test('개선 AI: 자원·기능 관문(AiImproved_GatesEconomyAndAbilities)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    world.resourcesReady = false; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.EconomyFirst);
    world.geyserIdle = true; evaluateAiImprovedPlan(plan, world, weights); assert.ok(!plan.foothold.valid); // 방금 한가해졌을 뿐이다.
    world.now += weights.geyserIdleSeconds - 1; evaluateAiImprovedPlan(plan, world, weights); assert.ok(!plan.foothold.valid);
    world.now += 1; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.valid && plan.foothold.target === 21 && plan.idleGrantUntil === world.now + weights.idleSliceSeconds);
    // 거점용으로 경로 상태를 쓰는 동안(overriding)에는 간헐천 관측을 읽지 않고, 내준 시간(90초)이 끝나면 자원 다리에 차례를 돌려준다.
    plan.overriding = true; world.geyserIdle = false; world.now += weights.idleSliceSeconds - 1; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.valid && plan.reason === AiImprovedReason.Kept);
    world.now += 1; evaluateAiImprovedPlan(plan, world, weights); assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.EconomyFirst && plan.geyserIdleSince < 0.0);
    // 자원 다리가 다시 20초 동안 한가하면 또 내주고, 시도할 간헐천이 생기면 내주지 않는다.
    plan.overriding = false; world.geyserIdle = true; world.now += 2; evaluateAiImprovedPlan(plan, world, weights); assert.ok(!plan.foothold.valid);
    world.now += weights.geyserIdleSeconds; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.valid);
    const busy = baseWorld(), waiter = improvedPlan(); add(busy, 21, 2, AiTargetKind.Workshop, 150, 128, 3000); busy.resourcesReady = false; busy.geyserIdle = true;
    evaluateAiImprovedPlan(waiter, busy, weights); busy.geyserIdle = false; busy.now += 30; evaluateAiImprovedPlan(waiter, busy, weights); busy.geyserIdle = true; busy.now += 19; evaluateAiImprovedPlan(waiter, busy, weights);
    assert.ok(!waiter.foothold.valid && waiter.reason === AiImprovedReason.EconomyFirst); // 중간에 할 일이 생겼으므로 한가한 시간을 처음부터 다시 잰다.
    world.resourcesReady = true; world.geyserIdle = false; world.now += 2; evaluateAiImprovedPlan(plan, world, weights);
    world.resourcesReady = true; world.mayAdvance = false; evaluateAiImprovedPlan(plan, world, weights); assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.AbilityOff);
    world.mayAdvance = true; world.enemy = 0; evaluateAiImprovedPlan(plan, world, weights); assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.NoEnemy);
    // 자원 연결이 덜 끝났어도 지갑이 기준 비용+1200을 넘으면 공격 거점을 열고, 거점이 있는 동안은 기준 비용을 넘는 한 유지한다(경계 진동 방지).
    const rich = baseWorld(), spender = improvedPlan(); add(rich, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    rich.resourcesReady = false; rich.baseCost = 400; rich.wallet = 1600; evaluateAiImprovedPlan(spender, rich, weights); assert.ok(!spender.foothold.valid && spender.reason === AiImprovedReason.EconomyFirst);
    rich.wallet = 1601; rich.now += 2; evaluateAiImprovedPlan(spender, rich, weights); assert.ok(spender.foothold.valid && spender.foothold.target === 21);
    rich.wallet = 401; rich.now += 2; evaluateAiImprovedPlan(spender, rich, weights); assert.ok(spender.foothold.valid && spender.reason === AiImprovedReason.Kept);
    rich.wallet = 400; rich.now += 2; evaluateAiImprovedPlan(spender, rich, weights); assert.ok(!spender.foothold.valid && spender.reason === AiImprovedReason.EconomyFirst);
    const empty = baseWorld(), none = improvedPlan(); evaluateAiImprovedPlan(none, empty, weights); assert.ok(!none.foothold.valid && none.reason === AiImprovedReason.NoTarget);
});

// 회귀 10~13: 자기 사제를 붙잡은 운반체/제단만 구출 표적이 되고, 일반 공격·자원 관문보다 우선하며, 해방되면 가산과 거점이 사라진다.
test('개선 AI: 자기 사제 구출(AiImproved_RescuesOwnPriest)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    add(world, 40, 3, AiTargetKind.Carrier, 120, 60, 100, 0, 0, true);  // 자기 사제를 싣고 있는 다른 적(3)의 운반체
    add(world, 41, 2, AiTargetKind.Carrier, 150, 60, 100);              // 다른 것을 싣고 있거나 빈 운반체
    world.priestCaptured = true; world.resourcesReady = false; // 자원이 부족해도 구출은 평가한다.
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.foothold.target === 40 && plan.foothold.rescue);
    assert.ok(noteOf(plan, 40).rescue && !noteOf(plan, 41).rescue && noteOf(plan, 40).value === weights.carrierValue + weights.rescueValue && noteOf(plan, 41).value === weights.carrierValue);
    assert.ok(adjustAiDropScore(plan, 40, 20, weights) === 620 && adjustAiDropScore(plan, 41, 20, weights) === 20); // 다른 운반체에는 구출 가산이 없다.
    // 지금 받는 피해가 구출 시한(8초) 안에 처리하기에 충분하면 덮였다고 보되, 구출 표적은 중복 감점과 반복 금지를 받지 않는다.
    world.now += 2; world.units[1].hp = 60; evaluateAiImprovedPlan(plan, world, weights); // 운반체가 초당 20씩 맞고 있다: 8초에 160 ≥ 60.
    assert.ok(noteOf(plan, 40).coverage === 1.0 && adjustAiDropScore(plan, 40, 20, weights) === 620 && allowAiRepeat(plan, 40));
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.AllCovered); // 이미 충분한 화력이 있으면 구출용 다리를 더 놓지 않고, 자원이 먼저라 통상 표적(워크샾)으로도 가지 않는다.
    // 운반체가 사제를 제단에 넘기면 표적을 제단으로 바꾼다.
    const altar = baseWorld(), second = improvedPlan(); altar.priestCaptured = true;
    add(altar, 21, 2, AiTargetKind.Workshop, 150, 128, 3000); add(altar, 40, 3, AiTargetKind.Carrier, 120, 60, 100, 0, 0, true);
    evaluateAiImprovedPlan(second, altar, weights); assert.ok(second.foothold.target === 40 && second.foothold.rescue);
    altar.units[1].holdsOwnPriest = false; add(altar, 50, 2, AiTargetKind.Altar, 180, 200, 800, 0, 0, true); altar.now += 2;
    evaluateAiImprovedPlan(second, altar, weights);
    assert.ok(second.foothold.valid && second.foothold.target === 50 && second.foothold.rescue && second.generation === 2);
    // 해방(또는 사망)되어 붙잡은 객체가 없으면 구출 거점을 버리고 통상 표적으로 돌아간다.
    altar.units.at(-1).holdsOwnPriest = false; altar.priestCaptured = false; altar.now += 2;
    evaluateAiImprovedPlan(second, altar, weights);
    assert.ok(second.foothold.valid && second.foothold.target === 21 && !second.foothold.rescue && adjustAiDropScore(second, 50, 20, weights) === 20);
    // 구출도 손실 상한은 있다: 붙잡은 운반체가 압도적인 화력 안에 있으면 구출 거점을 만들지 않는다.
    const deadly = baseWorld(), third = improvedPlan(); deadly.priestCaptured = true;
    add(deadly, 40, 2, AiTargetKind.Carrier, 150, 128, 100, 0, 0, true); add(deadly, 30, 2, AiTargetKind.Gun, 150, 130, 1000, 200, 42);
    evaluateAiImprovedPlan(third, deadly, weights); assert.ok(!third.foothold.valid && third.reason === AiImprovedReason.TooDangerous);
});

// 회귀 7·8: 도달·실패·정체·손실·표적 소멸에서 거점을 해제하고 표적을 잠시 제외한 뒤 다른 표적을 고른다. 기다리는 동안은 정체로 보지 않는다.
test('개선 AI: 진척·정체·재계획(AiImproved_ProgressStallAndReplan)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    add(world, 22, 2, AiTargetKind.Temple, 150, 40, 5000);
    evaluateAiImprovedPlan(plan, world, weights); assert.equal(plan.foothold.target, 21);
    const fx = plan.foothold.x, fy = plan.foothold.y;
    // 시작점이 아직 없는 진행과 기한 대기는 진척이 아니지만 실패도 아니다.
    noteAiBridgeProgress(plan, AiFootholdStatus.Advanced, false, -10000, -10000, world.now + 1, 6, 4, weights);
    noteAiBridgeProgress(plan, AiFootholdStatus.Waiting, false, 0, 0, world.now + 2, 6, 4, weights);
    noteAiBridgeProgress(plan, AiFootholdStatus.Gated, false, 0, 0, world.now + 3, 6, 4, weights);
    assert.ok(plan.foothold.valid && plan.counters.bridgeTicks === 1 && plan.lastProgress === world.now);
    // 다리 끝이 가까워지면 진척이다.
    noteAiBridgeProgress(plan, AiFootholdStatus.Advanced, true, fx - 40, fy, world.now + 30, 6, 4, weights);
    assert.ok(plan.foothold.valid && plan.lastProgress === world.now + 30 && plan.bestDistance === 40.0);
    // 같은 자리에서 멈춰 있어도 재고 보충 기한(45 + 4*6*4 = 141초) 안에는 유지한다.
    noteAiBridgeProgress(plan, AiFootholdStatus.Advanced, true, fx - 40, fy, world.now + 30 + 141, 6, 4, weights); assert.ok(plan.foothold.valid);
    noteAiBridgeProgress(plan, AiFootholdStatus.Advanced, true, fx - 40, fy, world.now + 30 + 142, 6, 4, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.Failed && plan.counters.failed === 1);
    // 실패한 표적은 120초 동안 빼고 다른 표적(신전)을 고른다.
    world.now += 200; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.foothold.target === 22 && plan.generation === 2);
    // 도달: 다리 끝이 4칸 안에 오면 해제하고 45초 동안 그 표적을 뺀다.
    noteAiBridgeProgress(plan, AiFootholdStatus.Advanced, true, plan.foothold.x + 3, plan.foothold.y, world.now + 1, 6, 4, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.Reached && plan.counters.reached === 1);
    // 기존 다리 탐색의 실패는 두 번까지 다시 시도하고(진척이 있으면 횟수를 지운다) 세 번 연속이면 포기한다.
    world.now += 130; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.valid);
    const target = plan.foothold.target;
    noteAiBridgeProgress(plan, AiFootholdStatus.Failed, false, 0, 0, world.now + 1, 6, 4, weights); noteAiBridgeProgress(plan, AiFootholdStatus.Failed, false, 0, 0, world.now + 2, 6, 4, weights);
    assert.ok(plan.foothold.valid && plan.searchFailures === 2);
    noteAiBridgeProgress(plan, AiFootholdStatus.Advanced, true, plan.foothold.x - 30, plan.foothold.y, world.now + 3, 6, 4, weights); assert.equal(plan.searchFailures, 0);
    // 연속 세 번 실패한다.
    for (let index = 0; index < 3; index += 1) noteAiBridgeProgress(plan, AiFootholdStatus.Failed, false, 0, 0, world.now + 4 + index, 6, 4, weights);
    assert.ok(!plan.foothold.valid && plan.counters.failed === 2 && plan.reason === AiImprovedReason.Failed);
    world.now += 2; evaluateAiImprovedPlan(plan, world, weights); assert.ok(!plan.foothold.valid || plan.foothold.target !== target);
    // 표적이 파괴되면 거점을 버리고 남은 표적으로 다시 계획한다.
    const second = baseWorld(), other = improvedPlan();
    add(second, 21, 2, AiTargetKind.Workshop, 150, 128, 3000); add(second, 22, 2, AiTargetKind.Temple, 150, 40, 5000);
    evaluateAiImprovedPlan(other, second, weights); assert.equal(other.foothold.target, 21);
    second.units.shift(); second.now += 2; evaluateAiImprovedPlan(other, second, weights);
    assert.ok(other.foothold.valid && other.foothold.target === 22 && other.generation === 2);
    // 손실 한도: 120초 창 안에 자기 사격 시설을 셋 잃으면 거점을 포기하고 180초 동안 새 거점을 열지 않는다. 거점을 바꿔도 손실 기록은 이어진다.
    const losing = baseWorld(), third = improvedPlan();
    add(losing, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    // 표적과 무관한 곳의 자기 시설 다섯이다.
    for (let index = 0; index < 5; index += 1) add(losing, 10 + index, 1, AiTargetKind.Gun, 40, 100.0 + index, 600, 16, 9);
    evaluateAiImprovedPlan(third, losing, weights); assert.ok(third.foothold.valid && third.lastGuns === 5);
    losing.units.shift(); losing.now += 2; evaluateAiImprovedPlan(third, losing, weights); assert.ok(third.foothold.valid && third.lossTimes.length === 1);
    losing.units.shift(); losing.now += 130; evaluateAiImprovedPlan(third, losing, weights); assert.ok(third.foothold.valid && third.lossTimes.length === 1); // 첫 손실은 창(120초)을 벗어났다.
    // 시설 둘을 더 지운다: 창 안의 손실이 셋이 된다.
    for (let index = 0; index < 2; index += 1) losing.units.shift();
    losing.now += 2; evaluateAiImprovedPlan(third, losing, weights);
    assert.ok(!third.foothold.valid && third.reason === AiImprovedReason.Losses && third.counters.losses === 1 && third.retreatUntil === losing.now + weights.retreatSeconds && third.lossTimes.length === 0);
    losing.now += weights.retreatSeconds - 1; evaluateAiImprovedPlan(third, losing, weights); assert.ok(!third.foothold.valid && third.reason === AiImprovedReason.Losses);
    losing.now += 121; evaluateAiImprovedPlan(third, losing, weights); assert.ok(third.foothold.valid && third.counters.losses === 1); // 후퇴 시간과 표적 제외(120초)가 모두 끝나면 다시 계획한다.
});

// 거점 진동 방지: 유지 시간 안에는 더 좋은 후보가 생겨도 갈아타지 않고, 그 뒤에도 충분히 더 좋아야 갈아탄다.
test('개선 AI: 거점 진동 방지(AiImproved_Hysteresis)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 22, 2, AiTargetKind.Supply, 150, 128, 700);
    evaluateAiImprovedPlan(plan, world, weights); assert.equal(plan.foothold.target, 22);
    add(world, 21, 2, AiTargetKind.Workshop, 150, 120, 3000); // 훨씬 가치 높은 표적이 나타난다.
    world.now += weights.minimumHoldSeconds - 1; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.target === 22 && plan.reason === AiImprovedReason.Kept);
    world.now += 2; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.target === 21 && plan.generation === 2);
    // 비슷한 가치의 표적은 유지 시간이 지나도 갈아타지 않는다.
    add(world, 23, 2, AiTargetKind.Workshop, 150, 136, 3000);
    world.now += weights.minimumHoldSeconds + 5; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.target === 21 && plan.generation === 2);
});

// 같은 입력은 같은 결과를 낸다(난수·벽시각을 쓰지 않는다). 관측 문자열의 형식도 고정한다.
test('개선 AI: 결정성과 관측 문자열(AiImproved_DeterministicAndDescribed)', () => {
    const weights = defaultAiImprovedWeights();
    // 같은 순서의 입력으로 계획을 진행한다.
    const run = () => {
        const world = baseWorld(), plan = improvedPlan();
        add(world, 10, 1, AiTargetKind.Gun, 60, 128, 600, 16, 20); add(world, 20, 2, AiTargetKind.Generic, 72, 128, 200); add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000); add(world, 22, 3, AiTargetKind.Temple, 100, 200, 5000);
        // 평가와 다리 진척을 번갈아 다섯 번 적용한다.
        for (let step = 0; step < 5; step += 1) { evaluateAiImprovedPlan(plan, world, weights); if (plan.foothold.valid) noteAiBridgeProgress(plan, AiFootholdStatus.Advanced, true, 70.0 + step * 10, 128, world.now, 6, 4, weights); world.now += 2; }
        return describeAiImprovedPlan(plan);
    };
    const first = run();
    assert.ok(first === run() && first.startsWith('improved\t'));
    assert.equal(first.split('\t').length - 1, 19); // 탭 수로 열 수(20칸)를 확인한다.
    assert.ok(describeAiImprovedPlan(createAiImprovedPlan()).startsWith('legacy\tnone\t0\t0'));
});

// 연결 계층: 등록/삭제 수명, 기존 전략 AI에는 hook을 부르지 않는 것, 평가 주기, 거점 전환 때의 경로 초기화를 확인한다.
test('개선 AI 연결 계층: 수명과 경로 전환(AiImprovedDirector_LifetimeAndPathSwitch)', () => {
    let now = 100, worlds = 0, resets = 0, advances = 0, status = AiFootholdStatus.Advanced, pathX = -10000, pathY = -10000, pathValid = false, lastX = 0, lastY = 0;
    const world = baseWorld(); add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    const logs = [];
    const hooks = {
        world: () => { worlds += 1; return { ...world, now }; },
        advance: (token, x, y) => { advances += 1; lastX = x; lastY = y; return status; },
        resetPath: () => { resets += 1; },
        pathPoint: (token, point) => { point.x = pathX; point.y = pathY; return pathValid; },
        log: (token, text) => { logs.push(text); },
    };
    const director = new AiImprovedDirector(() => now, hooks);
    director.register(0x1000, 1, AiPolicy.Legacy1078); director.register(0x2000, 2, AiPolicy.Improved20);
    assert.ok(director.size() === 2 && director.policy(0x1000) === AiPolicy.Legacy1078 && director.policy(0x2000) === AiPolicy.Improved20 && director.policy(0x3000) === AiPolicy.Legacy1078);
    // 기존 전략 AI: 어떤 hook도 부르지 않고 입력을 그대로 돌려준다.
    director.update(0x1000); assert.ok(!director.bridges(0x1000) && director.adjustScore(0x1000, 21, 30) === 30 && director.allowRepeat(0x1000, 21));
    director.noteDeployment(0x1000, 21, 16.0);
    assert.ok(worlds === 0 && resets === 0 && advances === 0 && director.plan(0x1000) && director.plan(0x1000).reservations.length === 0);
    // 개선 전략 AI: 첫 update에서 평가하고 주기(2초) 전에는 다시 평가하지 않는다.
    director.update(0x2000); director.update(0x2000); assert.ok(worlds === 1 && director.plan(0x2000).foothold.valid && logs.length === 1);
    now += 1.9; director.update(0x2000); assert.equal(worlds, 1);
    now += 0.2; director.update(0x2000); assert.ok(worlds === 2 && logs.length === 2); // 결론이 selected에서 kept로 바뀔 때만 한 줄 더 남긴다.
    assert.ok(director.adjustScore(0x2000, 21, 30) === 70 && director.planOfOwner(2) === director.plan(0x2000) && director.planOfOwner(7) === null);
    // 거점이 생기면 경로 상태를 한 번 초기화하고 그 좌표로 기존 다리 진행을 부른다.
    assert.ok(director.bridges(0x2000) && resets === 1 && advances === 1 && lastX === director.plan(0x2000).foothold.x && lastY === director.plan(0x2000).foothold.y);
    assert.ok(director.bridges(0x2000) && resets === 1 && advances === 2 && director.plan(0x2000).overriding);
    // 도달하면 경로 상태를 다시 초기화하고 다음 프레임부터 기존 다리 전략에 넘긴다.
    pathValid = true; pathX = lastX + 1; pathY = lastY;
    assert.ok(director.bridges(0x2000) && resets === 2 && !director.plan(0x2000).foothold.valid && !director.plan(0x2000).overriding);
    assert.ok(!director.bridges(0x2000) && resets === 2 && advances === 3);
    // 삭제하면 계획이 사라지고, 같은 token을 다시 등록해도 이전 계획이 붙지 않는다.
    director.noteDeployment(0x2000, 21, 16.0); assert.equal(director.plan(0x2000).reservations.length, 1);
    director.forget(0x2000); assert.ok(director.plan(0x2000) === null && director.size() === 1 && director.adjustScore(0x2000, 21, 30) === 30);
    director.register(0x2000, 2, AiPolicy.Improved20);
    assert.ok(director.plan(0x2000).reservations.length === 0 && director.plan(0x2000).holds.length === 0 && director.plan(0x2000).counters.evaluations === 0 && !director.plan(0x2000).foothold.valid);
    director.register(0, 3, AiPolicy.Improved20); assert.equal(director.size(), 2); // 0 token은 등록하지 않는다.
    director.clear(); assert.equal(director.size(), 0);
    // 개선 전략 AI가 도달한 경계의 누락은 빈 성공이 아니라 명시 실패다(웹 추가 확인).
    const bare = new AiImprovedDirector(() => now, {}); bare.register(0x4000, 4, AiPolicy.Improved20);
    assert.throws(() => bare.update(0x4000), /미연결/);
});

// 기존 다리 전략의 foothold: update와 같은 관문(신전·그래프·BUILD_BRIDGES·디버그 금지)과 재고 갱신·기한(+5b0)을 거친 뒤에만 지정 좌표로 기존 진행을 부르고, 본체는 스스로 쓰지 않는다.
test('개선 AI: 다리 거점 진행은 원본 관문과 기존 진행을 쓴다(AiImproved_BridgeFootholdUsesNativeGatesAndAdvance)', () => {
    const memory = new RawAiBrainMemory(0x54000000, (raw) => raw.fill(0));
    const token = memory.allocate(AI_BRAIN_BYTES);
    const pool = new SidPool(32768, { server: false }), types = Array.from({ length: 188 }, () => ({ flags2: 0 })), random = new GameRandom(1);
    let checking = false, disabled = false, advanced = true, trace = [];
    const now = 100;
    const hooks = {
        technology: (owner) => { trace.push(`technology:${owner}`); return 7; },
        refresh: (brain, parent) => { trace.push(`refresh:${parent}`); },
        advance: (brain, point) => { trace.push(`advance:${Math.trunc(point.x)},${Math.trunc(point.y)}`); return advanced; },
    };
    const strategies = new RawAiBridgeStrategies(memory, pool, types, random, { now: () => now, mapLimit: () => 256, invalidGraph: () => 255, checking: () => checking, disabled: () => disabled, geyserLog: () => 29 }, hooks);
    const field = (at, value) => { put(memory.bytes(token), at, value >>> 0); }; // 본체의 지정 DWORD만 쓴다.
    // 다음 행동 기한(+5b0 QWORD)이다.
    const deadline = (value) => { const view = new DataView(new ArrayBuffer(8)); view.setFloat64(0, value, true); field(0x5b0, view.getUint32(0, true)); field(0x5b4, view.getUint32(4, true)); };
    field(0x260, 1); field(0x2d4, 2); field(0x3cc, 77); field(0xaf0, 0x41200000); // 원본 목표·다리 표적·명시 좌표의 표식이다.
    assert.ok(strategies.foothold(token, { x: 150, y: 120 }) === AiFootholdStatus.Gated && trace.length === 0); // 신전(+294)이 없다.
    field(0x294, 9); field(0x298, 255); assert.equal(strategies.foothold(token, { x: 150, y: 120 }), AiFootholdStatus.Gated); // 그래프가 무효다.
    field(0x298, 3); assert.equal(strategies.foothold(token, { x: 150, y: 120 }), AiFootholdStatus.Gated); // BUILD_BRIDGES(0x1000)가 꺼져 있다.
    field(0x248, 0x1000); checking = disabled = true; assert.ok(strategies.foothold(token, { x: 150, y: 120 }) === AiFootholdStatus.Gated && trace.length === 0); // 디버그 다리 금지다.
    disabled = false; deadline(200); assert.equal(strategies.foothold(token, { x: 150, y: 120 }), AiFootholdStatus.Waiting); assert.deepEqual(trace, ['technology:1', 'refresh:7']); // 재고는 갱신하되 기한 전에는 진행하지 않는다.
    deadline(100); trace = []; assert.ok(strategies.foothold(token, { x: 0, y: 120 }) === AiFootholdStatus.Failed && trace.length === 2); // 지도 밖 좌표로는 진행을 부르지 않는다.
    const before = memory.bytes(token).slice();
    trace = []; assert.equal(strategies.foothold(token, { x: 150, y: 120 }), AiFootholdStatus.Advanced); assert.deepEqual(trace, ['technology:1', 'refresh:7', 'advance:150,120']);
    advanced = false; assert.equal(strategies.foothold(token, { x: 150, y: 120 }), AiFootholdStatus.Failed); // 기존 진행의 시간 초과다.
    assert.deepEqual(memory.bytes(token), before); // 원본 목표(+2d4)·+af0/+af4를 포함해 본체를 스스로 바꾸지 않는다.
});

// 전력 열세: 적 사격 시설의 화력 합이 자기 화력 합의 1.5배(하한 150)를 넘으면 전진하지 않는다. 화력이 갖춰지면 전진하고, 구출은 열세여도 평가한다.
test('개선 AI: 전력이 열세면 전진하지 않는다(AiImproved_DoesNotAdvanceWhenOutgunned)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    // 표적에서 멀리 떨어진 적 아처 열한 기다(화력 합 165). 거점 후보는 그 사거리 밖이다.
    for (let index = 0; index < 11; index += 1) add(world, 30 + index, 2, AiTargetKind.Gun, 200, 40.0 + index, 300, 15, 9);
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.Outgunned); // 자기 화력 0: 165 > max(150, 0)
    // 자기 캐논 일곱 기(112)면 165 ≤ 168이라 전진한다.
    for (let index = 0; index < 7; index += 1) add(world, 10 + index, 1, AiTargetKind.Gun, 40, 100.0 + index, 600, 16, 20);
    world.now += 2; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.foothold.target === 21);
    // 캐논 하나를 잃으면(96 → 144 < 165) 다시 열세라 거점을 버린다.
    world.units.shift(); world.now += 2; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.Outgunned);
    // 적 화력이 하한(150) 이하면 자기 화력이 없어도 다리부터 보낸다.
    const small = baseWorld(), opener = improvedPlan(); add(small, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
    // 아처 열 기(150)다.
    for (let index = 0; index < 10; index += 1) add(small, 30 + index, 2, AiTargetKind.Gun, 200, 40.0 + index, 300, 15, 9);
    evaluateAiImprovedPlan(opener, small, weights); assert.ok(opener.foothold.valid);
    // 열세여도 자기 사제 구출은 평가한다.
    const rescue = baseWorld(), saver = improvedPlan(); rescue.priestCaptured = true;
    add(rescue, 21, 2, AiTargetKind.Workshop, 150, 128, 3000); add(rescue, 40, 2, AiTargetKind.Carrier, 120, 60, 100, 0, 0, true);
    // 멀리 있는 아처 스무 기(300)다.
    for (let index = 0; index < 20; index += 1) add(rescue, 60 + index, 2, AiTargetKind.Gun, 220, 200.0 + index, 300, 15, 9);
    evaluateAiImprovedPlan(saver, rescue, weights); assert.ok(saver.foothold.valid && saver.foothold.target === 40 && saver.foothold.rescue);
});

// 마무리(연결 거점): 우세할 때는 통상 거점보다 먼저 적 신전(없으면 사제) 쪽으로 다리를 직접 잇고, 지면이 이어지면 끝낸다. 열세이거나 사격 시설이 없으면 잇지 않는다. (2026-12-24 E3012)
test('개선 AI: 우세하면 적 섬에 다리를 직접 잇는다(AiImproved_LinksToEnemyIslandWhenSuperior)', () => {
    const world = baseWorld(), weights = defaultAiImprovedWeights(), plan = improvedPlan();
    add(world, 21, 2, AiTargetKind.Workshop, 150, 100, 3000); add(world, 22, 2, AiTargetKind.Temple, 160, 128, 5000);
    world.linkTarget = 22; world.linkX = 160; world.linkY = 128;
    evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && !plan.foothold.link && plan.foothold.target === 21); // 자기 사격 시설이 없으면 통상 거점(워크샾)이다.
    add(world, 10, 1, AiTargetKind.Gun, 40, 120, 600, 16, 20); add(world, 11, 1, AiTargetKind.Gun, 40, 124, 600, 16, 20);
    world.now += 2; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && plan.foothold.link && plan.foothold.target === 22 && plan.foothold.x === 160.0 && plan.foothold.y === 128.0 && plan.foothold.wayX === 160.0 && !plan.foothold.detour && plan.generation === 2); // 우세(32 ≥ 0)하면 유지 시간과 무관하게 신전 중심으로 바로 갈아탄다.
    world.now += 2; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.link && plan.reason === AiImprovedReason.Kept && plan.generation === 2);
    // 적 화력(40)이 자기 화력(32)을 넘으면 연결을 그만두고 통상 거점으로 돌아간다.
    add(world, 30, 2, AiTargetKind.Gun, 220, 220, 600, 40, 9);
    world.now += 2; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(plan.foothold.valid && !plan.foothold.link);
    world.units.pop(); world.now += 30; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.link && plan.foothold.target === 22);
    // 지면이 이어지면 도달로 끝내고 그 표적을 잠시 뺀 뒤 통상 거점을 본다.
    world.linked = true; world.now += 2; evaluateAiImprovedPlan(plan, world, weights);
    assert.ok(!plan.foothold.valid && plan.reason === AiImprovedReason.Reached && plan.counters.reached === 1);
    world.now += 2; evaluateAiImprovedPlan(plan, world, weights); assert.ok(plan.foothold.valid && !plan.foothold.link && plan.foothold.target === 21);
    // 구출 표적이 있으면 연결보다 구출이 먼저다. 자원이 먼저인 동안(구출만 허용)에도 연결하지 않는다.
    const rescue = baseWorld(), saver = improvedPlan(); rescue.priestCaptured = true; rescue.linkTarget = 22; rescue.linkX = 160; rescue.linkY = 128;
    add(rescue, 10, 1, AiTargetKind.Gun, 40, 120, 600, 16, 20); add(rescue, 22, 2, AiTargetKind.Temple, 160, 128, 5000); add(rescue, 40, 2, AiTargetKind.Carrier, 120, 60, 100, 0, 0, true);
    evaluateAiImprovedPlan(saver, rescue, weights); assert.ok(saver.foothold.valid && saver.foothold.rescue && !saver.foothold.link && saver.foothold.target === 40);
    const poor = baseWorld(), waiter = improvedPlan(); poor.resourcesReady = false; poor.linkTarget = 22; poor.linkX = 160; poor.linkY = 128;
    add(poor, 10, 1, AiTargetKind.Gun, 40, 120, 600, 16, 20); add(poor, 22, 2, AiTargetKind.Temple, 160, 128, 5000);
    evaluateAiImprovedPlan(waiter, poor, weights); assert.ok(!waiter.foothold.valid && waiter.reason === AiImprovedReason.EconomyFirst);
});

// cpppj 헤더의 AiImprovedWeights 초기값을 읽어 웹 가중치와 이름·순서·값을 대조한다(세 판본이 같은 값을 쓴다는 계약의 교차 확인).
test('개선 AI: 가중치가 cpppj AiImprovedWeights 와 이름·순서·값까지 같다', () => {
    const header = fs.readFileSync(path.join(REPO_ROOT, 'cpppj', 'src', 'o', 'AiImprovedStrategy.h'), 'utf8');
    const body = /struct AiImprovedWeights \{([\s\S]*?)\n\};/.exec(header);
    assert.ok(body, 'cpppj 헤더에서 AiImprovedWeights 를 찾지 못했다');
    const expected = [...body[1].matchAll(/^\s*(?:double|std::int32_t)\s+(\w+)\s*=\s*(-?[\d.]+)\s*;/gm)].map((match) => [match[1], Number(match[2])]);
    assert.ok(expected.length >= 40, 'cpppj 가중치 항목 수가 예상보다 적다');
    assert.deepEqual(Object.entries(defaultAiImprovedWeights()), expected);
    assert.ok(Object.isFrozen(defaultAiImprovedWeights()));
});
