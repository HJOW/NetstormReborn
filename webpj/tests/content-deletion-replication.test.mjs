// 11.01 연결부가 실제 PATCH Content에만 적용되고 원본 flags/다른 클래스/구판을 보존하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { SidPool } from '../www/core/sid-pool.js';
import { SQUID_FORM_VTABLES } from '../www/core/squid-vtables.js';
import { contentDeletionFlags, restoreContentDeletionPaid, CONTENT_PAID_DELETION } from '../www/core/content-deletion-replication.js';

// 실제 독립 풀에 VT/지급 BYTE를 시작 입력으로 넣는다. 결과는 공개 어댑터가 계산한다.
function scene(table = SQUID_FORM_VTABLES.content, paid = 0) {
    const pool = new SidPool(), sid = pool.allocate(), raw = pool.allocated(sid);
    new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(0, table, true); raw[22] = paid;
    return { pool, sid };
}

test('내용물 삭제 억제는 현재 비영 BYTE만 읽고 기존 DWORD flags를 보존한다', () => {
    const { pool, sid } = scene();
    // BYTE0/1/255와 부호 있는 최상위 flags도 원래 DWORD 의미로 계산한다.
    for (const paid of [0, 1, 255]) for (const flags of [0, 8, 0x00200005, 0x80000000, 0xffffffff]) {
        pool.allocated(sid)[22] = paid;
        assert.equal(contentDeletionFlags(pool, sid, flags), (flags | (paid ? CONTENT_PAID_DELETION : 0)) >>> 0);
        assert.equal(pool.slot(sid)[22], paid);
    }
});

test('내용물 삭제 수신은 표식이 있을 때만 현재 +22를1로 복원한다', () => {
    const { pool, sid } = scene();
    restoreContentDeletionPaid(pool, sid, 0x00200008); assert.equal(pool.slot(sid)[22], 0);
    restoreContentDeletionPaid(pool, sid, 0x40200008); assert.equal(pool.slot(sid)[22], 1);
    pool.allocated(sid)[22] = 9;
    restoreContentDeletionPaid(pool, sid, 8); assert.equal(pool.slot(sid)[22], 9);
});

test('다른 Form VT의 같은 +22는 삭제 지급 상태로 해석하지 않는다', () => {
    const { pool, sid } = scene(SQUID_FORM_VTABLES.process, 255), before = pool.slot(sid);
    assert.equal(contentDeletionFlags(pool, sid, 0x00200008), 0x00200008);
    restoreContentDeletionPaid(pool, sid, CONTENT_PAID_DELETION); assert.deepEqual(pool.slot(sid), before);
});

test('CD판 연결부는 PATCH 슬롯 읽기와 쓰기를 선택하지 않는다', () => {
    // 판본 분기 앞에서는 슬롯 접근 자체가 없어야 한다. 선택하면 시험 경계가 즉시 실패한다.
    const unused = () => { throw new Error('CD판의 PATCH 슬롯 접근 금지'); }, pool = { edition: 'cd1072', slot: unused, allocated: unused };
    assert.equal(contentDeletionFlags(pool, 15000, 0x80000008), 0x80000008);
    restoreContentDeletionPaid(pool, 15000, CONTENT_PAID_DELETION);
});
