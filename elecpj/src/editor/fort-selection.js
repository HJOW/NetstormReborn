// 원본10.78의 Fort 선택은 현재 pending/next만 예약한다. 실제 편집 월드 설치를 앞당기지 않는다.
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { queueScriptCommand } from '../../../webpj/www/ui/script-command.js';

// 원본 명령 표의 AskEditFort/ReadFort와5차 스크롤 명령 번호다.
export const ASK_EDIT_FORT = 0x020000c9, READ_FORT = 0x020000ca, SCROLL_MAP_LIST = 0x02000134;

// 선택한 경계에서만 장치 누락을 검사해 앞선 원문 효과와 미선택 분기를 보존한다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('Fort 선택의 실제 효과 미연결: ' + name); return hooks[name](...args); }

// 현재 슬롯의16BYTE 이상 물리 뷰를 빌리며 다른 슬롯/필드를 생성하지 않는다.
function core(hooks, slot) { const bytes = need(hooks, 'core', slot); if (!(bytes instanceof Uint8Array) || bytes.length < 16) throw new RangeError('Fort 선택의 현재 State 크기 부족'); return bytes; }

// 원본 CRT의 signed64 절삭 하위 DWORD다. NaN/무한/범위 밖 indefinite의 하위 값은0이다.
function timeInteger(value) { return !Number.isFinite(value) || value >= 2 ** 63 || value < -(2 ** 63) ? 0 : Number(BigInt.asUintN(32, BigInt(Math.trunc(value)))); }

// holder.value 문자열 또는 실제 Uint8Array 목적 뷰에 복사한다. 바이트 뷰의 겹침/진단 뒤 변경은 그대로 읽는다.
export function setPendingFortName(holder, source, assertion = null) {
    if (holder instanceof Uint8Array) {
        if (!(source instanceof Uint8Array)) throw new TypeError('Fort pending의 원본 BYTE 뷰 필요');
        for (let index = 0; ; index++) { // 첫 점/첫NUL까지 검사하고 진단이 바꾼 현재 주소를 뒤에서 다시 읽는다.
            if (index >= source.length) throw new RangeError('Fort pending 이름 검사 NUL 범위');
            if (!source[index]) break;
            if (source[index] === 46) { need({ assertion }, 'assertion'); break; }
        }
        for (let index = 0; ; index++) { // 별도 임시 문자열 없이 원문처럼 전방 복사한다.
            if (index >= source.length || index >= holder.length) throw new RangeError('Fort pending 이름 복사 물리 범위');
            const byte = source[index]; holder[index] = byte; if (!byte) return;
        }
    }
    const text = String(source).split('\0', 1)[0];
    if (text.includes('.')) need({ assertion }, 'assertion'); holder.value = text;
}

// 같은 다섯 상태 블록의 next 첫 DWORD만 덮어쓴다. globals는 실제 저장소의 현재 getter/setter를 제공할 수 있다.
export function requestFortRead(globals) { globals.nextState = 6; }

// next1을 먼저 기록한 뒤 현재 전투 State14일 때만 파일/State 보존 효과를 수행한다.
export function requestFortEdit(globals, hooks) {
    globals.nextState = 1;
    if (!globals.inBattle || globals.currentState !== 14) return;
    const file = need(hooks, 'currentFortPath'); need(hooks, 'loadFort', globals.templateOwner, file);
    core(hooks, globals.templateOwner)[0] &= 0xfd;
    const stamp = timeInteger(need(hooks, 'gameSeconds')), bytes = core(hooks, globals.templateOwner);
    new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(12, stamp, true);
    if (need(hooks, 'ownedIslands', globals.owner) < 1) { core(hooks, globals.templateOwner)[0] &= 0xfb; need(hooks, 'notify', globals.templateOwner); }
}

// Guide/Gump가 소비하지 않은 입력의 release만 거르고 상위 보조 플래그를 제거한다.
export function dispatchFortSelectionCommand(event, globals, hooks) {
    if (event.code & InputCode.release) return false;
    const command = (event.code & 0x03ffffff) >>> 0;
    if (command === ASK_EDIT_FORT) {
        globals.mode = 2; const file = need(hooks, 'lastEditPath'); need(hooks, 'pending', file); need(hooks, 'refresh', 2); need(hooks, 'tell', 'LoadEditable'); return true;
    }
    if (command === READ_FORT) {
        need(hooks, 'pending', need(hooks, 'resolveString', event.y >>> 0));
        if (!globals.mode) requestFortRead(globals); else requestFortEdit(globals, hooks); return true;
    }
    return false;
}

// 원본 두 명령만 ASCII 대소문자를 무시한다. 원문에 없는 별칭을 추가하지 않는다.
export function fortSelectionScriptCode(name) { const lower = String(name).replace(/[A-Z]/gu, (letter) => letter.toLowerCase()); return lower === 'askeditfort' ? ASK_EDIT_FORT : lower === 'readfort' ? READ_FORT : 0xffffffff; }

// 공통 인자 parser·80칸 문자열 고리·40칸 입력 큐를 그대로 사용한다.
export function queueFortSelectionAction(name, argument, queue, strings) {
    if (fortSelectionScriptCode(name) === 0xffffffff) return false;
    queueScriptCommand(String(name) + ',' + String(argument), queue, strings, { lookup: fortSelectionScriptCode }); return true;
}
