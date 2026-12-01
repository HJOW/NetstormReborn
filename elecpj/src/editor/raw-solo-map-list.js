// 10.78 RawSoloMapList의 종류 필터·캐시·행·하위 요청 순서다. 파일 I/O와 DOM은 별도 장치가 담당한다.
// 사용: const state=createSoloMapListState({limit:0x7fffffff}); const list=new RawSoloMapList(state,hooks); list.refresh(2); list.row(0,current,fallback).

// 원본 정적 저장소의50칸이다. 사용자 홈 정책의 실제 목록은 limit을 올리고 필요한 만큼 확장한다.
export const ORIGINAL_SOLO_MAP_LIMIT = 50;

// 원본의 좁은 문자열처럼 첫 NUL까지만 ASCII 대소문자를 접는다.
function comparable(value) { return String(value).split('\0', 1)[0].replace(/[A-Z]/gu, (letter) => letter.toLowerCase()); }
// 기본 상태는 원본과 같고 무제한 목록의 limit만 호출자가 명시한다.
export function createSoloMapListState({ limit = ORIGINAL_SOLO_MAP_LIMIT } = {}) {
    if (!Number.isInteger(limit) || limit < 0 || limit > 0x7fffffff) throw new RangeError('단독 맵 목록 개수 한도가 올바르지 않습니다.');
    return { names: Array(ORIGINAL_SOLO_MAP_LIMIT).fill(null), flags: Array(ORIGINAL_SOLO_MAP_LIMIT).fill(0), count: 0, dirty: 0, limit, windowFirst: 0, keepCache: false };
}

// 실제 파일/Template 효과를 선택된 분기에서만 요구하며 가짜 빈 파일/정상 행을 만들지 않는다.
export class RawSoloMapList {
    // 같은 Client 수명의 변경 가능한 상태와 현재 파일/번역 장치다.
    #state; #hooks;
    // 생성은 저장소만 빌린다. 파일을 열거나 목록을 갱신하지 않는다.
    constructor(state, hooks) {
        if (!state || !Array.isArray(state.names) || !Array.isArray(state.flags) || state.names.length !== state.flags.length || !hooks || typeof hooks !== 'object') throw new TypeError('단독 맵 목록의 상태/장치가 필요합니다.');
        this.#state = state; this.#hooks = hooks;
    }
    // 현재 호출 위치의 장치만 확인한다. 유효한 캐시 재사용에는 열거·파일 장치가 필요 없다.
    #call(name, ...args) { const hook = this.#hooks[name]; if (typeof hook !== 'function') throw new Error('단독 맵 목록의 실제 하위 미연결: ' + name); return hook(...args); }
    // 부호 있는 물리 칸 범위를 검사한다. count 밖 조회와 실제 배열 밖 조회는 별개다.
    #index(value) { if (!Number.isInteger(value) || value < 0 || value >= this.#state.names.length) throw new RangeError('단독 맵 목록 물리 인덱스 범위'); return value; }
    // null 포인터와 존재하는 빈 문자열을 구분하고 매 접근 현재 이름을 다시 읽는다.
    #name(value) { const name = this.#state.names[this.#index(value)]; if (typeof name !== 'string') throw new Error('단독 맵 목록의 현재 이름 포인터 누락'); return name; }
    // dirty 정리·설정 조회·캐시 분기와 선택한 파일별 요청을 원본 순서로 실행한다.
    refresh(mode) {
        if (!Number.isInteger(mode) || mode < -0x80000000 || mode > 0x7fffffff) throw new RangeError('단독 맵 목록 모드 범위');
        const state = this.#state;
        if (state.dirty) {
            for (let index = 0; index < state.names.length; index++) { // 이름이 있는 칸만 flags도 지우는 원본 정리 순서다.
                if (state.names[index] !== null) { state.names[index] = null; state.flags[index] = 0; }
            }
            if (state.names.length > ORIGINAL_SOLO_MAP_LIMIT) { state.names.length = ORIGINAL_SOLO_MAP_LIMIT; state.flags.length = ORIGINAL_SOLO_MAP_LIMIT; }
            state.count = 0; state.dirty = 0;
        }
        const mayEdit = this.#call('mayEditMissions') | 0; if (state.names[0] !== null) return state.count;
        const files = this.#call('enumerate');
        for (const file of files) { // OS 열거 순서를 유지하고 사용자 정책이 지정한 limit까지만 수락한다.
            if (state.count >= state.limit) break;
            const kind = this.#call('kind', file) & 255, selected = state.count;
            if (kind !== mode && !(mayEdit && mode === 2 && kind === 1)) continue;
            if (selected >= 0 && selected >= state.names.length) {
                for (let index = state.names.length; index <= selected; index++) { state.names.push(null); state.flags.push(0); } // 5차의 늘어난 칸만 함께 초기화한다.
            }
            const slot = this.#index(selected); state.names[slot] = String(file).split('\0', 1)[0];
            this.#call('construct'); this.#call('load', this.#name(state.count));
            if (!this.#call('present')) state.flags[slot] = (state.flags[slot] | 1) >>> 0;
            else {
                const subscriber = this.#call('subscriber');
                if (this.#call('stateByte') & 1) state.flags[slot] = (state.flags[slot] | 2) >>> 0;
                if (comparable(subscriber) !== comparable(this.#call('userName'))) state.flags[slot] = (state.flags[slot] | 4) >>> 0;
                if (this.#call('reserved')) state.flags[slot] = (state.flags[slot] | 8) >>> 0;
            }
            state.count = (state.count + 1) | 0;
        }
        return state.count;
    }
    // 번역 효과 전의 선택/flags와 번역 뒤 현재 이름을 원문처럼 구분한다. JS 문자열은256바이트 스택 버퍼 제한이 없다.
    row(index, current = '', fallback = '') {
        const state = this.#state; if (!Number.isInteger(index)) throw new RangeError('단독 맵 목록 물리 인덱스 범위'); if (index >= state.count) return null;
        const name = this.#name(index), value = String(current).split('\0', 1)[0];
        const checked = (!value && comparable(name) === comparable(fallback)) || comparable(name) === comparable(value), flags = state.flags[this.#index(index)] >>> 0;
        const pattern = flags & 1 ? '~r%s' : flags & 2 ? this.#call('translate', '%s (~rCORRUPT~.)') : '%s';
        if (typeof pattern !== 'string' || pattern.split('%s').length !== 2) throw new Error('단독 맵 이름 표시 형식이 올바르지 않습니다.');
        const label = pattern.replace('%s', () => this.#name(index));
        return { label, name: this.#name(index), checked, enabled: (flags & 8) === 0 };
    }
}
