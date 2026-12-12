// 실제 세 Client의 변환표와 두 저장 항목을 독립 C++ 덱 복원 결과와 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

// 실제 TCP 관측의 여섯 입력과 동일 입력의 C++ 결과를 각각 대조한다.
test('실제 TCP 전투의 두 항목과 변환표는 C++ 덱 복원 결과와 같다', () => {
    const sample = JSON.parse(fs.readFileSync(new URL('./fixtures/converted-deck-load-e2066.json', import.meta.url), 'utf8'));
    const rows = fs.readFileSync(new URL('./fixtures/converted-deck-load-cpp-e2066.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u).map(line => line.split('\t'));
    assert.equal(sample.format, 1); assert.equal(sample.samples.length, 6); assert.equal(rows.length, 6);
    // 실제 선택된 변환표·스트림과 재계산 전 352바이트를 C++ 부모와 비교한다.
    for (const [index, value] of sample.samples.entries()) {
        const [name, client, slot, random, position, depth, deck, accesses, ...positions] = rows[index];
        assert.equal(name, value.sample); assert.equal(Number(client), value.client); assert.equal(Number(slot), value.slot);
        assert.equal(value.bytes, '02990101ff850201ff'); assert.equal(value.position, 0); assert.equal(value.end, 9); assert.equal(value.capacity, 9);
        const conversion = Buffer.from(value.conversion, 'hex'); assert.equal(conversion.length, 255); assert.equal(conversion[153], 153); assert.equal(conversion[133], 133);
        assert.equal(Number(random), value.beforeRefreshRandom); assert.equal(value.beforeRefreshRandom, value.afterRefreshRandom);
        assert.equal(Number(position), 9); assert.equal(Number(depth), 0); assert.equal(deck, value.beforeRefresh);
        assert.equal(Number(accesses), 4); assert.deepEqual(positions.map(Number), value.accesses.flatMap(event => [event.before, event.after]));
        assert.deepEqual(value.accesses.map(event => [event.before, event.after]), [[0, 0], [0, 1], [1, 5], [5, 9]]);
        const before = Buffer.from(deck, 'hex'), after = Buffer.from(value.afterRefresh, 'hex');
        assert.equal(before.length, 352); assert.equal(before.readUInt32LE(332), 2); assert.deepEqual([...before.subarray(0, 10)], [153, 1, 1, 255, 0, 133, 2, 1, 255, 0]);
        // Electron의 실제 재계산에서 달라진 위치만 별도로 확인한다. C++ 재계산으로 간주하지 않는다.
        const changed = []; for (let offset = 0; offset < before.length; offset++) if (before[offset] !== after[offset]) changed.push([offset, before[offset], after[offset]]);
        assert.deepEqual(changed, [[7, 1, 255], [332, 2, 1], [336, 3, 1]]);
    }
});
