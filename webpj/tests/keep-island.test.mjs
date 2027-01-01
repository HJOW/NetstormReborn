// 21차 캠페인 "Twisted Tide" 의 자료·웨이브·월드 처리를 실제 게임 자료와 실제 세션으로 확인한다. (2026-12-29 E3055~E3056)
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { openKeepIsland, stages, baseFort, readRepo } from './keep-island-support.mjs';
import { game } from './campaign-visual-session-support.mjs';
import { KeepIslandWaves, keepIslandClock, keepIslandSpawnList, keepIslandStageHp, keepIslandWaveGroups, keepIslandWaveHp } from '../www/core/keep-island-waves.js';
import { buildKeepIslandHeader, createKeepIslandFileSource, isKeepIslandMissionName, joinKeepIslandScript, keepIslandDifficultyIndex, keepIslandTechnology, makeKeepIslandWorldFort } from '../www/core/keep-island-setup.js';
import { addKeepIslandEndless, fillKeepIslandResult, keepIslandStatusText } from '../www/core/keep-island-text.js';
import { keepIslandAirOffset, keepIslandCells, keepIslandRoute } from '../www/core/keep-island-world.js';
import { connectionMask } from '../www/assets/terrain-mask.js';
import { createFortTypes } from '../www/assets/type-flags.js';
import { setRawSquidHitPoints } from '../www/core/raw-squid-word.js';

// 타입 이름으로 게임의 타입 번호를 찾는 도우미이다.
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
    assert.deepEqual(keepIslandSpawnList([{ unit: 'a', tier: 0, count: 2, gap: 3, delay: 1, path: 0 }], { pace: 1, minGap: 0, restEvery: 10, restSeconds: 0 }).map((entry) => entry.at), [1, 4]);
});

test('웨이브: 자료보다 1.5배 천천히, 같은 길은 0.6초 이상 띄우고, 10마리마다 1초를 더 쉰다', () => {
    const times = (groups) => keepIslandSpawnList(groups, stages.rules.spawn).map(({ at }) => Math.round(at * 1000) / 1000), group = (extra) => ({ unit: 'a', tier: 0, count: 1, gap: 1, delay: 0, path: 0, ...extra });
    assert.deepEqual(times([group({ count: 21 })]).filter((_, index) => [0, 1, 9, 10, 19, 20].includes(index)), [0, 1.5, 13.5, 16, 29.5, 32]);
    // 같은 때의 두 종류는 같은 길이면 벌리고 다른 길이면 함께 나온다.
    assert.deepEqual(times([group(), group({ unit: 'b' })]), [0, 0.6]); assert.deepEqual(times([group(), group({ unit: 'b', path: 1 })]), [0, 0]);
    // 실제 웨이브 160개 모두에서 수가 그대로이고, 같은 길의 간격과 10마리마다의 쉼이 지켜진다.
    for (const stage of stages.stages) for (const wave of stage.waves) {
        const list = keepIslandSpawnList(wave, stages.rules.spawn), last = new Map(); assert.equal(list.length, wave.reduce((sum, { count }) => sum + count, 0));
        list.forEach(({ at, path }, index) => {
            assert.ok(at - (last.get(path) ?? -9) > 0.599); last.set(path, at);
            if (index) assert.ok(at - list[index - 1].at >= (index % 10 ? 0 : 0.999), `${stage.id} ${index}`);
        });
    }
});

test('시작 자료: 이름 판정·난이도 자리·머리말·BOM 뒤 결합·섬 하나짜리 월드', () => {
    assert.equal(isKeepIslandMissionName('keepisland6'), true); assert.equal(isKeepIslandMissionName('KeepIsland7'), true); assert.equal(isKeepIslandMissionName('KeepIsland8'), false);
    assert.deepEqual([4, 1, 2, 3, 5].map(keepIslandDifficultyIndex), [0, 1, 2, 3, 4]);
    const header = buildKeepIslandHeader(stages.rules, 'windBattery;bulf', 2); assert.match(header, /myTech="windBattery;bulf"/u);
    assert.deepEqual([0, 1, 2, 3, 4].map((place) => Number(/myStartMoney=(\d+)/u.exec(buildKeepIslandHeader(stages.rules, 'bulf', place))[1])), [3000, 2500, 2000, 1500, 1000], '아주 쉬움부터 아주 어려움까지의 시작 자금'); assert.throws(() => buildKeepIslandHeader(stages.rules, 'bulf'), RangeError); assert.match(header, /techAllowed="deny;.*rainFence.*rainWalker/u);
    const joined = joinKeepIslandScript('H', Uint8Array.of(0xef, 0xbb, 0xbf, 65)); assert.deepEqual([...joined], [0xef, 0xbb, 0xbf, 72, 65]);
    const stage = stages.stages[0], world = makeKeepIslandWorldFort(baseFort, stage);
    const source = createKeepIslandFileSource({ data: stages, stage, technology: 'bulf', difficulty: () => 4, emptyWorld: world, pathSpec: (_key, name) => `d\\${name}.fort`, read: () => readRepo('assets/keep-your-island/korean/KeepIsland1.korean') });
    assert.equal(source('D\\KeepIsland1.fort'), world); assert.equal(source('d\\other.korean'), null); assert.match(new TextDecoder().decode(source('d\\keepisland1.korean')), /\[Header\][^[]*myStartMoney=1000\n/u);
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
});

test('실적: 승리 창은 스톰파워를, 패배 창은 시간·적·스톰파워·웨이브를 더하고 다른 창은 그대로다', () => {
    const words = { textPlayTime: '시간 %1', textKills: '적 %1', textMoney: '돈 %1', textReached: '웨이브 %1', textBest: '최고 %1', textEndless: '7 끝', textEndlessBest: '7 끝 (%1)' }, text = (key) => words[key], waves = { elapsed: 754.9, kills: 31, money: 1234, wave: 4 }, time = keepIslandClock(754.9);
    assert.equal(fillKeepIslandResult('a: %KEEP_TIME%<br>\nb: %KEEP_KILLS%\n$Button=x', waves, 'Succeeded', text), `a: ${time}<br>\nb: 31<br>\n돈 1234\n$Button=x`);
    assert.equal(fillKeepIslandResult('졌다\n$Button=계속,Tell,TryAgain\n', waves, 'failed', text), `졌다\n<p>\n시간 ${time}<br>\n적 31<br>\n돈 1234<br>\n웨이브 5\n$Button=계속,Tell,TryAgain\n`);
    assert.match(fillKeepIslandResult('$Button=x', waves, 'Failed', text, 12), /웨이브 5<br>\n최고 12\n\$Button/u); assert.equal(fillKeepIslandResult('$Button=x', waves, 'TryAgain', text), '$Button=x'); assert.equal(fillKeepIslandResult('$Button=x', null, 'Failed', text), '$Button=x');
    const list = '$Checked=6 여섯,MissionBegin,KeepIsland6,0,1\n\n$Button=뒤로,Tell,UCampaign'; // 무한 모드 행은 마지막 스테이지 바로 아래에 한 번만 들어간다.
    const added = addKeepIslandEndless(list, text, { open: false, best: 0 }); assert.equal(added, '$Checked=6 여섯,MissionBegin,KeepIsland6,0,1\n$Checked=7 끝,MissionBegin,KeepIsland7,0,0\n\n$Button=뒤로,Tell,UCampaign'); assert.equal(addKeepIslandEndless(added, text, { open: true, best: 9 }), added);
    assert.match(addKeepIslandEndless(list, text, { open: true, best: 9 }), /\$Checked=7 끝 \(9\),MissionBegin,KeepIsland7,0,1\n/u); assert.equal(addKeepIslandEndless('빈 창', text, { open: true, best: 9 }), '빈 창');
});

test('무한 모드: 자료 뒤에는 31~40번째를 되풀이하고 HP 는 웨이브마다 5% 복리로 늘며 이기지 않는다', () => {
    const stage = stages.stages.at(-1); assert.equal(stage.id, 'KeepIsland7'); assert.equal(stages.stages.length, 7);
    assert.equal(keepIslandWaveGroups(stage, 39), stage.waves[39]); assert.equal(keepIslandWaveGroups(stage, 40), stage.waves[30]); assert.equal(keepIslandWaveGroups(stage, 49), stage.waves[39]); assert.equal(keepIslandWaveGroups(stage, 50), stage.waves[30]); assert.equal(keepIslandWaveGroups(stages.stages[0], 10), undefined);
    assert.equal(keepIslandStageHp(stage, 39, stages.rules), 4.04); assert.ok(Math.abs(keepIslandStageHp(stage, 40, stages.rules) - 4.04 * 1.05) < 1e-12); assert.equal(keepIslandStageHp(stages.stages[2], 39, stages.rules), 4.04); assert.ok(Math.abs(keepIslandStageHp(stage, 99, stages.rules) - 75.46) < 0.01);
    const waves = new KeepIslandWaves(stage, stages.rules, { spawn: () => {} }); assert.equal(waves.waveCount, 0);
    for (let wave = 0; wave < 60; wave += 1) { assert.equal(waves.wave, wave); assert.equal(waves.startNow(), true); waves.advance(600); const count = waves.alive; assert.equal(count, keepIslandWaveGroups(stage, wave).reduce((sum, group) => sum + group.count, 0)); for (let index = 0; index < count; index += 1) waves.enemyKilled(); waves.advance(0); assert.equal(waves.phase, 'countdown'); } // 웨이브마다 모두 없앤다.
    waves.templeLost(); waves.settleMoney(99.9); waves.settleMoney(5); assert.deepEqual([waves.phase, waves.money, waves.wave], ['lost', 99, 60]);
    const text = (key) => ({ textWaveEndless: '웨이브 %1', textCountdown: '다음 %1' })[key]; assert.equal(keepIslandStatusText({ phase: 'countdown', wave: 61, waves: 0, countdown: 30 }, text), '웨이브 61\n다음 0:30');
});

test('무한 모드: 실제 월드에서 200번째를 넘어도 이어지고, 시작한 웨이브를 기록하며, HP 상한을 지킨다', () => {
    const groups = [[{ unit: 'bulf', tier: 0, count: 1, gap: 1, delay: 0, path: 0 }], [{ unit: 'sunWalker', tier: 0, count: 1, gap: 1, delay: 0, path: 1 }]], run = openKeepIsland('KeepIsland7', { stage: { waves: groups, endless: { repeatFrom: 1, hpPercent: 100, hpLimit: 1000000 } } }); // 두 웨이브를 되풀이하고 HP 는 두 배씩 는다.
    try {
        const live = () => { let count = 0; for (let sid = 2; sid < run.pool.capacity; sid += 1) if (!(run.at(sid).state & 1)) count += 1; return count; }; run.step(1); const before = live();
        for (let wave = 1; wave <= 205; wave += 1) { // 웨이브마다 나온 적을 지운다.
            assert.equal(run.island.startNow(), true); run.step(0.2); const [sid] = run.island.enemies, base = wave % 2 ? 800 : 50; assert.equal(run.at(sid).hp, Math.min(1000000, Math.round(base * (wave === 1 ? 1 : 1.06 * 2 ** Math.max(0, wave - 2))))); run.owner.world.destroy(sid, 0); run.step(0.4); assert.equal(run.island.waves.phase, 'countdown');
        }
        assert.deepEqual([...new Set(run.records)], Array.from({ length: 205 }, (_, index) => index + 1)); assert.equal(run.statuses.at(-1).waves, 0); assert.deepEqual(run.sections, []); run.step(3); assert.ok(Math.abs(live() - before) < 20, `객체 수 ${before} → ${live()}`); assert.deepEqual(run.diagnostics, []);
    } finally { run.close(); }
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
        // 섬에 속성별 워크샾이 하나씩 놓였는지 확인한다.
        for (const name of ['sunFactory', 'windFactory', 'rainFactory', 'thunderFactory']) assert.equal(found.get(type(name)), 1, name);
        // 썬 워크샾만 레벨 III(저장값 2)으로 시작해 생산 칸이 넷이다. (2026-12-29 E3068)
        for (let sid = 2; sid < run.pool.capacity; sid += 1) { const raw = run.pool.slot(sid); if (!(raw[11] & 1) && ['sunFactory', 'windFactory', 'rainFactory', 'thunderFactory'].some((name) => type(name) === raw[10])) assert.equal(raw[11] >> 5, raw[10] === type('sunFactory') ? 2 : 0); }
        assert.equal(found.get(type('geyser')), stage.geysers.length); assert.equal(power, stage.geysers.reduce((sum, [, , value]) => sum + value, 0));
        // 섬 밖의 간헐천마다 일반 미션처럼 3×3칸의 받침(TYPE 157)이 있다. (E3061)
        const ground = run.owner.world.storage.spots; assert.equal(found.get(157), stage.geysers.length * 9);
        // 간헐천마다 3x3 받침 칸의 지면 표시가 있는지 확인한다.
        for (const [x, y] of stage.geysers) for (let cell = 0; cell < 9; cell += 1) assert.ok(ground[(y - Math.trunc(cell / 3)) * 256 + x - cell % 3] & 2, `간헐천 ${x},${y} 의 받침`);
        const spots = run.owner.world.storage.spots, road = [...keepIslandCells(stage.paths)].map((cell) => cell.split(',').map(Number));
        // 다리 조각마다 그림의 열린 방향이 이웃한 다리·섬의 방향과 정확히 같아야 이음새 없이 이어져 보인다. (2026-12-30 E3077 사용자 제보)
        const codes = run.owner.core.frames[82].codes, solid = (x, y) => Boolean(spots[y * 256 + x] & 6);
        // 다리 조각마다 그림의 연결 방향이 이웃 다리·섬과 일치하고 강화 상태인지 확인한다.
        for (let sid = 1; sid < run.pool.capacity; sid += 1) {
            const item = run.at(sid); if ((item.state & 7) || item.type !== type('bridge')) continue; const { x, y, frame } = item;
            const wanted = (solid(x, y - 1) ? 1 : 0) | (solid(x + 1, y) ? 2 : 0) | (solid(x, y + 1) ? 4 : 0) | (solid(x - 1, y) ? 8 : 0);
            assert.equal(connectionMask(String.fromCharCode(codes[frame].side)), wanted, `${stage.id} ${x},${y}`); assert.ok(codes[frame].flags & 0x40, '강화된 조각');
        }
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

test('공중 적: 가려진 구역의 좌우로 퍼진 자리에서 나와 모두 신전에 닿는다', () => {
    const wanted = [0, -11, 7, -4, 14, 3, -8, 9, -2, -13, 5, -6]; assert.deepEqual(wanted.map((_, index) => keepIslandAirOffset(index, 14)), wanted);
    const all = Array.from({ length: 290 }, (_, index) => keepIslandAirOffset(index, 14)); assert.deepEqual([Math.min(...all), Math.max(...all), new Set(all).size], [-14, 14, 29]);
    // 직접 나는 훨리기그와 원본 이동을 쓰는 벌룬을 모두 본다.
    for (const unit of ['sunFlyer', 'sunBalloon']) {
        const run = openKeepIsland('KeepIsland1', { stage: single(unit, 12, { gap: 1 }) }), stage = stages.stages[0], first = new Map();
        try {
            // 적이 모두 나올 때까지 돌리며 각 적의 첫 등장 상태를 기록한다.
            run.island.startNow(); run.step(150, () => { for (const sid of run.island.enemies) if (!first.has(sid)) first.set(sid, run.at(sid)); return run.sections.length > 0; });
            const starts = [...first.values()], middle = starts[0].x; assert.deepEqual(starts.map(({ x }) => Math.round(x - middle)), wanted, unit); assert.ok(Math.abs(middle - stage.paths[0][0][0]) <= 4);
            assert.ok(starts.every(({ y }) => y >= stage.hiddenRows - 8 && y < stage.hiddenRows - 7), '세로 위치는 가려진 구역에 그대로이다');
            assert.deepEqual(run.sections, ['Succeeded']); assert.equal(run.at(run.island.temple).hp, 5000 - 12 * stages.units[unit].damage); assert.deepEqual(run.diagnostics, []);
        } finally { run.close(); }
    }
    // 갈래마다 따로 세므로 번갈아 나와도 한 갈래의 순서는 그대로이고, 둘째 갈래는 셋째 값에서 시작한다.
    const group = single('sunBalloon', 4, { gap: 1 }).waves[0][0], run = openKeepIsland('KeepIsland4', { stage: { waves: [[group, { ...group, path: 1 }]] } }), columns = new Map(), foot = ((run.owner.core.types[type('sunBalloon')].footX ?? 1) - 1) / 2;
    try {
        // 적 8기가 나올 때까지 돌리며 각 적의 등장 가로 위치를 기록한다.
        run.island.startNow(); run.step(12, () => { for (const sid of run.island.enemies) if (!columns.has(sid)) columns.set(sid, Math.round(run.at(sid).x - foot)); return columns.size === 8; });
        const order = (left, right) => left - right, lanes = stages.stages[3].paths.flatMap((points, path) => wanted.slice(path * 2, path * 2 + 4).map((offset) => points[0][0] + offset)); assert.deepEqual([...columns.values()].sort(order), lanes.sort(order));
    } finally { run.close(); }
});

test('웨이브: 뒤로 갈수록 적 HP 가 첫 웨이브의 6%씩 늘고 수입은 그대로다', () => {
    const [wave] = single('bulf').waves, run = openKeepIsland('KeepIsland1', { stage: { waves: [wave, wave, wave] } }), base = stages.units.bulf.hp * stages.tiers[wave[0].tier].hp, seen = [];
    try {
        // 웨이브를 세 번 차례로 시작해 생성된 적의 HP를 모은 뒤 제거한다.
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
            // 맵에 놓인 모든 다리의 SID와 프레임을 수집해 나중에 변화를 비교한다.
            const bridges = []; for (let sid = 2; sid < run.pool.capacity; sid += 1) { const raw = run.pool.slot(sid); if (!(raw[11] & 1) && raw[10] === type('bridge')) bridges.push([sid, raw[36]]); }
            const nest = o.world.create(type('windAviary'), 0); o.ownership.setOwner(nest, 1); o.world.pop(nest, 136, 150, 0); run.island.startNow(); run.step(60);
            assert.ok(bridges.every(([sid]) => run.island.look(sid) === stages.rules.bridgeLook)); assert.equal(run.island.look(run.island.temple), null);
            return bridges.filter(([sid, frame]) => run.pool.slot(sid)[36] !== frame).length;
        } finally { run.close(); assert.equal(o.damageablePost?.hardened ?? null, null); }
    };
    assert.ok(changed(false) > 0); assert.equal(changed(true), 0);
});

test('건물에서 나온 사람이 자리를 비워도 길 위의 적은 멈추지 않는다', () => {
    // 길 양옆에 발사기를 붙여 짓고 싸우게 한다. 예전에는 밀려난 윈드 골렘과 벌프의 경로가 지워져 그 자리에 남았다(E3070 사용자 제보). 막는 판정을 떼면 다시 멈추는 것도 확인한다.
    const stage = stages.stages[0], cells = [...keepIslandCells(stage.paths)].map((cell) => cell.split(',').map(Number)), solid = new Set([...cells, ...stage.stubs].map((cell) => cell.join()));
    // 발사기 사이로 적을 보내 가장 오래 제자리에 멈춘 시간을 재는 함수이다.
    const stuck = (unit, guarded) => {
        const run = openKeepIsland(stage.id, { stage: single(unit, 12, { gap: 0.8 }) }), o = run.owner, guns = [], still = new Map(); let most = 0; run.step(0.4);
        const free = (x, y) => [...Array(9).keys()].every((index) => !solid.has(`${x - index % 3},${y - Math.trunc(index / 3)}`)) && !guns.some(([a, b]) => Math.abs(x - a) < 4 && Math.abs(y - b) < 4);
        // 길 양옆의 빈 자리를 찾아 발사기를 최대 16기 짓는다.
        for (const [x, y] of cells) for (const spot of [[x + 3, y + 1], [x - 1, y + 1]]) if (y >= stage.hiddenRows + 14 && guns.length < 16 && free(...spot)) {
            guns.push(spot); const sid = o.world.create(type(guns.length % 3 ? 'sunArcher' : 'windBattery'), 0); o.ownership.setOwner(sid, 1); o.world.pop(sid, ...spot, 0);
        }
        if (!guarded) o.state.buildingEffectsState.excluded = null; run.island.startNow();
        try {
            // 웨이브가 끝날 때까지 돌리며 적마다 같은 위치에 머문 프레임 수를 센다.
            run.step(90, () => { for (const sid of run.island.enemies) { const { x, y } = run.at(sid), last = still.get(sid), count = last && last.x === x && last.y === y ? last.count + 1 : 0; still.set(sid, { x, y, count }); most = Math.max(most, count); } return run.island.waves.finished; });
            return most * 0.04;
        } finally { run.close(); }
    };
    // 윈드 워커와 벌프가 막힘 판정이 있으면 멈추지 않고, 없으면 멈추는지 확인한다.
    for (const unit of ['windWalker', 'bulf']) { assert.ok(stuck(unit, true) < 1.5, unit); assert.ok(stuck(unit, false) > 2, `${unit} 재현`); }
});

test('가격: Arc Spire 는 덱과 배치가 읽는 기록까지 800이고, 떠나면 원래 가격이다', () => {
    const run = openKeepIsland('KeepIsland1'), records = [run.owner.core.types[type('thunderFence')], run.owner.world.storage.types[type('thunderFence')]];
    assert.deepEqual([...records.map(({ cost }) => cost), run.owner.hp.typeCostUnits(type('thunderFence'))], [800, 800, 800]); run.close(); assert.deepEqual(records.map(({ cost }) => cost), [400, 400]);
});

test('도착과 승리: 신전에 닿은 적은 한 번 폭발하고, 승리 창은 게임을 멈추지 않으며 패배 창은 멈춘다', () => {
    // 패배와 승리 두 경우에 도착 폭발, 소리, 결과 창의 정지 여부를 확인한다.
    for (const lost of [false, true]) {
        const run = openKeepIsland('KeepIsland1', { stage: single('bulf') }), o = run.owner, sounds = []; let blasts = 0; run.step(0.4);
        const blast = o.ritualExplosion; o.ritualExplosion = (sid) => { blasts += 1; blast(sid); }; o.services.sound.playOnceAt = (_x, _y, sound) => { sounds.push(sound); return 0; };
        try {
            if (lost) setRawSquidHitPoints(run.pool, run.island.temple, 1); run.island.startNow(); run.step(90, () => run.sections.length > 0);
            assert.equal(blasts, 1); assert.ok(sounds.includes(o.soundNames.lookup('explosion.wav')));
            assert.deepEqual([run.sections, run.pauses], lost ? [['Failed'], ['Failed']] : [['Succeeded'], []]); assert.deepEqual(run.diagnostics, []);
        } finally { run.close(); }
    }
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
        // 맵에서 첫 번째 다리 객체의 SID를 찾는다.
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
    try { run.step(1); run.owner.developerDamage(run.island.temple, 100000, 0, 0); run.step(6); assert.equal(run.island.waves.phase, 'lost'); assert.deepEqual(run.sections, ['Failed']); run.step(3); assert.deepEqual(run.sections, ['Failed']); } finally { run.close(); }
});

// 21차 캠페인의 패배 연출이다. (2027-01-01 E3093)
test('패배 연출: 신전 뒤에 플레이어의 모든 유닛이 가까운 순서로 부서지고 폭발이 끝난 뒤에 창이 열린다', () => {
    const run = openKeepIsland('KeepIsland1'), o = run.owner, wrecked = []; run.step(0.4); const [x, y] = run.stage.temple;
    try {
        const put = (name, left, top) => { const sid = o.world.create(type(name), 0); o.ownership.setOwner(sid, 1); o.world.pop(sid, left, top, 0); return sid; }, mine = [put('sunArcher', x - 12, y + 6), put('thunderCannon', x - 2, y + 9), put('windBattery', x + 4, y + 6), put('sunBalloon', x + 2, y - 20)];
        const standing = () => { let units = 0, bridges = 0; for (let sid = 2; sid < run.pool.capacity; sid += 1) { const item = run.at(sid); if (item.state & 3 || item.owner !== 1) continue; if (item.type === type('bridge')) bridges += 1; else if (item.type !== 70 && o.core.types[item.type]?.maxHitPoints > 0) units += 1; } return { units, bridges }; };
        o.hp.addSp(1, 1234.75); run.step(0.4); const before = standing(), destroy = o.world.destroy; assert.ok(before.units >= mine.length + 5); o.world.destroy = function (sid, ...rest) { if (run.at(sid).owner === 1 && !(run.at(sid).state & 3)) wrecked.push(sid); return destroy.call(this, sid, ...rest); };
        const money = Math.floor(run.session.sp(1)); o.developerDamage(run.island.temple, 100000, 0, 0); run.step(0.2); assert.equal(run.island.waves.phase, 'lost'); assert.deepEqual(run.sections, []); assert.equal(run.island.hidesPlacement({ x, y, type: type('sunArcher') }), true); assert.equal(run.island.upgrades.state(mine[0]), null); // 지는 순간부터 짓거나 올리지 못한다.
        let gone = 0, shown = 0; const start = run.now(); let frame = 0; run.step(8, (now) => { frame += 1; if (!gone && frame % 5 === 0 && !standing().units) gone = now - start; if (!shown && run.sections.length) { shown = now - start; return true; } return false; });
        assert.ok(gone > 0.5 && gone < 4, `모두 부서짐 ${gone}`); assert.ok(shown - gone > 1 && shown < 8, `창 ${shown}`); assert.deepEqual(run.sections, ['Failed']); assert.equal(standing().bridges, before.bridges); // 다리는 남는다.
        assert.equal(run.island.waves.money, money); assert.equal(run.island.waves.kills, 0); assert.deepEqual(run.diagnostics, []); for (const sid of mine) assert.ok(wrecked.includes(sid));
    } finally { run.close(); }
});

test('패배 연출: 화면이 느려 폭발 그림이 늦게 사라지면 그만큼 기다린 뒤에 창이 열린다', () => { // 2027-01-01 E3094
    const run = openKeepIsland('KeepIsland1'), blasts = () => { let count = 0; for (let sid = 2; sid < run.pool.capacity; sid += 1) { const item = run.at(sid); if (item.type === 160 && !(item.state & 3)) count += 1; } return count; }; // 폭발 객체의 수이다.
    try {
        run.step(0.4); run.owner.developerDamage(run.island.temple, 100000, 0, 0); const start = run.now(); let seen = 0;
        run.step(9, () => { seen = Math.max(seen, blasts()); return run.sections.length > 0; }, 0.1); const taken = run.now() - start; // 한 프레임이 0.1초이다.
        assert.ok(seen > 0); assert.equal(blasts(), 0); assert.ok(taken > 2.3 && taken < 7.9, `창까지 ${taken}초`); assert.deepEqual(run.sections, ['Failed']);
    } finally { run.close(); }
});

test('패배 연출: 유닛이 많아도 다섯 초 안에 끝난다', () => {
    const run = openKeepIsland('KeepIsland1'), o = run.owner; run.step(0.4); const [x, y] = run.stage.temple;
    try {
        for (let index = 0; index < 40; index += 1) { const sid = o.world.create(type('sunArcher'), 0); o.ownership.setOwner(sid, 1); o.world.pop(sid, x - 40 + (index % 10) * 4, y - 30 + Math.trunc(index / 10) * 4, 0); } // 섬 밖이어도 부수는 순서와 시간은 같다.
        run.step(0.4); o.developerDamage(run.island.temple, 100000, 0, 0); const start = run.now(); run.step(8, () => run.sections.length > 0); const taken = run.now() - start; assert.ok(taken > 4 && taken < 5.5, `창까지 ${taken}초`); assert.deepEqual(run.sections, ['Failed']); assert.deepEqual(run.diagnostics, []);
    } finally { run.close(); }
});

test('패배 연출: 그 뒤에 부서진 적은 세지 않고 수입도 주지 않으며, 도중에 떠나도 오류가 없다', () => {
    const run = openKeepIsland('KeepIsland1', { stage: single('bulf', 2) });
    try {
        run.island.startNow(); run.step(40, () => run.island.enemies.length > 1 && run.at(run.island.enemies[0]).y > run.stage.hiddenRows + 2); run.owner.developerDamage(run.island.temple, 100000, 0, 0); run.step(0.2); const sp = run.session.sp(1);
        run.owner.developerDamage(run.island.enemies[0], 1000000, 1, 0); run.step(0.4); assert.equal(run.island.waves.kills, 0); assert.equal(run.session.sp(1), sp); assert.deepEqual(run.sections, []);
    } finally { run.close(); }
});

test('반납: 관문과 카메라 제한을 풀고 다른 미션에는 처리가 없다', () => {
    const run = openKeepIsland('KeepIsland1'), camera = run.owner.gameplayGlobals.camera(), hp = run.owner.hp, targets = run.owner.state.gunTargetState;
    run.close(); assert.equal(camera.target().minimumY, 0); assert.equal(targets.excluded, null); assert.notEqual(hp.typeCostUnits(type('thunderFence')), 800);
});

// 자료의 모든 웨이브를 실제 세션에서 끝까지 돌린다. 카운트다운만 건너뛰고, 적은 보이는 곳에 나온 뒤 실제 피해로 파괴한다.
for (const stage of stages.stages.filter((entry) => !entry.endless)) test(`끝까지: ${stage.id} 의 모든 웨이브 뒤 승리하고 객체가 남지 않는다`, () => {
    const run = openKeepIsland(stage.id);
    try {
        // 사용 중인 객체 슬롯 수를 세는 함수이다.
        const used = () => { let count = 0; for (let sid = 1; sid < run.pool.capacity; sid += 1) if (!(run.at(sid).state & 1)) count += 1; return count; };
        run.step(1, null, 0.1); const before = used(), total = stage.waves.flat().reduce((sum, group) => sum + group.count, 0);
        run.step(20000, () => {
            run.island.startNow();
            // 가려진 구역을 벗어난 적을 큰 피해로 제거한다.
            for (const sid of run.island.enemies) if (run.at(sid).y > stage.hiddenRows + 4 + (sid % 20)) run.owner.developerDamage(sid, 1000000, 1, 0);
            return run.sections.length > 0;
        }, 0.1);
        run.step(20, null, 0.1);
        assert.deepEqual(run.sections, ['Succeeded']); assert.equal(run.island.waves.kills, total); assert.equal(run.at(run.island.temple).hp, 5000);
        assert.ok(used() <= before, `남은 객체: ${used()} > ${before}`); assert.deepEqual(run.diagnostics, []);
    } finally { run.close(); }
});

test('규칙: 플레이어의 같은 유닛은 원래 HP 이고, 강화 다리 회수는 돈을 주지 않으며, 플레이어 다리가 있어도 적의 길이 같다', () => {
    // 추가 조작을 한 뒤 적 하나가 지나간 위치들을 기록해 돌려주는 함수이다.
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
        // 맵에서 강화 다리 프레임(2, 7, 40, 49)을 가진 첫 다리 객체를 찾는다.
        let bridge = 0; for (let sid = 1; sid < run.pool.capacity && !bridge; sid += 1) if (!(run.at(sid).state & 7) && run.at(sid).type === type('bridge') && [2, 7, 40, 49].includes(run.at(sid).frame)) bridge = sid;
        const before = run.session.sp(1); owner.hp.refund(bridge, 1, true); owner.world.destroy(bridge, 0); assert.equal(run.session.sp(1), before); assert.equal(run.at(bridge).state & 3, 0);
    });
    assert.ok(plain.length > 100); assert.deepEqual(linked, plain);
});

test('시작 기술: 원본 all 에서 금지 유닛만 빠지고 주문은 들어 있지 않다', () => {
    const names = keepIslandTechnology(createFortTypes(game.typeTable).records, stages.rules).split(';');
    assert.deepEqual(names.map((name) => name.toLowerCase()).sort(), ['bulf', 'priest', 'rainaviary', 'rainballoon', 'rainbattery', 'raincannon', 'sunarcher', 'sunballoon', 'suncannon', 'sunwalker', 'thunderarcher', 'thunderbattery', 'thundercannon', 'thunderfence', 'windarcher', 'windaviary', 'windballoon', 'windbattery', 'windwalker']);
});

test('웨이브별 HP: 5번째까지는 6%씩, 6번째부터는 8%씩 더한다', () => {
    assert.deepEqual([1, 2, 5, 6, 10, 20, 30, 40].map((wave) => keepIslandWaveHp(wave - 1, stages.rules)), [1, 1.06, 1.24, 1.32, 1.64, 2.44, 3.24, 4.04]);
});
