// 두 실제 세 Client의 최초 지형 캐시와 예측 슬롯 프레임을 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gunzipSync } from 'node:zlib';
import { CrtRandom } from '../../webpj/www/core/random.js';
import { threeTerrainCacheInput } from '../tools/three-terrain-cache-input.mjs';

// 저장된 전체 풀의 순서·자유 비트·원래 SHA-256을 검사한다.
function rows(client) {
    const hash = createHash('sha256'), key = Buffer.alloc(4), result = new Map(); let previous = 0;
    // SID와 50바이트를 관측한 순서로 모두 해시에 넣는다.
    for (const [sid, hex] of client.rows) {
        assert.ok(Number.isInteger(sid) && sid > previous); assert.match(hex, /^[0-9a-f]{100}$/u);
        const raw = Buffer.from(hex, 'hex'); assert.equal(raw[11] & 1, 0);
        key.writeUInt32LE(sid); hash.update(key); hash.update(raw); result.set(sid, raw); previous = sid;
    }
    assert.equal(hash.digest('hex'), client.digest); return result;
}

test('첫 지형 캐시는 실제 CRT 상태에서 99회 생성되고 예측 프레임 차이와 함께 관측된다', () => {
    // 두 독립 세 Client 관측의 고정 결과를 각각 확인한다.
    for (const [version, expectedCaches, expectedFrames] of [[26, [0, 99, 99], [200, 4287, 4282]], [22, [99, 99, 0], [3731, 3734, 85]]]) {
        const file = new URL(`./fixtures/three-terrain-e2033-node${version}.json.gz`, import.meta.url);
        const capture = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8')); assert.equal(capture.clients.length, 3);
        const maps = capture.clients.map(rows);
        // 실제 생성 전 CRT 상태와 생성 직후 99개 값·상태를 대조한다.
        for (const client of capture.clients) {
            const { before, after } = client.terrainInit; assert.equal(before.variants, null); assert.equal(after.variants.length, 99);
            const random = new CrtRandom(before.crtRandom), values = [];
            // 원본의 직전 mod 4 조정도 관측 순서대로 적용한다.
            for (let index = 0; index < 99; index++) { let value = random.next(); if (index && values[index - 1] % 4 === value % 4) value++; values.push(value); }
            assert.deepEqual(values, after.variants); assert.equal(random.state, after.crtRandom); assert.deepEqual(client.finalTerrain.variants, after.variants);
        }
        // 같은 실행 안의 세 쌍만 비교하며 다른 실행의 맵을 합치지 않는다.
        for (const [index, [left, right]] of [[0, [0, 1]], [1, [0, 2]], [2, [1, 2]]]) {
            const a = capture.clients[left], b = capture.clients[right], aa = maps[left], bb = maps[right];
            assert.equal(a.finalTerrain.variants.filter((value, at) => value !== b.finalTerrain.variants[at]).length, expectedCaches[index]);
            assert.equal([...aa.keys()].filter(sid => sid >= a.predictableFirst).length, [...bb.keys()].filter(sid => sid >= b.predictableFirst).length);
            let frameDifferences = 0;
            // 같은 예측 SID의 타입·좌표를 먼저 확인하고 프레임 DWORD만 별도 집계한다.
            for (const [sid, first] of aa) {
                if (sid < a.predictableFirst) continue;
                const second = bb.get(sid); assert.ok(second); assert.equal(first[10], second[10]); assert.deepEqual(first.subarray(14, 22), second.subarray(14, 22));
                if (first.readUInt32LE(36) !== second.readUInt32LE(36)) { assert.ok([97, 102, 121].includes(first[10])); frameDifferences++; }
            }
            assert.equal(frameDifferences, expectedFrames[index]);
        }
    }
});

test('실제 C++ FrameAt의 99캐시와 CRT 종료 상태는 여섯 실제 입력에서 같다', () => {
    const expected = threeTerrainCacheInput().map(row => [row.sample, row.owner, row.crt, row.afterCrt, ...row.variants].join('\t'));
    const cpp = fs.readFileSync(new URL('./fixtures/three-terrain-cache-cpp-e2034.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u);
    assert.equal(expected.length, 6); assert.deepEqual(cpp, expected);
});
