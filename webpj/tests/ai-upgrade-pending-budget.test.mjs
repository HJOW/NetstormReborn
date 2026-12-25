// 요청 대기 중 지갑 변화와 현재 비용을 실제 AI 관리·58h·Kernel로 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { aiProductionScene } from './ai-production-budget-support.mjs';

test('AI 업그레이드 최종 예산: 대기 중 다른 생산이 자금을 쓰면 수신은 무차감/무진행이며 재시도한다', () => {
    const scene = aiProductionScene(), body = scene.brains.get(2);
    try {
        scene.stock(71); scene.stock(78); scene.setWallet(1200); scene.session.setSp(2, 1200); scene.queueUpgrade();
        scene.session.manageAiFactories(2); assert.equal(scene.requests.length, 1); assert.ok(scene.core.processes.findEvent(scene.workshop, 4));
        const packet = scene.requests[0].packet.slice();
        // 실제 두 배치가500SP를 써서 송신 뒤의 현재 지갑은700이다.
        for (const type of [71, 78]) { const at = scene.point(type); assert.equal(scene.session.deployAi(2, type, at.x, at.y, 0, 0), true); }
        assert.equal(scene.wallet(2), 700); scene.flushRequests();
        assert.equal(scene.wallet(2), 700); assert.equal(scene.core.processes.findEvent(scene.workshop, 3), null); assert.equal(scene.core.processes.findEvent(scene.workshop, 4), null);
        assert.equal(body.getUint32(0x320, true), 1); assert.equal(scene.core.pool.slot(scene.workshop)[11] >>> 5, 0);
        scene.session.receiveFixedConstructionPacket(0x00453d70, 2, packet); assert.equal(body.getUint32(0x320, true), 1); assert.equal(scene.wallet(2), 700);
        // 정상 자금이 들어온 뒤 같은 실제 대기열에서 다시 요청·수신·완료한다.
        scene.setWallet(1200); scene.session.setSp(2, 1200); body.setFloat64(0x5a8, 0, true); scene.session.manageAiFactories(2);
        assert.equal(scene.requests.length, 1); scene.flushRequests(); assert.equal(scene.wallet(2), 400); scene.step(700);
        assert.equal(scene.core.pool.slot(scene.workshop)[11] >>> 5, 1); assert.equal(scene.wallet(2), 400); assert.equal(scene.session.sp(2), 400);
    } finally { scene.session.dispose(); }
});

// 실제 송신 뒤 입력 지갑을 한 SP 경계로 바꾸고 현재 수신의 거절/정상 완공을 확인한다.
for (const amount of [799, 800, 801]) {
    test(`AI 업그레이드 수신 경계: 현재 예산${amount}과 실제 비용800`, () => {
        const scene = aiProductionScene();
        try {
            scene.setWallet(1200); scene.queueUpgrade(); scene.session.manageAiFactories(2); assert.equal(scene.requests.length, 1);
            scene.setWallet(amount); scene.session.setSp(2, amount); scene.flushRequests();
            if (amount < 800) {
                assert.equal(scene.wallet(2), amount); assert.equal(scene.session.sp(2), amount); assert.equal(scene.core.processes.findEvent(scene.workshop, 3), null); assert.equal(scene.brains.get(2).getUint32(0x320, true), 1);
            } else {
                assert.equal(scene.wallet(2), amount - 800); scene.step(700); assert.equal(scene.core.pool.slot(scene.workshop)[11] >>> 5, 1); assert.equal(scene.wallet(2), amount - 800); assert.equal(scene.session.sp(2), amount - 800);
            }
        } finally { scene.session.dispose(); }
    });
}

test('AI 업그레이드 현재 비용: 배치 TYPE 사본과 달라도 실제58h 로딩 비용을 비교한다', () => {
    const scene = aiProductionScene(), type = scene.core.types[85], cost = type.cost;
    try {
        type.cost = 1300; scene.setWallet(1200); scene.queueUpgrade(); scene.session.manageAiFactories(2);
        assert.equal(scene.requests.length, 1); scene.flushRequests(); assert.equal(scene.wallet(2), 400, '실제58h 로딩 비용800만 차감');
        scene.step(700); assert.equal(scene.wallet(2), 400); assert.equal(scene.core.pool.slot(scene.workshop)[11] >>> 5, 1);
    } finally { type.cost = cost; scene.session.dispose(); }
});

test('AI 업그레이드 중복 수신: 진행 중 같은58h는 이중 차감/중복 예약하지 않는다', () => {
    const scene = aiProductionScene();
    try {
        scene.setWallet(2000); scene.session.setSp(2, 2000); scene.queueUpgrade(); scene.session.manageAiFactories(2);
        const packet = scene.requests[0].packet.slice(); scene.flushRequests(); const pool = scene.core.pool.bytes().slice(), size = scene.core.kernel.size;
        scene.session.receiveFixedConstructionPacket(0x00453d70, 2, packet);
        assert.equal(scene.wallet(2), 1200); assert.deepEqual(scene.core.pool.bytes(), pool); assert.equal(scene.core.kernel.size, size);
        scene.step(700); assert.equal(scene.wallet(2), 1200); assert.equal(scene.core.pool.slot(scene.workshop)[11] >>> 5, 1);
    } finally { scene.session.dispose(); }
});

// 고정1199 관문 없이 실제 비용800만 본다(cpppj 1577, 2026-12-26 WB-CP1577-03).
for (const amount of [799, 800, 801]) {
    test(`AI 업그레이드 시작 경계: 예산${amount}과 실제 비용800`, () => {
        const scene = aiProductionScene(), body = scene.brains.get(2);
        try {
            scene.setWallet(amount); scene.queueUpgrade(); scene.session.manageAiFactories(2);
            assert.equal(scene.requests.length, amount < 800 ? 0 : 1);
            assert.equal(body.getUint32(0x320, true), amount < 800 ? 1 : 0, '부족하면 대기열을 남긴다');
        } finally { scene.session.dispose(); }
    });
}

// 완료 때 추가로 빠지던 경로다. 표시 SP를 지갑에 맞추는 일은 같은 지갑을 다시 바꾸지 않는다(cpppj 1577, 2026-12-26 WB-CP1577-01).
test('AI 자금: 로컬 AI의 표시 SP 맞춤은 지갑을 다시 차감하지 않는다', () => {
    const scene = aiProductionScene();
    try {
        scene.addAi(1);
        // 지갑이 표시 SP보다 적은 경우와 많은 경우를 모두 본다.
        for (const [wallet, shown] of [[700, 1700], [2500, 300]]) {
            scene.setWallet(wallet, 1); scene.session.setSp(1, shown); scene.session.prepareAi(1);
            assert.equal(scene.wallet(1), wallet); assert.equal(scene.session.sp(1), wallet);
        }
    } finally { scene.session.dispose(); }
});
