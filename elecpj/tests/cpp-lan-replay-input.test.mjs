// 동일 실행 자료의 결합과 다른 장면 혼입 거절을 검사한다. 게임 창과 네트워크는 사용하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { readCppLanReplayInput, replayInputHash } from '../tools/cpp-lan-replay-input.mjs';

// 실제 세 창 실행 한 번에서 나온 자료만 읽는다. (E2194)
const folder = fileURLToPath(new URL('./fixtures/cpp-lan-replay-e2196/', import.meta.url));

test('E2194 한 실행의 세 전체 장면·패킷·Fort·checkpoint를 손실 없이 결합한다', () => {
    const input = readCppLanReplayInput(folder);
    assert.deepEqual(input.clients.map(client => client.packets.length), [275, 116, 114]);
    assert.deepEqual(input.clients.map(client => client.snapshots.settled.dump.rows.get('frame')[1]), ['1805', '1075', '342']);
    assert.deepEqual(input.clients.map(client => client.begin.owner), [1, 2, 3]);
    assert.deepEqual(input.clients.map(client => client.begin.beginSeed), [0, 0, 0]);
    assert.deepEqual(input.clients.map(client => client.begin.battleSeed), [0, 0, 0]);
    assert.equal(input.frameScheduleAvailable, false);
    const other = readCppLanReplayInput(folder); input.clients[0].fort.fill(0);
    assert.notDeepEqual(input.clients[0].fort, other.clients[0].fort);
});

test('해시를 다시 선언해도 E2193의 다른 장면을 E2194 실행에 혼합하지 못한다', t => {
    const parent = path.resolve(os.tmpdir()), scratch = fs.mkdtempSync(path.join(parent, 'netstorm-replay-input-'));
    t.after(() => { assert.equal(path.dirname(scratch), parent); assert.ok(path.basename(scratch).startsWith('netstorm-replay-input-')); fs.rmSync(scratch, { recursive: true }); });
    fs.cpSync(folder, scratch, { recursive: true });
    const mixed = fs.readFileSync(new URL('./fixtures/cpp-lan-scene-e2193/host.session.tsv.gz', import.meta.url));
    fs.writeFileSync(path.join(scratch, 'host.settled.tsv.gz'), mixed);
    const file = path.join(scratch, 'manifest.json'), manifest = JSON.parse(fs.readFileSync(file, 'utf8'));
    manifest.files['host.settled.tsv.gz'] = replayInputHash(mixed); fs.writeFileSync(file, JSON.stringify(manifest));
    assert.throws(() => readCppLanReplayInput(scratch), /실행별 Session 불일치/u);
    fs.writeFileSync(path.join(scratch, 'host.settled.tsv.gz'), Buffer.from([0]));
    assert.throws(() => readCppLanReplayInput(scratch), /해시 불일치/u);
});

test('E2937 재접속 자료는 두 번 뜬 원격을 포함한 네 프로세스와 역할별 관측 시점을 결합한다', () => {
    // remote2는 참가자 3의 두 번째 프로세스이고 reconnected만 관측했다. CPP E2928 수집에서 포장한 자료다. (2026-12-22 EL-9-80)
    const input = readCppLanReplayInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2937', import.meta.url)));
    assert.deepEqual(input.clients.map(client => [client.role, client.owner, client.labels.join('+')]), [['host', 1, 'begin+settled+reconnected'], ['peer', 2, 'begin+settled+reconnected'], ['remote', 3, 'begin+settled'], ['remote2', 3, 'reconnected']]);
    // 각 역할이 선언한 시점의 전체 Session만 실려 있다.
    for (const client of input.clients) assert.deepEqual(Object.keys(client.snapshots), client.labels, client.role);
    assert.equal(input.clockTapeAvailable, true);
    assert.equal(input.frameScheduleAvailable, true);
});
