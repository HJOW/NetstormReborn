// 20차 개선 AI의 사제 안전 판단(ai-priest-safety.js)을 DOM·Session 없이 검사한다. 항목과 수치는 cpppj tests/AiPriestSafetyTests.cpp(CP1592)와 같다.
//  - 위험도·경로 피해·허용 기준, 채집·건설 요청을 감싸는 판단기, 자원 선택의 선택적 allow, cpppj 헤더와의 수치 대조를 본다.
// 실제 창·브라우저 실행이 아니다. (2026-12-29 E3064: cpppj CP1592 이식과 함께 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { AiTargetKind, createAiImprovedUnit, createAiImprovedWorld } from '../www/core/ai-improved-strategy.js';
import { AI_PRIEST_SAFETY_WEIGHTS, AiGunArc, AiPriestErrand, AiPriestGuard, aiPriestAccepts, aiPriestHeld, aiPriestInFire, aiPriestRouteDamage, aiPriestThreatAt, createAiPriestPlan, describeAiPriestPlan, updateAiPriestPlan } from '../www/core/ai-priest-safety.js';

// 저장소 최상위 경로, 시험용 AI 본체 번호와 사제 번호다. (2026-12-29 E3064)
const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..'), TOKEN = 0x1000, PRIEST = 50;
// 적 시설 하나를 만든다. 기본은 사거리 안이면 어느 쪽이든 쏘는 시설이다. (2026-12-29 E3064)
function gun(x, y, dps, range, arc = AiGunArc.Any, facing = 0) { return Object.assign(createAiImprovedUnit(), { sid: 100, owner: 2, x, y, hp: 500, maxHp: 500, dps, range, kind: AiTargetKind.Gun, arc, facing }); }
// 경로 한 점이다. (2026-12-29 E3064)
function at(x, y, time) { return { x, y, time }; }
// 사제 한 명과 이동 경계를 흉내 낸 장면이다. 이동은 직선이고 한 칸에 0.5초가 걸린다. 신전은 (40,40)이다. (2026-12-29 E3064)
function scene(overrides = {}) {
    const s = { now: 100, improved: true, occupied: false, reachable: true, x: 40, y: 40, plan: Object.assign(createAiPriestPlan(), {}), route: [], trace: [], ...overrides };
    const walk = (x, y) => { s.route = s.reachable ? [at(s.x, s.y, s.now), at(x, y, s.now + Math.hypot(x - s.x, y - s.y) * 0.5)] : []; }; // 목적지까지의 직선 경로를 만든다.
    s.to = (x, y) => () => { s.trace.push('move'); walk(x, y); }; // 원래 이동 하나를 흉내 낸다.
    s.guard = new AiPriestGuard(() => s.now, {
        plan: (token) => (s.improved && token === TOKEN ? s.plan : null), priest: (sid) => sid === PRIEST, position: () => ({ x: s.x, y: s.y }), hitPoints: () => 100, occupied: () => s.occupied, route: () => s.route,
        stop: () => { s.route = []; s.trace.push('stop'); }, home: () => { s.trace.push('home'); if (Math.hypot(s.x - 40, s.y - 40) > 3) walk(40, 40); }, // 신전 곁이면 원래 복귀가 아무 일도 하지 않는다.
    });
    return s;
}

test('사제 안전: 사거리 여유와 죽은 시설, 방향이 제한된 시설을 구별한다', () => {
    const guns = [gun(100, 100, 10, 12)];
    assert.deepEqual([aiPriestThreatAt(guns, 110, 100), aiPriestThreatAt(guns, 113.5, 100), aiPriestThreatAt(guns, 113.6, 100)], [10, 10, 0]);
    guns.push(gun(120, 100, 6, 12)); assert.equal(aiPriestThreatAt(guns, 110, 100), 16); guns[1].hp = 0; assert.equal(aiPriestThreatAt(guns, 110, 100), 10);
    const cross = gun(100, 100, 8, 12, AiGunArc.Cross);
    // 십자 사격 포의 주변 점마다 사격 범위 안인지 판정 결과가 기대와 같은지 확인한다.
    for (const [x, y, hit] of [[110, 101, true], [100, 90, true], [90, 98, true], [101, 112, true], [107, 107, false], [114, 100, false]]) assert.equal(aiPriestInFire(cross, x, y), hit, `${x},${y}`);
    const front = [[100, 90], [110, 100], [100, 110], [90, 100]];
    // 놓인 방향마다 앞만 위험하고 뒤와 옆은 안전하다.
    for (let side = 0; side < 4; side += 1) for (let other = 0; other < 4; other += 1) assert.equal(aiPriestInFire(gun(100, 100, 8, 12, AiGunArc.Line, side * 2), ...front[other]), side === other);
    const cone = gun(100, 100, 8, 12, AiGunArc.Cone, 1);
    assert.deepEqual([[106, 94], [94, 106], [110, 100], [99, 100]].map(([x, y]) => aiPriestInFire(cone, x, y)), [true, false, false, true]);
});

test('사제 안전: 경로 피해는 위험한 구간에 머무는 시간만 세고 체력이 낮을수록 엄격하다', () => {
    const guns = [gun(50, 40, 10, 3.5)], damage = aiPriestRouteDamage(guns, [at(40, 40, 100), at(60, 40, 110)]);
    assert.ok(damage > 49 && damage < 51); assert.equal(aiPriestRouteDamage(guns, [at(40, 60, 100), at(60, 60, 110)]), 0); assert.equal(aiPriestRouteDamage(guns, [at(50, 40, 100)]), 0);
    assert.deepEqual([[25, 100], [25, 99], [25, 40], [0, 1], [0.1, 1]].map(([value, hp]) => aiPriestAccepts(value, hp, 0.25)), [true, false, false, true, false]);
});

test('사제 안전: 건설 후보에서 안전한 다른 자리가 남고, 위험한 자리는 가장 덜 위험한 것만 기억한다', () => {
    const s = scene(); s.plan.guns = [gun(100, 100, 20, 10), gun(104, 100, 5, 40)]; let asked = 0; const legal = () => { asked += 1; return true; };
    s.guard.beginSearch(TOKEN); assert.ok(s.guard.candidate(TOKEN, PRIEST, 40, 40, legal)); assert.equal(asked, 1);
    assert.ok(!s.guard.candidate(TOKEN, PRIEST, 100, 95, legal)); assert.deepEqual([asked, s.plan.fallbackThreat], [2, 25]); assert.ok(!s.guard.candidate(TOKEN, PRIEST, 101, 95, legal)); assert.equal(asked, 2);
    assert.ok(!s.guard.candidate(TOKEN, PRIEST, 120, 100, legal)); assert.deepEqual([asked, s.plan.fallbackThreat], [3, 5]); assert.ok(!s.guard.candidate(TOKEN, PRIEST, 121, 100, () => false)); assert.equal(s.plan.fallbackX, 120);
    assert.equal(s.guard.settle(TOKEN, false), null); assert.deepEqual(s.guard.settle(TOKEN, true), { x: 120, y: 100 }); assert.ok(!s.plan.lastResort); assert.equal(s.guard.settle(TOKEN, true), null);
});

test('사제 안전: 다시 세울 때는 가장 덜 위험한 자리로 가되 쓰러질 만큼 위험하면 가지 않는다', () => {
    // 위험 dps 36과 37 두 경우로 쓰러지지 않을 때만 다시 건설 자리에 가는지 검사한다.
    for (const [dps, goes] of [[36, true], [37, false]]) {
        const s = scene(); s.plan.rebuilding = true; s.plan.guns = [gun(60, 40, dps, 40)];
        s.guard.beginSearch(TOKEN); assert.ok(!s.guard.candidate(TOKEN, PRIEST, 41, 40, () => true)); const spot = s.guard.settle(TOKEN, false); assert.ok(spot && s.plan.lastResort);
        assert.equal(s.guard.build(TOKEN, PRIEST, spot.x, spot.y, s.to(spot.x, spot.y)), goes); if (!goes) { assert.deepEqual(s.trace, ['move', 'stop', 'home']); continue; } // 자리의 74는 견디지만 가는 동안의 18.5를 더하면 허용 비율을 넘는다.
        s.x = 41; s.route = []; s.now += 1; assert.ok(!s.guard.watch(TOKEN, PRIEST)); // 도착한 뒤 곧바로 물러나지 않아 실제로 지을 수 있다.
        s.x = 44; s.plan.errandX = 44; s.now += 2; assert.ok(s.guard.watch(TOKEN, PRIEST)); assert.deepEqual([s.trace.at(-1), s.plan.retreats], ['home', 0]); // 건설을 시작할 시간이 지나면 신전으로 돌아간다.
    }
});

test('사제 안전: 목적지와 경로를 따로 거부해 신전으로 돌려보내고, 거부한 자리는 잠시 뺀다', () => {
    const s = scene(); s.plan.guns = [gun(60, 40, 10, 5)];
    assert.ok(!s.guard.build(TOKEN, PRIEST, 62, 40, s.to(62, 40))); assert.deepEqual([s.trace, s.route, s.plan.refusedMoves], [['home'], [], 1]);
    assert.ok(!s.guard.build(TOKEN, PRIEST, 80, 40, s.to(80, 40))); assert.deepEqual(s.trace, ['home', 'move', 'stop', 'home']); assert.ok(!s.guard.build(TOKEN, PRIEST, 81, 40, s.to(81, 40))); assert.deepEqual([s.trace.length, s.plan.refusedMoves], [5, 2]);
    assert.ok(s.guard.build(TOKEN, PRIEST, 40, 80, s.to(40, 80))); s.now += 31; assert.ok(!aiPriestHeld(s.plan, 80, 40, s.now)); assert.equal(describeAiPriestPlan(s.plan), 'priest spots=0 moves=2 retreats=0 last=0');
    // 채집도 같은 규칙이다.
    const miner = scene(); miner.plan.guns = [gun(60, 40, 10, 5)]; assert.deepEqual([miner.guard.allows(TOKEN, PRIEST, 62, 40), miner.guard.allows(TOKEN, PRIEST, 40, 60)], [false, true]);
    assert.deepEqual([[62, 40], [80, 40], [40, 60]].map(([x, y]) => miner.guard.collect(TOKEN, PRIEST, x, y, miner.to(x, y))), [false, false, true]); assert.equal(miner.plan.errand, AiPriestErrand.Collect);
});

test('사제 안전: 하러 가는 길이 위험해지면 신전으로 돌아가고, 신전 쪽이 더 위험해도 계속 돌아간다', () => {
    const s = scene(); assert.ok(s.guard.build(TOKEN, PRIEST, 80, 40, s.to(80, 40))); s.trace.length = 0; s.x = 60; s.route = [at(60, 40, 110), at(80, 40, 120)]; s.now = 110;
    assert.ok(!s.guard.watch(TOKEN, PRIEST)); s.plan.guns = [gun(80, 40, 10, 8)]; assert.ok(!s.guard.watch(TOKEN, PRIEST)); s.now += 0.5; assert.ok(s.guard.watch(TOKEN, PRIEST)); assert.deepEqual([s.trace, s.plan.errand, s.plan.retreats], [['stop', 'home'], AiPriestErrand.None, 1]);
    s.plan.guns = [gun(40, 40, 50, 60)]; s.now += 0.5; assert.ok(!s.guard.watch(TOKEN, PRIEST)); assert.equal(s.trace.length, 2);
    // 건설 예약이나 의식 중이면 끊지 않는다.
    const busy = scene(); assert.ok(busy.guard.build(TOKEN, PRIEST, 80, 40, busy.to(80, 40))); busy.trace.length = 0; busy.plan.guns = [gun(80, 40, 50, 8)]; busy.occupied = true; busy.now += 1; assert.ok(!busy.guard.watch(TOKEN, PRIEST)); assert.deepEqual(busy.trace, []);
    // 채집을 그만두는 기준은 시작하는 기준보다 느슨하다.
    const miner = scene(); assert.ok(miner.guard.collect(TOKEN, PRIEST, 70, 40, miner.to(70, 40))); miner.x = 70; miner.route = []; miner.trace.length = 0; miner.now = 130; miner.plan.guns = [gun(72, 40, 10, 10)];
    assert.ok(!miner.guard.allows(TOKEN, PRIEST, 70, 40)); assert.ok(!miner.guard.watch(TOKEN, PRIEST)); miner.now += 1; miner.plan.guns[0].dps = 15; assert.ok(miner.guard.watch(TOKEN, PRIEST)); assert.deepEqual(miner.trace, ['home']);
});

test('사제 안전: 신전 곁의 사제는 신전이 공격받아도 떠나지 않고, 건설을 마치면 신전으로 돌아온다', () => {
    const s = scene({ x: 42 }); s.plan.guns = [gun(45, 40, 90, 40)];
    for (let turn = 0; turn < 5; turn += 1) { s.now += 1; assert.ok(!s.guard.watch(TOKEN, PRIEST)); assert.deepEqual([s.trace, s.route], [[], []]); } // 살피는 간격을 여러 번 지나도 움직이지 않는다.
    const done = scene(); assert.ok(done.guard.build(TOKEN, PRIEST, 60, 40, done.to(60, 40))); done.x = 60; done.route = []; done.trace.length = 0; done.now = 111; assert.ok(!done.guard.watch(TOKEN, PRIEST)); // 도착은 110초이며 2초 동안 건설을 시작하게 둔다.
    done.now = 112.5; assert.ok(done.guard.watch(TOKEN, PRIEST)); assert.deepEqual([done.trace, done.route.at(-1).x, done.plan.retreats], [['home'], 40, 0]);
    const pushed = scene(); assert.ok(pushed.guard.build(TOKEN, PRIEST, 60, 40, pushed.to(60, 40))); Object.assign(pushed, { x: 57, y: 44, route: [], now: 112.5 }); pushed.trace.length = 0; assert.ok(pushed.guard.watch(TOKEN, PRIEST)); assert.deepEqual(pushed.trace, ['home']); // 새 건물이 옆으로 밀어낸 자리에서도 돌아온다.
    const scripted = scene({ route: [at(40, 40, 100), at(80, 80, 130)] }); scripted.plan.guns = [gun(80, 80, 50, 10)]; assert.ok(!scripted.guard.watch(TOKEN, PRIEST)); assert.equal(scripted.route.length, 2); // 미션 대본의 이동은 막지 않는다.
    const taken = scene(); assert.ok(taken.guard.build(TOKEN, PRIEST, 60, 40, taken.to(60, 40))); taken.trace.length = 0; taken.route = [at(50, 40, 105), at(80, 80, 130)]; taken.now = 105; assert.ok(!taken.guard.watch(TOKEN, PRIEST)); assert.deepEqual([taken.plan.errand, taken.trace], [AiPriestErrand.None, []]); // 건설하러 가던 중에 옮겨도 막지 않는다.
});

test('사제 안전: 기존 전략 AI와 사제가 아닌 운반체는 원래 이동만 하고 아무것도 묻지 않는다', () => {
    // 기존 전략 AI와 사제가 아닌 운반체 두 경우 모두 안전 판단이 끼어들지 않는지 확인한다.
    for (const [improved, actor] of [[true, 77], [false, PRIEST]]) {
        const s = scene({ improved }); s.plan.guns = [gun(40, 40, 90, 90)]; let legal = 0;
        assert.ok(s.guard.build(TOKEN, actor, 60, 40, s.to(60, 40))); assert.ok(s.guard.collect(TOKEN, actor, 60, 40, s.to(60, 40))); assert.deepEqual(s.trace, ['move', 'move']);
        assert.ok(s.guard.allows(TOKEN, actor, 60, 40)); assert.ok(s.guard.candidate(TOKEN, actor, 60, 40, () => { legal += 1; return true; })); assert.ok(!s.guard.watch(TOKEN, actor)); assert.equal(legal, 1); assert.deepEqual(s.plan.holds, []);
    }
});

test('사제 안전: 스냅샷에서는 땅을 쏠 수 있는 적의 살아 있는 시설만 옮긴다', () => {
    const world = Object.assign(createAiImprovedWorld(), { owner: 1, ownWorkshops: 1 }); world.hostile[2] = true; world.templeAlive[1] = true;
    world.units.push({ ...gun(10, 10, 5, 5), owner: 1 }, gun(9, 10, 5, 5), { ...gun(11, 10, 5, 5), owner: 3 }, { ...gun(12, 10, 5, 5), hp: 0 }, { ...gun(13, 10, 0, 0), kind: AiTargetKind.Blocker }, { ...gun(14, 10, 35, 15), hitsGround: false });
    const plan = createAiPriestPlan(); plan.holds.push({ x: 1, y: 2, until: 500 }); updateAiPriestPlan(plan, world); assert.deepEqual(plan.guns.map((unit) => unit.x), [9]); assert.deepEqual([plan.rebuilding, plan.holds.length], [false, 1]);
    world.ownWorkshops = 0; updateAiPriestPlan(plan, world); assert.ok(plan.rebuilding); world.ownWorkshops = 2; world.templeAlive[1] = false; updateAiPriestPlan(plan, world); assert.ok(plan.rebuilding);
});

test('사제 안전: 수치가 cpppj 헤더와 이름·순서·값까지 같다', () => {
    const body = /struct AiPriestSafetyWeights \{([\s\S]*?)\n\};/.exec(fs.readFileSync(path.join(ROOT, 'cpppj', 'src', 'o', 'AiPriestSafety.h'), 'utf8')); assert.ok(body);
    assert.deepEqual(Object.entries(AI_PRIEST_SAFETY_WEIGHTS), [...body[1].matchAll(/^\s*double\s+(\w+)\s*=\s*([\d.]+)\s*;/gm)].map((match) => [match[1], Number(match[2])]));
});
