// 실제 Client별 전투 지형 생성기와 호출 시각의 난수·프레임을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gunzipSync } from 'node:zlib';

// 관측한 풀 전체를 해시로 검증하고 원본 슬롯을 반환한다.
function readRows(client) {
    const hash = createHash('sha256'), key = Buffer.alloc(4), rows = new Map(); let previous = 0;
    // 저장된 SID와 50바이트를 실제 순서대로 읽는다.
    for (const [sid, hex] of client.rows) { assert.ok(sid > previous); assert.match(hex, /^[0-9a-f]{100}$/u); key.writeUInt32LE(sid); const raw = Buffer.from(hex, 'hex'); hash.update(key); hash.update(raw); rows.set(sid, raw); previous = sid; }
    assert.equal(hash.digest('hex'), client.digest); return rows;
}

test('같은 캐시의 전투 생성 중 한 영역은 첫 게임 난수 상태가 한 번 차이 난다', () => {
    // 두 독립 실행의 같은 시드 Client 쌍과 해당 지역을 따로 확인한다.
    for (const [version, regions, frameDifferences] of [[26, [0, 62, 63, 64], [0, 0, 50, 0]], [22, [0, 67, 68, 69], [0, 0, 49, 0]]]) {
        const file = new URL(`./fixtures/three-battle-terrain-e2039-node${version}.json.gz`, import.meta.url);
        const sample = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8')); assert.deepEqual(sample.unassignedGenerations, []);
        assert.equal(sample.clients.length, 3); sample.clients.forEach(readRows);
        const left = sample.clients[1], right = sample.clients[2];
        assert.equal(left.terrainInit.randomTrace.crt.value, right.terrainInit.randomTrace.crt.value);
        assert.deepEqual(left.finalTerrain.variants, right.finalTerrain.variants);
        // 각 Client의 실제 생성기 호출은 독립 인스턴스와 고유 지역으로 보존된다.
        for (const client of sample.clients) {
            assert.equal(client.terrainGenerations.length, 5);
            // Client의 지형 생성마다 난수 호출과 프레임 관측이 온전한지 확인한다.
            for (const generation of client.terrainGenerations) {
                assert.ok(generation.randomCalls > 0 && generation.frames.length > 0); assert.equal(generation.frames[0].beforeGame, null);
                assert.ok(generation.frames.slice(1).every(row => Number.isInteger(row.beforeGame) && Number.isInteger(row.afterGame)));
            }
        }
        // 같은 전투 영역의 실제 좌표와 프레임 결과를 순서대로 비교한다.
        for (const [index, region] of regions.entries()) {
            const a = left.terrainGenerations.find(value => value.region === region), b = right.terrainGenerations.find(value => value.region === region);
            assert.ok(a && b); assert.deepEqual(a.bounds, b.bounds); assert.equal(a.frames.length, b.frames.length);
            let different = 0;
            // 다른 Client의 좌표가 빠졌으면 프레임 일치로 간주하지 않는다.
            for (let at = 0; at < a.frames.length; at++) { assert.deepEqual([a.frames[at].x, a.frames[at].y], [b.frames[at].x, b.frames[at].y]); if (a.frames[at].frame !== b.frames[at].frame) different++; }
            assert.equal(different, frameDifferences[index]);
            if (index === 2) assert.equal((Math.imul(a.initial.gameRandom, 0x10003) + 3) >>> 0, b.initial.gameRandom);
            else assert.equal(a.initial.gameRandom, b.initial.gameRandom);
        }
    }
});
