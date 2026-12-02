// 원문 UberGump의 DelStateFile은 뗌을 소비하고 누름에서만 삭제하며 반환값·상태 요청은 사용하지 않는다.
import { InputCode } from '../../../webpj/www/core/input-queue.js';

// 원문 일반 입력의 고정 명령 번호다. 문자열/포인터 인자는 필요 없다.
export const DELETE_SAVED_STATE = 0x020000ac;

// 실제 꺼낸 사건을 처리한다. false는 다른 일반 입력 부모에 남길 사건이다.
export function dispatchSavedStateDelete(event, remove) {
    if (((event.code & 0x03ffffff) >>> 0) !== DELETE_SAVED_STATE) return false;
    if (!(event.code & InputCode.release)) {
        if (typeof remove !== 'function') throw new Error('DelStateFile의 실제 고정 삭제 장치 미연결');
        remove();
    }
    return true;
}
