// 원본처럼 8비트 색 번호로 화면을 합성하는 표면 모듈이다. 모든 그림은 색 번호로 그리고,
// 표시 직전에 팔레트로 RGB 로 바꾼다(render/presenter.js). 원본 DIB 화면(8비트)과 같은 합성 결과를 얻기 위해서다.
// 사각형은 { left, top, right, bottom } 이며 right/bottom 은 포함하지 않는다(원본 ScreenRect 와 같음).
// 복원 기준: cpppj Renderer.cpp(DrawIndexedImage)·UberGump.cpp(Tile)·GumpVisual.cpp(DrawGumpLines).
// (2026-10-23 WB03-M1: 메인 메뉴 화면 합성을 위해 추가)

import { menuTitleLayer, menuTitleMask } from './menu-title-color.js'; // 같은 표면의 실제 쓰기만 RGB를 가린다.
import { drawLayerFor } from './draw-observer.js'; // 호스트의 선택적 표시 층이다. 웹에는 없다.
// 사각형의 네 좌표를 각각 bounds 안으로 제한한다(원본 ClipScreenRect). 결과가 비어 있을 수도 있다.
// 사용: 그림 출력 전에 클립 영역을 화면 경계와 겹칠 때 쓴다. (2026-10-23 WB03-M1)
export function clipRect(rect, bounds) {
    const clamp = (value, low, high) => Math.max(low, Math.min(value, high));
    return {
        left: clamp(rect.left, bounds.left, bounds.right),
        top: clamp(rect.top, bounds.top, bounds.bottom),
        right: clamp(rect.right, bounds.left, bounds.right),
        bottom: clamp(rect.bottom, bounds.top, bounds.bottom),
    };
}

// 색 번호 그림을 (left, top) 에 그린다(원본 Renderer DrawIndexedImage). pixels 는 pitch × height 의 색 번호 버퍼이며 클래스 없이 직접 쓸 수 있다(VFX 변환 커널의 단위 배율 경로가 쓴다).
// 투명 픽셀은 기존 색을 유지한다. clip 은 출력 제한 사각형(right/bottom 은 포함하지 않으며 표면 경계와 교차), colorMap 이 있으면 그림의 색 번호를 colorMap[번호] 로 바꿔 쓰고,
// shadow=true이면 불투명 픽셀에서 원본 그림 색 대신 현재 배경 색을 colorMap으로 변환한다. image 는 { width, height, indices, opacity } 이다.
// (2026-11-13 WB04-E378: IndexedSurface.drawImage 의 본문을 독립 함수로 분리, 동작 변경 없음)
export function drawIndexedImage(pixels, pitch, height, image, left, top, clip = { left: 0, top: 0, right: pitch, bottom: height }, colorMap = null, shadow = false) {
    if (shadow && !colorMap) throw new TypeError('그림자에는 배경 색 변환표가 필요합니다.');
    const area = clipRect(clip, { left: 0, top: 0, right: pitch, bottom: height });
    const startY = Math.max(top, area.top);
    const endY = Math.min(top + image.height, area.bottom);
    const startX = Math.max(left, area.left);
    const endX = Math.min(left + image.width, area.right);
    const { indices, opacity } = image;
    const titleMask = menuTitleMask(pixels); // 선택적 타이틀 가림이다.
    drawLayerFor(pixels)?.image(pixels, image, left, top, { left: startX, top: startY, right: endX, bottom: endY }, colorMap, shadow);
    // 클립 안에 들어오는 행만 처리한다.
    for (let y = startY; y < endY; y += 1) {
        const input = (y - top) * image.width - left;
        const output = y * pitch;
        // 불투명 픽셀만 써서 투명 영역의 기존 화면 값을 남긴다.
        for (let x = startX; x < endX; x += 1) {
            if (opacity[input + x]) {
                pixels[output + x] = colorMap ? colorMap[shadow ? pixels[output + x] : indices[input + x]] : indices[input + x];
                if (titleMask) titleMask[output + x] = 0;
            }
        }
    }
}

// 그림을 지정한 높이에 맞추되 비율·색 번호·투명도를 유지한다. 메뉴는 크기가 바뀔 때만 결과를 캐시한다.
export function fitImageToHeight(image, height) {
    if (image.height === height) return image;
    const width = Math.max(1, Math.round(image.width * height / image.height)); // 원래 비율을 정수 픽셀 폭으로 반올림한다.
    const indices = new Uint8Array(width * height), opacity = new Uint8Array(width * height); // 원본과 분리된 표시용 색 번호/투명도다.
    // 출력 픽셀 중심에 가장 가까운 원본 행을 선택한다.
    for (let y = 0; y < height; y += 1) {
        const sourceY = Math.floor((2 * y + 1) * image.height / (2 * height)); // 현재 원본 행이다.
        // 같은 원본 픽셀의 색과 투명도를 복사한다.
        for (let x = 0; x < width; x += 1) {
            const source = sourceY * image.width + Math.floor((2 * x + 1) * image.width / (2 * width)), target = y * width + x; // 원본/출력 위치다.
            indices[target] = image.indices[source]; opacity[target] = image.opacity[source];
        }
    }
    return { width, height, indices, opacity };
}

// 8비트 색 번호 화면 버퍼이다. pixels[y * width + x] 가 한 픽셀의 색 번호다.
// 사용: new IndexedSurface(1024, 768) 로 만들고 tile·drawImage·drawLines 로 합성한 뒤 표시기에 넘긴다. (2026-10-23 WB03-M1)
export class IndexedSurface {
    // 가로·세로 크기(정수 픽셀)로 표면을 만든다. 처음에는 모두 색 번호 0 이다.
    constructor(width, height) {
        if (!Number.isInteger(width) || !Number.isInteger(height) || width <= 0 || height <= 0) {
            throw new RangeError(`IndexedSurface: 잘못된 크기입니다: ${width}x${height}`);
        }
        // 가로 크기(픽셀)다.
        this.width = width;
        // 세로 크기(픽셀)다.
        this.height = height;
        // 색 번호 버퍼(가로×세로)다.
        this.pixels = new Uint8Array(width * height);
    }

    // 표면 전체를 나타내는 사각형이다.
    get bounds() {
        return { left: 0, top: 0, right: this.width, bottom: this.height };
    }

    // 표면 전체를 한 색 번호로 채운다.
    fill(color) {
        this.pixels.fill(color);
        menuTitleLayer(this.pixels)?.clear(); drawLayerFor(this.pixels)?.cover(this.bounds);
    }

    // 색 번호 그림을 (left, top) 에 그린다(원본 DrawIndexedImage). 투명 픽셀은 기존 색을 유지한다.
    // clip 은 출력 제한 사각형(생략 시 표면 전체), colorMap 이 있으면 그림의 색 번호를 colorMap[번호] 로 바꿔 쓴다.
    // image 는 { width, height, indices, opacity } 이다.
    // shadow=true이면 불투명 픽셀에서 원본 그림 색 대신 현재 배경 색을 colorMap으로 변환한다(Renderer::DrawIndexedImage). (2026-11-02 WB03-Z)
    drawImage(image, left, top, clip = this.bounds, colorMap = null, shadow = false) {
        drawIndexedImage(this.pixels, this.width, this.height, image, left, top, clip, colorMap, shadow);
    }

    // 그림을 rect 의 왼쪽 위부터 원본 크기 그대로 반복해 채운다(cpppj UberGump 의 Tile). 마지막 타일은 rect 에서 자른다.
    // 사용: 메인 메뉴의 구름 배경(gifcloud.gif)을 화면 (0,0) 기준으로 깔 때 쓴다.
    tile(image, rect = this.bounds) {
        // 영역 위에서 아래로 그림 높이만큼씩 내려간다.
        for (let y = rect.top; y < rect.bottom; y += image.height) {
            // 한 줄에서 왼쪽에서 오른쪽으로 그림 폭만큼씩 이동한다.
            for (let x = rect.left; x < rect.right; x += image.width) this.drawImage(image, x, y, rect);
        }
    }

    // 수평·수직 선 목록을 그린다(원본 VFX 선, 양 끝 포함). 각 선은 { x1, y1, x2, y2, color } 이다.
    // 원본 호출 순서대로 그려 겹치는 픽셀은 뒤 선이 덮는다. 대각선은 원본 UI 에 없으므로 오류다.
    drawLines(lines) {
        const mask = menuTitleMask(this.pixels); // 직교선의 같은 실제 가림이다.
        // 선을 주어진 순서대로 그린다.
        for (const line of lines) {
            if (line.x1 !== line.x2 && line.y1 !== line.y2) throw new Error('GUI 선이 수평/수직이 아닙니다.');
            const left = Math.max(0, Math.min(line.x1, line.x2));
            const top = Math.max(0, Math.min(line.y1, line.y2));
            const right = Math.min(this.width, Math.max(line.x1, line.x2) + 1);
            const bottom = Math.min(this.height, Math.max(line.y1, line.y2) + 1);
            if (left >= right || top >= bottom) continue;
            // 선이 덮는 각 행을 색 번호로 채운다.
            for (let y = top; y < bottom; y += 1) {
                this.pixels.fill(line.color & 255, y * this.width + left, y * this.width + right);
                if (mask) mask.fill(0, y * this.width + left, y * this.width + right);
            }
            drawLayerFor(this.pixels)?.cover({ left, top, right, bottom });
        }
    }
}
