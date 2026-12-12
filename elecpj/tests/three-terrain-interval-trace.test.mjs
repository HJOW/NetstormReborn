// 실제 세 Client의 지형 생성 사이에 소비된 게임 난수 순서를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

test('자기 Fort 덱을 여는 한 호출은 Client별로 서로 다른 섬 사이에 있다', () => {
    // 서로 독립된 실제 연결 두 회의 동일 캐시 Client 쌍을 검증한다.
    for (const [version, regions, differences] of [[26, [61, 62, 63], [0, 42, 0]], [22, [62, 63, 64], [0, 48, 0]]]) {
        const file = new URL(`./fixtures/three-terrain-interval-e2041-node${version}.json.gz`, import.meta.url);
        const sample = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8'));
        assert.deepEqual(sample.unassignedGenerations, []);
        const [left, right] = sample.clients.slice(1);
        assert.equal(left.terrainInit.randomTrace.crt.value, right.terrainInit.randomTrace.crt.value);
        assert.deepEqual(left.finalTerrain.variants, right.finalTerrain.variants);
        // 마지막 세 전투 영역의 순서와 서로 다른 지형 프레임 수를 확인한다.
        for (const [index, region] of regions.entries()) {
            const a = left.terrainGenerations.find(value => value.region === region), b = right.terrainGenerations.find(value => value.region === region);
            assert.ok(a && b); assert.deepEqual(a.bounds, b.bounds); assert.equal(a.frames.length, b.frames.length);
            let different = 0;
            // 서로 같은 좌표를 생성했는지부터 확인한다.
            for (let at = 0; at < a.frames.length; at++) { assert.deepEqual([a.frames[at].x, a.frames[at].y], [b.frames[at].x, b.frames[at].y]); if (a.frames[at].frame !== b.frames[at].frame) different++; }
            assert.equal(different, differences[index]);
        }
        const leftFirst = left.terrainGenerations.find(value => value.region === regions[0]);
        const rightFirst = right.terrainGenerations.find(value => value.region === regions[0]);
        const leftMiddle = left.terrainGenerations.find(value => value.region === regions[1]);
        const rightMiddle = right.terrainGenerations.find(value => value.region === regions[1]);
        const leftLast = left.terrainGenerations.find(value => value.region === regions[2]);
        const rightLast = right.terrainGenerations.find(value => value.region === regions[2]);
        assert.equal(leftFirst.final.gameRandom, rightFirst.final.gameRandom);
        // 자기 Fort의 덱을 여는 두 호출은 각각 다른 영역 경계에서 소비된다.
        for (const [previous, next] of [[leftFirst, leftMiddle], [rightMiddle, rightLast]]) {
            const interval = next.interval; assert.equal(interval.count, 1); assert.equal(interval.dropped, 0);
            const [call] = interval.events; assert.equal(call.type, 'next'); assert.equal(call.limit, 10000);
            assert.ok(call.callers.includes('at RawDeckDraw.open')); assert.ok(call.callers.includes('at readSessionFortDeck'));
            assert.equal(call.before, previous.final.gameRandom); assert.equal(call.after, next.initial.gameRandom);
            assert.equal((Math.imul(call.before || 0x0bad0bad, 0x10003) + 3) >>> 0, call.after);
            assert.equal((call.after >>> 16) % call.limit, call.result);
        }
        assert.deepEqual(rightMiddle.interval, { count: 0, dropped: 0, events: [] });
        assert.deepEqual(leftLast.interval, { count: 0, dropped: 0, events: [] });
        assert.equal(rightMiddle.initial.gameRandom, rightFirst.final.gameRandom);
        assert.equal(leftLast.initial.gameRandom, leftMiddle.final.gameRandom);
        assert.equal(leftLast.initial.gameRandom, rightLast.initial.gameRandom);
    }
});
