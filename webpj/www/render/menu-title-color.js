// cpppj MenuTitleColor의 표시 전용 RGB/가림이다. 원본 인덱스·팔레트·입력은 바꾸지 않는다.

import { drawLayerFor } from './draw-observer.js'; // 호스트의 선택적 표시 층이다. 웹에는 없다.

// 실제 ArrayBuffer별 계층이다. 같은 메모리의 정확한 범위만 공유하며 표면 소멸 시 함께 수거된다.
const layers = new WeakMap();

// 비압축24비트 BMP를 ImageData와 같은 RGBA Uint32 배열로 읽는다. 과대/손상 파일은 명시 거부한다.
export function decodeMenuTitle(bytes) {
    if (!(bytes instanceof Uint8Array) || bytes.length < 54 || bytes[0] !== 66 || bytes[1] !== 77) throw new Error('타이틀 BMP 머리 오류');
    const data = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); // 원본 바이트 범위를 빌린다.
    const offset = data.getUint32(10, true), header = data.getUint32(14, true); // 픽셀 시작과 DIB 길이다.
    const width = data.getInt32(18, true), signedHeight = data.getInt32(22, true); // 방향을 포함한 치수다.
    if (header < 40 || 14 + header > offset || width < 1 || width > 4096 || !signedHeight || Math.abs(signedHeight) > 4096
        || data.getUint16(26, true) !== 1 || data.getUint16(28, true) !== 24 || data.getUint32(30, true) !== 0) throw new Error('타이틀은4096 이하 비압축24비트 BMP 필요');
    const height = Math.abs(signedHeight), stride = (width * 3 + 3) & ~3; // BMP 행 패딩이다.
    if (offset > bytes.length || stride * height > bytes.length - offset) throw new Error('타이틀 BMP 픽셀 잘림');
    const colors = new Uint32Array(width * height), rgba = new Uint8Array(colors.buffer); // 바이트 순서에 무관한 소유 RGBA다.
    // BMP 행 방향을 위에서 아래로 통일한다.
    for (let y = 0; y < height; y += 1) {
        const row = offset + stride * (signedHeight < 0 ? y : height - 1 - y); // 현재 원본 행이다.
        // BGR을 RGBA로 옮기며 팔레트로 양자화하지 않는다.
        for (let x = 0; x < width; x += 1) {
            const source = row + x * 3, target = (y * width + x) * 4; // 원본과 출력 위치다.
            rgba[target] = bytes[source + 2]; rgba[target + 1] = bytes[source + 1]; rgba[target + 2] = bytes[source]; rgba[target + 3] = 255;
        }
    }
    return { width, height, colors };
}

// 복사본에는 계층을 적용하지 않으며 같은 실제 범위의 TypedArray 보기는 공유한다.
export function menuTitleLayer(pixels) {
    return layers.get(pixels.buffer)?.find((layer) => layer.offset === pixels.byteOffset && layer.length === pixels.length) ?? null;
}

// 같은 표면의 현재 가림만 빌린다. RGB를 쓰지 않은 게임 표면에는 할당하지 않는다.
export function menuTitleMask(pixels) { return menuTitleLayer(pixels)?.mask ?? null; }

// 현재 표면의 별도 표시용 색과 UI 가림을 소유한다.
export class MenuTitleLayer {
    // 정확한 메모리 범위와 pitch/행 수를 등록한다.
    constructor(pixels, pitch, height) {
        if (!Number.isInteger(pitch) || !Number.isInteger(height) || pitch < 1 || height < 1 || pixels.length !== pitch * height) throw new RangeError('타이틀 표면 범위 오류');
        this.offset = pixels.byteOffset; this.length = pixels.length; // 다른 부분 보기와 구별할 범위다.
        this.pitch = pitch; this.height = height; // 실제 표면의 행 간격과 행 수다.
        this.mask = new Uint8Array(pixels.length); this.colors = new Uint32Array(pixels.length); // 별도 표시용 소유 버퍼다.
        const entries = layers.get(pixels.buffer) ?? []; // 같은 메모리의 독립 범위 목록이다.
        entries.push(this); layers.set(pixels.buffer, entries);
    }
    // 기존 GIF와 같은 비율 반올림/픽셀 중심 표본으로 보이는 타이틀만 기록한다.
    paint(image, position, height, clip) {
        if (!image || image.width < 1 || image.height < 1 || height < 1 || image.colors.length !== image.width * image.height) throw new RangeError('타이틀 그림/높이 오류');
        const width = Math.max(1, Math.round(image.width * height / image.height)); // GIF와 같은 확대 폭이다.
        const left = Math.max(0, clip.left, position.x), right = Math.min(this.pitch, clip.right, position.x + width); // 보이는 열 범위다.
        const top = Math.max(0, clip.top, position.y), bottom = Math.min(this.height, clip.bottom, position.y + height); // 보이는 행 범위다.
        // 클립 안의 행만 표본화한다.
        for (let y = top; y < bottom; y += 1) {
            const sy = Math.floor((2 * (y - position.y) + 1) * image.height / (2 * height)); // 중심 표본의 원본 행이다.
            // 실제 보이는 색과 마스크를 함께 기록한다.
            for (let x = left; x < right; x += 1) {
                const sx = Math.floor((2 * (x - position.x) + 1) * image.width / (2 * width)), at = y * this.pitch + x; // 원본/대상 위치다.
                this.mask[at] = 255; this.colors[at] = image.colors[sy * image.width + sx];
            }
        }
    }
    // dirty 사각형 안의 이전 타이틀만 지우고 바깥은 유지한다.
    clear(clip = { left: 0, top: 0, right: this.pitch, bottom: this.height }) {
        const left = Math.max(0, clip.left), right = Math.min(this.pitch, clip.right); // 행의 유효 열 범위다.
        if (left >= right) return;
        // 현재 클립의 유효 행만 지운다.
        for (let y = Math.max(0, clip.top); y < Math.min(this.height, clip.bottom); y += 1) this.mask.fill(0, y * this.pitch + left, y * this.pitch + right);
    }
    // 전체 RGBA 예약에서 변경 영역의 보이는 타이틀만 합친다.
    composite(output, width, rect = { left: 0, top: 0, right: width, bottom: this.height }) {
        if (width > this.pitch || output.length !== width * this.height) throw new RangeError('타이틀 합성 표면 범위 오류');
        // 출력 패딩을 제외하고 부분 갱신 영역을 합친다.
        for (let y = rect.top; y < rect.bottom; y += 1) {
            // 불투명 UI가 덮은 위치는 팔레트 출력대로 유지한다.
            for (let x = rect.left; x < rect.right; x += 1) if (this.mask[y * this.pitch + x]) output[y * width + x] = this.colors[y * this.pitch + x];
        }
    }
}

// 실제 메뉴 표면에 처음 RGB를 그릴 때만 계층을 생성한다.
export function paintMenuTitle(pixels, pitch, height, image, position, displayHeight, clip) {
    let layer = menuTitleLayer(pixels); // 같은 실제 표면의 기존 소유자다.
    if (!layer) layer = new MenuTitleLayer(pixels, pitch, height);
    layer.paint(image, position, displayHeight, clip);
    drawLayerFor(pixels)?.title(pixels, image, position, Math.max(1, Math.round(image.width * displayHeight / image.height)), displayHeight, clip);
}
