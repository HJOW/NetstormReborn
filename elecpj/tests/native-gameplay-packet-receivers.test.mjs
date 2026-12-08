// 공개 CPP26F/26행·관찰기/대여와 실제 NoWorld Client의 같은 현재 전역을 비교한다. 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';
import { SocketPacketDispatch } from '../src/network/socket-packet-dispatch.js';
import { installNativeGameplayPacketReceivers, bindNativeGameplayPacketReceiver } from '../src/network/native-gameplay-packet-receivers.js';

// 초안 관측은 명시 경로가 있을 때만 사용하고 기본 검사는 Git의 고정 자료만 읽는다.
const file = process.env.NETSTORM_NATIVE_GAMEPLAY_FIXTURE ?? new URL('./fixtures/native-gameplay-receivers-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(file instanceof URL ? new URL(file.href + '.json') : file + '.json', 'utf8'));
// URL의 부속 파일은 파일 URI의 뒤에 확장자를 붙여 같은 위치에서 읽는다.
const rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n').map(line => line.split('\t')), selected = kind => rows.filter(row => row[0] === kind), text = hex => hex === '-' ? '' : Buffer.from(hex, 'hex').toString('utf8');
// 등록/직접 호출은 OS dispatch hook을 선택하지 않아야 한다.
function dispatch() { const unused = () => assert.fail('선택하지 않은 소켓/시각/기록'); return new SocketPacketDispatch({ now: unused, record: unused, terminate: unused, close: unused, release: unused }); }
// CPP와 같은 독립 기존32h만 설치한다. 이 단위에서는 전역32h의 실제 본문을 대신하지 않는다. Native 장기 장치가 있는 장면을 쓰고 typed 저장소에서는 설치를 거부한다. (2026-12-09 WB04-E1840)
function setup(t) {
    const s = multiplayerFortScene(t, { nativeClientDevices: true }), client = s.network.client(), table = dispatch(); t.after(() => s.finish());
    table.observe(0x32, () => {}); table.version(0x32, 1, 0); table.requireLength(0x32, 32); table.registerCanonicalDirect(0x32, 0x0044dc20, () => assert.fail('별도32h 호출')); const previous = table.snapshotReceiver(0x32); installNativeGameplayPacketReceivers(client, table); return { ...s, client, table, previous };
}

test('CPP Native Gameplay의26행과 기존32h·같은 F 대여가 NoWorld Client에서 일치한다', async t => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows); const s = setup(t), { table } = s;
    assert.equal(table.snapshotReceiver(0x32), s.previous); assert.equal(Number(selected('preserve')[0][1]), 1);
    // 실제 CPP 출력의 type/진입값/길이·버전·두 observer 종류와 같은 F 정체성을 비교한다.
    for (const [, ...values] of selected('row')) { const [type, entry, length, version, mismatch, observer, packetObserver, retained] = values.map(Number), row = table.registration(type), fixed = table.snapshotReceiver(type); assert.deepEqual([fixed.nativeEntry, row.length, row.version, row.mismatch, Number(Boolean(row.observer)), Number(Boolean(row.packetObserver))], [entry, length, version, mismatch, observer, packetObserver]); bindNativeGameplayPacketReceiver(table, type); assert.equal(table.snapshotReceiver(type), fixed); assert.equal(retained, 1); }
    assert.equal(s.app._campaignWorld, null);
});

test('CPP Native Gameplay의 NoWorld 실패는 packet/연결을 읽기 전에 같은 실제 현재 Runtime을 요구한다', async t => {
    const s = setup(t), before = s.app._clientPlayers.records().slice();
    // 설치된 실제26F를 NULL 연결/빈 payload로 직접 호출한다.
    for (const [, type, error] of selected('noWorld')) assert.throws(() => s.table.invokeDirect(Number(type), 1, null, new Uint8Array()), { message: text(error) });
    assert.deepEqual(s.app._clientPlayers.records(), before);
});

test('CPP Native Gameplay의 NULL·빈·다섯 mutable observer 전체 결과가 같다', async t => {
    const s = setup(t), storage = s.client.surfaceStorage(), previous = storage.assertDisplay; let packet, trace, mode;
    storage.assertDisplay = (expression, file, line) => { trace += expression + ':' + file + ':' + line + ';'; if (mode === 'mutate') { packet.set([2, 0, 0, 0], 4); packet[8] = packet[13] = 2; packet[14] = 0; } if (mode === 'throw') throw new Error('observer stop'); }; // 현재 바이트 재조회와 첫 예외를 실제 등록에서 관측한다.
    try {
        // CPP와 같은 독립 입력을26개 실제 observer에 전달한다.
        for (const [, type, name, error, expectedTrace, expectedPacket] of selected('observer')) { mode = name; packet = new Uint8Array(mode === 'short' ? 0 : 32).fill(0xa5); trace = ''; if (packet.length) { packet.set([3, 0, 0, 0], 4); packet[8] = packet[13] = 3; packet[14] = 0; if (['sentinel', 'mutate', 'throw'].includes(mode)) { packet.fill(255, 4, 8); packet[8] = packet[13] = packet[14] = 255; } } let failure = ''; try { s.table.registration(Number(type)).notifyObserver(packet, mode === 'receive' ? 0 : 1); } catch (cause) { failure = cause instanceof RangeError ? 'range' : cause.message; } assert.equal(failure, text(error), type + name); assert.equal(trace, text(expectedTrace), type + name); assert.equal(Buffer.from(packet).toString('hex') || '-', expectedPacket, type + name); }
    } finally { storage.assertDisplay = previous; }
});

test('CPP Native Gameplay의 실제 setter 파손과 미지 종류를 같은 대여 위치에서 거부한다', async t => {
    const s = setup(t), { table, client } = s;
    // 실제 공개 setter만 바꾸고 각 사례 전에 같은 장기 기본표를 설치한다.
    for (const [, name, error] of selected('reject')) { installNativeGameplayPacketReceivers(client, table); if (name === 'version') table.version(0x7a, 2, 0); if (name === 'policy') table.version(0x7a, 1, 8); if (name === 'length') table.requireLength(0x7a, 1); if (name === 'observer') table.observe(0x7a, null); if (name === 'entry') table.registerCanonicalDirect(0x7a, 123, () => assert.fail('파손 F 호출')); if (name === 'missing') table.registerCanonical(0x7a, null); assert.throws(() => bindNativeGameplayPacketReceiver(table, name === 'unknown' ? 1 : 0x7a), { message: text(error) }); }
});

test('typed 저장소의 NoWorld Client에는 Native gameplay 수신기를 설치하지 않는다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: false }), client = s.network.client(), table = dispatch(); t.after(() => s.finish());
    assert.equal(client.surfaceStorage().usesNativeTransmissionDevices(), false);
    assert.throws(() => installNativeGameplayPacketReceivers(client, table), /Native gameplay의 실제 Client 소유자 미연결/u);
});
