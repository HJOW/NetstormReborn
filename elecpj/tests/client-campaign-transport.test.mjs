// 실제 Netstorm Client/전체 World와 전송 공장의 현재 owner·기록 순서·인계/기본 등록을 검사한다. 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { makeClientCampaignTransport } from '../src/network/client-campaign-transport.js';
import { NATIVE_LOGIN_RECEIVERS } from '../src/network/native-login-packet-receivers.js';
import { NATIVE_CARRIER_RECEIVERS } from '../src/network/native-carrier-packet-receivers.js';
import { ModLanBattle, makeModLanBattleForRequest } from '../src/network/mod-lan-battle.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { MOD_API_VERSION } from '../../webpj/www/modding/mod-api.js';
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
// 실제 TCP 상대에서 정확히 n바이트를 모아 돌려준다. 부족·오류는 관측 기한 안에 드러난다. (2026-12-09 WB04-E1841)
async function receiveExactly(peer, n) {
    const out = new Uint8Array(n); let used = 0;
    await until(() => { const got = peer.receive(out.subarray(used)); if (got < 0) throw new Error('실제 TCP 수신 오류'); used += got; return used === n; });
    return out;
}
// 실제 TCP 상대에서 집합 프레임 하나를 받아 안쪽 패킷만 돌려준다. 클라이언트 연결은 항상 집합 전송이다. (2026-12-09 WB04-E1841)
async function receiveBatchInner(peer) {
    const head = await receiveExactly(peer, 4);
    assert.equal(head[0], 255); assert.equal(head[1], 4);
    const total = head[2] | (head[3] << 8);
    const rest = await receiveExactly(peer, total - 4);
    const frame = new Uint8Array(total); frame.set(head); frame.set(rest, 4);
    return frame.subarray(4);
}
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
        assert.equal(wire.dispatch.registration(0x42).canonicalReceive.nativeEntry, 0x004437f0); assert.equal(wire.dispatch.registration(0x32).canonicalReceive.nativeEntry, 0x0044dc20); assert.equal(typeof wire.dispatch.registration(0x7b).packetObserver, 'function'); assert.equal(wire.dispatch.snapshotReceiver(0x20).nativeEntry,0x004b4710);assert.equal(wire.dispatch.snapshotReceiver(0x23).nativeEntry,0x004b4640);assert.equal(wire.dispatch.registration(0x23).length,20);assert.equal(wire.dispatch.snapshotReceiver(0x22).nativeEntry,0x004b4820);assert.equal(wire.dispatch.registration(0x22).length,17);assert.equal(wire.dispatch.snapshotReceiver(0x25).nativeEntry,0x004b47e0);assert.equal(wire.dispatch.registration(0x25).length,8);assert.equal(wire.dispatch.snapshotReceiver(0x71).nativeEntry,0x004b49c0);assert.equal(wire.dispatch.registration(0x71).length,0xffff);assert.equal(wire.dispatch.snapshotReceiver(0x88).nativeEntry,0x004b4680);assert.equal(wire.dispatch.registration(0x88).length,98);assert.equal(wire.dispatch.registration(0x88).version,1);assert.equal(wire.dispatch.snapshotReceiver(0x21).nativeEntry,0x004b46d0);assert.equal(typeof wire.dispatch.registration(0x21).packetObserver,'function');assert.equal(typeof wire.dispatch.registration(0x20).packetObserver,'function');assert.equal(wire.dispatch.snapshotReceiver(0x26).nativeEntry,0x004b45a0);assert.equal(typeof wire.dispatch.registration(0x26).packetObserver,'function');
        const ended = wire.dispatch.snapshotReceiver(2), technology = wire.dispatch.snapshotReceiver(0x69), fixed = new Map(NATIVE_LOGIN_RECEIVERS.map(([type]) => [type, wire.dispatch.snapshotReceiver(type)])), devices = bindCompositeCampaignTransport(wire, s.world);
        try {
            assert.equal(wire.dispatch.snapshotReceiver(2), ended); assert.equal(wire.dispatch.snapshotReceiver(0x69), technology);
            // 실제 공장 기본표의 동일 F를 이번 Session에 대여하고 미연결 metadata는 즉시 거부한다.
            for (const [type, entry, length] of NATIVE_LOGIN_RECEIVERS) { assert.equal(fixed.get(type).nativeEntry, entry); assert.equal(wire.dispatch.registration(type).length, length); devices.bindLoginPacketReceiver(type); assert.equal(wire.dispatch.snapshotReceiver(type), fixed.get(type)); }
            wire.dispatch.requireLength(0x67, 3); assert.throws(() => devices.bindLoginPacketReceiver(0x67), /고정F\/metadata 불일치/u); wire.dispatch.requireLength(0x67, 0xffff); devices.bindLoginPacketReceiver(0x67);
            // 같은 LAN 공장과 Front 서비스가 Native Carrier 고정 F를 실제로 대여한다.
            for (const [type, entry] of NATIVE_CARRIER_RECEIVERS) {
                const fixedCarrier = wire.dispatch.snapshotReceiver(type); assert.equal(fixedCarrier.nativeEntry, entry);
                devices.bindCarrierPacketReceiver(type); assert.equal(wire.dispatch.snapshotReceiver(type), fixedCarrier);
            }
            const session = s.world.session(), participation = session.participation(), request = participation.receiveAllianceRequest, packet = Uint8Array.of(1, 0x40, 6, 0, 1, 2); let delivered = 0;
            // LAN 공장의 실제 고정 F가 현재 Session을 pin하고 동일 패킷을 전달한다.
            participation.receiveAllianceRequest = value => { assert.equal(value, packet); assert.equal(s.app._clientGameplay.runtimeCallActive(session), true); delivered += 1; };
            try { wire.dispatch.snapshotReceiver(0x77).invoke(7, null, packet); } finally { participation.receiveAllianceRequest = request; }
            assert.equal(delivered, 1); assert.equal(s.app._clientGameplay.runtimeCallActive(session), false);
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
        s.world.isLive = () => false; wire.dispatch.hooks.record(node, packet, packet.length); delete s.world.isLive; assert.deepEqual(events, ['record']); events.length = 0; // 반납한 World는 건너뛰고 기록만 남긴다. (2026-12-28 E3043)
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
    const s = await scene(t, { nativeClientDevices: false }), wires = []; try {
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), false);
        const wire = makeClientCampaignTransport(s.client, 'LanClient', s.world, s.clock, s.channel); wires.push(wire);
        assert.equal(typeof wire.bindLoginPacketReceiver, 'undefined');
        assert.equal(typeof wire.bindGameplayPacketReceiver, 'undefined');
        assert.equal(wire.dispatch.registration(0x42).canonicalReceive.nativeEntry, 0x004437f0);
        assert.equal(wire.dispatch.registration(0x32).canonicalReceive.nativeEntry, 0x0044dc20);
    } finally { await finish(s, wires); }
});

test('실제 루프백 TCP에서 상대 7Ah는 4바이트 fallback이 아닌 CPP 선언 길이를 받는다', async t => {
    const s = await scene(t, { nativeClientDevices: true }), wires = []; try {
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), true);
        s.app._clientConnections.closeAll(); s.app._clientConnections.closePending();
        const wire = makeClientCampaignTransport(s.client, 'LanClient', s.world, s.clock, s.channel); wires.push(wire);
        // 송신 분배기는 Native 고정 F·가변 길이를 설치했다.
        assert.equal(wire.dispatch.registration(0x7a).length, 0xffff);
        assert.equal(wire.dispatch.snapshotReceiver(0x7a).nativeEntry, 0x00434080);
        const localAddress = s.listener.localAddress(), port = localAddress[2] << 8 | localAddress[3], address = Uint8Array.of(2, 0, port >>> 8, port & 255, 127, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0); assert.equal(await wire.connect(address, port), true);
        let peer; await until(() => { const accepted = s.listener.accept(); if (accepted.result === 1) { peer = accepted.device; s.peers.push(peer); return true; } return false; }); wire.poll();
        // 7Ah 선언 WORD는 writer가 남긴 4바이트 fallback 그대로 둔다.
        const count = 5, payload = Uint8Array.from({ length: count }, (_, index) => (index * 7 + 3) & 255);
        const fallbackPacket = () => { const packet = new Uint8Array(9 + count); packet[0] = 1; packet[1] = 0x7a; packet[2] = 4; packet[3] = 0; packet[8] = count; packet.set(payload, 9); return packet; };
        // 읽기 전용 송신은 observer를 실행하지 않아 4바이트만 간다.
        assert.equal(wire.send(9, fallbackPacket()), true); wire.flush();
        assert.deepEqual([...await receiveBatchInner(peer)], [1, 0x7a, 4, 0]);
        // mutable 송신은 관찰기가 CPP 길이(데이터+9)를 확정해 전체가 간다.
        assert.equal(wire.sendMutable(9, fallbackPacket()), true); wire.flush();
        const full = await receiveBatchInner(peer);
        assert.equal(full.length, 9 + count);
        assert.equal(full[1], 0x7a); assert.equal(full[2] | (full[3] << 8), 9 + count); assert.equal(full[8], count);
        assert.deepEqual([...full.subarray(9)], [...payload]);
        assert.equal(wire.dispatch.validate(full), true);
    } finally { await finish(s, wires); }
});

test('실제 루프백 TCP에서 Login 0x27 선언 길이는 CPP 관찰기 길이를 따른다', async t => {
    const s = await scene(t, { nativeClientDevices: true }), wires = []; try {
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), true);
        s.app._clientConnections.closeAll(); s.app._clientConnections.closePending();
        const wire = makeClientCampaignTransport(s.client, 'LanClient', s.world, s.clock, s.channel); wires.push(wire);
        assert.equal(wire.dispatch.registration(0x27).length, 0xffff);
        assert.equal(wire.dispatch.snapshotReceiver(0x27).nativeEntry, 0x004a7800);
        const localAddress = s.listener.localAddress(), port = localAddress[2] << 8 | localAddress[3], address = Uint8Array.of(2, 0, port >>> 8, port & 255, 127, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 16, 0, 0, 0); assert.equal(await wire.connect(address, port), true);
        let peer; await until(() => { const accepted = s.listener.accept(); if (accepted.result === 1) { peer = accepted.device; s.peers.push(peer); return true; } return false; }); wire.poll();
        // 27h 선언 WORD는 fallback 4 그대로 두며 이름 2·파일 5바이트 관측 입력만 둔다.
        const loginPacket = () => { const packet = new Uint8Array(32); packet[0] = 1; packet[1] = 0x27; packet[2] = 4; packet[3] = 0; packet[12] = 2; packet[13] = 5; packet[14] = 0; return packet; };
        // 읽기 전용 송신은 4바이트 fallback만 간다.
        assert.equal(wire.send(9, loginPacket()), true); wire.flush();
        assert.deepEqual([...await receiveBatchInner(peer)], [1, 0x27, 4, 0]);
        // mutable 송신은 관찰기가 이름+파일+17의 CPP 길이를 확정한다.
        assert.equal(wire.sendMutable(9, loginPacket()), true); wire.flush();
        const full = await receiveBatchInner(peer);
        assert.equal(full.length, 2 + 5 + 17);
        assert.equal(full[1], 0x27); assert.equal(full[2] | (full[3] << 8), 2 + 5 + 17);
        assert.equal(wire.dispatch.validate(full), true);
    } finally { await finish(s, wires); }
});

test('MOD 전투 정책은 실제 제품 전송의 입장 장치로 고정된다', async t => {
    const s = await scene(t, { nativeClientDevices: true }), wires = []; try {
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), true);
        const manifest = { id: 'probe', version: '1.0.0', apiVersion: MOD_API_VERSION };
        const normalized = JSON.stringify({ manifest });
        const frozen = freezeModLanSnapshot([{ succeeded: true, package: JSON.parse(normalized), normalized }], { api: 'peer', math: 'peer' });
        const battle = makeModLanBattleForRequest({ mods: frozen, battleId: 77, host: true }, { randomState: () => 1234 });
        assert.ok(battle instanceof ModLanBattle);
        assert.equal(battle.seed(), 1234);
        const policy = battle.policy();
        assert.equal(typeof policy.offer, 'function');
        const wire = makeClientCampaignTransport(s.client, 'LanClient', s.world, s.clock, s.channel, { modAdmission: policy }); wires.push(wire);
        assert.equal(wire.dispatch.snapshotReceiver(0x7a).nativeEntry, 0x00434080);
    } finally { await finish(s, wires); }
});
