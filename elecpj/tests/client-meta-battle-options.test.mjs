import '../../webpj/tests/nan-exact.mjs';
// CPP 실제 Client67h의 전체 옵션·TYPE·CS·부분 실패와 독립 JS 실제 Client 결과를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gunzipSync } from 'node:zlib';
import { clientMetaBattleOptionsCase } from './client-meta-battle-options-support.mjs';
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';
import { installClientMetaBattleOptionsReceiver } from '../src/network/client-meta-battle-options.js';
import { installNativeLoginPacketReceivers, bindNativeLoginPacketReceiver } from '../src/network/native-login-packet-receivers.js';
import { SocketPacketDispatch } from '../src/network/socket-packet-dispatch.js';
import { observeMissionClientPacket } from '../../webpj/www/core/raw-mission-client-packets.js';
// 초안 관측은 명시 경로에서만 읽고 기본은 Git 고정 자료다.
const file = process.env.NETSTORM_CLIENT_OPTIONS_FIXTURE ?? new URL('./fixtures/client-meta-battle-options-cpp-20261206.tsv.gz', import.meta.url), packed = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(file instanceof URL ? new URL(file.href + '.json') : file + '.json', 'utf8')), bytes = gunzipSync(packed), rows = bytes.toString('utf8').trimEnd().split('\n').map(row => row.split('\t')), sha = value => createHash('sha256').update(value).digest('hex'), text = hex => hex === '-' ? '' : Buffer.from(hex, 'hex').toString('utf8');
test('CPP Client67h 관측32사례의 압축/전체 BYTE 해시를 보존한다', () => { assert.equal(rows.length, metadata.cases); assert.equal(rows.length, 32); assert.equal(bytes.length, metadata.rawBytes); assert.equal(sha(packed), metadata.sha256); assert.equal(sha(bytes), metadata.rawSha256); });
// 각 행의 모든 실제 원문 효과를 독립 장면에서 비교한다.
for (const [kind, name, error, trace, options, range, squared, refund, costs, challenge, packet] of rows) test('CPP Client67h 현재 전역/부분 효과: ' + name, async t => {
    assert.equal(kind, 'case'); assert.deepEqual(await clientMetaBattleOptionsCase(t, name), { error: text(error), trace: text(trace), options, range: Number(range), squared: Number(squared), refund: Number(refund), costs, challenge, packet });
});

test('Client67h는 공통 observer 정체성과 Native 대여를 보존하고 Session 없이 현재 전역에 배송한다', async t => {
    const unused = () => assert.fail('선택하지 않은 dispatch 장치'), hooks = { now: unused, record: unused, terminate: unused, close: unused, release: unused };
    const s = multiplayerFortScene(t, { nativeClientDevices: true }), client = s.network.client(), game = client.gameplayGlobals(), table = new SocketPacketDispatch(hooks), observer = (packet, sending) => observeMissionClientPacket(0x67, packet, sending);
    try {
        table.observePacket(0x67, observer); installClientMetaBattleOptionsReceiver(client, table); const fixed = table.snapshotReceiver(0x67);
        installNativeLoginPacketReceivers(client, table); bindNativeLoginPacketReceiver(table, 0x67); assert.equal(table.snapshotReceiver(0x67), fixed); assert.equal(table.registration(0x67).packetObserver, observer); assert.equal(fixed.nativeEntry, 0x004b4900);
        const options = game.battleOptionsOwner(); options[4] = 1; options[0x10] = 2; options[0xf] = 4;
        fixed.invoke(0x1234, null, Uint8Array.of(1, 0x27, 7, 0, 1, 0, 0)); assert.equal(game.gameAux().refundPercent, 100); assert.equal(client.surfaceStorage().types[game.gameAux().geyserType].cost, 3000); assert.equal(s.app._campaignWorld, null);
        options[0x10] = 0; options[0xf] = 5; fixed.invoke(9, null, Uint8Array.of(1, 0x67, 7, 0, 1, 0, 0)); assert.equal(game.gameAux().refundPercent, 150); assert.equal(client.surfaceStorage().types[game.gameAux().geyserType].cost, 1000);
        const bare = new SocketPacketDispatch(hooks); installClientMetaBattleOptionsReceiver(client, bare); assert.equal(Boolean(bare.registration(0x67).observer || bare.registration(0x67).packetObserver), false); // 원문 installer는 NULL observer를 합성하지 않는다.
    } finally { await s.finish(); }
});

// 실제 Native Client가 같은 현재 Guide·설정·TYPE를 사용해 단독 미션 용량만 바꾸는지 검사한다.
test('Native67h 난이도 간헐천: 현재 Guide·해금·데모·Test Battle과 TYPE 적용', async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), client = scene.network.client(), app = scene.app, game = client.gameplayGlobals(); // 실제 제품 Client 어댑터다.
    const previous = app._clientGuide, runtime = { gate: { demo: 0 }, mode64: 0 }; // 수신 전 현재 Guide의 정확한 읽기 계약이다.
    try {
        app._clientGuide = { current: () => ({ script: { name: 'TheWarBegins' }, runtime }) }; game.world.missionPost = true;
        const unused = () => assert.fail('미선택 분배 장치'); // 이 시험은 직접 수신만 선택한다.
        const dispatch = new SocketPacketDispatch({ now: unused, record: unused, terminate: unused, close: unused, release: unused }); installClientMetaBattleOptionsReceiver(client, dispatch); // 실제 등록된67h로 전달한다.
        const receiver = dispatch.snapshotReceiver(0x67), options = game.battleOptionsOwner(); options[0x10] = 2; // 기본3000 선택이다.
        const packet = Uint8Array.of(1, 0x67, 7, 0, 1, 0, 0), capacity = () => client.surfaceStorage().types[game.gameAux().geyserType].cost; // 현재 TYPE 비용을 읽는다.
        // 양끝은 해금 전 보통이며 높은 단계는2000이다.
        for (const [level, unlocked, expected] of [[1, 0, 3000], [2, 0, 3000], [3, 0, 2000], [4, 0, 3000], [5, 0, 3000], [4, 1, 4000], [5, 1, 2000]]) {
            app._gameData.setInt('difficulty', level); app._gameData.setInt('difficultyVeryEasyUnlocked', unlocked); app._gameData.setInt('difficultyVeryHardUnlocked', unlocked);
            receiver.invoke(9, null, packet); assert.equal(capacity(), expected);
        }
        runtime.gate.demo = 1; receiver.invoke(9, null, packet); assert.equal(capacity(), 3000);
        runtime.gate.demo = 0; runtime.mode64 = 1; receiver.invoke(9, null, packet); assert.equal(capacity(), 3000);
        runtime.mode64 = 0; game.world.editor = 1; receiver.invoke(9, null, packet); assert.equal(capacity(), 3000);
        game.world.editor = 0; game.world.missionPost = false; receiver.invoke(9, null, packet); assert.equal(capacity(), 3000);
        game.world.missionPost = true; options[0x10] = 3; receiver.invoke(9, null, packet); assert.equal(capacity(), 5000);
    } finally { app._clientGuide = previous; await scene.finish(); }
});
