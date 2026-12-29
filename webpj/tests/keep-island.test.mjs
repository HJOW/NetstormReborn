// 21차 캠페인 "Twisted Tide" 의 자료·웨이브·월드 처리를 실제 게임 자료와 실제 세션으로 확인한다. (2026-12-29 E3055~E3056)
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { openKeepIsland, stages, baseFort, readRepo } from './keep-island-support.mjs';
import { game } from './campaign-visual-session-support.mjs';
import { KeepIslandWaves, keepIslandClock, keepIslandSpawnList } from '../www/core/keep-island-waves.js';
import { buildKeepIslandHeader, createKeepIslandFileSource, isKeepIslandMissionName, joinKeepIslandScript, keepIslandDifficultyIndex, keepIslandTechnology, makeKeepIslandWorldFort } from '../www/core/keep-island-setup.js';
import { fillKeepIslandResult, keepIslandStatusText } from '../www/core/keep-island-text.js';
import { keepIslandCells, keepIslandRoute } from '../www/core/keep-island-world.js';
import { createFortTypes } from '../www/assets/type-flags.js';

const type = (name) => game.typeTable.find(name);
// 한 종류만 나오는 한 웨이브짜리 배치이다.
const single = (unit, count = 1, extra = {}) => ({ waves: [[{ unit, tier: 0, count, gap: 2, delay: 0, path: 0, ...extra }]] });

test('웨이브: 첫 180초, 다음부터 30초, 전멸 뒤에만 넘어가고 마지막 웨이브가 비면 이긴다', () => {
    const spawned = [], group = { unit: 'sunWalker', tier: 0, count: 2, gap: 1, delay: 0, path: 0 };
    const waves = new KeepIslandWaves({ waves: [[group], [group]] }, stages.rules, { spawn: (enemy) => spawned.push(enemy) });
    assert.equal(waves.countdown, 180); waves.advance(179); assert.equal(waves.phase, 'countdown'); waves.advance(1); assert.equal(waves.phase, 'wave');
    waves.advance(5); assert.equal(spawned.length, 2); waves.enemyKilled(); assert.equal(waves.phase, 'wave'); waves.enemyArrived(); waves.advance(0);
    assert.deepEqual([waves.phase, waves.wave, waves.countdown, waves.kills], ['countdown', 1, 30, 1]);
    assert.equal(waves.startNow(), true); assert.equal(waves.startNow(), false); waves.advance(3); waves.enemyKilled(); waves.enemyKilled(); waves.advance(0); assert.equal(waves.phase, 'won');
});

test('웨이브: 신전이 먼저 무너지면 남은 적과 관계없이 진다', () => {
    const waves = new KeepIslandWaves(stages.stages[0], stages.rules, { spawn: () => {} });
    waves.startNow(); waves.advance(1); waves.templeLost(); assert.equal(waves.phase, 'lost'); waves.enemyKilled(); assert.equal(waves.phase, 'lost');
    assert.deepEqual(keepIslandSpawnList([{ unit: 'a', tier: 0, count: 2, gap: 3, delay: 1, path: 0 }]).map((entry) => entry.at), [1, 4]);
});

test('시작 자료: 이름 판정·난이도 자리·머리말·BOM 뒤 결합·섬 하나짜리 월드', () => {
    assert.equal(isKeepIslandMissionName('keepisland6'), true); assert.equal(isKeepIslandMissionName('KeepIsland7'), false);
    assert.deepEqual([4, 1, 2, 3, 5].map(keepIslandDifficultyIndex), [0, 1, 2, 3, 4]);
    const header = buildKeepIslandHeader(stages.rules, 'windBattery;bulf'); assert.match(header, /myTech="windBattery;bulf"/u); assert.match(header, /myStartMoney=1000/u); assert.match(header, /techAllowed="deny;.*rainFence.*rainWalker/u);
    const joined = joinKeepIslandScript('H', Uint8Array.of(0xef, 0xbb, 0xbf, 65)); assert.deepEqual([...joined], [0xef, 0xbb, 0xbf, 72, 65]);
    const stage = stages.stages[0], world = makeKeepIslandWorldFort(baseFort, stage);
    const source = createKeepIslandFileSource({ data: stages, stage, technology: 'bulf', emptyWorld: world, pathSpec: (_key, name) => `d\\${name}.fort`, read: () => readRepo('assets/keep-your-island/korean/KeepIsland1.korean') });
    assert.equal(source('D\\KeepIsland1.fort'), world); assert.equal(source('d\\other.korean'), null); assert.match(new TextDecoder().decode(source('d\\keepisland1.korean')), /\[Header\]/u);
});

test('경로: 꺾이는 점을 두 번 넣고 갈래가 겹치는 칸은 한 번만 센다', () => {
    const route = keepIslandRoute([[1, 1], [1, 3], [4, 3]]);
    assert.deepEqual(route.points.map(({ x, y }) => `${x},${y}`), ['1,1', '1,3', '1,3', '4,3']); assert.deepEqual(route.directions, [4, 4, 2, 2]);
    assert.equal(keepIslandCells([[[1, 1], [1, 3]], [[0, 3], [1, 3]]]).size, 4);
});

test('표시 문구: 카운트다운·남은 적·승리 창 값', () => {
    const text = (key) => ({ textWave: '웨이브 %1/%2', textCountdown: '다음 웨이브까지 %1', textEnemies: '남은 적: %1' })[key];
    assert.equal(keepIslandStatusText({ phase: 'countdown', wave: 1, waves: 10, countdown: 180, remaining: 0 }, text), '웨이브 1/10\n다음 웨이브까지 3:00');
    assert.equal(keepIslandStatusText({ phase: 'wave', wave: 2, waves: 10, countdown: 0, remaining: 7 }, text), '웨이브 2/10\n남은 적: 7');
    assert.equal(keepIslandStatusText({ phase: 'won', wave: 2, waves: 10 }, text), '');
    assert.equal(fillKeepIslandResult('%KEEP_TIME% %KEEP_KILLS%', { elapsed: 754.9, kills: 31 }), `${keepIslandClock(754.9)} 31`);
});

// 여섯 스테이지의 시작 배치가 모두 실제 월드에서 성립하는지 하나씩 확인한다.
for (const stage of stages.stages) test(`배치: ${stage.id} 의 신전·워크샾·간헐천·강화 다리와 가려진 구역`, () => {
    const run = openKeepIsland(stage.id);
    try {
        assert.equal(run.at(run.island.temple).hp, 5000); assert.equal(run.at(run.island.temple).owner, 1);
        const found = new Map(); let bridges = 0, power = 0;
        // 살아 있는 슬롯을 모두 세어 종류별 수를 모은다.
        for (let sid = 1; sid < run.pool.capacity; sid += 1) {
            const item = run.at(sid); if (item.state & 7) continue;
            found.set(item.type, (found.get(item.type) ?? 0) + 1);
            if (item.type === type('bridge')) bridges += 1;
            if (item.type === type('geyser')) power += item.quantity;
        }
        for (const name of ['sunFactory', 'windFactory', 'rainFactory', 'thunderFactory']) assert.equal(found.get(type(name)), 1, name);
        // 썬 워크샾만 레벨 III(저장값 2)으로 시작해 생산 칸이 넷이다. (2026-12-29 E3068)
        for (let sid = 2; sid < run.pool.capacity; sid += 1) { const raw = run.pool.slot(sid); if (!(raw[11] & 1) && ['sunFactory', 'windFactory', 'rainFactory', 'thunderFactory'].some((name) => type(name) === raw[10])) assert.equal(raw[11] >> 5, raw[10] === type('sunFactory') ? 2 : 0); }
        assert.equal(found.get(type('geyser')), stage.geysers.length); assert.equal(power, stage.geysers.reduce((sum, [, , value]) => sum + value, 0));
        // 섬 밖의 간헐천마다 일반 미션처럼 3×3칸의 받침(TYPE 157)이 있다. (E3061)
        const ground = run.owner.world.storage.spots; assert.equal(found.get(157), stage.geysers.length * 9);
        for (const [x, y] of stage.geysers) for (let cell = 0; cell < 9; cell += 1) assert.ok(ground[(y - Math.trunc(cell / 3)) * 256 + x - cell % 3] & 2, `간헐천 ${x},${y} 의 받침`);
        const spots = run.owner.world.storage.spots, road = [...keepIslandCells(stage.paths)].map((cell) => cell.split(',').map(Number));
        assert.ok(bridges > 0); assert.ok(road.every(([x, y]) => spots[y * 256 + x] & 6), '모든 경로 칸은 섬이거나 다리이다');
        assert.equal(run.island.hidesPlacement({ type: type('sunArcher'), x: 100, y: stage.hiddenRows }), true); assert.equal(run.island.hidesPlacement({ type: type('sunArcher'), x: 100, y: stage.hiddenRows + 4 }), false);
        assert.equal(run.owner.gameplayGlobals.camera().target().minimumY, stage.hiddenRows * 11);
        assert.equal(run.owner.hp.typeCostUnits(type('thunderFence')), 800);
    } finally { run.close(); }
});

// 자료에 나오는 모든 적이 경로를 끝까지 지나 신전에 닿는지 확인한다.
for (const unit of Object.keys(stages.units)) test(`적: ${unit} 이 신전에 닿아 타고 종류별 피해를 준다`, () => {
    const run = openKeepIsland('KeepIsland1', { stage: single(unit, 2) });
    try {
        run.island.startNow(); let moved = false; run.step(120, () => { moved ||= run.island.enemies.length === 2; return run.sections.length > 0; });
        assert.equal(moved, true); assert.deepEqual(run.sections, ['Succeeded']); assert.equal(run.island.waves.kills, 0); assert.equal(run.session.sp(1), 0);
        assert.equal(run.at(run.island.temple).hp, 5000 - 2 * stages.units[unit].damage); assert.deepEqual(run.told, []); assert.deepEqual(run.diagnostics, []);
    } finally { run.close(); }
});

test('웨이브: 뒤로 갈수록 적 HP 가 첫 웨이브의 6%씩 늘고 수입은 그대로다', () => {
    const [wave] = single('bulf').waves, run = openKeepIsland('KeepIsland1', { stage: { waves: [wave, wave, wave] } }), base = stages.units.bulf.hp * stages.tiers[wave[0].tier].hp, seen = [];
    try {
        for (let index = 0; index < 3; index += 1) {
            run.island.startNow(); run.step(0.2); const [sid] = run.island.enemies; seen.push(run.at(sid).hp); run.owner.world.destroy(sid, 0); run.step(0.4);
        }
        assert.deepEqual(seen, [1, 1.06, 1.12].map((scale) => Math.round(base * scale)));
    } finally { run.close(); }
});

test('최상위 다리: 더스트 데빌이 지나가도 등급이 낮아지지 않고 검붉게 그린다', () => {
    // 막는 장치를 떼면 원래 규칙대로 하얀 다리가 약해지는 것을 함께 확인해, 시험이 실제로 다리 위를 지나는지 본다.
    const changed = (guarded) => {
        const run = openKeepIsland('KeepIsland1', { stage: single('bulf') }), o = run.owner; run.step(0.4); if (!guarded) o.damageablePost.hardened = null;
        try {
            const bridges = []; for (let sid = 2; sid < run.pool.capacity; sid += 1) { const raw = run.pool.slot(sid); if (!(raw[11] & 1) && raw[10] === type('bridge')) bridges.push([sid, raw[36]]); }
            const nest = o.world.create(type('windAviary'), 0); o.ownership.setOwner(nest, 1); o.world.pop(nest, 136, 150, 0); run.island.startNow(); run.step(60);
            assert.ok(bridges.every(([sid]) => run.island.look(sid) === stages.rules.bridgeLook)); assert.equal(run.island.look(run.island.temple), null);
            return bridges.filter(([sid, frame]) => run.pool.slot(sid)[36] !== frame).length;
        } finally { run.close(); assert.equal(o.damageablePost?.hardened ?? null, null); }
    };
    assert.ok(changed(false) > 0); assert.equal(changed(true), 0);
});

test('난이도: 적 HP 만 배율을 따른다', () => {
    const hp = [0, 1, 2, 3, 4].map((difficulty) => {
        const run = openKeepIsland('KeepIsland1', { difficulty, stage: single('bulf') });
        try { run.island.startNow(); run.step(0.2); return run.at(run.island.enemies[0]).hp; } finally { run.close(); }
    });
    assert.deepEqual(hp, stages.rules.difficultyHp.map((scale) => Math.round(stages.units.bulf.hp * stages.tiers[0].hp * scale)));
});

test('보호: 강화 다리는 피해와 삭제를, 가려진 구역의 적은 피해를 받지 않고 보이는 적은 파괴되어 25% 수입을 준다', () => {
    const run = openKeepIsland('KeepIsland1', { stage: single('bulf') });
    try {
        const { owner, island, stage } = run, graph = owner.world.storage; let bridge = 0;
        for (let sid = 1; sid < run.pool.capacity && !bridge; sid += 1) if (!(run.at(sid).state & 7) && run.at(sid).type === type('bridge')) bridge = sid;
        const before = run.at(bridge); owner.developerDamage(bridge, 100000, 0, 0); owner.world.destroy(bridge, 0); run.step(1); assert.deepEqual(run.at(bridge), before); assert.ok(graph);
        island.startNow(); run.step(0.2); const enemy = island.enemies[0], hp = run.at(enemy).hp;
        assert.ok(run.at(enemy).y < stage.hiddenRows); owner.developerDamage(enemy, 100000, 1, 0); assert.equal(run.at(enemy).hp, hp);
        run.step(60, () => run.at(enemy).y > stage.hiddenRows + 2); owner.developerDamage(enemy, 100000, 1, 0); run.step(3);
        assert.equal(island.waves.kills, 1); assert.equal(run.session.sp(1), Math.floor(stages.units.bulf.value * stages.tiers[0].value * stages.rules.killRewardPercent / 100)); assert.deepEqual(run.sections, ['Succeeded']);
    } finally { run.close(); }
});

test('패배: 신전이 파괴되면 Failed 를 한 번만 연다', () => {
    const run = openKeepIsland('KeepIsland1');
    try { run.step(1); run.owner.developerDamage(run.island.temple, 100000, 0, 0); run.step(5); assert.equal(run.island.waves.phase, 'lost'); assert.deepEqual(run.sections, ['Failed']); } finally { run.close(); }
});

test('반납: 관문과 카메라 제한을 풀고 다른 미션에는 처리가 없다', () => {
    const run = openKeepIsland('KeepIsland1'), camera = run.owner.gameplayGlobals.camera(), hp = run.owner.hp, targets = run.owner.state.gunTargetState;
    run.close(); assert.equal(camera.target().minimumY, 0); assert.equal(targets.excluded, null); assert.notEqual(hp.typeCostUnits(type('thunderFence')), 800);
});

// 자료의 모든 웨이브를 실제 세션에서 끝까지 돌린다. 카운트다운만 건너뛰고, 적은 보이는 곳에 나온 뒤 실제 피해로 파괴한다.
for (const stage of stages.stages) test(`끝까지: ${stage.id} 의 모든 웨이브 뒤 승리하고 객체가 남지 않는다`, () => {
    const run = openKeepIsland(stage.id);
    try {
        const used = () => { let count = 0; for (let sid = 1; sid < run.pool.capacity; sid += 1) if (!(run.at(sid).state & 1)) count += 1; return count; };
        run.step(1, null, 0.1); const before = used(), total = stage.waves.flat().reduce((sum, group) => sum + group.count, 0);
        run.step(20000, () => {
            run.island.startNow();
            for (const sid of run.island.enemies) if (run.at(sid).y > stage.hiddenRows + 4 + (sid % 20)) run.owner.developerDamage(sid, 1000000, 1, 0);
            return run.sections.length > 0;
        }, 0.1);
        run.step(20, null, 0.1);
        assert.deepEqual(run.sections, ['Succeeded']); assert.equal(run.island.waves.kills, total); assert.equal(run.at(run.island.temple).hp, 5000);
        assert.ok(used() <= before, `남은 객체: ${used()} > ${before}`); assert.deepEqual(run.diagnostics, []);
    } finally { run.close(); }
});

test('규칙: 플레이어의 같은 유닛은 원래 HP 이고, 강화 다리 회수는 돈을 주지 않으며, 플레이어 다리가 있어도 적의 길이 같다', () => {
    const track = (extra) => {
        const run = openKeepIsland('KeepIsland1', { difficulty: 4, stage: single('rainWalker') }), path = [];
        try {
            extra?.(run); run.island.startNow();
            run.step(60, () => { const [sid] = run.island.enemies; if (sid) path.push(`${run.at(sid).x.toFixed(2)},${run.at(sid).y.toFixed(2)}`); return run.sections.length > 0; }); return path;
        } finally { run.close(); }
    };
    const plain = track(), linked = track((run) => {
        const { owner } = run, place = (name, x, y) => { const sid = owner.world.create(type(name), 0); owner.ownership.setOwner(sid, 1); owner.world.pop(sid, x, y, 0); return sid; };
        // 첫 굽이를 가로지르는 지름길 다리를 놓는다.
        const [[startX, startY], , [, endY]] = stages.stages[0].paths[0]; for (let y = startY + 1; y < endY; y += 1) if (!(owner.world.storage.spots[y * 256 + startX] & 6)) place('bridge', startX, y); owner.core.graph.rebuild(true);
        const [x, y] = stages.stages[0].temple, own = place('rainWalker', x + 3, y + 2); assert.equal(run.at(own).hp, 200);
        let bridge = 0; for (let sid = 1; sid < run.pool.capacity && !bridge; sid += 1) if (!(run.at(sid).state & 7) && run.at(sid).type === type('bridge') && [2, 7, 40, 49].includes(run.at(sid).frame)) bridge = sid;
        const before = run.session.sp(1); owner.hp.refund(bridge, 1, true); owner.world.destroy(bridge, 0); assert.equal(run.session.sp(1), before); assert.equal(run.at(bridge).state & 3, 0);
    });
    assert.ok(plain.length > 100); assert.deepEqual(linked, plain);
});

test('시작 기술: 원본 all 에서 금지 유닛만 빠지고 주문은 들어 있지 않다', () => {
    const names = keepIslandTechnology(createFortTypes(game.typeTable).records, stages.rules).split(';');
    assert.deepEqual(names.map((name) => name.toLowerCase()).sort(), ['bulf', 'priest', 'rainaviary', 'rainballoon', 'rainbattery', 'raincannon', 'sunarcher', 'sunballoon', 'suncannon', 'sunwalker', 'thunderarcher', 'thunderbattery', 'thundercannon', 'thunderfence', 'windarcher', 'windaviary', 'windballoon', 'windbattery', 'windwalker']);
});
