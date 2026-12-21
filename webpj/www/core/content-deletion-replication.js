// 11.01 Native 삭제 연결부의 선지급 억제 전파다. 원본 writer/receiver/내용물 수명은 수정하지 않는다.
import { SQUID_FORM_VTABLES } from './squid-vtables.js';

// 삭제 flags의 상위 WORD4000으로 보내며 원본 최근 표식의 하위4비트와 겹치지 않는다.
export const CONTENT_PAID_DELETION = 0x40000000;

// 현재 PATCH 슬롯의 실제 생성자 VT만 검사한다. 다른 클래스의 +22를 지급 상태로 해석하지 않는다.
function replicatedContent(pool, sid) {
    if (pool.edition !== 'patch1078') return false;
    const raw = pool.slot(sid);
    return new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true) === SQUID_FORM_VTABLES.content;
}

// 서버 preDestroy 뒤 반납 전의 +22가 비영이면 기존 삭제 flags에 표식을 추가한다.
export function contentDeletionFlags(pool, sid, flags) {
    return (replicatedContent(pool, sid) && pool.slot(sid)[22] ? flags | CONTENT_PAID_DELETION : flags) >>> 0;
}

// 실제 원격 가상 삭제 직전에 같은 Content의 +22를 복원한다. 표식 없는 정상 지급은 그대로 실행한다.
export function restoreContentDeletionPaid(pool, sid, flags) {
    if ((flags & CONTENT_PAID_DELETION) && replicatedContent(pool, sid)) pool.allocated(sid)[22] = 1;
}
