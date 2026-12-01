// 원본 일반 입력020000c2의 저장/Guide 교체와 편집 복귀 예약 순서를 실제 큰 하위에 연결한다.
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { beginGuideMission, closeGuideMission } from '../../../webpj/www/core/guide-mission-transitions.js';

// 원본005429fc의 Test Battle/Return to Editing 공통 명령이다.
export const EDITOR_TEST_BATTLE = 0x020000c2;

// 도달한 실제 경계만 요구한다. 이미 실행한 앞선 효과를 되돌리거나 빈 성공으로 바꾸지 않는다.
function need(effect) { if (typeof effect !== 'function') throw new Error('편집 Test Battle의 실제 수명 경계 미연결'); return effect; }

// 같은 고정 이름 BYTE를 빌리며 Guide의 finish/release 뒤 String 변환 위치에서 현재 NUL 또는 뷰 끝까지 읽는다.
function borrowedName(value) {
    if (!(value instanceof Uint8Array)) return value;
    return {
        // pointer는 현재 이름 조회 때 선택한 버퍼에 고정하고 그 안의 변경된 길이/내용만 늦게 읽는다.
        toString() {
            const nul = value.indexOf(0), end = nul < 0 ? value.length : nul;
            let text = '';
            // 원문 ANSI 바이트를 이진 문자열로 보존해 UTF-8 치환이나 배열 쉼표 변환을 피한다.
            for (let at = 0; at < end; at += 1) text += String.fromCharCode(value[at]);
            return text;
        },
    };
}

// y==0만 테스트 시작이고 나머지 signed/DWORD 비영은 복귀이다. globals.mode는 실제 현재 선택 모드의 live 접근자다.
export function dispatchEditorTestBattle(event, globals, hooks) {
    if (((event.code & 0x03ffffff) >>> 0) !== EDITOR_TEST_BATTLE) return false;
    if (event.code & InputCode.release) return true;
    if (!event.y) {
        need(hooks.snapshot)();
        beginGuideMission(borrowedName(need(hooks.currentFortName)()), hooks.guide);
        need(hooks.guide.mode)(1);
    } else {
        closeGuideMission(hooks.guide);
        need(hooks.pending)(need(hooks.currentFortName)());
        globals.mode = 2;
        need(hooks.requestEdit)();
    }
    return true;
}
