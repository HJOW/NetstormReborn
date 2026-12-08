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
