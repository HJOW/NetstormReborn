// 원본 SaveGoMain의 현재 저장 선택과 다음 State3 예약만 수행한다. 실제 전체 snapshot과 UI는 호출자가 소유한다.
import { InputCode } from '../../../webpj/www/core/input-queue.js';

// 원본00542a20의 SaveGoMain 일반 명령 번호다.
export const SAVE_GO_MAIN = 0x020000cb;

// 실제로 선택한 위치의 장치만 요구하며 실패 전에 끝난 효과는 되돌리지 않는다.
function need(device) { if (typeof device !== 'function') throw new Error('SaveGoMain의 선택된 실제 저장 경계 미연결'); return device; }

// 004bfb50: 최초 manager0 자연 반환, Battle/Fort의 독립 두 if와 Battle 뒤에만 owner 재조회를 보존한다.
export function snapshotCurrentMap(reads, hooks) {
    let owner = need(reads.owner)();
    if (!need(reads.manager)(owner)) return;
    if (need(reads.battle)()) { need(hooks.battle)(owner); owner = need(reads.owner)(); }
    if (need(reads.fort)()) need(hooks.fort)(owner);
}

// 뗌은 소비만 하고 y 비영에서 실제 저장이 정상 복귀한 뒤 next 첫 DWORD만3으로 쓴다. nextState는 local.state().next의 실제 뷰다.
export function dispatchEditorSaveGoMain(event, nextState, saveCurrent) {
    if (((event.code & 0x03ffffff) >>> 0) !== SAVE_GO_MAIN) return false;
    if (event.code & InputCode.release) return true;
    if (event.y) need(saveCurrent)();
    if (!(nextState instanceof Uint32Array) || !nextState.length) throw new RangeError('SaveGoMain의 실제 next DWORD 물리 누락');
    nextState[0] = 3;
    return true;
}
