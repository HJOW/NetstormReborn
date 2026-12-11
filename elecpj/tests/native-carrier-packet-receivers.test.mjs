// 원본 Carrier 15행의 고정 진입값·관찰기·현재 Runtime 대여를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createRuntimePin } from '../../webpj/www/core/runtime-pin.js';
import { SocketPacketDispatch } from '../src/network/socket-packet-dispatch.js';
import { NATIVE_CARRIER_RECEIVERS, installNativeCarrierPacketReceivers, bindNativeCarrierPacketReceiver } from '../src/network/native-carrier-packet-receivers.js';
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';

// OS와 소켓 없이 실제 패킷 등록 표를 생성한다.
function table() { const unused = () => assert.fail('선택하지 않은 실제 장치'); return new SocketPacketDispatch({ now: unused, record: unused, terminate: unused, close: unused, release: unused }); }
// CPP 원천의 15개 진입값·길이·관찰기를 직접 읽는다.
function cppRows() {
    const text = fs.readFileSync(new URL('../../cpppj/src/client/NativeCarrierPacketReceivers.cpp', import.meta.url), 'utf8');
    return [...text.matchAll(/\{(0x[\da-f]+),(0x[\da-f]+)U,(0x[\da-f]+|\d+),ObserverKind::(\w+)\}/gu)].map(row => [Number(row[1]), Number(row[2]), Number(row[3]), row[4].toLowerCase()]);
}

test('CPP Carrier 15행은 같은 고정 F·메타데이터를 설치하고 다른 슬롯을 보존한다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: true }); t.after(() => s.finish());
    const dispatch = table(), rows = cppRows(); assert.equal(rows.length, 15); assert.deepEqual(NATIVE_CARRIER_RECEIVERS, rows);
    dispatch.registerCanonicalDirect(0x70, 123, () => {}); const unrelated = dispatch.snapshotReceiver(0x70);
    installNativeCarrierPacketReceivers(s.network.client(), dispatch);
    // 각 원본 행의 고정 주소·버전·길이·관찰기를 검사하고 동일 F를 대여한다.
    for (const [type, entry, length, observer] of rows) {
        const row = dispatch.registration(type), fixed = dispatch.snapshotReceiver(type);
        assert.deepEqual([fixed.nativeEntry, row.version, row.mismatch, row.length, Boolean(row.observer), Boolean(row.packetObserver)], [entry, 1, 0, length, observer === 'empty', observer !== 'empty']);
        bindNativeCarrierPacketReceiver(dispatch, type); assert.equal(dispatch.snapshotReceiver(type), fixed);
    }
    assert.equal(dispatch.snapshotReceiver(0x70), unrelated); assert.equal(s.app._campaignWorld, null);
});

test('실제 NoWorld Client는 15개 F에서 패킷보다 현재 Session을 먼저 요구한다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: true }); t.after(() => s.finish());
    const dispatch = table(), client = s.network.client(); installNativeCarrierPacketReceivers(client, dispatch);
    let message; try { client.gameplayGlobals().requireSession(); } catch (error) { message = error.message; } assert.ok(message);
    // 모든 고정 수신기가 같은 현재 Session 부재를 먼저 보고한다.
    for (const [type] of cppRows()) assert.throws(() => dispatch.snapshotReceiver(type).invoke(7, null, new Uint8Array()), { message });
});

test('저장된 Carrier F는 현재 Session과 불변 진입값을 선택하고 예외에도 pin을 반납한다', () => {
    const dispatch = table(), calls = [], failure = new Error('실제 Carrier 본문 실패'); let current, fail = false;
    // 서로 다른 Session의 실제 호출 순서와 전달 인자를 기록한다.
    const session = name => ({ receiveFixedCarrierPacket: (...args) => { calls.push([name, ...args]); if (fail) throw failure; } });
    const first = session('first'), second = session('second'); current = first;
    const game = { requireSession: () => current, pinCurrentRuntime: value => { assert.equal(value, current); calls.push(['pin', value]); return createRuntimePin(value, () => calls.push(['release', value])); } };
    const client = { gameplayGlobals: () => game, surfaceStorage: () => ({ usesNativeTransmissionDevices: () => true }) };
    installNativeCarrierPacketReceivers(client, dispatch); const fixed = dispatch.snapshotReceiver(0x40), packet = Uint8Array.of(1, 0x75, 4, 0);
    dispatch.registerCanonicalDirect(0x40, 99, () => assert.fail('현재 표 재분배')); current = second; fixed.invoke(123, null, packet);
    assert.deepEqual(calls[1], ['second', 0x00428570, 123, packet]); assert.deepEqual(calls[2], ['release', second]);
    fail = true; assert.throws(() => fixed.invoke(124, null, packet), error => error === failure); assert.deepEqual(calls.at(-1), ['release', second]);
});

test('세 가변 관찰기는 수신을 보존하고 송신 길이와 현재 진단을 적용한다', () => {
    const dispatch = table(), reports = [], client = { gameplayGlobals: () => ({}), surfaceStorage: () => ({ usesNativeTransmissionDevices: () => true, assertDisplay: (...args) => reports.push(args) }) };
    installNativeCarrierPacketReceivers(client, dispatch);
    // 세 관찰기가 수신 데이터를 보존하고 각각의 원본 길이를 기록하는지 검사한다.
    for (const [type, offset, count, length] of [[0x5f, 6, 2, 14], [0x7d, 16, 3, 28], [0x75, 16, 4, 28]]) {
        const packet = new Uint8Array(64); packet[offset] = count; const before = packet.slice(), observer = dispatch.registration(type).packetObserver;
        observer(packet, false); assert.deepEqual(packet, before); observer(packet, true); assert.equal(packet[2] | packet[3] << 8, length);
    }
    const effect = new Uint8Array(64); effect.fill(255, 6, 10); dispatch.registration(0x5f).packetObserver(effect, true);
    const meltdown = new Uint8Array(64); meltdown.fill(255, 16, 20); dispatch.registration(0x75).packetObserver(meltdown, true);
    assert.deepEqual(reports, [['count != (int)-1', '\\Ns\\O\\_p_packets.cpp', 0x96b], ['count != (int)-1', '\\Ns\\O\\_p_packets.cpp', 0xb23]]);
    const timer = new Uint8Array(64); timer[16] = timer[17] = 255; assert.throws(() => dispatch.registration(0x7d).packetObserver(timer, true), /진단/);
});

// 진단이 count를 바꾼 경우 반환 뒤 같은 버퍼의 현재 값을 다시 읽는다.
test('Carrier 가변 관찰기는 진단 복귀 뒤 변경된 count를 사용한다', () => {
    const dispatch = table(), effect = new Uint8Array(64), meltdown = new Uint8Array(64);
    effect.fill(255, 6, 10); meltdown.fill(255, 16, 20);
    const client = { gameplayGlobals: () => ({}), surfaceStorage: () => ({ usesNativeTransmissionDevices: () => true,
        assertDisplay: (_expression, _file, line) => { if (line === 0x96b) { effect.fill(0, 6, 10); effect[6] = 2; } else { meltdown.fill(0, 16, 20); meltdown[16] = 3; } } }) };
    installNativeCarrierPacketReceivers(client, dispatch); dispatch.registration(0x5f).packetObserver(effect, true); dispatch.registration(0x75).packetObserver(meltdown, true);
    assert.equal(effect[2] | effect[3] << 8, 14); assert.equal(meltdown[2] | meltdown[3] << 8, 26);
});

test('Native 설치와 대여는 잘못된 장치·F·메타데이터를 표 변경 전에 거부한다', () => {
    const dispatch = table(), bad = { gameplayGlobals: () => ({}), surfaceStorage: () => ({ usesNativeTransmissionDevices: () => false }) };
    assert.throws(() => installNativeCarrierPacketReceivers(bad, dispatch), /실제 Client 소유자/); assert.equal(dispatch.snapshotReceiver(0x40), null);
    const client = { gameplayGlobals: () => ({}), surfaceStorage: () => ({ usesNativeTransmissionDevices: () => true }) };
    // 네 메타데이터 오류를 각각 독립적인 설치 상태에서 검사한다.
    for (const mutate of [row => { row.version = 2; }, row => { row.mismatch = 1; }, row => { row.length = 9; }, row => { row.observer = null; }]) {
        installNativeCarrierPacketReceivers(client, dispatch); mutate(dispatch.registration(0x40)); assert.throws(() => bindNativeCarrierPacketReceiver(dispatch, 0x40), /불일치/);
    }
    installNativeCarrierPacketReceivers(client, dispatch); dispatch.registerCanonicalDirect(0x40, 123, () => {});
    assert.throws(() => bindNativeCarrierPacketReceiver(dispatch, 0x40), /불일치/); assert.throws(() => bindNativeCarrierPacketReceiver(dispatch, 0x10), /알 수 없는/);
});
