// 실제 두 창 LAN 건설·생산의 Factory 재계산을 독립 C++ 생산 부모와 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

// 실제 신전·작업장·유닛 생산 세 시점의 공장과 전체 Deck을 대조한다.
test('실제 LAN Factory와 내용물의 생산 재계산은 C++과 같다', () => {
    const input = JSON.parse(fs.readFileSync(new URL('./fixtures/factory-production-e2071.json', import.meta.url), 'utf8'));
    const rows = fs.readFileSync(new URL('./fixtures/factory-production-cpp-e2071.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u).map(line => line.split('\t'));
    assert.equal(input.format, 1); assert.equal(input.samples.length, 3); assert.equal(rows.length, 3);
    assert.deepEqual(input.samples.map(value => value.stage), ['temple', 'workshop', 'produced']);
    // 현재 실제 공장 수와 내용물 및 재계산 후 Deck 전체를 각각 비교한다.
    for (const [index, value] of input.samples.entries()) {
        const [sample, stage, owner, deck] = rows[index];
        assert.equal(sample, value.sample); assert.equal(stage, value.stage); assert.equal(Number(owner), value.owner);
        assert.equal(value.fort, false); assert.equal(value.battle, true); assert.equal(value.fullDeck, 0); assert.equal(value.config, 0); assert.equal(value.factories.length, index === 0 ? 1 : 2);
        assert.equal(Buffer.from(value.before, 'hex').length, 352); assert.equal(Buffer.from(deck, 'hex').length, 352); assert.equal(deck, value.after); assert.equal(value.before, value.after);
        assert.equal(value.randomBefore, value.randomAfter); assert.ok(value.allowed.some(item => item.type === 133 && item.value));
        // 사용한 모든 SID와 TYPE·종속 입력은 50바이트 원본 슬롯이다.
        for (const factory of value.factories) { assert.equal(Buffer.from(factory.raw, 'hex').length, 50); for (const child of factory.contents) assert.equal(Buffer.from(child.raw, 'hex').length, 50); }
        if (value.stage === 'produced') assert.ok(value.factories[1].contents.some(child => { const raw = Buffer.from(child.raw, 'hex'); return raw[10] === 6 && raw.readUInt16LE(18) === 77 && (raw.readUInt16LE(20) & 16); }));
    }
});
