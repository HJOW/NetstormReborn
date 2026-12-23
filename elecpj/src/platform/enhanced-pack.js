// 18차 향상된 에셋 묶음(DN-UPTOOL-1 형식 명세 3.2절의 shapes.nsep·cursors.nsep)을 렌더러에서 읽는 해독기다(elecpj 전용).
// 사용: const pack = parseEnhancedShapePack(bytes); const image = decodeEnhancedShape(pack, block, frame);
//   image 는 webpj ShapeDatabase.decode 와 같은 모양 { width, height, left, top, indices, opacity } 이라 표시 합성층(EL-14-02)이 원본 그림 자리에 바로 쓸 수 있다.
//   파일 읽기·SHA 검증은 메인 프로세스(main/enhanced-pack-verify.js)가 하고, 이 모듈은 Node API 없이 바이트만 다룬다.
// 원본에 없는 11.01 기능이며 webpj 배포물·번들에는 들어가지 않는다(AGENTS 18차, EL-14). (2026-12-23 E2960 EL-14-01에서 추가)

// 리틀 엔디언 매직 "NSEP"와 지원하는 형식 버전이다. (2026-12-23 E2960)
const MAGIC = 0x5045534e;
const FORMAT_VERSION = 1;
// 헤더(16바이트)와 항목 하나(24바이트)의 크기다. (2026-12-23 E2960)
const HEADER_SIZE = 16;
const ENTRY_SIZE = 24;
// 손상 파일로 거대한 버퍼를 만들지 않도록 한 항목 그림의 픽셀 수와 배율을 제한한다. (2026-12-23 E2960)
const MAX_PIXELS = 16 * 1024 * 1024;
const MAX_SCALE = 8;

// 묶음 헤더와 항목 표를 검사해 (block, frame) → 항목 표를 만든다. 형식이 다르면 예외로 알리며 호출자는 원본 자산으로 돌아간다.
// 반환: { formatVersion, scale, entries: Map<"block:frame", entry>, bytes }. (2026-12-23 E2960)
export function parseEnhancedShapePack(bytes) {
    if (!(bytes instanceof Uint8Array)) throw new TypeError('향상 셰이프 묶음은 Uint8Array 여야 합니다.');
    if (bytes.length < HEADER_SIZE) throw new RangeError('향상 셰이프 묶음 헤더가 잘렸습니다.');
    const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
    if (view.getUint32(0, true) !== MAGIC) throw new Error('향상 셰이프 묶음 매직(NSEP)이 아닙니다.');
    const formatVersion = view.getUint32(4, true), scale = view.getUint32(8, true), count = view.getUint32(12, true);
    if (formatVersion !== FORMAT_VERSION) throw new Error('지원하지 않는 향상 셰이프 묶음 버전: ' + formatVersion);
    if (scale < 2 || scale > MAX_SCALE) throw new RangeError('향상 셰이프 묶음 배율 범위 밖: ' + scale);
    if (count > Math.floor((bytes.length - HEADER_SIZE) / ENTRY_SIZE)) throw new RangeError('향상 셰이프 묶음 항목 표가 잘렸습니다.');
    const entries = new Map(), tableEnd = HEADER_SIZE + count * ENTRY_SIZE;
    // 항목마다 payload 범위와 그림 크기를 검사한다. 같은 (block, frame)이 두 번 나오면 손상으로 본다.
    for (let index = 0; index < count; index += 1) {
        const at = HEADER_SIZE + index * ENTRY_SIZE;
        const entry = { block: view.getUint16(at, true), frame: view.getUint16(at + 2, true), payloadOffset: view.getUint32(at + 4, true), payloadLength: view.getUint32(at + 8, true),
            xmin: view.getInt32(at + 12, true), ymin: view.getInt32(at + 16, true), width: view.getUint16(at + 20, true), height: view.getUint16(at + 22, true) };
        if (entry.payloadOffset < tableEnd || entry.payloadOffset > bytes.length || entry.payloadLength > bytes.length - entry.payloadOffset) throw new RangeError('향상 셰이프 항목의 payload 범위 밖');
        if (entry.width * entry.height > MAX_PIXELS) throw new RangeError('향상 셰이프 항목 그림이 픽셀 상한을 넘었습니다.');
        const key = entry.block + ':' + entry.frame;
        if (entries.has(key)) throw new Error('향상 셰이프 항목이 중복됐습니다: ' + key);
        entries.set(key, Object.freeze(entry));
    }
    return Object.freeze({ formatVersion, scale, entries, bytes });
}

// 한 프레임의 payload 를 원본 SHP 와 같은 행 토큰 RLE(0=행 끝, 1 n=투명 n, 홀수 t=(t>>1)바이트 복사, 짝수 t=다음 1바이트 (t>>1)번 반복)로 푼다.
// 반환: { width, height, left, top, indices, opacity } 또는 그 프레임이 묶음에 없으면 null(호출자는 원본 프레임을 쓴다). (2026-12-23 E2960)
export function decodeEnhancedShape(pack, block, frame) {
    const entry = pack?.entries?.get(block + ':' + frame);
    if (!entry) return null;
    const { width, height } = entry, bytes = pack.bytes, end = entry.payloadOffset + entry.payloadLength;
    const indices = new Uint8Array(width * height), opacity = new Uint8Array(width * height);
    let position = entry.payloadOffset;
    // 선언한 모든 행을 행 끝 토큰까지 해석한다.
    for (let row = 0; row < height; row += 1) {
        let column = 0;
        // 행 끝 0 은 픽셀 폭을 다 채워도 반드시 소비한다.
        for (;;) {
            if (position >= end) throw new Error('향상 셰이프 행 끝 표시가 없습니다.');
            const token = bytes[position++];
            if (token === 0) break;
            if (position >= end) throw new Error('향상 셰이프 run 이 잘렸습니다.');
            const count = token === 1 ? bytes[position++] : token >> 1;
            if (count > width - column) throw new Error('향상 셰이프 run 이 행 폭을 넘었습니다.');
            if (token !== 1) {
                const literal = (token & 1) !== 0, inputSize = literal ? count : 1;
                if (inputSize > end - position) throw new Error('향상 셰이프 run 픽셀이 잘렸습니다.');
                // 실제 기록된 픽셀만 불투명으로 표시한다(색 번호 0 포함).
                for (let i = 0; i < count; i += 1) { const output = row * width + column + i; indices[output] = bytes[position + (literal ? i : 0)]; opacity[output] = 255; }
                position += inputSize;
            }
            column += count;
        }
    }
    return Object.freeze({ width, height, left: entry.xmin, top: entry.ymin, indices, opacity });
}
