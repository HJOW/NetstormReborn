// CPP 4cbab0(0)의 선택된 조회/두 사제 검색·팀/flag0 단락을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { canLeaveBattle } from '../src/network/raw-battle-can-leave.js';

// 값은 시험 입력이며 실제 실행기의 분기를 모사하지 않고 외부 조회 순서만 기록한다.
function scene(values = {}) {
    const calls = [], source = { priest: 7, temple: 0, known: 1, funds: 100, cost: 100, immobile: false, team: false, flag: false, ...values };
    const read = (name, value) => (...args) => { calls.push([name, ...args]); return typeof value === 'function' ? value() : value; }; // 명시 장치 효과를 한 번 기록한다.
    const hooks = { localOwner: read('owner', 2), findPriest: read('priest', source.priest), temple: read('temple', source.temple), playerKnown: read('known', source.known), funds: read('funds', source.funds), templeCost: read('cost', source.cost), groundImmobile: read('immobile', source.immobile), teamFinished: read('team', source.team), flagFinished: read('flag', source.flag) };
    return { hooks, calls };
}
test('사제 없음은 다른 조회 없이 거절한다', () => { const s = scene({ priest: 0 }); assert.equal(canLeaveBattle(s.hooks), false); assert.deepEqual(s.calls.map(call => call[0]), ['owner', 'priest']); });
test('신전 보유는 funds/TYPE/재검색/이동 판정을 건너뛰고 flag0을 읽는다', () => { const s = scene({ temple: 5 }); assert.equal(canLeaveBattle(s.hooks), true); assert.deepEqual(s.calls.map(call => call[0]), ['owner', 'priest', 'owner', 'temple', 'team', 'flag']); assert.deepEqual(s.calls.at(-1), ['flag', 0]); });
test('미확인 Player는 SP를 읽지 않고 0 자금으로 판정한다', () => { const s = scene({ known: 0 }); assert.equal(canLeaveBattle(s.hooks), false); assert.equal(s.calls.some(call => call[0] === 'funds'), false); assert.equal(s.calls.at(-1)[0], 'cost'); });
test('정확한 가격·NaN은 통과하고 부족 자금·이동 불가는 종료 관문 전 거절한다', () => {
    for (const [values, expected] of [[{}, true], [{ funds: NaN }, true], [{ funds: 99.5 }, false], [{ immobile: true }, false]]) { // 비교의 비유한 값과 같은 값 경계를 독립 입력으로 확인한다.
        const s = scene(values); assert.equal(canLeaveBattle(s.hooks), expected); if (!expected) assert.equal(s.calls.some(call => call[0] === 'team'), false);
    }
});
test('두 번째 사제 검색의 현재 SID와 WORD 범위를 보존한다', () => { let calls = 0; const s = scene({ priest: () => ++calls === 1 ? 7 : 65536 }); assert.throws(() => canLeaveBattle(s.hooks), /SID/); assert.equal(calls, 2); assert.equal(s.calls.some(call => call[0] === 'immobile'), false); });
test('팀 종료는 flag를 읽지 않고 기권 종료도 거절한다', () => { const team = scene({ temple: 1, team: true }); assert.equal(canLeaveBattle(team.hooks), false); assert.equal(team.calls.some(call => call[0] === 'flag'), false); const flag = scene({ temple: 1, flag: true }); assert.equal(canLeaveBattle(flag.hooks), false); });
