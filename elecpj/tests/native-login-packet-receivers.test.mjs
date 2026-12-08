// 공개 CPP14F/15행·관찰기/대여와 실제 NoWorld Client의 같은 현재 전역을 비교한다. 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';
import { SocketPacketDispatch } from '../src/network/socket-packet-dispatch.js';
import { installNativeLoginPacketReceivers, bindNativeLoginPacketReceiver } from '../src/network/native-login-packet-receivers.js';
import { observeMissionClientPacket } from '../../webpj/www/core/raw-mission-client-packets.js';
// 초안 관측은 명시 경로가 있을 때만 사용하고 기본 검사는 Git의 고정 자료만 읽는다.
const file = process.env.NETSTORM_NATIVE_LOGIN_FIXTURE ?? new URL('./fixtures/native-login-receivers-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(file instanceof URL ? new URL(file.href + '.json') : file + '.json', 'utf8'));
// URL의 부속 파일은 파일 URI의 뒤에 확장자를 붙여 같은 위치에서 읽는다.
const rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n').map(line => line.split('\t')), selected = kind => rows.filter(row => row[0] === kind), text = hex => hex === '-' ? '' : Buffer.from(hex, 'hex').toString('utf8');
// 등록/직접 호출은 OS dispatch hook을 선택하지 않아야 한다.
function dispatch() { const unused = () => assert.fail('선택하지 않은 소켓/시각/기록'); return new SocketPacketDispatch({ now: unused, record: unused, terminate: unused, close: unused, release: unused }); }
// CPP와 같은 독립 기존67h만 설치한다. 이 단위에서는 전역67h의 실제 본문을 대신하지 않는다. Native 장기 장치가 있는 장면을 쓰고 typed 저장소에서는 설치를 거부한다. (2026-12-09 WB04-E1840)
function setup(t) {
    const s = multiplayerFortScene(t, { nativeClientDevices: true }), client = s.network.client(), table = dispatch(); t.after(() => s.finish());
    table.observePacket(0x67, (packet, sending) => observeMissionClientPacket(0x67, packet, sending)); table.version(0x67, 1, 0); table.requireLength(0x67, 0xffff); table.registerCanonicalDirect(0x67, 0x004b4900, () => assert.fail('별도67h 호출')); const previous = table.snapshotReceiver(0x67); installNativeLoginPacketReceivers(client, table); return { ...s, client, table, previous };
}

test('CPP Native Login의15행과 기존67h·같은 F 대여가 NoWorld Client에서 일치한다', async t => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows); const s = setup(t), { table } = s;
    assert.equal(table.snapshotReceiver(0x67), s.previous); assert.equal(Number(selected('preserve')[0][1]), 1);
    // 실제 CPP 출력의 type/진입값/길이·버전·두 observer 종류와 같은 F 정체성을 비교한다.
    for (const [, ...values] of selected('row')) { const [type, entry, length, version, mismatch, observer, packetObserver, retained] = values.map(Number), row = table.registration(type), fixed = table.snapshotReceiver(type); assert.deepEqual([fixed.nativeEntry, row.length, row.version, row.mismatch, Number(Boolean(row.observer)), Number(Boolean(row.packetObserver))], [entry, length, version, mismatch, observer, packetObserver]); bindNativeLoginPacketReceiver(table, type); assert.equal(table.snapshotReceiver(type), fixed); assert.equal(retained, 1); }
    assert.equal(s.app._campaignWorld, null);
});

test('CPP Native Login의 NoWorld 실패는 packet/연결을 읽기 전에 같은 실제 현재 Runtime을 요구한다', async t => {
    const s = setup(t), before = s.app._clientPlayers.records().slice();
    // 설치된 실제12F를 NULL 연결/빈 payload로 직접 호출한다.
    for (const [, type, error] of selected('noWorld')) assert.throws(() => s.table.invokeDirect(Number(type), 1, null, new Uint8Array()), { message: text(error) });
    assert.deepEqual(s.app._clientPlayers.records(), before);
});

test('CPP27h observer의 진단/변경/예외·방향·WORD 감김과 전체 BYTE가 같다', async t => {
    const s = setup(t); let packet, trace, mode; const storage = s.client.surfaceStorage(), previous = storage.assertDisplay;
    storage.assertDisplay = (expression, file, line) => { trace += expression + ':' + file + ':' + line + ';'; if (mode === 'mutate') { packet[12] = 4; packet[13] = 10; packet[14] = packet[15] = packet[16] = 0; } if (mode === 'throw') throw new Error('observer stop'); };
    try {
        // 같은 독립 입력을 실제 등록의 observer에 전달하고 원문 전체 결과를 비교한다.
        for (const [, name, error, expectedTrace, expectedPacket] of selected('observer')) { mode = name; packet = new Uint8Array(mode === 'short' ? 13 : 23).fill(0xa5); trace = ''; if (packet.length >= 17) packet.set([3, 0x44, 0x33, 0x22, 0x11], 12); if (['sentinel', 'mutate', 'throw'].includes(mode)) packet.fill(255, 12, 17); if (mode === 'wrap') packet.set([254, 255, 255], 12); let failure = ''; try { s.table.registration(0x27).notifyObserver(packet, mode === 'receive' ? 0 : 1); } catch (cause) { failure = cause instanceof RangeError ? 'range' : cause.message; } assert.equal(failure, text(error), name); assert.equal(trace, text(expectedTrace), name); assert.equal(Buffer.from(packet).toString('hex'), expectedPacket, name); }
    } finally { storage.assertDisplay = previous; }
});

test('CPP52h는 현재 Player9 전체에서 해당 flags 비트만 쓰며 Session/packet이 필요 없다', async t => {
    const s = setup(t), players = s.app._clientPlayers.records();
    // 실제 장기 Player 물리의 전체 입력/출력을 CPP의 세 sender와 비교한다.
    for (const [, sender, expected] of selected('leave')) { for (let at = 0; at < players.length; at += 1) players[at] = (at * 7 + 3) & 255; s.table.invokeDirect(0x52, Number(sender), null, new Uint8Array()); assert.equal(Buffer.from(players).toString('hex'), expected); }
});

test('CPP Native Login은 실제 setter로 파손한 F/metadata·미지 종류의 대여를 거부한다', async t => {
    const s = setup(t), { table, client } = s;
    // 각 거부는 실제 공개 setter만 사용하며 다른 행을 수정하지 않는다.
    for (const [, name, error] of selected('reject')) { installNativeLoginPacketReceivers(client, table); if (name === 'version') table.version(0x27, 2, 0); if (name === 'policy') table.version(0x27, 1, 8); if (name === 'length') table.requireLength(0x27, 1); if (name === 'observer') table.observe(0x27, null); if (name === 'entry') table.registerCanonicalDirect(0x27, 123, () => assert.fail('파손 F 호출')); if (name === 'missing') table.registerCanonical(0x27, null); assert.throws(() => bindNativeLoginPacketReceiver(table, name === 'unknown' ? 1 : 0x27), { message: text(error) }); }
});

test('실제64h의 NoWorld UI 실패도 선행 활동 두 표 쓰기를 보존하고 미션 억제는 UI를 읽지 않는다', async t => {
    const s = setup(t), client = { ...s.client, menu: () => null }, table = dispatch(), app = s.app; installNativeLoginPacketReceivers(client, table); app._gameClock.captureFrame(); const frame = client.frameNumber(), start = Math.trunc(client.wallSeconds()) >>> 0;
    const missionPost = app._clientGameplay.world.missionPost; app._clientGameplay.world.missionPost = false; // 두 모드의 독립 수신 입력이며 World/Ready 성공을 만들지 않는다.
    try { assert.throws(() => table.invokeDirect(0x64, 3, null, new Uint8Array()), /활동 안내/u); const end = Math.trunc(client.wallSeconds()) >>> 0, tables = app._clientConnectionActivity.tables(); assert.equal(tables.frames[3], frame); assert.ok(tables.wallSeconds[3] >= start && tables.wallSeconds[3] <= end); app._clientGameplay.world.missionPost = true; table.invokeDirect(0x64, 4, null, new Uint8Array()); assert.equal(tables.frames[4], frame); } finally { app._clientGameplay.world.missionPost = missionPost; }
});

test('typed 저장소의 NoWorld Client에는 Native Login 수신기를 설치하지 않는다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: false }), client = s.network.client(), table = dispatch(); t.after(() => s.finish());
    assert.equal(client.surfaceStorage().usesNativeTransmissionDevices(), false);
    assert.throws(() => installNativeLoginPacketReceivers(client, table), /Native Login의 실제 Client owner 미연결/u);
});
