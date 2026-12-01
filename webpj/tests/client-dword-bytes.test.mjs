// 기존 숫자 접근과 Native 부분 읽기의 같은4BYTE 소유권·전역 별칭을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { DwordBox } from '../www/core/client-subscriber-globals.js';
import { ClientLocalStateGlobals } from '../www/core/client-local-state-globals.js';
import { GameAuxState } from '../www/core/game-aux-state.js';

test('DWORD 숫자 계약과 같은 BYTE 뷰의 양방향 쓰기·부분 상위 BYTE 보존', () => {
    const box = new DwordBox(0x11223344), bytes = box.bytes(); assert.equal(box.bytes(), bytes); assert.deepEqual([...bytes], [0x44, 0x33, 0x22, 0x11]); bytes.set([0xaa, 0xbb]); assert.equal(box.value, 0x1122bbaa); box.value = 0x87654321; assert.deepEqual([...bytes], [0x21, 0x43, 0x65, 0x87]);
    for (const [input, expected] of [[-1, 0xffffffff], [4294967297, 1], [2.8, 2], [NaN, 0], [Infinity, 0], [-Infinity, 0]]) { box.value = input; assert.equal(box.value, expected); } // 기존 DWORD 숫자 정규화의 고정 경계다.
});
test('실제 Client State의 restore/source/tick BYTE와 기존 시간 동기화 접근자가 같은 장기 슬롯이다', () => {
    const local = new ClientLocalStateGlobals(), owner = local.restoreOwner(), ticks = local.gameTicks(); owner.bytes().set([1, 0, 0, 0]); assert.equal(owner.value, 1); ticks.bytes().set([0x11, 0x22, 0x33, 0x44]); assert.equal(local.clockSynchronization().gameTicks, 0x44332211); local.clockSynchronization().gameTicks = 0x12345678; assert.deepEqual([...ticks.bytes()], [0x78, 0x56, 0x34, 0x12]); assert.notEqual(local.sourceType().bytes(), ticks.bytes());
});
test('저장 상태의 00595090은 기존 스펠 수 속성과 같은 물리이고 별도 Client에는 전파되지 않는다', () => {
    const aux = new GameAuxState(), other = new GameAuxState(), bytes = aux.savedGeyserCountBytes(); aux.savedGeyserCount = 0x11223344; bytes[0] = 0xab; assert.equal(aux.savedGeyserCount, 0x112233ab); assert.equal(other.savedGeyserCount, 0); assert.equal(aux.savedGeyserCountBytes(), bytes); assert.throws(() => { aux.savedGeyserCount = -1; }, RangeError);
});
