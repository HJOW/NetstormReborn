// 18차 향상된 에셋을 논리 화면과 나란히 두 배 크기로 그리는 표시 전용 층이다(elecpj 전용). dotnetpj EnhancedLayer.cs 와 같은 규칙이다.
// 8비트 논리 화면은 그대로 두고 같은 그리기를 두 배로 한 번 더 한다. 입력·판정·캡처는 이 층을 읽지 않는다.
// 논리 픽셀마다 두 배 층의 2×2칸과 "그 칸을 그렸을 때의 논리 색"을 함께 기억한다. 표시할 때 논리 색이 기억한 색과 다르면 이 층을 모르는 경로가 덮어쓴 것이므로
// 그 칸은 논리 색을 2×2로 키워 쓴다. 그래서 연결하지 않은 그리기도 위치가 어긋나지 않는다.
// 사용: 공유 소스의 관찰 지점(webpj/www/render/draw-observer.js)이 표면마다 층을 얻어 그리기 함수를 부르고, 표시기는 compose 로 두 배 RGBA 를 만든다.
// (2026-12-25 E3015 EL-14-02 에서 추가)

// 층의 배율이다. 묶음 pack-2x 와 같다. (2026-12-25 E3015)
export const ENHANCED_SCALE = 2;
// 층의 값이 색 번호가 아니라 확정 RGB 임을 나타내는 최상위 바이트다. (2026-12-25 E3015)
const RGB = 0xff000000;
// 팔레트를 따르는 확정 색의 최상위 바이트다. 화면 팔레트가 그림의 팔레트와 다르면 논리 색을 쓴다. (2026-12-25 E3015)
const BOUND_RGB = 0xfe000000;
// 논리 화면의 현재 색을 그대로 키워 쓸 칸과, 곧 다시 그릴 칸이라 남은 색을 믿을 수 없는 칸이다. (2026-12-25 E3015)
const STALE = 0x100, UNKNOWN = 0x200;

// 한 축의 두 배 출력 칸마다 두 배 그림의 표본 번호를 만든다. (2026-12-25 E3015)
function axis(length, source, mirror) {
    const count = length * ENHANCED_SCALE, result = new Int32Array(count);
    // 출력 칸의 중심이 가리키는 원본 칸을 고른다.
    for (let i = 0; i < count; i += 1) {
        const at = Math.floor((2 * i + 1) * source / (2 * count));
        result[i] = mirror ? source - 1 - at : at;
    }
    return result;
}

// 한 표시 표면의 두 배 층이다. assets 는 { shape(image), picture(image), named(path), title(image), cells(buffer) } 를 주는 묶음이다. (2026-12-25 E3015)
export class EnhancedLayer {
    // 묶음, 표면의 행 간격과 행 수, 두 배 색(최상위 바이트가 0이면 색 번호), 칸마다의 기억한 논리 색, 마지막으로 그린 그림의 팔레트다.
    #assets; #pitch; #height; #colors; #known; #bound = null; #match = new Uint8Array(256); #matchLookup = null; #matchBound = null;

    // 표면과 같은 크기의 층을 만든다. 처음에는 모든 칸이 논리 색을 쓴다.
    constructor(assets, pitch, height) {
        if (!assets || !Number.isInteger(pitch) || !Number.isInteger(height) || pitch < 1 || height < 1) throw new RangeError('향상 표시 층의 묶음 또는 크기 오류');
        this.#assets = assets; this.#pitch = pitch; this.#height = height;
        this.#colors = new Uint32Array(pitch * height * ENHANCED_SCALE * ENHANCED_SCALE); this.#known = new Uint16Array(pitch * height).fill(STALE);
    }

    // 표면의 행 간격과 행 수다.
    get pitch() { return this.#pitch; }
    // 표면의 행 수를 돌려준다.
    get height() { return this.#height; }

    // 불투명하게 한 번에 덮는 영역을 논리 색 그대로 쓰게 한다.
    cover(rect) { this.#mark(rect, STALE); }
    // 곧 배경부터 다시 그릴 영역의 이전 그림을 버린다.
    forget(rect) { this.#mark(rect, UNKNOWN); }

    // 영역의 상태를 한 값으로 바꾼다.
    #mark(rect, state) {
        const left = Math.max(0, rect.left), right = Math.min(this.#pitch, rect.right), bottom = Math.min(this.#height, rect.bottom);
        if (left >= right) return;
        // 화면 안의 행만 바꾼다.
        for (let y = Math.max(0, rect.top); y < bottom; y += 1) this.#known.fill(state, y * this.#pitch + left, y * this.#pitch + right);
    }

    // 확대하지 않는 그림 한 장을 그린다. 논리 화면에 그리기 직전에 부른다. area 는 그림과 화면이 겹친 영역이다.
    image(pixels, image, left, top, area, colors, shadow) {
        if (area.left >= area.right || area.top >= area.bottom) return;
        const shape = this.#assets.shape(image), known = this.#known, { indices, opacity } = image;
        if (!shape) {
            if (!colors && !shadow && this.#unshaped(pixels, image, left, top, area)) return;
            // 두 배 그림이 없는 그림은 덮은 칸만 논리 색으로 돌린다.
            for (let y = area.top; y < area.bottom; y += 1) {
                let input = (y - top) * image.width + area.left - left, at = y * this.#pitch + area.left;
                // 불투명 화소가 덮는 칸의 이전 두 배 그림을 무효로 표시한다.
                for (let x = area.left; x < area.right; x += 1, input += 1, at += 1) if (opacity[input]) known[at] = STALE;
            }
            return;
        }
        // 한 행의 각 논리 픽셀과 그 2×2칸을 함께 그린다.
        for (let y = area.top; y < area.bottom; y += 1) {
            let input = (y - top) * image.width + area.left - left, at = y * this.#pitch + area.left, source = ((y - top) * shape.width + area.left - left) * ENHANCED_SCALE;
            // 행의 각 화소와 대응하는 2×2 칸을 함께 그린다.
            for (let x = area.left; x < area.right; x += 1, input += 1, at += 1, source += ENHANCED_SCALE) {
                const opaque = opacity[input] !== 0, old = pixels[at];
                this.#block(shape, source, 1, shape.width, at, y, x, opaque, old, !opaque ? old : colors ? colors[shadow ? old : indices[input]] : indices[input], colors, shadow, false);
            }
        }
    }

    // 셰이프가 아닌 그림 가운데 구름과 안내 그림을 그린다. 처리했으면 true 다.
    #unshaped(pixels, image, left, top, area) {
        const cells = this.#assets.cells(image.indices.buffer);
        if (cells) { this.#cells(image.indices, cells, image.indices.byteOffset + (area.top - top) * image.width + area.left - left, image.width, area); return true; }
        const picture = this.#assets.picture(image);
        if (!picture) return false;
        this.#picture(picture, left, top, image.width, image.height, area, (x, y) => { const at = (y - top) * image.width + x - left; return image.opacity[at] ? image.indices[at] : -1; });
        return true;
    }

    // 배율·뒤집기 그림의 두 배 표본 위치를 미리 계산한다. (left, top)·(width, height)는 표시 사각형이다.
    map(image, left, top, width, height, mirrorX, mirrorY, colors, translated) {
        const shape = this.#assets.shape(image);
        return { shape, left, top, columns: shape ? axis(width, shape.width, mirrorX) : null, rows: shape ? axis(height, shape.height, mirrorY) : null, colors, translated };
    }

    // 배율·뒤집기 그림의 한 논리 픽셀을 그린다. opaque 는 논리 화면에 실제로 썼는지, old·ink 는 쓰기 전후의 논리 색이다.
    mapped(map, x, y, opaque, old, ink) {
        const at = y * this.#pitch + x, shape = map.shape;
        if (!shape) { if (opaque) this.#known[at] = STALE; return; }
        const column = (x - map.left) * ENHANCED_SCALE, row = (y - map.top) * ENHANCED_SCALE, u = map.columns[column], v = map.rows[row] * shape.width;
        this.#block(shape, v + u, map.columns[column + 1] - u, map.rows[row + 1] * shape.width - v, at, y, x, opaque, old, ink, map.colors, map.translated, true);
    }

    // 논리 픽셀 하나의 2×2칸을 갱신한다. input 은 왼쪽 위 칸의 두 배 그림 위치, stepX·stepY 는 오른쪽·아래 칸까지의 간격이다.
    #block(shape, input, stepX, stepY, at, y, x, opaque, old, ink, colors, shadow, keyed) {
        const state = this.#known[at], { opacity } = shape;
        // 두 배 그림의 윤곽은 원본보다 반 픽셀쯤 넓을 수 있다. 바탕을 모르는 칸에는 넓히지 않는다.
        if (!opaque && (state === UNKNOWN || (opacity[input] | opacity[input + stepX] | opacity[input + stepY] | opacity[input + stepX + stepY]) === 0)) return;
        const layer = this.#colors, target = (y * this.#pitch * ENHANCED_SCALE + x) * ENHANCED_SCALE, below = target + this.#pitch * ENHANCED_SCALE;
        if (state !== old) layer[target] = layer[target + 1] = layer[below] = layer[below + 1] = state === UNKNOWN && !shadow ? ink : old;
        this.#paint(shape, input, target, ink, colors, shadow, keyed);
        this.#paint(shape, input + stepX, target + 1, ink, colors, shadow, keyed);
        this.#paint(shape, input + stepY, below, ink, colors, shadow, keyed);
        this.#paint(shape, input + stepX + stepY, below + 1, ink, colors, shadow, keyed);
        this.#known[at] = ink;
    }

    // 두 배 층의 한 칸을 그린다. keyed 면 변환 출력의 투명색 255 를 건너뛴다.
    #paint(shape, input, target, ink, colors, shadow, keyed) {
        if (shape.opacity[input] === 0) return;
        const source = shape.indices[input];
        if (shadow) {
            // 확정 RGB 위의 그림자는 색 변환표를 쓸 수 없으므로 논리 결과 색을 쓴다.
            if (keyed && source === 255) return;
            const current = this.#colors[target];
            this.#colors[target] = current > 255 ? ink : colors[current];
            return;
        }
        const color = colors ? colors[source] : source;
        if (keyed && color === 255) return;
        this.#colors[target] = color;
    }

    // 원시 복사 한 번을 처리한다. 알려진 그림의 일부면 두 배 그림을, 아니면 논리 색을 쓴다. (left, top)은 원본 (0,0)의 화면 위치다.
    bitmap(pixels, source, stride, left, top, area) {
        const picture = this.#assets.picture({ indices: source });
        if (picture) this.named(pixels, picture, left, top, stride, Math.floor(source.length / stride), area); else this.cover(area);
    }

    // 논리 화면에 방금 그린 그림을 두 배 그림으로 바꿔 표시한다. picture 는 경로 문자열이거나 준비된 그림이다.
    named(pixels, picture, left, top, width, height, area) {
        const found = typeof picture === 'string' ? this.#assets.named(picture) : picture;
        if (found) this.#picture(found, left, top, width, height, area, (x, y) => pixels[y * this.#pitch + x]); else this.cover(area);
    }

    // 메뉴 타이틀의 고해상도 RGB 그림을 두 배 크기로 표본해 표시한다.
    title(pixels, image, position, width, height, area) { this.#picture(this.#assets.title(image), position.x, position.y, width, height, area, (x, y) => pixels[y * this.#pitch + x]); }

    // RGB 그림을 화면의 (left, top)~(폭, 높이)에 맞춰 area 안에만 그린다. ink(x, y)는 그 칸의 논리 색이며 음수면 투명이다.
    #picture(picture, left, top, width, height, area, ink) {
        const x0 = Math.max(0, area.left, left), x1 = Math.min(this.#pitch, area.right, left + width), y0 = Math.max(0, area.top, top), y1 = Math.min(this.#height, area.bottom, top + height);
        if (x0 >= x1 || y0 >= y1) return;
        const colors = picture.scaled(width * ENHANCED_SCALE, height * ENHANCED_SCALE), layer = this.#colors, tag = picture.palette ? BOUND_RGB : RGB, stride = width * ENHANCED_SCALE;
        if (picture.palette) this.#bound = picture.palette;
        // 불투명 색에는 종류 표시를 붙이고 투명 색은 논리 색 번호로 바꾼다.
        const tagged = (color, index) => color >>> 24 === 0 ? index : (color & 0xffffff) + tag;
        // 실제로 그린 논리 행마다 두 행을 옮긴다.
        for (let y = y0; y < y1; y += 1) {
            let source = (y - top) * ENHANCED_SCALE * stride + (x0 - left) * ENHANCED_SCALE, target = (y * this.#pitch * ENHANCED_SCALE + x0) * ENHANCED_SCALE;
            // 잉크가 있는 화소마다 2×2 색에 팔레트 번호 표시를 붙여 층에 쓴다.
            for (let x = x0; x < x1; x += 1, source += ENHANCED_SCALE, target += ENHANCED_SCALE) {
                const index = ink(x, y); if (index < 0) continue;
                const below = target + this.#pitch * ENHANCED_SCALE;
                layer[target] = tagged(colors[source], index); layer[target + 1] = tagged(colors[source + 1], index);
                layer[below] = tagged(colors[source + stride], index); layer[below + 1] = tagged(colors[source + stride + 1], index);
                this.#known[y * this.#pitch + x] = index;
            }
        }
    }

    // 색 번호 버퍼의 사각형 복사를 처리한다. 움직이는 구름이면 두 배 구름을, 아니면 논리 색을 쓴다. first 는 읽기 시작한 위치다.
    blit(pixels, source, first, sourcePitch, target) {
        const cells = this.#assets.cells(source.buffer);
        if (cells) this.#cells(source, cells, source.byteOffset + first, sourcePitch, target); else this.cover(target);
    }

    // 원본 칸마다의 2×2 색 번호를 화면 안의 영역에 그린다. from 은 버퍼 처음부터 센 시작 위치다.
    #cells(source, cells, from, sourcePitch, target) {
        const layer = this.#colors, { values, origin } = cells;
        // 복사한 행만 처리한다. 한 칸이 네 표시 칸을 만든다.
        for (let y = target.top; y < target.bottom; y += 1) {
            let at = y * this.#pitch + target.left, input = from + (y - target.top) * sourcePitch, upper = (y * this.#pitch * ENHANCED_SCALE + target.left) * ENHANCED_SCALE;
            // 논리 칸마다 원본의 2×2 색을 층에 옮긴다.
            for (let x = target.left; x < target.right; x += 1, at += 1, input += 1, upper += ENHANCED_SCALE) {
                const cell = values[origin[input]], lower = upper + this.#pitch * ENHANCED_SCALE;
                layer[upper] = cell & 255; layer[upper + 1] = cell >>> 8 & 255; layer[lower] = cell >>> 16 & 255; layer[lower + 1] = cell >>> 24;
                this.#known[at] = source[input - source.byteOffset];
            }
        }
    }

    // 논리 화면의 행 이동과 같은 이동을 한다. 인자는 scrollScreenPixels 와 같다.
    scroll(width, height, x, y, regionWidth, regionHeight, dx, dy) {
        const pitch = this.#pitch, wide = pitch * ENHANCED_SCALE, columns = regionWidth - Math.abs(dx), rows = regionHeight - Math.abs(dy);
        const sourceX = x + Math.max(dx, 0), targetX = x + Math.max(-dx, 0);
        // 아래로 복사할 때는 뒤쪽 행부터 옮겨 겹친 원본을 보존한다.
        for (let index = 0; index < rows; index += 1) {
            const row = dy > 0 ? index : rows - 1 - index, from = y + Math.max(dy, 0) + row, to = y + Math.max(-dy, 0) + row;
            this.#known.copyWithin(to * pitch + targetX, from * pitch + sourceX, from * pitch + sourceX + columns);
            // 두 배 층의 두 행도 같은 거리만큼 옮긴다. 위아래 순서는 논리 행의 순서를 따른다.
            for (let half = 0; half < ENHANCED_SCALE; half += 1) {
                const line = dy > 0 ? half : ENHANCED_SCALE - 1 - half, source = (from * ENHANCED_SCALE + line) * wide + sourceX * ENHANCED_SCALE;
                this.#colors.copyWithin((to * ENHANCED_SCALE + line) * wide + targetX * ENHANCED_SCALE, source, source + columns * ENHANCED_SCALE);
            }
        }
    }

    // 다른 표면의 층에서 같은 사각형을 옮겨 온다. 두 표면의 행 간격은 달라도 된다.
    copyFrom(other, rect) {
        const left = Math.max(0, rect.left), right = Math.min(this.#pitch, other.#pitch, rect.right), bottom = Math.min(this.#height, other.#height, rect.bottom);
        if (left >= right) return;
        if (other.#bound) this.#bound = other.#bound;
        // 논리 행 하나와 그에 딸린 두 행을 옮긴다.
        for (let y = Math.max(0, rect.top); y < bottom; y += 1) {
            this.#known.set(other.#known.subarray(y * other.#pitch + left, y * other.#pitch + right), y * this.#pitch + left);
            // 복사 영역의 두 배 색 행을 다른 층에서 가져온다.
            for (let line = y * ENHANCED_SCALE; line < (y + 1) * ENHANCED_SCALE; line += 1) {
                const source = (line * other.#pitch + left) * ENHANCED_SCALE;
                this.#colors.set(other.#colors.subarray(source, source + (right - left) * ENHANCED_SCALE), (line * this.#pitch + left) * ENHANCED_SCALE);
            }
        }
    }

    // 논리 화면과 두 배 층을 합쳐 사각형 안의 두 배 RGBA 를 만든다.
    // pixels 는 폭이 width 인 논리 화면, lookup 은 256색의 RGBA(R 이 최하위 바이트), title 은 메뉴 타이틀 층(없으면 null), output 의 폭은 width×2 다.
    compose(pixels, width, lookup, title, output, rect) {
        const pitch = this.#pitch, layer = this.#colors, known = this.#known, match = this.#matching(lookup), wide = width * ENHANCED_SCALE;
        // 기억한 색과 같으면 두 배 그림을, 다르면 논리 색을 키워 쓴다.
        for (let y = rect.top; y < rect.bottom; y += 1) {
            let at = y * pitch + rect.left, source = (y * pitch * ENHANCED_SCALE + rect.left) * ENHANCED_SCALE, target = (y * wide + rect.left) * ENHANCED_SCALE;
            // 논리 화소와 두 배 층을 합쳐 출력 2×2 화소를 만든다.
            for (let x = rect.left; x < rect.right; x += 1, at += 1, source += ENHANCED_SCALE, target += ENHANCED_SCALE) {
                const ink = pixels[y * width + x], current = known[at] === ink;
                if (title !== null && title.mask[at] !== 0 && !(current && layer[source] > 255)) { output[target] = output[target + 1] = output[target + wide] = output[target + wide + 1] = title.colors[at]; continue; }
                if (!current) { output[target] = output[target + 1] = output[target + wide] = output[target + wide + 1] = lookup[ink]; continue; }
                const lower = source + pitch * ENHANCED_SCALE, a = layer[source], b = layer[source + 1], c = layer[lower], d = layer[lower + 1];
                // 색 번호는 현재 팔레트를 쓰므로 번개·날씨 효과가 그대로 적용된다. 팔레트를 따르는 확정 색은 그 번호의 색이 그림과 같을 때만 쓴다.
                output[target] = a <= 255 ? lookup[a] : a >= RGB ? a : match[ink] ? a | RGB : lookup[ink];
                output[target + 1] = b <= 255 ? lookup[b] : b >= RGB ? b : match[ink] ? b | RGB : lookup[ink];
                output[target + wide] = c <= 255 ? lookup[c] : c >= RGB ? c : match[ink] ? c | RGB : lookup[ink];
                output[target + wide + 1] = d <= 255 ? lookup[d] : d >= RGB ? d : match[ink] ? d | RGB : lookup[ink];
            }
        }
    }

    // 그림의 팔레트와 지금 화면 팔레트가 같은 번호의 표다. 어느 한쪽이 바뀔 때만 다시 만든다.
    #matching(lookup) {
        if (this.#matchLookup === lookup && this.#matchBound === this.#bound) return this.#match;
        // 같은 번호가 같은 색인지 비교한다.
        for (let i = 0; i < 256; i += 1) this.#match[i] = this.#bound !== null && this.#bound[i] === lookup[i] ? 1 : 0;
        this.#matchLookup = lookup; this.#matchBound = this.#bound;
        return this.#match;
    }
}
