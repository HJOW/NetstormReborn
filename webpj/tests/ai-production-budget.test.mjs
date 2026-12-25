// 최종 AI 생산 진입점의 현재 예산·비용 경계를 실제 건설/재고/Host와 함께 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { aiProductionScene } from './ai-production-budget-support.mjs';

// 두 일반 TYPE의 부족/일치/충분 입력은 새 Scene을 사용해 다른 건설의 충돌과 구분한다.
for (const [type, cost] of [[71, 200], [78, 300]]) {
    for (const delta of [-1, 0, 1]) { // 한 SP 경계에서 재고·예약·현재 지갑과 실제 객체를 확인한다.
        test(`AI 생산 자금: TYPE${type} 비용${cost} 예산${cost + delta}`, () => {
            const scene = aiProductionScene(), { session, core, token, technology } = scene;
            try {
                assert.equal(core.types[type].cost, cost);
                const stock = scene.stock(type), at = scene.point(type); scene.setWallet(cost + delta);
                const pool = core.pool.bytes().slice(), brain = session.aiMemory().bytes(token).slice(), count = core.kernel.size, displayedSp = session.sp(2);
                const result = session.deployAi(2, type, at.x, at.y, 0, 0);
                const made = session.world().objects().filter(row => row.object.type === type && row.object.owner === 2);
                if (delta < 0) {
                    assert.equal(result, false); assert.equal(made.length, 0); assert.equal(scene.wallet(2), cost - 1);
                    assert.deepEqual(core.pool.bytes(), pool); assert.deepEqual(session.aiMemory().bytes(token), brain); assert.equal(core.kernel.size, count);
                    assert.equal(session.sp(2), displayedSp);
                } else {
                    assert.equal(result, true); assert.equal(made.length, 1); assert.equal(scene.wallet(2), delta); assert.ok(core.pool.slot(stock)[11] & 1);
                    const pending = session.priests().carrier.findContained(technology, 8, type, 0);
                    assert.ok(pending); assert.equal(core.pool.slot(pending)[20] | (core.pool.slot(pending)[21] << 8), 0x108); assert.ok(core.processes.findEvent(pending, 0));
                    assert.equal(session.sp(2), displayedSp);
                    scene.advance(); assert.equal(core.pool.slot(made[0].sid)[11] & 1, 0); assert.equal(core.pool.slot(made[0].sid)[40] & 1, 0); assert.equal(scene.wallet(2), delta);
                    assert.equal(session.sp(2), delta, '실제 AI 경제 프레임이 지갑을 표시 SP에 동기화');
                }
                assert.equal(session.sp(1), 777);
            } finally { session.dispose(); }
        });
    }
}

test('AI 생산 자금: 다른 AI 예산을 빌리지 않고 자기 예산만 사용한다', () => {
    const scene = aiProductionScene(), { session, core } = scene;
    try {
        scene.addAi(3); scene.setWallet(10000, 3); scene.setWallet(199); const stock = scene.stock(71), at = scene.point(71);
        assert.equal(session.deployAi(2, 71, at.x, at.y, 0, 0), false); assert.equal(scene.wallet(3), 10000); assert.equal(core.pool.slot(stock)[11] & 1, 0);
        scene.setWallet(0, 3); scene.setWallet(200); session.setSp(2, 0);
        assert.equal(session.deployAi(2, 71, at.x, at.y, 0, 0), true); assert.equal(scene.wallet(2), 0); assert.equal(scene.wallet(3), 0);
    } finally { session.dispose(); }
});

test('AI 생산 자금: 앞선 배치가 예산을 쓰면 대기 중 다른 종류의 재고를 보존한다', () => {
    const scene = aiProductionScene(), { session, core } = scene;
    try {
        scene.stock(71); const stock = scene.stock(78), first = scene.point(71), second = scene.point(78, (x, y) => Math.abs(x - first.x) + Math.abs(y - first.y) > 8);
        scene.setWallet(399); assert.ok(scene.wallet(2) >= core.types[71].cost); assert.ok(scene.wallet(2) >= core.types[78].cost);
        assert.equal(session.deployAi(2, 71, first.x, first.y, 0, 0), true); assert.equal(scene.wallet(2), 199);
        const bytes = core.pool.slot(stock).slice(); assert.equal(session.deployAi(2, 78, second.x, second.y, 0, 0), false);
        assert.equal(scene.wallet(2), 199); assert.deepEqual(core.pool.slot(stock), bytes); assert.equal(session.world().objects().filter(row => row.object.type === 78).length, 0);
    } finally { session.dispose(); }
});

test('AI 생산 자금: 현재 TYPE 비용 변경을 보고, 데모도 예외 없이 막되 차감 뒤1190 하한은 유지한다', () => {
    const scene = aiProductionScene(), { session, core } = scene;
    try {
        const stock = scene.stock(71), at = scene.point(71); scene.setWallet(200); core.types[71].cost = 201;
        assert.equal(session.deployAi(2, 71, at.x, at.y, 0, 0), false); assert.equal(scene.wallet(2), 200); assert.equal(core.pool.slot(stock)[11] & 1, 0);
        core.types[71].cost = 200; scene.setWallet(199); scene.mode.demo = 1;
        // 데모도 부족하면 배치하지 않는다(cpppj 1577과 같음, 2026-12-26 WB-CP1577).
        assert.equal(session.deployAi(2, 71, at.x, at.y, 0, 0), false); assert.equal(scene.wallet(2), 199); assert.equal(core.pool.slot(stock)[11] & 1, 0);
        scene.mode.demo = 0; scene.setWallet(200); scene.mode.demo = 1;
        assert.equal(session.deployAi(2, 71, at.x, at.y, 0, 0), true); assert.equal(scene.wallet(2), 1190);
    } finally { core.types[71].cost = 200; session.dispose(); }
});

test('AI 생산 자금: 재고 없이 짓는 신전도 최종 예산 경계를 지킨다', () => {
    for (const delta of [-1, 0, 1]) { // 시설의 별도 charge 분기도 실제 비용5000 경계로 확인한다.
        const scene = aiProductionScene({ foundation: false }), { session } = scene;
        try {
            scene.setWallet(5000 + delta); const at = scene.point(123);
            assert.equal(session.deployAi(2, 123, at.x, at.y, 0, 0), delta >= 0);
            assert.equal(scene.wallet(2), delta >= 0 ? delta : 4999);
            assert.equal(session.world().objects().filter(row => row.object.type === 123).length, delta >= 0 ? 1 : 0);
        } finally { session.dispose(); }
    }
});

test('AI 생산 자금: 무료/음수 비용의 기존 규칙은 음수 예산에서도 보존한다', () => {
    for (const cost of [0, -1]) { // 실제 단가 입력 변경으로 비용이 없는 경우와 환급 단가를 구분한다.
        const scene = aiProductionScene(), { session, core } = scene;
        try {
            scene.stock(71); const at = scene.point(71); scene.setWallet(-1); core.types[71].cost = cost;
            assert.equal(session.deployAi(2, 71, at.x, at.y, 0, 0), true); assert.equal(scene.wallet(2), -1 - cost);
            assert.equal(session.world().objects().filter(row => row.object.type === 71).length, 1);
        } finally { core.types[71].cost = 200; session.dispose(); }
    }
});
