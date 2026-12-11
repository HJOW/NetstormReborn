// 실제 제품 Session의 Carrier 고정 코드값과 현재 동맹 본문을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { NATIVE_CARRIER_RECEIVERS } from '../src/network/native-carrier-packet-receivers.js';
import { RawPacketDispatch } from '../../webpj/www/core/raw-packet-dispatch.js';

test('실제 Session은 고정 Carrier 코드로 동맹 본문을 선택하고 현재 draw 전역을 전달한다', async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), app = scene.app;
    try {
        app._gameData.set('lastMultiplayerFort', 'CarrierFixed'); app._runScriptCommand({ name: 'Connect', argument: '0' });
        app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력 부모'), app); scene.poll(); acceptPlayerName(app, 'CarrierOwner');
        const world = app._campaignWorld, session = world.session(), participation = session.participation(), calls = [];
        const ids = app._clientConnections.cleanup().transceivers, node = app._clientConnections.node(ids[9]);
        const wire = app._clientConnections.packetSources().resolve(node)?.device; assert.ok(wire); const dispatch = wire.dispatch;
        // 실제 Fort Session의 각 등록은 같은 고정 주소·메타데이터·관찰기를 유지한다.
        for (const [type, entry, length, observer] of NATIVE_CARRIER_RECEIVERS) {
            const row = dispatch.registration(type); assert.equal(dispatch.snapshotReceiver(type).nativeEntry, entry);
            assert.deepEqual([row.version, row.mismatch, row.length, Boolean(row.observer), Boolean(row.packetObserver)], [1, 0, length, observer === 'empty', observer !== 'empty']);
        }
        const fixed = dispatch.snapshotReceiver(0x77), binder = wire.bindCarrierPacketReceiver;
        const unused = () => assert.fail('다른 등록표 효과');
        const foreign = new RawPacketDispatch({ now: unused, record: unused, terminate: unused, close: unused, release: unused });
        assert.throws(() => session.registerCarrierCommandPrefix(foreign), /같은 Client 전송\/등록표 불일치/);
        assert.equal(foreign.snapshotReceiver(0x77), null); assert.equal(dispatch.snapshotReceiver(0x77), fixed);
        wire.bindCarrierPacketReceiver = undefined;
        assert.throws(() => session.registerCarrierCommandPrefix(dispatch), /Native Carrier의 실제 Client 기본 수신기 미설치/);
        assert.equal(dispatch.snapshotReceiver(0x77), fixed); wire.bindCarrierPacketReceiver = binder;
        const row = dispatch.registration(0x77), length = row.length; row.length = 5;
        assert.throws(() => session.registerCarrierCommandPrefix(dispatch), /고정F\/metadata 불일치/);
        assert.equal(dispatch.snapshotReceiver(0x77), fixed); row.length = length;
        const request = participation.receiveAllianceRequest, broken = participation.receiveBrokenAlliance, draw = participation.receiveDraw;
        // 실제 동맹 객체가 선택한 본문과 전달된 현재 참조만 기록한다.
        participation.receiveAllianceRequest = (packet, hooks) => calls.push(['request', packet, hooks, app._clientGameplay.runtimeCallActive(session)]);
        participation.receiveBrokenAlliance = (packet, hooks) => calls.push(['broken', packet, hooks]);
        participation.receiveDraw = (packet, deadline, hooks) => { deadline.value = 123; calls.push(['draw', packet, hooks]); };
        const packet = Uint8Array.of(1, 0x40, 6, 0, 1, 2);
        try {
            session.receiveFixedCarrierPacket(0x0048f7f0, 7, packet); session.receiveFixedCarrierPacket(0x0048f8f0, 8, packet); session.receiveFixedCarrierPacket(0x004900e0, 9, packet);
            fixed.invoke(10, null, packet); assert.equal(calls.at(-1)[3], true); assert.equal(app._clientGameplay.runtimeCallActive(session), false);
            assert.deepEqual(calls.map(row => row[0]), ['request', 'broken', 'draw', 'request']);
            // 세 본문이 패킷의 메시지 바이트 대신 저장한 고정 주소를 사용한다.
            for (const [, value, hooks] of calls) { assert.equal(value, packet); assert.equal(typeof hooks.broadcast, 'function'); }
            assert.equal(app._clientGameplay.gameAux().scheduledDrawDeadline, 123);
            assert.throws(() => session.receiveFixedCarrierPacket(0x12345678, 0, packet), /알 수 없는 Native F/);
        } finally { participation.receiveAllianceRequest = request; participation.receiveBrokenAlliance = broken; participation.receiveDraw = draw; }
        world.dispose(); app._campaignWorld = null; assert.throws(() => session.receiveFixedCarrierPacket(0x0048f7f0, 0, packet), /반납/);
        assert.equal(dispatch.snapshotReceiver(0x77), fixed); assert.throws(() => fixed.invoke(0, null, packet), /미연결/);
    } finally { await scene.finish(); }
});
