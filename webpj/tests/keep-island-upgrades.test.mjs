// 21차 캠페인의 유닛 업그레이드(keep-island-upgrades.js)를 화면 없는 실제 세션에서 확인한다.
//  대상·가격·4초·HP 회복, 사거리와 피해, 제네레이터의 공급 범위, 진행 중 정지, 같은 종류의 다른 유닛과 다른 미션으로 번지지 않는 것, 도중 삭제와 반납을 본다.
// (2026-12-29 E3066: AGENTS.md 21차 유닛 업그레이드 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import { openKeepIsland, stages } from './keep-island-support.mjs';
import { setRawSquidHitPoints } from '../www/core/raw-squid-word.js';
import { keepIslandCells } from '../www/core/keep-island-world.js';
import { keepIslandPowerScale, keepIslandRangeScale } from '../www/core/keep-island-upgrades.js';
import { keepIslandUpgradeItem, parseKeepIslandUpgradeTarget } from '../www/core/keep-island-text.js';

// 적이 한 마리만 천천히 나오는 짧은 웨이브이다. HP 가 많아 시험 동안 죽지 않는다.
const ONE_ENEMY = { waves: [[{ unit: 'bulf', tier: 4, count: 1, gap: 1, delay: 0, path: 0 }]] };

// 1스테이지의 길이 세로 150 칸째를 지나는 가로 칸이다. 길을 바꿔도 시험의 아처가 길 옆에 선다. (2026-12-29 E3069)
const ROAD_X = Math.max(...[...keepIslandCells(stages.stages[0].paths)].map((cell) => cell.split(',').map(Number)).filter(([, y]) => y === 150).map(([x]) => x));

// 스테이지를 열고 유닛을 놓거나 값을 읽는 도우미를 붙인다.
function scene(override = {}) {
    const run = openKeepIsland('KeepIsland1', { stage: override }), { owner: o, pool } = run, type = (name) => o.assets.game.typeTable.find(name); run.step(0.4);
    const sp = () => { const view = new DataView(new ArrayBuffer(4)); view.setUint32(0, o.sp.get(1), true); return view.getFloat32(0, true); };
    const put = (name, x, y) => { const sid = o.world.create(type(name), 0); o.ownership.setOwner(sid, 1); o.world.pop(sid, x, y, 0); run.step(0.4); return sid; };
    const upgrade = (sid) => { assert.equal(run.island.upgrades.request(sid), true); run.step(4.2); };
    // 장면 실행에 객체 배치, 업그레이드, SP 조회 등의 도우미를 붙여 돌려준다.
    return { ...run, o, type, sp, put, upgrade, upgrades: run.island.upgrades, extra: (sid) => pool.slot(sid)[40], live: () => { let count = 0; for (let sid = 2; sid < pool.capacity; sid += 1) if (!(pool.slot(sid)[11] & 1)) count += 1; return count; } };
}

test('업그레이드: 힘은 20%씩 복리, 사거리는 10%씩 3레벨까지만 늘고, 메뉴 행과 명령이 상태를 그대로 나타낸다', () => {
    assert.deepEqual([1, 2, 3, 4, 10].map((level) => Math.round(keepIslandPowerScale(level, 20) * 1000)), [1000, 1200, 1440, 1728, 5160]); assert.deepEqual([1, 2, 3, 4, 10].map((level) => keepIslandRangeScale(level, 10, 3)), [1, 1.1, 1.2, 1.2, 1.2]);
    const item = (reason) => keepIslandUpgradeItem(15001, reason && { level: 1, next: 2, cost: 400, reason }), row = { cost: 400, affordable: true, target: 'Patch1101.KeepIslandUpgrade(15001)' };
    assert.deepEqual([item('ready'), item('money'), item('busy'), item('max'), item(null)], [row, { ...row, affordable: false }, null, null, null], '지금 올릴 수 없으면 행이 없다');
    assert.deepEqual([parseKeepIslandUpgradeTarget('Patch1101.KeepIslandUpgrade(15001)'), parseKeepIslandUpgradeTarget('Patch1101.KeepIslandNextWave')], [15001, null]);
});

test('업그레이드: 공격 시설과 제네레이터만 4초 걸려 10레벨까지 오르고, 값은 건설 가격부터 20%씩 복리이며 HP 가 가득 찬다', () => {
    const run = scene(); let x = 60;
    try {
        run.o.hp.addSp(1, 200000);
        // 업그레이드 가능한 유닛마다 배치해 레벨별 가격, HP, 사거리를 확인한다.
        for (const name of ['sunArcher', 'windArcher', 'thunderArcher', 'sunCannon', 'rainCannon', 'thunderCannon', 'windAviary', 'rainAviary', 'windBattery', 'rainBattery', 'thunderBattery']) {
            const sid = run.put(name, x, 200), base = run.o.hp.maxHitPoints(sid), cost = run.o.hp.typeCostUnits(run.type(name)), frame = run.pool.slot(sid).slice(36, 40); x += 12;
            // 아처와 제네레이터 하나씩은 끝까지, 나머지는 3레벨까지 올린다. 모두 끝까지 올리면 시험이 네 배로 길어진다.
            const top = name === 'sunArcher' || name === 'windBattery' ? 10 : 3;
            // 레벨을 하나씩 올리며 가격, 업그레이드 중 상태, 완료 후 HP를 확인한다.
            for (let level = 2; level <= top; level += 1) {
                const ratio = 1.2 ** (level - 1), price = Math.round(cost * 1.2 ** (level - 2)), money = run.sp(); setRawSquidHitPoints(run.pool, sid, 10); assert.deepEqual(run.upgrades.state(sid), { level: level - 1, next: level, cost: price, reason: 'ready' }, name);
                assert.equal(run.upgrades.request(sid), true); assert.equal(money - run.sp(), price, name);
                run.step(3.6); assert.equal(run.upgrades.state(sid).reason, 'busy', name); assert.ok(run.extra(sid) & 0x20); assert.equal(run.upgrades.request(sid), false); assert.equal(run.at(sid).hp, 10, name);
                run.step(0.6); assert.equal(run.upgrades.level(sid), level, name); assert.ok(!(run.extra(sid) & 0x20)); assert.equal(run.at(sid).hp, Math.round(base * ratio), name); assert.equal(run.o.hp.maxHitPoints(sid), Math.round(base * ratio));
            }
            if (top === 10) { assert.equal(run.upgrades.state(sid).reason, 'max'); assert.equal(run.upgrades.request(sid), false); }
            if (name.endsWith('Battery')) assert.deepEqual(run.pool.slot(sid).slice(36, 40), frame, '전후 그림이 같다');
        }
        // 펜스, Outpost, 워크샾은 업그레이드 대상이 아닌지 확인한다.
        for (const name of ['thunderFence', 'outpost', 'sunFactory']) { const sid = run.put(name, x, 200); x += 12; assert.equal(run.upgrades.state(sid), null, name); assert.equal(run.upgrades.request(sid), false); }
        assert.equal(run.upgrades.state(run.island.temple), null); assert.deepEqual(run.diagnostics, []);
    } finally { run.close(); }
});

test('업그레이드: 돈이 모자라면 시작하지 않고, 도중에 사라지면 그림과 기록이 남지 않는다', () => {
    const run = scene();
    try {
        const poor = run.put('thunderCannon', 60, 200); run.o.hp.addSp(1, Math.fround(1199 - run.sp())); assert.equal(run.upgrades.state(poor).reason, 'money'); assert.equal(run.upgrades.request(poor), false); assert.equal(run.sp(), 1199);
        run.o.hp.addSp(1, 5000); const count = run.live(), sid = run.put('sunCannon', 80, 200), placed = run.live(); run.upgrades.request(sid); run.step(1); assert.ok(run.live() > placed);
        assert.equal(run.told.filter((name) => name === 'unitLost').length, 0); run.o.world.destroy(sid, 0); run.step(0.2); assert.ok(run.live() <= count, `${run.live()} ${count}`); assert.equal(run.upgrades.busy(sid), false); run.step(5); assert.equal(run.upgrades.level(sid), 1); assert.equal(run.told.filter((name) => name === 'unitLost').length, 1, '겹친 그림은 잃은 유닛으로 세지 않는다');
        // 진행 중에 미션을 떠나도 장치가 풀린다.
        run.upgrades.request(poor); run.island.dispose(); assert.deepEqual([run.o.unitScale, run.o.gunHit.scale, run.o.energyState.reach, run.o.state.gunTargetState.scale, run.o.state.missileState.scale], [null, null, null, null, null]); assert.deepEqual([run.o.unitRange, run.o.state.missileState.damageScale], [null, null]); assert.equal(run.o.hp.maxHitPoints(poor), 1000);
    } finally { run.close(); }
});

test('업그레이드: 사거리와 피해가 그 유닛만 늘고, 진행 중에는 쏘지 않는다', () => {
    // 하얀 다리의 곧은 구간 옆에서 적이 지나가는 동안 두 아처가 준 피해를 잰다.
    const measure = (level) => {
        const run = scene(ONE_ENEMY); run.o.hp.addSp(1, 20000);
        try {
            // 선 아처 두 기를 놓고 하나를 지정 레벨까지 업그레이드해 사거리를 잰다.
            const sid = run.put('sunArcher', ROAD_X + 7, 150), other = run.put('sunArcher', 60, 200); for (let step = 1; step < level; step += 1) run.upgrade(sid);
            const find = (source, distance) => { const enemy = run.island.enemies[0], at = run.at(enemy); return run.o.gunTarget.findTarget(Math.fround(at.x + distance + 0.5), Math.fround(at.y + 0.5), run.type('sunArcher'), 0, 1, source); };
            run.island.startNow(); let first = 0, start = 0, last = 0, far = 0, reach = null;
            run.step(60, () => {
                const [enemy] = run.island.enemies; if (!enemy) return true; const at = run.at(enemy); if (at.y < stages.stages[0].hiddenRows + 8) return false;
                if (!far) far = [8, 10, 12, 14].filter((distance) => find(sid, distance) === enemy).length * 10 + [8, 10, 12, 14].filter((distance) => find(other, distance) === enemy).length;
                if (!reach) reach = [sid, other].map((source) => { let most = 0; for (let tenth = 60; tenth < 200; tenth += 1) if (find(source, tenth / 10) === enemy) most = tenth; return most; }); // 0.1칸 단위의 가장 먼 거리다.
                if (!start) start = at.hp; if (at.hp < start && !first) first = run.now(); last = at.hp; return first > 0 && run.now() - first >= 4;
            });
            return { far, reach, lost: start - last };
        } finally { run.close(); }
    };
    const one = measure(1), three = measure(3);
    assert.equal(one.far, 11); assert.equal(three.far, 21, '사거리 9 → 10.8. 같은 종류의 다른 아처는 그대로다'); assert.equal(one.reach[0], one.reach[1]); assert.ok(Math.abs(three.reach[0] - three.reach[1] - 18) <= 1, `늘어난 1.8칸을 끝까지 쓴다: ${three.reach}`); assert.ok(three.lost / one.lost > 1.3 && three.lost / one.lost < 1.5, `${one.lost} → ${three.lost}`);

    // 쏘는 도중에 업그레이드하면 이미 날아간 것 말고는 피해가 없고, 끝나면 다시 쏜다.
    const run = scene(ONE_ENEMY);
    try {
        run.o.hp.addSp(1, 20000); const sid = run.put('sunArcher', ROAD_X + 7, 150); run.island.startNow(); let hit = 0;
        run.step(60, () => { const [enemy] = run.island.enemies; if (!enemy) return true; const at = run.at(enemy); hit ||= at.y > 130 && run.pool.slot(sid) ? at.hp : 0; return Boolean(hit) && at.hp < hit; });
        const enemy = run.island.enemies[0]; assert.ok(enemy); assert.equal(run.upgrades.request(sid), true); run.step(1); const quiet = run.at(enemy).hp; run.step(2.8); assert.equal(run.at(enemy).hp, quiet, '진행 중에는 쏘지 않는다');
    } finally { run.close(); }
});

test('업그레이드: 제네레이터의 공급 범위만 넓어지고, 진행 중에는 공급하지 않는다', () => {
    const run = scene();
    try {
        run.o.hp.addSp(1, 20000); const sid = run.put('windBattery', 60, 200), other = run.put('windBattery', 60, 230), radius = Math.sqrt(run.o.energyState.radiusSquared), center = run.o.gunTarget.center(sid);
        // 제네레이터 가운데에서 오른쪽으로 distance 칸 떨어진 점까지 공급하는지이다.
        const covers = (source, distance) => { const from = run.o.gunTarget.center(source); return run.o.energySupply.covers(source, [0, 0, 0, 0], from[0] + distance, from[1], 0, 0); };
        assert.ok(center[0] > 0 && covers(sid, radius * 0.98) && !covers(sid, radius * 1.02)); run.upgrades.request(sid); run.step(1); assert.ok(!covers(sid, 1), '진행 중에는 공급하지 않는다'); assert.ok(covers(other, 1)); run.step(3.4);
        assert.ok(covers(sid, radius * 1.08) && !covers(sid, radius * 1.12)); run.upgrade(sid); assert.ok(covers(sid, radius * 1.18) && !covers(sid, radius * 1.22)); run.upgrade(sid); assert.ok(covers(sid, radius * 1.18) && !covers(sid, radius * 1.22), '4레벨부터는 넓어지지 않는다'); assert.ok(!covers(other, radius * 1.02), '다른 제네레이터는 그대로다');
    } finally { run.close(); }
});
