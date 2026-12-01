// 기존 Fort 파일 설치와 편집 checkpoint의 원문 순서를 같은 현재 owner/State에 적용한다.
import { installMissingNewFort } from './raw-new-fort.js';

// 선택한 실제 하위만 요구하며 앞선 부분 효과를 되돌리지 않는다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('기존 Editor 설치 장치 미연결: ' + name); return hooks[name](...args); }
// 미연결 원문 분기를 알린 뒤에도 이 한정 부모의 성공으로 귀환시키지 않는다.
function outside(hooks, branch) { need(hooks, 'outside', branch); throw new Error('기존 Editor 설치 범위 밖: ' + branch); }
// 실제 반환 State 주소를 유지하고 첫 BYTE만 접근한다.
function state(hooks, slot) { const bytes = need(hooks, 'state', slot); if (!(bytes instanceof Uint8Array) || !bytes.length) throw new RangeError('기존 Editor State 첫 BYTE 범위'); return bytes; }
// 유효 파일의 진단→State→통지→등록→설정→제목을 현재 조회 위치마다 실행한다.
function completePresent(hooks) {
    const fixed = need(hooks, 'owner'); if (!need(hooks, 'manager', fixed)) need(hooks, 'assertion', 410);
    state(hooks, need(hooks, 'owner'))[0] |= 1; need(hooks, 'notify', need(hooks, 'owner'));
    need(hooks, 'subscriber', need(hooks, 'owner')); need(hooks, 'setConfig', 'fort.mySubHandle', need(hooks, 'handle')); need(hooks, 'title');
}
// 현재20BYTE 헤더의 +8 DWORD만 바꾸며 clear 중의 owner 변경은 복제하지 않는다.
function setReadOnly(hooks, slot, value) { const bytes = need(hooks, 'header', slot); if (!(bytes instanceof Uint8Array) || bytes.length !== 20) throw new RangeError('잘못된 Editor 파일의20BYTE 헤더 범위'); new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(8, value, true); }

// 존재 확인 직후 실제 경로를 다시 읽고 동일 저장소에 설치한다.
export function installExistingEditorFile(hooks) { if (!need(hooks, 'exists', need(hooks, 'path'))) outside(hooks, 'new-fort'); installPresentEditorFile(hooks); }
// 공통 분배가 존재 확인을 끝낸 위치이며 중복 존재 검사는 하지 않는다.
export function installPresentEditorFile(hooks) { const path = need(hooks, 'path'); need(hooks, 'load', need(hooks, 'owner'), path); if (!need(hooks, 'valid', need(hooks, 'owner'))) outside(hooks, 'invalid-file'); completePresent(hooks); }

// 부재/유효 파일에 도달할 때까지 손상 파일 반납·진단·기본 이름 선택을 반복한다.
export function installEditorFortFile(alternate, missing, present, invalid) {
    for (;;) { // 원문처럼 임의 재시도 상한과 자동 성공을 두지 않는다.
        if (installMissingNewFort(alternate, missing)) return;
        const path = need(present, 'path'); need(present, 'load', need(present, 'owner'), path);
        if (need(present, 'valid', need(present, 'owner'))) { completePresent(present); return; }
        const fixed = need(present, 'owner'); setReadOnly(invalid, fixed, 1); need(invalid, 'clear', fixed); setReadOnly(invalid, need(present, 'owner'), 0);
        need(invalid, 'log', 29, 'Game file was invalid.\n');
        if (need(invalid, 'isDefaultName')) { need(invalid, 'log', 29, 'Killing game file.\n'); need(invalid, 'erase', need(present, 'path')); }
        need(invalid, 'defaultName');
    }
}

// 이름 선택부터 편집 checkpoint까지이며 전체 State 완료나 최종 loaded는 설정하지 않는다.
export function installExistingEditorFort(hooks) {
    const pending = need(hooks, 'pendingName'), current = need(hooks, 'currentName');
    if (need(hooks, 'compare', current, pending)) { if (need(hooks, 'inMission') && !need(hooks, 'missionName', need(hooks, 'pendingName'))) need(hooks, 'closeGuide'); need(hooks, 'setName', need(hooks, 'pendingName')); }
    const name = need(hooks, 'currentName'); if (!name.length || name[0] === '.' || name[0] === 46) need(hooks, 'defaultName');
    need(hooks, 'file'); if (need(hooks, 'inMission')) { if (typeof hooks.requestMission !== 'function') outside(hooks, 'mission'); need(hooks, 'requestMission'); return false; }
    need(hooks, 'world'); need(hooks, 'deck', need(hooks, 'owner')); need(hooks, 'priests'); need(hooks, 'camera'); need(hooks, 'production');
    need(hooks, 'coreWrite', need(hooks, 'owner')); need(hooks, 'snapshot', need(hooks, 'owner'));
    state(hooks, need(hooks, 'owner'))[0] &= 0xfe; need(hooks, 'notify', need(hooks, 'owner')); need(hooks, 'startupStateCheck');
    if (need(hooks, 'editor')) { need(hooks, 'setConfig', 'lastEditFort', need(hooks, 'currentName')); need(hooks, 'editorPlayers'); }
    return true;
}
