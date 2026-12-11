// 실제 제품 Session의 Carrier 고정 코드값과 현재 동맹 본문을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';

test('실제 Session은 고정 Carrier 코드로 동맹 본문을 선택하고 현재 draw 전역을 전달한다', async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), app = scene.app;
    try {
        app._gameData.set('lastMultiplayerFort', 'CarrierFixed'); app._runScriptCommand({ name: 'Connect', argument: '0' });
        app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력 부모'), app); scene.poll(); acceptPlayerName(app, 'CarrierOwner');
        const world = app._campaignWorld, session = world.session(), participation = session.participation(), calls = [];
        const request = participation.receiveAllianceRequest, broken = participation.receiveBrokenAlliance, draw = participation.receiveDraw;
        // 실제 동맹 객체가 선택한 본문과 전달된 현재 참조만 기록한다.
        participation.receiveAllianceRequest = (packet, hooks) => calls.push(['request', packet, hooks]);
        participation.receiveBrokenAlliance = (packet, hooks) => calls.push(['broken', packet, hooks]);
        participation.receiveDraw = (packet, deadline, hooks) => { deadline.value = 123; calls.push(['draw', packet, hooks]); };
        const packet = Uint8Array.of(1, 0x40, 6, 0, 1, 2);
        try {
            session.receiveFixedCarrierPacket(0x0048f7f0, 7, packet); session.receiveFixedCarrierPacket(0x0048f8f0, 8, packet); session.receiveFixedCarrierPacket(0x004900e0, 9, packet);
            assert.deepEqual(calls.map(row => row[0]), ['request', 'broken', 'draw']);
            // 세 본문이 패킷의 메시지 바이트 대신 저장한 고정 주소를 사용한다.
            for (const [, value, hooks] of calls) { assert.equal(value, packet); assert.equal(typeof hooks.broadcast, 'function'); }
            assert.equal(app._clientGameplay.gameAux().scheduledDrawDeadline, 123);
            assert.throws(() => session.receiveFixedCarrierPacket(0x12345678, 0, packet), /알 수 없는 Native F/);
        } finally { participation.receiveAllianceRequest = request; participation.receiveBrokenAlliance = broken; participation.receiveDraw = draw; }
        world.dispose(); app._campaignWorld = null; assert.throws(() => session.receiveFixedCarrierPacket(0x0048f7f0, 0, packet), /반납/);
    } finally { await scene.finish(); }
});
