// 실제 세 Client의 서버 종속 머리 차이가 가리키는 ProcessForm과 Kernel 내용을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { threeInitialProcesses } from '../tools/three-initial-process-input.mjs';

// 두 관측의 모든 다른 서버 머리를 검사한다. SID/PID와 시각은 값으로 보존하고 동일하다고 가정하지 않는다.
test('세 Client 서버 종속 목록은 실제 ProcessForm·Kernel에 연결된다', () => {
    const rows = threeInitialProcesses(); assert.equal(rows.length, 6);
    // 각 장면의 사제 회복과 거주 구역 Regular 목록을 실제 CPP postPop의 이벤트 순서와 비교한다.
    for (const row of rows) {
        const expected = row.type === 158 ? [602] : row.type === 89 ? [3, 1, 0] : null; assert.ok(expected);
        // 동일 서버 부모를 가진 세 Client의 목록을 각각 읽는다.
        for (const client of row.clients) {
            assert.deepEqual(client.chain.map(value => value.event), expected);
            // 각 단계의 실제 프로세스 종류·payload·호출 횟수를 별도로 확인한다.
            for (const value of client.chain) { assert.equal(value.kind, 'RegularProcess'); assert.equal(value.type, 46); assert.equal(value.count, 0); assert.equal(value.shared, false); assert.ok(Number.isFinite(value.time)); assert.equal(value.payloadBits, row.type === 158 ? 0x41000000 : 0); }
        }
    }
});
