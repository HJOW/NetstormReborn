// 편집기 임시 청크 지도에서 원문0046de50의 읽기 전용 섬 배치 판정을 수행한다. 10.78만 대상이다.
import { CanonDecoder, ChunkMap, NO_ISLAND } from '../../../webpj/www/assets/territory.js';
import { TERRITORY_PATTERNS } from '../../../webpj/www/assets/territory-patterns.js';
import { ISLAND_BUILDER_ASSERTION } from '../../../webpj/www/core/raw-island-builder.js';

// signed 원점과 위치 nibble의 DWORD 덧셈 뒤 원문 float32 저장이다.
function placementOrigin(value, offset) { return Math.fround((value + offset) | 0); }
// 실제 decoder의 유한 float 좌표를 signed64 절삭의 하위 DWORD로 변환한다.
function coordinate(value) { return Number(BigInt.asIntN(32, BigInt(Math.trunc(value)))); }

// frames는 실제188개 프레임 코드 배열, piece는 현재 TYPE getter다. 진단 뒤 현재 bounds/TYPE/청크를 다시 읽는다.
export function canPlaceIsland(target, frames, piece, state, record, diagnostic) {
    if (!(target instanceof ChunkMap) || !Array.isArray(frames) || frames.length !== 188 || typeof piece !== 'function' || !(record instanceof Uint8Array) || record.length !== 6) throw new TypeError('섬 배치 검사의 실제 PATCH 지도/프레임/레코드 계약');
    const value = Uint8Array.from(record); // 원문 stack 값 전달이므로 진단이 외부 record를 바꾸어도 현재 인자는 유지한다.
    if (typeof diagnostic !== 'function') throw new TypeError('섬 배치 검사의 원본 진단 장치 누락');
    if (state.bounds.left === -1 || state.bounds.top === -1 || state.bounds.right === -1 || state.bounds.bottom === -1) diagnostic(ISLAND_BUILDER_ASSERTION.invalidBounds);
    const type = piece() >>> 0; if (type >= frames.length) throw new RangeError('섬 배치 검사의 현재 puzzlePiece TYPE 범위'); // 진단 복귀 뒤 TYPE을 고정해 decoder 안에서 유지한다.
    const x = placementOrigin(state.bounds.left, value[2] & 15), y = placementOrigin(state.bounds.top, value[2] >> 4); // decoder 진단보다 앞서 원점 인자를 확정한다.
    const decoder = new CanonDecoder(frames[type], TERRITORY_PATTERNS[value[0] & 63], value[0] >> 6, x, y, () => diagnostic(ISLAND_BUILDER_ASSERTION.missingFrame), state.decoderDiagnostics ?? null);
    // 첫 유효 패턴 칸부터 현재 오른쪽/아래 경계와 실제 청크를 읽는다. 원문에 없는 왼쪽/위쪽 하한 거부를 추가하지 않는다.
    for (; decoder.valid; decoder.advance()) {
        const cx = coordinate(decoder.x), cy = coordinate(decoder.y);
        if (state.bounds.right <= cx || state.bounds.bottom <= cy) return false;
        if (cx < 0 || cy < 0 || cx >= target.xLength || cy >= target.yLength) diagnostic(ISLAND_BUILDER_ASSERTION.chunkRange);
        if (target.at(cx, cy).island !== NO_ISLAND) return false;
    }
    return true;
}
