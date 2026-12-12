// 실제 TCP 세 Client의 비항등 타입 변환과 두 저장 Deck 항목을 C++ 로더와 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { nameHash } from '../../webpj/www/assets/type-flags.js';

// 실제 선택 입력의 C++ 변환표와 Deck 복원 결과를 각각 대조한다.
test('실제 TCP 전투의 비항등 TypeNames와 Deck은 C++과 같다', () => {
    const input = JSON.parse(fs.readFileSync(new URL('./fixtures/swapped-deck-e2073.json', import.meta.url), 'utf8'));
    const readRows = filename => fs.readFileSync(new URL(filename, import.meta.url), 'utf8').trim().split(/\r?\n/u).map(line => line.split('\t'));
    const names = readRows('./fixtures/swapped-typenames-cpp-e2073.tsv'), decks = readRows('./fixtures/swapped-deck-cpp-e2073.tsv');
    assert.equal(input.format, 1); assert.equal(input.samples.length, 6); assert.equal(names.length, 6); assert.equal(decks.length, 6);
    // 각 Client의 실제 저장 인덱스와 변환·스트림·전체 Deck을 비교한다.
    for (const [index, value] of input.samples.entries()) {
        const [sample, client, slot, position, end, depth, pointer, table] = names[index], [deckSample, deckClient, deckSlot, random, deckPosition, deckDepth, deck, accesses, ...positions] = decks[index];
        assert.equal(sample, value.sample); assert.equal(Number(client), value.client); assert.equal(Number(slot), value.slot);
        assert.equal(deckSample, value.sample); assert.equal(Number(deckClient), value.client); assert.equal(Number(deckSlot), value.slot);
        assert.equal(value.bytes, '02960101ff850201ff'); assert.equal(value.typeNames.length, 188);
        const section = Buffer.from(value.typeNamesBytes, 'hex'), conversion = Buffer.from(value.conversion, 'hex');
        assert.equal(section.length, 753); assert.equal(section[0], 188); assert.equal(section.readUInt32LE(1 + 150 * 4), nameHash(value.typeNames[153])); assert.equal(section.readUInt32LE(1 + 153 * 4), nameHash(value.typeNames[150]));
        assert.equal(conversion.length, 255); assert.equal(conversion[150], 153); assert.equal(conversion[153], 150); assert.equal(table, value.conversion);
        assert.equal(Number(position), 1); assert.equal(Number(end), 753); assert.equal(Number(depth), 0); assert.equal(Number(pointer), 1);
        assert.equal(Number(random), value.beforeRefreshRandom); assert.equal(value.beforeRefreshRandom, value.afterRefreshRandom); assert.equal(Number(deckPosition), 9); assert.equal(Number(deckDepth), 0); assert.equal(deck, value.beforeRefresh);
        assert.equal(Number(accesses), 4); assert.deepEqual(positions.map(Number), value.accesses.flatMap(event => [event.before, event.after]));
        assert.deepEqual([...Buffer.from(deck, 'hex').subarray(0, 10)], [153, 1, 1, 255, 0, 133, 2, 1, 255, 0]);
    }
});
