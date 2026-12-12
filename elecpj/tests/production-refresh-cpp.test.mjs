// 실제 세 Client의 공장 없는 생산 재계산과 C++ 생산 부모를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';

// 실제 TCP 전투의 여섯 생산 입력과 C++의 352바이트 결과를 대조한다.
test('실제 TCP 전투의 빈 Factory 생산 재계산은 C++과 같다', () => {
    const input = JSON.parse(fs.readFileSync(new URL('./fixtures/production-refresh-e2069.json', import.meta.url), 'utf8'));
    const rows = fs.readFileSync(new URL('./fixtures/production-refresh-cpp-e2069.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/u).map(line => line.split('\t'));
    assert.equal(input.format, 1); assert.equal(input.samples.length, 6); assert.equal(rows.length, 6);
    // 실제 모드·설정·호출과 전체 Deck·난수의 보존을 각각 확인한다.
    for (const [index, value] of input.samples.entries()) {
        const [sample, client, owner, deck] = rows[index], refresh = value.refreshInputs;
        assert.equal(sample, value.sample); assert.equal(Number(client), value.client); assert.equal(Number(owner), value.slot);
        assert.equal(refresh.owner, value.slot); assert.equal(refresh.fort, false); assert.equal(refresh.battle, true); assert.equal(refresh.fullDeck, 0); assert.equal(refresh.config, 1); assert.deepEqual(refresh.factories, []);
        assert.deepEqual(refresh.calls, [{ op: 'activate', type: 153, increment: 1 }, { op: 'compact' }]);
        assert.equal(Buffer.from(value.beforeRefresh, 'hex').length, 352); assert.equal(Buffer.from(deck, 'hex').length, 352); assert.equal(deck, value.afterRefresh);
        assert.equal(value.beforeRefreshRandom, value.afterRefreshRandom);
    }
});
