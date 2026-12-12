// 세 Client의 실제 항목 있는 저장 Deck 입력과 독립 C++ 읽기 결과를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

// Node26·22의 실제 Client 관측과 동일 입력의 C++ 관측을 각각 읽는다.
test('실제 TCP 전투의 항목 있는 Deck 여섯 입력은 C++ 복원 전부와 같다', () => {
    const sample = JSON.parse(fs.readFileSync(new URL('./fixtures/populated-deck-load-e2065.json', import.meta.url), 'utf8'));
    const rows = fs.readFileSync(new URL('./fixtures/populated-deck-load-cpp-e2065.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u).map(line => line.split('\t'));
    assert.equal(sample.format, 1); assert.equal(sample.samples.length, 6); assert.equal(rows.length, 6);
    // 실제 관측의 Client별 입력과 C++ 전체 Deck·시각·스트림 위치를 대조한다.
    for (const [index, value] of sample.samples.entries()) {
        const [name, client, slot, random, position, depth, deck, accesses, ...positions] = rows[index];
        assert.equal(name, value.sample); assert.equal(Number(client), value.client); assert.equal(Number(slot), value.slot);
        assert.equal(value.bytes, '01990101ff'); assert.equal(value.conversion, undefined); assert.equal(value.position, 0); assert.equal(value.end, 5); assert.equal(value.capacity, 5);
        assert.equal(Number(random), value.beforeRefreshRandom); assert.equal(value.beforeRefreshRandom, value.afterRefreshRandom);
        assert.equal(Number(position), 5); assert.equal(Number(depth), 0); assert.equal(deck, value.beforeRefresh); assert.equal(value.beforeRefresh, value.afterRefresh);
        assert.equal(Number(accesses), 3); assert.deepEqual(positions.map(Number), value.accesses.flatMap(event => [event.before, event.after]));
        assert.deepEqual(value.accesses.map(event => [event.before, event.after]), [[0, 0], [0, 1], [1, 5]]);
        const raw = Buffer.from(deck, 'hex'); assert.equal(raw.length, 352); assert.equal(raw.readUInt32LE(332), 1); assert.deepEqual([...raw.subarray(0, 4)], [153, 1, 1, 255]);
    }
});
