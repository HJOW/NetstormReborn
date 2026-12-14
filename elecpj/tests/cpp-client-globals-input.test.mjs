// 같은 실제 세 창의 Session·장기 전역이 단일 MCP 응답으로 묶였는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';

// 독립 E2247 실제 실행만 읽으며 이전 실행의 입력/전역을 합치지 않는다.
const folder = fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2247', import.meta.url));

test('새 실제 여섯 관측의99캐시·255분류·SP전체는 같은 Session 요청에 속한다', () => {
    const input = readCppLanSocketInput(folder); // 모든 압축/원문/결합 해시와 입력 경계를 검사한다.
    assert.equal(input.manifest.clientGlobals, true);
    assert.deepEqual(input.clients.map(client => [Number(client.snapshots.begin.dump.rows.get('frame')[1]), Number(client.snapshots.settled.dump.rows.get('frame')[1])]), [[1600, 2140], [865, 1449], [209, 802]]);
    assert.deepEqual(input.clients.map(client => client.socketTable.rows.length), [4604, 3054, 1635]);
    assert.deepEqual(input.clients.map(client => client.crtClock.calls), [33, 77, 50]);
    // 각 Client가 실제로 유지한 같은99캐시와 분류를 확인하며 SP는 실제 진행으로 달라져야 한다.
    for (const client of input.clients) {
        const begin = client.clientGlobals.begin.data, settled = client.clientGlobals.settled.data; // 독립 두 시점의 전체 정수 배열이다.
        assert.equal(begin.terrainVariants.length, 100); assert.equal(begin.terrainVariants[0], 1);
        assert.deepEqual(begin.terrainVariants, settled.terrainVariants);
        assert.deepEqual(begin.terrainClassified, settled.terrainClassified); assert.equal(begin.terrainClassified.length, 255);
        assert.equal(begin.spPools.length, 288); assert.notDeepEqual(begin.spPools, settled.spPools);
        assert.deepEqual(settled.spPermutation, Array.from({ length: 32 }, (_, index) => index));
        assert.equal(client.stateAllocation.calls, 1); assert.equal(client.startup.snapshot.verifiedUnchangedOnExit, true);
    }
    assert.notDeepEqual(input.clients[0].clientGlobals.begin.data.terrainVariants, input.clients[1].clientGlobals.begin.data.terrainVariants);
    assert.ok(readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2238', import.meta.url))).clients.every(client => client.clientGlobals === null));
});

test('전역 선언 누락·다른 응답 결합·원문 해시 손상은 출처 오류로 거부한다', () => {
    const temporary = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-client-globals-')); // 자기 임시 복사본만 변조한다.
    try {
        fs.cpSync(folder, temporary, { recursive: true });
        const manifestPath = path.join(temporary, 'manifest.json'), original = fs.readFileSync(manifestPath, 'utf8'); // 원문 fixture는 보존한다.
        const change = update => { const manifest = JSON.parse(original); update(manifest); fs.writeFileSync(manifestPath, JSON.stringify(manifest)); }; // 독립 오류마다 정상 manifest에서 시작한다.
        change(manifest => { manifest.clientGlobals = false; });
        assert.throws(() => readCppLanSocketInput(temporary), /전역 선언/u);
        change(manifest => { manifest.clientGlobalsRequests.host.begin.sha256 = manifest.clientGlobalsRequests.peer.begin.sha256; });
        assert.throws(() => readCppLanSocketInput(temporary), /동일 MCP 응답/u);
        change(manifest => { manifest.files['host.begin.globals.tsv.gz'] = '0'.repeat(64); });
        assert.throws(() => readCppLanSocketInput(temporary), /파일 해시/u);
    } finally { fs.rmSync(temporary, { recursive: true, force: true }); }
});
