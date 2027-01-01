// 편집 모드의 noIsland 정리·현재 표 직접 쓰기·반납·마지막 Graph 순서를 복원한다.

// 원본 raw50BYTE의 폭과 필드 위치다.
const STRIDE = 50, TYPE = 10, STATE = 11, X = 14, Y = 18;
// 선택한 실제 경계에서만 누락을 거부한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('Editor WorldFinish 장치 미연결: ' + name); return hooks[name](...args); }
// 지정 물리 BYTE만 읽고 원문 DWORD 비트를 반환한다.
function read(bytes, offset, width = 4) { if (offset > bytes.length || width > bytes.length - offset) throw new RangeError('Editor WorldFinish raw 조회 범위'); let result = 0; for (let byte = 0; byte < width; byte++) result |= bytes[offset + byte] << (byte * 8); return result >>> 0; } // 낮은 BYTE부터 조합한다.
// 표의 지정 폭만 쓰며 이웃 항목과 앞선 부분 효과를 보존한다.
function put(bytes, offset, width, value) { if (offset > bytes.length || width > bytes.length - offset) throw new RangeError('Editor WorldFinish 표 쓰기 범위'); for (let byte = 0; byte < width; byte++) bytes[offset + byte] = (value >>> (byte * 8)) & 0xff; } // WORD/BYTE의 실제 각 BYTE를 쓴다.
// 같은 캡처 form의 비정렬 float32 좌표를 읽는다.
function coordinate(form, offset) { return new DataView(form.bytes.buffer, form.bytes.byteOffset, form.bytes.byteLength).getFloat32(offset, true); }
// 원문 __ftol의 signed64 절삭 하위 signed DWORD이며 indefinite의 하위는0이다.
function truncate(value) { return !Number.isFinite(value) || value >= 2 ** 63 || value < -(2 ** 63) ? 0 : Number(BigInt.asIntN(32, BigInt(Math.trunc(value)))); }
// 최초 capacity를 고정한 free bit0 순회이며 현재 Pool/capacity를 추가 조회하지 않는다.
function advance(index, cachedEnd, pool) { index = (index + 1) | 0; while (index < cachedEnd) { if (!(read(pool.bytes, (((index >>> 0) * STRIDE) + STATE) >>> 0, 1) & 1)) break; index = (index + 1) | 0; } return index; } // 최초 실제 증가는 SID2부터다.

// Pool/form은 {bytes,address,capacity}, Finder는 {current(),next()}이며 표는 같은 현재 Uint8Array다.
export function finishEditorWorld(hooks) {
    const initial = need(hooks, 'pool'), cachedEnd = initial.capacity | 0; let index = advance(1, cachedEnd, initial);
    for (;;) { // 후보마다 현재 Pool/유효 capacity를 다시 읽고 최초 free-skip 상한만 유지한다.
        const pool = need(hooks, 'pool'), offset = ((index >>> 0) * STRIDE) >>> 0, address = (pool.address + offset) >>> 0, capacity = need(hooks, 'pool').capacity;
        if (address < ((pool.address + STRIDE) >>> 0) || address >= ((pool.address + capacity * STRIDE) >>> 0)) { need(hooks, 'graph', 0); return; }
        const formOffset = ((Math.trunc((offset | 0) / STRIDE) >>> 0) * STRIDE) >>> 0;
        if (formOffset > pool.bytes.length || STRIDE > pool.bytes.length - formOffset) throw new RangeError('Editor WorldFinish Pool 물리 범위');
        const form = { bytes: pool.bytes.subarray(formOffset, formOffset + STRIDE), address: (pool.address + formOffset) >>> 0 };
        index = advance(index, cachedEnd, pool);
        if (read(form.bytes, TYPE, 1) !== (need(hooks, 'noIslandType') >>> 0)) continue;
        const x = truncate(Math.fround(truncate(coordinate(form, X)))), y = truncate(Math.fround(truncate(coordinate(form, Y)))), cursor = need(hooks, 'begin', form, x, y, x, y); let island = false;
        for (;;) { // island를 발견한 뒤에도 Finder 후보를 끝까지 소진한다.
            const candidate = need(cursor, 'current') >>> 0; if (!candidate) break; const currentPool = need(hooks, 'pool'), type = read(currentPool.bytes, (candidate * STRIDE + TYPE) >>> 0, 1);
            if (type === (need(hooks, 'islandType') >>> 0)) island = true; need(cursor, 'next');
        }
        let keep = false; // Finder 뒤 캡처 form의 두 좌표를 board callback보다 먼저 읽는다.
        if (island) { const currentX = coordinate(form, X), currentY = coordinate(form, Y); if (currentX > 0) { const bound = Math.fround(need(hooks, 'boardSize') | 0); keep = currentX < bound && currentY > 0 && currentY < bound; } }
        if (keep) continue;
        const deleteX = truncate(coordinate(form, X)), deleteY = truncate(coordinate(form, Y)), cell = (((deleteY >>> 0) << 8) + (deleteX >>> 0)) >>> 0, wordOffset = (cell << 1) >>> 0;
        const temporarySid = Math.trunc(((form.address - need(hooks, 'pool').address) | 0) / STRIDE); put(need(hooks, 'surfaces'), wordOffset, 2, temporarySid >>> 0);
        need(hooks, 'unpop', form, 0); put(need(hooks, 'spots'), cell, 1, 0);
        const releaseSid = Math.trunc(((form.address - need(hooks, 'pool').address) | 0) / STRIDE); need(hooks, 'release', releaseSid);
        put(need(hooks, 'surfaces'), wordOffset, 2, 0);
    }
}
