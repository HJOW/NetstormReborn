// 실제 Deck stream 여섯 건과 C++ Fort Deck 부모의 관측 결과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

test('실제 빈 Deck 입력의 C++ 부모 접근 순서와 원격 난수가 일치한다', () => {
    const rows = fs.readFileSync(new URL('./fixtures/three-deck-load-cpp-e2045.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u);
    assert.equal(rows.length, 6); const seen = new Set();
    // 각 독립 실행의 실제 Client 선택과 C++ 결과를 한 행씩 대응한다.
    for (const row of rows) {
        const [version, clientText, slotText, beforeText, afterText, seedText, positionText, depthText, countText, ...positions] = row.split('\t');
        assert.match(version, /^node(?:22|26)$/u); const client = Number(clientText), key = `${version}/${client}`; assert.ok(!seen.has(key)); seen.add(key);
        const source = JSON.parse(gunzipSync(fs.readFileSync(new URL(`./fixtures/three-deck-load-e2045-${version}.json.gz`, import.meta.url))).toString('utf8'));
        const value = source.clients[client - 1].deckSelections.find(item => item.phase === 14);
        assert.deepEqual([value.slot, value.position, value.end, value.capacity, value.bytes], [Number(slotText), 0, 1, 1, '00']);
        assert.equal(value.gameRandom, Number(beforeText)); assert.equal(Number(depthText), 0);
        assert.equal(Number(countText), value.accesses.length); assert.deepEqual(positions.map(Number), value.accesses.flatMap(access => [access.before, access.after]));
        assert.equal(Number(positionText), value.accesses.at(-1).after);
        if (client === 1) continue; // 호스트의 긴 구간은 덱 난수 호출을 포함하지 않는다.
        const calls = source.clients[client - 1].terrainGenerations.flatMap(generation => generation.interval?.events.filter(event => event.callers.includes('at RawDeckDraw.open')) ?? []);
        assert.equal(calls.length, 1); assert.equal(calls[0].before, Number(beforeText)); assert.equal(calls[0].after, Number(afterText)); assert.equal(calls[0].result, Number(seedText));
    }
});
