// 실제 세 Client의 덱 난수 호출과 C++ Open 본문 결과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

test('실제 덱 호출 네 건의 C++ 게임 난수와 seed가 일치한다', () => {
    const rows = fs.readFileSync(new URL('./fixtures/three-deck-open-cpp-e2042.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u);
    assert.equal(rows.length, 4); const seen = new Set();
    // C++ 출력의 각 행을 원래 관측된 개별 Client와 경계에 대응한다.
    for (const row of rows) {
        const [version, clientText, regionText, beforeText, afterText, seedText, openText] = row.split('\t');
        assert.match(version, /^node(?:22|26)$/u); const client = Number(clientText), region = Number(regionText);
        const key = `${version}/${client}/${region}`; assert.ok(!seen.has(key)); seen.add(key);
        const source = JSON.parse(gunzipSync(fs.readFileSync(new URL(`./fixtures/three-terrain-interval-e2041-${version}.json.gz`, import.meta.url))).toString('utf8'));
        const generation = source.clients[client - 1].terrainGenerations.find(value => value.region === region);
        assert.equal(generation.interval.count, 1); assert.equal(generation.interval.dropped, 0);
        const [event] = generation.interval.events; assert.ok(event.callers.includes('at RawDeckDraw.open'));
        assert.equal(Number(beforeText), event.before); assert.equal(Number(afterText), event.after);
        assert.equal(Number(seedText), event.result); assert.equal(Number(openText), 1);
    }
});
