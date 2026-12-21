// 실제58h 수신·같은 지갑·Kernel 완료를 함께 실행해 업그레이드 이중 청구를 막는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { aiProductionScene } from './ai-production-budget-support.mjs';
import { writeFactoryResearchCommand } from '../www/core/raw-factory-research.js';

// 실제 원문 송신기와 같은16BYTE 입력을 현재 Session의 실제 고정58h 본문으로 넘긴다.
function receiveUpgrade(scene) {
    const packet = new Uint8Array(16);
    writeFactoryResearchCommand(scene.workshop, 0, scene.core.processState.now + 15, packet); packet[7] = 1;
    scene.session.receiveFixedConstructionPacket(0x00453d70, 2, packet);
    assert.ok(scene.core.processes.findEvent(scene.workshop, 3));
}
// 원래 event3의 정상 완료와 실제 레벨·생존·대기 제거를 확인한다.
function finishUpgrade(scene, level) {
    scene.step(700);
    assert.equal(scene.core.pool.slot(scene.workshop)[11] & 3, 0);
    assert.equal(scene.core.pool.slot(scene.workshop)[11] >>> 5, level);
    assert.equal(scene.core.processes.findEvent(scene.workshop, 3), null);
    assert.equal(scene.core.processes.findEvent(scene.workshop, 4), null);
}

// 정확한 비용·여유1·기존 자동 관문의 최소1200을 각각 독립 실제 장면에서 확인한다.
for (const amount of [800, 801, 1200]) {
    test(`AI 워크샾 자금: 예산${amount}의 비용800은 수신 때 한 번만 지불한다`, () => {
        const scene = aiProductionScene();
        try {
            assert.equal(scene.core.types[85].cost, 800); scene.setWallet(amount); scene.session.setSp(2, amount);
            receiveUpgrade(scene); assert.equal(scene.wallet(2), amount - 800); assert.equal(scene.session.sp(2), amount - 800);
            finishUpgrade(scene, 1); assert.equal(scene.wallet(2), amount - 800); assert.equal(scene.session.sp(2), amount - 800); assert.equal(scene.session.sp(1), 777);
            const body = scene.brains.get(2); assert.ok(body.getInt32(0x314, true) > 0, '완료 시설이 실제 생산 목록으로 돌아간다');
        } finally { scene.session.dispose(); }
    });
}

test('AI 워크샾 자금: 업그레이드 대기 중 유닛 비용을 써도 완료 재청구가 없다', () => {
    const scene = aiProductionScene();
    try {
        scene.setWallet(1200); scene.session.setSp(2, 1200); receiveUpgrade(scene);
        scene.stock(71); const at = scene.point(71); assert.equal(scene.session.deployAi(2, 71, at.x, at.y, 0, 0), true); assert.equal(scene.wallet(2), 200);
        finishUpgrade(scene, 1); assert.equal(scene.wallet(2), 200); assert.equal(scene.session.sp(2), 200);
        scene.advance(); assert.equal(scene.wallet(2), 200);
    } finally { scene.session.dispose(); }
});

test('AI 워크샾 자금: 두 차례 정상 완료는 각각 현재 비용 한 번만 지불한다', () => {
    const scene = aiProductionScene();
    try {
        scene.setWallet(1600); scene.session.setSp(2, 1600); receiveUpgrade(scene); finishUpgrade(scene, 1); assert.equal(scene.wallet(2), 800);
        receiveUpgrade(scene); finishUpgrade(scene, 2); assert.equal(scene.wallet(2), 0); assert.equal(scene.session.sp(2), 0);
    } finally { scene.session.dispose(); }
});

test('AI 워크샾 자금: 수신 뒤 TYPE 비용 변화는 이미 지불한 완료를 재청구하지 않는다', () => {
    const scene = aiProductionScene(), type = scene.core.types[85], cost = type.cost;
    try {
        scene.setWallet(1200); scene.session.setSp(2, 1200); receiveUpgrade(scene); type.cost = 1000;
        finishUpgrade(scene, 1); assert.equal(scene.wallet(2), 400); assert.equal(scene.session.sp(2), 400);
    } finally { type.cost = cost; scene.session.dispose(); }
});
