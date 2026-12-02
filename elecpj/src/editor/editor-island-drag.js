// 원문0047fb90의 섬 창 입력 부모다. 실제 이미지/목록/World 효과는 선택된 훅에만 위임한다.
import { InputCode } from '../../../webpj/www/core/input-queue.js';

// 선택된 원문 효과를 그 호출 위치에서만 요구한다. 누락을 빈 성공으로 바꾸지 않는다.
function need(effect) { if (typeof effect !== 'function') throw new Error('섬 드래그의 실제 하위 장치 미연결'); return effect; }
// 원문 사각형의 오른쪽/아래 끝은 포함하지 않는다.
function inside(bounds, x, y) { return bounds[0] <= x && x < bounds[2] && bounds[1] <= y && y < bounds[3]; }
// event 정수−현재 float 크기×0.5를 signed64로 절삭하고 하위 DWORD를 읽는다.
function origin(point, size) {
    const value = point - size * 0.5;
    if (!Number.isFinite(value) || value >= 9223372036854775808 || value < -9223372036854775808) return 0;
    return Number(BigInt.asIntN(32, BigInt(Math.trunc(value))));
}
// 첫 절삭 뒤 원문 SUB의 DWORD 감김과 signed /16의 0방향 절삭을 각각 수행한다.
function chunk(value, offset) { return Math.trunc(((value - offset) | 0) / 16); }

// 원본21행·드래그6BYTE·현재 목록 ID는 별도 저장소다. sharedFlags는 실제 창 flags의 { value } 참조다.
export class EditorIslandDragState {
    // 독립 재생의 부모 flags와 현재 dirty/drag 토큰이다.
    flags = 0; dirty = 1; drag = 0;
    // 창 후보21행이며 저장 Territory120BYTE와 합치지 않는다.
    choices = new Uint8Array(126);
    // 드래그 시작 때 선택 행에서 복사한 원문6BYTE다.
    record = new Uint8Array(6);
    // 현재 목록 선택을 ID로 바꾼 signed 값과 같은 실제 부모 flags 참조다.
    sourceIndex = 0; sharedFlags = null;
}

// 사건 하나만 처리한다. 충돌 false와 늦은 하위 실패에서 이미 쓴 record/flags/선택 효과를 되돌리지 않는다.
export function handleEditorIslandDrag(state, event, hooks) {
    const flags = state.sharedFlags ?? { get value() { return state.flags; }, set value(value) { state.flags = value >>> 0; } }; // 콜백이 sharedFlags를 바꾸어도 진입 시 선택한 같은 원문 필드를 계속 쓴다.
    const code = (event.code & 0x03ffffff) >>> 0;
    if (code === 0x0200002c || code === 0x0200002f) { if ((event.x >>> 0) === need(hooks.closeSerial)()) need(hooks.killParent)(); return true; }
    if (code === 0x02000004) {
        if (event.y) {
            if (state.drag) need(hooks.assertion)('dragIsland == NULL');
            const image = need(hooks.image)(event.x); // 선택 통지의 x를 실제 목록 이미지 조회에 그대로 전달한다.
            if (image) {
                state.drag = need(hooks.createDrag)(image) >>> 0; if (!state.drag) need(hooks.assertion)('dragIsland != NULL');
                state.sourceIndex = need(hooks.recordIndex)(need(hooks.selection)()) | 0;
                if (state.sourceIndex < 0 || state.sourceIndex >= 21) throw new RangeError('Add Island 실제21행 레코드의 물리 범위');
                // 원문 DWORD+WORD 복사와 같은6BYTE만 현재 선택 행에서 읽는다.
                for (let byte = 0; byte < 6; byte += 1) state.record[byte] = state.choices[state.sourceIndex * 6 + byte];
                need(hooks.adjustDrag)(state.drag); need(hooks.parentBounds)();
                const size = need(hooks.size)(state.drag); // 앞선 가상 효과 뒤 현재 drag 크기를 다시 읽는다.
                need(hooks.attachDrag)(state.drag, Math.fround(origin(event.x, size[0])), Math.fround(origin(event.y, size[1])));
                flags.value = (flags.value | 0x100) >>> 0; need(hooks.pushParent)(); flags.value = (flags.value | 0x200) >>> 0;
            }
        }
        return true;
    }
    if (code === 0x02000003) state.dirty = 1;
    if (code !== 0x10000 || (event.code & InputCode.release) || !state.drag) return false;
    if (inside(need(hooks.listBounds)(), event.x, event.y)) {
        flags.value = (flags.value & ~0x300) >>> 0; need(hooks.killDrag)(state.drag); state.drag = 0; need(hooks.clearSelectionAndUpdate)(); return true;
    }
    const bounds = [...need(hooks.mapBounds)()]; if (!inside(bounds, event.x, event.y)) return false; // 원문 반환 array 값 사본은 뒤의 size 콜백이 원본 배열을 바꾸어도 유지한다.
    const size = need(hooks.size)(state.drag), x = chunk(origin(event.x, size[0]), bounds[0]), y = chunk(origin(event.y, size[1]), bounds[1]); // 미리보기 Motion의 절삭 순서와 구별한다.
    if (x < 0 || x > 13 || y < 0 || y > 13) return true;
    state.record[2] = ((y << 4) | (x & 15)) & 0xff;
    const [mapWidth, mapHeight] = need(hooks.mapSize)(); if (!need(hooks.drop)(state.record)) return false; // 실제 drop 전 읽은 지도 크기 값 사본은 camera까지 보존한다.
    need(hooks.camera)(Math.fround(Math.fround(mapWidth << 4) * 0.5), Math.fround(Math.fround(mapHeight << 4) * 0.5));
    flags.value = (flags.value & ~0x300) >>> 0; need(hooks.killDrag)(state.drag); state.drag = 0;
    const image = need(hooks.image)(need(hooks.selection)()); if (image) need(hooks.releaseImage)(image);
    need(hooks.remove)(need(hooks.selection)()); need(hooks.clearSelectionAndUpdate)(); state.dirty = 1; need(hooks.incrementRevision)(); return true;
}
