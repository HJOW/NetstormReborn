// CPP FinalizeBattleLeave의 unsigned WORD 포화·현재 Core 반복 조회·부분 저장 효과다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { finalizeBattleLeave } from '../src/network/raw-battle-leave-finalize.js';

// 외부 Core/Template/파일 효과만 기록하며 기존 사용자 파일을 사용하지 않는다.
function scene(word, early = false, allowed = false) {
    const bytes = new Uint8Array(10).fill(0xa5), view = new DataView(bytes.buffer), calls = []; view.setUint16(early ? 2 : 0, word, true);
    const hooks = { canLeave: () => { calls.push('can'); return allowed; }, captureEnd: () => { calls.push('timer'); return early ? 1 : 0; }, core: () => { calls.push('core'); return bytes; }, templateOwner: () => { calls.push('template'); return 4; }, localOwner: () => { calls.push('owner'); return 2; }, writeCore: slot => calls.push(['write', slot]), changed: slot => calls.push(['changed', slot]), status: (...args) => calls.push(['status', ...args]), snapshot: () => calls.push('snapshot') };
    return { bytes, view, calls, hooks };
}
test('이탈 허용은 현재 지도 저장만 하며 reason9도 CanLeave를 먼저 실행한다', () => { const s = scene(10, false, true); finalizeBattleLeave(1, s.hooks); assert.deepEqual(s.calls, ['can', 'snapshot']); const forced = scene(10, false, true); finalizeBattleLeave(9, forced.hooks); assert.equal(forced.view.getUint16(0, true), 9); assert.equal(forced.calls[0], 'can'); });
test('일반 패널티의 0 포화·32700 상한과 반복 getter 횟수·꼬리를 보존한다', () => {
    for (const [word, expected, reads] of [[0, 0, 3], [1, 0, 5], [2, 1, 5], [32700, 32699, 5], [32701, 32700, 5], [32702, 32700, 3], [65535, 32700, 3]]) { // CPP 경계 입력별 WORD 결과와 실제 조회 수다.
        const s = scene(word); finalizeBattleLeave(1, s.hooks); assert.equal(s.view.getUint16(0, true), expected); assert.equal(s.calls.filter(call => call === 'core').length, reads); assert.deepEqual(s.bytes.subarray(2), new Uint8Array(8).fill(0xa5)); assert.deepEqual(s.calls.slice(-5), ['template', ['write', 4], 'template', ['changed', 4], 'snapshot']);
    }
});
test('초기 이탈의 +1 상한·버리는 getter·종류10 상태를 저장 뒤 실행한다', () => {
    for (const [word, expected, reads] of [[0, 1, 5], [32699, 32700, 5], [32700, 32700, 3], [65535, 32700, 3]]) { // 상한을 넘는 WORD도 음수로 해석하지 않는다.
        const s = scene(word, true); finalizeBattleLeave(9, s.hooks); assert.equal(s.view.getUint16(2, true), expected); assert.equal(s.calls.filter(call => call === 'core').length, reads); assert.deepEqual(s.calls.slice(-3), ['owner', ['status', 10, 2, 0], 'snapshot']);
    }
});
test('반복 getter와 두 Template owner는 앞선 외부 효과 뒤 현재값을 다시 읽는다', () => {
    const s = scene(0), inputs = [5, 4, 3, 2]; let reads = 0, slot = 4;
    s.hooks.core = () => { reads++; if (reads <= 4) { const bytes = new Uint8Array(10); new DataView(bytes.buffer).setUint16(0, inputs[reads - 1], true); return bytes; } return s.bytes; };
    s.hooks.templateOwner = () => slot; s.hooks.writeCore = value => { s.calls.push(['write', value]); slot = 5; };
    finalizeBattleLeave(1, s.hooks); assert.equal(reads, 5); assert.equal(s.view.getUint16(0, true), 1); assert.ok(s.calls.some(call => Array.isArray(call) && call[0] === 'changed' && call[1] === 5));
});
test('파일 쓰기 실패는 앞선 Core만 남기고 통지/전체 저장을 실행하지 않는다', () => { const s = scene(10); s.hooks.writeCore = () => { throw new Error('쓰기 거절'); }; assert.throws(() => finalizeBattleLeave(1, s.hooks), /쓰기 거절/); assert.equal(s.view.getUint16(0, true), 9); assert.equal(s.calls.some(call => Array.isArray(call) && call[0] === 'changed'), false); assert.equal(s.calls.includes('snapshot'), false); });
