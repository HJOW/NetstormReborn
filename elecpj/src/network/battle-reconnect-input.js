// CPP UberGump.cpp의 일반 재접속 두 명령을 같은 부모에 전달한다.
import { InputCode } from '../../../webpj/www/core/input-queue.js';

// 저장 복귀와 강제 서버 장애의 원문 일반 입력 번호다.
export const STATE_RECONNECT = 0x020000ab, FORCE_SERVER_DEATH = 0x020000a9;

// 미선택 입력은 false, 뗌은 효과 없이 true다. 실제 누름만 reload 구분을 부모에 전달한다.
// request는 동기 RequestBattleReconnect 부모이며 반환 상태/요청을 다른 전환으로 바꾸지 않는다.
export function dispatchBattleReconnectInput(event, request) {
    const code = (event.code & 0x03ffffff) >>> 0;
    if (code !== STATE_RECONNECT && code !== FORCE_SERVER_DEATH) return false;
    if (!(event.code & InputCode.release)) {
        if (typeof request !== 'function') throw new TypeError('일반 재접속 입력의 실제 요청 부모 누락');
        request(code === STATE_RECONNECT);
    }
    return true;
}
