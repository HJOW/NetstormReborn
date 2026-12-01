// 원본 TellMapMenus의 현재 메뉴 수·캐시·키·행 분할 순서와5차50행 스크롤을 옮긴다.
// 사용: appendTellMapMenus(label, {value:메뉴수}, hooks). 실제 행/파일/메뉴 부착은 호출자가 제공한다.

// 원본 새 메뉴 플래그와5차 한 페이지 행 수다.
export const TELL_MAP_MENU_FLAGS = 0x40000;
export const MAP_LIST_PAGE_ROWS = 50;

// 선택된 효과만 요구한다. 비맵 입력에는 파일/목록 장치가 필요 없다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('Tell 맵 목록의 현재 장치 미연결: ' + name); return hooks[name](...args); }

// 원문처럼 예외 발생 시 앞선 메뉴·dirty·키 효과를 임의 복구하지 않는다.
export function appendTellMapMenus(label, menuCount, hooks) {
    const begin = () => { need(hooks, 'beginVertical', TELL_MAP_MENU_FLAGS); menuCount.value = (menuCount.value + 1) >>> 0; };
    if (!menuCount.value) begin();
    const lower = String(label).replace(/[A-Z]/gu, (letter) => letter.toLowerCase()), solo = lower === '*sololist*';
    if (!solo && lower !== '*fortlist*') return false;
    const keep = hooks.takeKeepCache && hooks.takeKeepCache();
    if (!keep) { need(hooks, 'invalidate'); hooks.setWindowFirst?.(0); } else hooks.reuseCache?.();
    need(hooks, 'selectFileSpec', solo); need(hooks, 'refresh', solo ? 2 : 0);
    if (hooks.windowFirst && hooks.setWindowFirst && hooks.appendScroll && need(hooks, 'count') > MAP_LIST_PAGE_ROWS) {
        const total = need(hooks, 'count'), first = Math.max(0, Math.min(hooks.windowFirst(), total - MAP_LIST_PAGE_ROWS)), last = first + MAP_LIST_PAGE_ROWS;
        hooks.setWindowFirst(first); const word = (key) => hooks.translate ? hooks.translate(key) : key;
        if (first > 0) hooks.appendScroll(`~o< ${word('Previous')} ${MAP_LIST_PAGE_ROWS}  (${Math.max(1, first - MAP_LIST_PAGE_ROWS + 1)}-${first} ${word('of')} ${total})`, -MAP_LIST_PAGE_ROWS);
        let shown = 0;
        for (let item = first; item < last; item++) { // 페이지 행을 원문 순서로 추가하고25행 뒤 두 번째 열을 연다.
            if (!need(hooks, 'appendRow', item)) break;
            if (++shown === MAP_LIST_PAGE_ROWS / 2) begin();
        }
        if (last < total) hooks.appendScroll(`~o${word('Next')} ${MAP_LIST_PAGE_ROWS} >  (${last + 1}-${Math.min(total, last + MAP_LIST_PAGE_ROWS)} ${word('of')} ${total})`, MAP_LIST_PAGE_ROWS);
    } else {
        let index = 0;
        while (need(hooks, 'appendRow', index)) { // 행 효과 뒤의 현재 count로 분할 시점을 다시 계산한다.
            index++; const count = need(hooks, 'count'); if (count > 15 && index === Math.trunc(count / 2)) begin();
        }
    }
    if (solo) { need(hooks, 'invalidate'); need(hooks, 'selectFileSpec', false); }
    return true;
}
