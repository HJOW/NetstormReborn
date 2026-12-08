// 실제 Netstorm Client/전체 World와 전송 공장의 현재 owner·기록 순서·인계/기본 등록을 검사한다. 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { makeClientCampaignTransport } from '../src/network/client-campaign-transport.js';
import { NATIVE_LOGIN_RECEIVERS } from '../src/network/native-login-packet-receivers.js';
import { bindCompositeCampaignTransport } from '../../webpj/www/core/campaign-transport-services.js';
import { RawConnectionRegistry } from '../../webpj/www/core/raw-connection-registry.js';
import { MessageChannel } from 'node:worker_threads';
import { LanSocketPort } from '../src/network/lan-socket-port.js';
import { createRequire } from 'node:module';
// 실제 main 세션/OS listener를 사용하며 wrapper는 Node의 message 인자 형태만 맞춘다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { RootSocketDevice } = require('../main/root-socket-device.js');
// Electron main의 MessageEvent와 Node MessagePort event 인자 차이만 변환한다.
function mainPort(port) { const listeners = new Map(); return { on: (name, callback) => { const wrapped = name === 'message' ? data => callback({ data }) : callback; listeners.set(callback, wrapped); port.on(name, wrapped); }, off: (name, callback) => { port.off(name, listeners.get(callback)); listeners.delete(callback); }, start: () => port.start(), postMessage: value => port.postMessage(value), close: () => port.close() }; }
// 실제 OS/포트 응답만 기다리며 완료나 수신 결과를 대신 만들지 않는다.
async function until(check) { for (let at = 0; at < 3000; at++) { if (check()) return; await new Promise(resolve => setTimeout(resolve, 1)); } throw new Error('실제 전송 관측 기한 초과'); }
// 제품 메뉴의 같은 Connect0/State6과 이름 큐로 실제 일반 Fort/World를 준비한다. 게임 성공/Ready 상태는 쓰지 않는다. options는 Native 설치 검사용으로 장면에 그대로 전달한다. (2026-12-09 WB04-E1840)
async function scene(t, options = {}) {
    const s = multiplayerFortScene(t, options), app = s.app; app._gameData.set('lastMultiplayerFort', 'TransportFactory'); app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력 부모'), app); s.poll(); acceptPlayerName(app, 'TransportOwner');
    const { port1, port2 } = new MessageChannel(), channel = new LanSocketPort(port2), hostSession = new LanSocketSession(mainPort(port1)), listener = new RootSocketDevice(); assert.equal(await listener.listen(0), true);
    return { ...s, client: s.network.client(), world: app._campaignWorld, clock: app._gameClock, channel, hostSession, listener, peers: [] };
}
// CPP처럼 실제 Client의 Node/Source shutdown 뒤에 전체 coordinator의 최종 OS 반납을 기다린다.
async function finish(s, wires) { try { await s.finish(); } finally { for (const wire of new Set(wires)) await wire.dispose(); for (const peer of [...s.peers, s.listener]) { peer.close(); await peer.waitClosed(); } s.channel.dispose(); await s.hostSession.dispose(); } } // 실제 같은 객체의 중복 인계와 자기 OS 장치만 반납한다.

test('실제 Client/World 공장은 세 장기 owner와 같은 기록/현재 시계·실행 장부/지연을 보유하고 기본 표를 먼저 설치한다', async t => {
    const s = await scene(t, { nativeClientDevices: true }), wires = []; try {
        const before = s.app._clientConnections.cleanup().transceivers.slice(), state = s.app._clientLocal.blocks().map(block => block.slice()), players = s.app._clientPlayers.records().slice(), wire = makeClientCampaignTransport(s.client, 'LanClient', s.world, s.clock, s.channel); wires.push(wire);
        assert.equal(wire.globalsLifetime.players, s.app._clientPlayers); assert.equal(wire.globalsLifetime.game, s.app._clientGameplay); assert.equal(wire.globalsLifetime.clock, s.clock); assert.equal(wire.registry, s.app._clientConnections); assert.ok(wire.sharedNetwork().tcp);
        const hooks = wire.dispatch.hooks; assert.equal(hooks.execution, s.app._clientConnections.executionLedger());
        let reads = 0; const wall = s.clock.wallSeconds; s.clock.wallSeconds = function () { reads++; return wall.call(this); }; try { const frozen = { ...s.clock.time() }; assert.equal(Number.isInteger(hooks.now()), true); assert.equal(reads, 1); assert.deepEqual(s.clock.time(), frozen); } finally { s.clock.wallSeconds = wall; }
        assert.equal(wire.dispatch.registration(0x42).canonicalReceive.nativeEntry, 0x004437f0); assert.equal(wire.dispatch.registration(0x32).canonicalReceive.nativeEntry, 0x0044dc20); assert.equal(typeof wire.dispatch.registration(0x7b).packetObserver, 'function');
        const ended = wire.dispatch.snapshotReceiver(2), technology = wire.dispatch.snapshotReceiver(0x69), fixed = new Map(NATIVE_LOGIN_RECEIVERS.map(([type]) => [type, wire.dispatch.snapshotReceiver(type)])), devices = bindCompositeCampaignTransport(wire, s.world);
        try {
            assert.equal(wire.dispatch.snapshotReceiver(2), ended); assert.equal(wire.dispatch.snapshotReceiver(0x69), technology);
            // 실제 공장 기본표의 동일 F를 이번 Session에 대여하고 미연결 metadata는 즉시 거부한다.
            for (const [type, entry, length] of NATIVE_LOGIN_RECEIVERS) { assert.equal(fixed.get(type).nativeEntry, entry); assert.equal(wire.dispatch.registration(type).length, length); devices.bindLoginPacketReceiver(type); assert.equal(wire.dispatch.snapshotReceiver(type), fixed.get(type)); }
            wire.dispatch.requireLength(0x67, 3); assert.throws(() => devices.bindLoginPacketReceiver(0x67), /고정F\/metadata 불일치/u); wire.dispatch.requireLength(0x67, 0xffff); devices.bindLoginPacketReceiver(0x67);
        } finally { devices.detachSession(); }
        // 대여를 반납해도 같은 장기 기본 F가 복원된다.
        for (const [type] of NATIVE_LOGIN_RECEIVERS) assert.equal(wire.dispatch.snapshotReceiver(type), fixed.get(type));
        assert.deepEqual(s.app._clientConnections.cleanup().transceivers, before); assert.deepEqual(s.app._clientPlayers.records(), players); assert.deepEqual(s.app._clientLocal.blocks(), state);
    } finally { await finish(s, wires); }
});

test('같은 실제 기록 FILE의 방향0이 현재 전체 Session보다 먼저 실행되고 기록 예외가 후속 Session을 막는다', async t => {
    const s = await scene(t, { nativeClientDevices: true }), wires = [], events = [], record = s.network.packetRecord(), session = s.world.session(), write = record.write, receive = session.recordConnectionPacket; let reject = false;
    try {
        record.write = function (outgoing, ...args) { events.push(outgoing ? 'send' : 'record'); if (reject) throw new Error('실제 기록 경계 실패'); return write.call(this, outgoing, ...args); };
        session.recordConnectionPacket = function (...args) { events.push('session'); return receive.apply(this, args); };
        s.app._clientConnections.closeAll(); s.app._clientConnections.closePending(); const wire = makeClientCampaignTransport(s.client, 'LanClient', s.world, s.clock, s.channel); wires.push(wire); const localAddress = s.listener.localAddress(), port = localAddress[2] << 8 | localAddress[3], address = Uint8Array.of(2, 0, port >>> 8, port & 255, 127, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0); assert.equal(await wire.connect(address, port), true); // 상태 교체의 연결 정리와 실제 loopback 접속 입력을 사용하며 App 최종 shutdown은 실행하지 않는다.
        let peer; await until(() => { const accepted = s.listener.accept(); if (accepted.result === 1) { peer = accepted.device; s.peers.push(peer); return true; } return false; }); wire.poll(); events.length = 0;
        const node = wire.connection(9), packet = Uint8Array.of(1, 0x42, 12, 0, 0, 0, 0, 0, 0, 0, 0, 0); assert.equal(peer.send(packet), packet.length); await until(() => { wire.poll(); return events.length >= 2; }); assert.deepEqual(events, ['record', 'session']); events.length = 0;
        assert.equal(wire.send(9, packet), true); wire.flush(); await until(() => { wire.flush(); return events.length > 0; }); assert.deepEqual(events, ['send']); events.length = 0; assert.equal(node.execution.ledger, s.app._clientConnections.executionLedger());
        reject = true; assert.throws(() => wire.dispatch.hooks.record(node, packet, packet.length), /실제 기록 경계 실패/u); assert.deepEqual(events, ['record']);
    } finally { record.write = write; session.recordConnectionPacket = receive; await finish(s, wires); }
});

test('현재 coordinator 재인계는 같은 노드/표·Source와 실제 owner를 유지하고 기존 TCP의 MOD 정책을 덮지 않는다', async t => {
    const s = await scene(t, { nativeClientDevices: true }), wires = []; try {
        const registry = s.app._clientConnections, original = registry.node(registry.cleanup().transceivers[9]), source = registry.packetSources().resolve(original); assert.ok(source.network.editor);
        const first = makeClientCampaignTransport(s.client, 'LanClient', s.world, s.clock, s.channel, { network: source.network }); wires.push(first);
        const own = first.connection(9), network = first.sharedNetwork(), table = first.dispatch.registrations, before = registry.cleanup().transceivers.slice(); assert.equal(own, original); assert.equal(first.registry.packetSources().resolve(own).device, first);
        const next = makeClientCampaignTransport(s.client, 'LanHost', s.world, s.clock, s.channel, { network, modAdmission: { invalid: '기존 coordinator에서는 새 정책을 해석하지 않는다' } }); wires.push(next);
        assert.equal(next, first); assert.equal(next.dispatch.registrations, table); assert.equal(next.role, 'LanHost'); assert.equal(next.sharedNetwork().tcp, network.tcp); assert.equal(next.globalsLifetime.clock, s.clock); assert.deepEqual(s.app._clientConnections.cleanup().transceivers, before); assert.equal(next.connection(9), own); assert.equal(next.registry.packetSources().resolve(own).device, next); assert.equal(next.metaSource(), null);
        const other = new RawConnectionRegistry(); assert.throws(() => makeClientCampaignTransport({ ...s.client, connectionGlobals: () => other }, 'LanHost', s.world, s.clock, s.channel, { network: next.sharedNetwork() }), /owner 불일치/u);
    } finally { await finish(s, wires); }
});

test('잘못된 판본/World Player/시계와 새 TCP MOD 정책은 Source 공개 전에 거부한다', async t => {
    const s = await scene(t, { nativeClientDevices: true }), wires = []; try {
        assert.throws(() => makeClientCampaignTransport({ ...s.client, edition: 'cd1072' }, 'InternalMission', s.world, s.clock, null), /수명 계약/u);
        assert.throws(() => makeClientCampaignTransport(s.client, 'InternalMission', { session: () => ({ playerRecords: () => s.app._clientPlayers.records().slice() }) }, s.clock, null), /수명 계약/u);
        assert.throws(() => makeClientCampaignTransport(s.client, 'InternalMission', s.world, {}, null), /실제 Client 시계/u);
        assert.throws(() => makeClientCampaignTransport(s.client, 'LanHost', s.world, s.clock, s.channel, { modAdmission: {} }), /offer/u);
        const wire = makeClientCampaignTransport(s.client, 'InternalMission', s.world, s.clock, s.channel); wires.push(wire); const registry = s.app._clientConnections, node = registry.node(registry.cleanup().transceivers[9]), resolved = wire.registry.packetSources().resolve(node); assert.ok(resolved); assert.notEqual(resolved.device, wire); assert.equal(resolved.device.client, node);
    } finally { await finish(s, wires); }
});

test('typed 저장소의 제품 전송은 Native 대여 장치를 합성하지 않고 typed 기본표만 둔다', async t => {
    const s = await scene(t), wires = []; try {
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), false);
        const wire = makeClientCampaignTransport(s.client, 'LanClient', s.world, s.clock, s.channel); wires.push(wire);
        assert.equal(typeof wire.bindLoginPacketReceiver, 'undefined');
        assert.equal(typeof wire.bindGameplayPacketReceiver, 'undefined');
        assert.equal(wire.dispatch.registration(0x42).canonicalReceive.nativeEntry, 0x004437f0);
        assert.equal(wire.dispatch.registration(0x32).canonicalReceive.nativeEntry, 0x0044dc20);
    } finally { await finish(s, wires); }
});
