// 18차 향상된 에셋 묶음(pack-2x)의 그림을 원본 그림에 대응시키고, 화면 표면마다 두 배 층을 관리한다(elecpj 전용). dotnetpj EnhancedAssets.cs·EnhancedShapes.cs·EnhancedPicture.cs 와 같은 규칙이다.
// 사용: const drawing = new EnhancedDrawing(() => 전체 다시 그리기); setDrawObserver(drawing); drawing.use(await loadEnhancedAssets(장치)); 끌 때는 drawing.use(null).
//   관찰자는 꺼져 있을 때도 그림의 출처를 기억하므로, 게임 중에 켜도 이미 읽은 그림에 바로 적용된다.
// 파일 검증은 메인 프로세스(main/enhanced-pack-verify.js)가 끝낸 뒤이며 이 모듈은 Node API 를 쓰지 않는다. 묶음에 없는 그림은 원본을 그대로 쓴다.
// (2026-12-25 E3015 EL-14-02 에서 추가)
import { GamePalette, buildRgbaLookup, buildScreenPalette } from '../../../webpj/www/assets/palette.js';
import { decodeBackgroundGif } from '../../../webpj/www/assets/gif.js';
import { ENHANCED_SCALE, EnhancedLayer } from './enhanced-layer.js';
import { decodeEnhancedShape, parseEnhancedShapePack } from './enhanced-pack.js';

// 한 번에 계산하는 구름 행 수다. 큰 그림을 바꾸는 동안 화면이 멈추지 않게 나눈다. (2026-12-25 E3015)
const DITHER_ROWS = 32;
// 데이터 폴더 기준 경로를 묶음 목록의 표기(소문자, '/')로 맞춘다. (2026-12-25 E3015)
const packPath = path => String(path).replaceAll('\\', '/').replace(/^\/+/u, '').toLowerCase();

// 한 축의 출력 칸마다 섞을 두 입력 칸과 두 번째 칸의 가중치(0~256)를 만든다. (2026-12-25 E3015)
function blendAxis(source, target) {
    const first = new Int32Array(target), second = new Int32Array(target), weight = new Int32Array(target);
    // 출력 칸 중심의 입력 위치를 256분의 1 단위로 구한다.
    for (let i = 0; i < target; i += 1) {
        const at = Math.min(Math.max(Math.trunc((2 * i + 1) * source * 128 / target) - 128, 0), (source - 1) * 256);
        first[i] = at >> 8; second[i] = Math.min(first[i] + 1, source - 1); weight[i] = at & 255;
    }
    return { first, second, weight };
}

// 두 배 층에 그릴 RGB 그림 한 장이다. colors 는 R 이 최하위 바이트인 RGBA 이고 알파 0 은 투명이다. palette 는 이 색을 만든 256색(없으면 화면 팔레트와 무관)이다. (2026-12-25 E3015)
export class EnhancedPicture {
    // 마지막으로 쓴 크기의 그림이다. 다시 그릴 때마다 표본을 계산하지 않게 한다.
    #scaled = null;
    // 크기와 색 수가 맞는 그림만 받는다.
    constructor(width, height, colors, palette = null, canvas = null) {
        if (width < 1 || height < 1 || colors.length !== width * height || (palette !== null && palette.length !== 256)) throw new RangeError('향상 그림의 크기 오류');
        this.width = width; this.height = height; this.colors = colors; this.palette = palette; this.canvas = canvas; Object.freeze(this);
    }
    // 지정한 크기의 색이다. 크기가 다르면 이웃 네 칸을 섞는다. 결과는 다음 크기 변경까지 유효하다.
    scaled(width, height) {
        if (width === this.width && height === this.height) return this.colors;
        if (this.#scaled?.width === width && this.#scaled.height === height) return this.#scaled.colors;
        const output = new Uint32Array(width * height), columns = blendAxis(this.width, width), rows = blendAxis(this.height, height), { colors } = this;
        // 가로·세로 가중치는 각각 0~256이다.
        for (let y = 0; y < height; y += 1) {
            const top = rows.first[y] * this.width, bottom = rows.second[y] * this.width, down = rows.weight[y];
            // 가로 칸마다 이웃 네 색을 섞어 늘린 그림을 만든다.
            for (let x = 0; x < width; x += 1) {
                const left = columns.first[x], right = columns.second[x], across = columns.weight[x], a = colors[top + left], b = colors[top + right], c = colors[bottom + left], d = colors[bottom + right];
                // 투명 칸의 색은 의미가 없으므로 경계에서는 가까운 한 칸만 쓴다.
                if ((a & b & c & d) >>> 24 !== 255) { output[y * width + x] = down < 128 ? (across < 128 ? a : b) : (across < 128 ? c : d); continue; }
                let color = 0;
                // 세 채널을 같은 반올림으로 섞는다.
                for (let shift = 0; shift <= 16; shift += 8) {
                    const upper = (a >>> shift & 255) * (256 - across) + (b >>> shift & 255) * across, lower = (c >>> shift & 255) * (256 - across) + (d >>> shift & 255) * across;
                    color |= (upper * (256 - down) + lower * down + 32768) >>> 16 << shift;
                }
                output[y * width + x] = color + 0xff000000;
            }
        }
        this.#scaled = { width, height, colors: output };
        return output;
    }
}

// RGB 그림을 정해진 색 번호만으로 나타내고 원본 칸마다 2×2 번호를 묶는다. 가까운 색 하나로 바꾸며 생긴 차이는 이웃 칸에 나눈다(Floyd–Steinberg).
// 구름은 미션마다 팔레트가 다르고 그 위에 그림자가 지므로 RGB 대신 색 번호가 필요하다. pause 는 계산을 나눌 때 쉬는 약속을 준다. (2026-12-25 E3015)
export async function ditherCells(picture, indices, pause = () => Promise.resolve()) {
    const used = [...new Set(indices)].sort((a, b) => a - b), { width, height, colors, palette } = picture, result = new Uint8Array(width * height);
    const red = used.map(i => (palette[i] & 255) * 16), green = used.map(i => (palette[i] >>> 8 & 255) * 16), blue = used.map(i => (palette[i] >>> 16 & 255) * 16);
    // 현재 행과 다음 행에 남은 차이(16분의 1 단위, 채널 셋)다. 양 끝에 여유 한 칸을 둔다.
    let current = new Int32Array((width + 2) * 3), next = new Int32Array((width + 2) * 3);
    // 위에서 아래로 처리하며 차이는 오른쪽과 다음 행으로만 간다.
    for (let y = 0; y < height; y += 1) {
        if (y % DITHER_ROWS === 0) await pause();
        // 한 행의 화소를 오차를 반영해 팔레트 색으로 바꾼다.
        for (let x = 0; x < width; x += 1) {
            const color = colors[y * width + x], slot = (x + 1) * 3, r = (color & 255) * 16 + current[slot], g = (color >>> 8 & 255) * 16 + current[slot + 1], b = (color >>> 16 & 255) * 16 + current[slot + 2];
            let best = Infinity, chosen = 0;
            // 쓸 수 있는 번호 중 가장 가까운 색을 고른다.
            for (let i = 0; i < used.length; i += 1) {
                const dr = r - red[i], dg = g - green[i], db = b - blue[i], distance = dr * dr + dg * dg + db * db;
                if (distance < best) { best = distance; chosen = i; }
            }
            result[y * width + x] = used[chosen];
            const errors = [r - red[chosen], g - green[chosen], b - blue[chosen]];
            // 남은 차이를 오른쪽 7, 왼쪽 아래 3, 아래 5, 오른쪽 아래 1의 비율로 넘긴다.
            for (let channel = 0; channel < 3; channel += 1) {
                const error = errors[channel];
                current[slot + 3 + channel] += Math.trunc(error * 7 / 16); next[slot - 3 + channel] += Math.trunc(error * 3 / 16);
                next[slot + channel] += Math.trunc(error * 5 / 16); next[slot + 3 + channel] += Math.trunc(error / 16);
            }
        }
        [current, next] = [next, current]; next.fill(0);
    }
    const cells = new Uint32Array(indices.length), columns = width / ENHANCED_SCALE;
    // 원본 칸마다 네 칸을 한 값으로 묶는다.
    for (let i = 0; i < cells.length; i += 1) {
        const at = (Math.floor(i / columns) * width + i % columns) * ENHANCED_SCALE;
        cells[i] = result[at] | result[at + 1] << 8 | result[at + width] << 16 | result[at + width + 1] << 24;
    }
    return cells;
}

// 검증을 마친 묶음의 내용이다. 셰이프는 처음 쓸 때 풀고, 그림은 처음 필요할 때 읽어 준비되면 ready 를 부른다. (2026-12-25 E3015)
export class EnhancedAssets {
    // 묶음 목록·셰이프 표·커서와, 데이터 경로의 원본 표기·파일 읽기·PNG 해독 장치다.
    #manifest; #shapePack; #shapes = new Map(); #cursors = new Map(); #sources; #read; #decode; #pictures = new Map(); #cells = new Map(); #titles = new WeakMap(); #failed; #ready; #shapeBytes;

    // devices: { manifest, shapes, cursors, sources(소문자 경로 → 실제 경로), read(종류, 경로) → 바이트 약속, decode(PNG 바이트) → { width, height, colors, canvas } 약속, ready(), failed(오류) }
    constructor({ manifest, shapes, cursors, sources, read, decode, ready = () => {}, failed = () => {} }) {
        this.#manifest = manifest; this.#shapePack = parseEnhancedShapePack(shapes); this.#sources = sources; this.#read = read; this.#decode = decode; this.#ready = ready; this.#failed = failed;
        if (this.#shapePack.scale !== ENHANCED_SCALE) throw new RangeError('향상 셰이프의 배율이 2가 아닙니다: ' + this.#shapePack.scale);
        this.#shapeBytes = manifest.sources.find(source => source.path === 'd/_shapes.shp')?.bytes ?? -1; // 원천 셰이프 파일의 크기다.
        const pack = parseEnhancedShapePack(cursors);
        // 커서는 18개뿐이므로 바로 푼다. 프레임 번호가 RT_CURSOR 번호다.
        for (const { block, frame } of pack.entries.values()) this.#cursors.set(frame, decodeEnhancedShape(pack, block, frame));
    }

    // 묶음에 담긴 셰이프 수다.
    get shapeCount() { return this.#shapePack.entries.size; }
    // RT_CURSOR 번호의 두 배 커서다. 색 번호 0은 검정, 1은 흰색이다. 없으면 null 이다.
    cursor(resource) { return this.#cursors.get(resource) ?? null; }

    // 원본 셰이프 그림의 두 배 그림이다. 원천 파일이 아닌 저장소의 그림이거나 크기가 정확히 두 배가 아니면 쓰지 않는다.
    shape({ block, frame, size }, image) {
        if (size !== this.#shapeBytes) return null;
        const key = block + ':' + frame, cached = this.#shapes.get(key);
        if (cached !== undefined) return cached;
        let shape = null;
        try { shape = decodeEnhancedShape(this.#shapePack, block, frame); } catch (error) { this.#failed(error); }
        if (shape && (shape.width !== image.width * ENHANCED_SCALE || shape.height !== image.height * ENHANCED_SCALE)) shape = null;
        this.#shapes.set(key, shape);
        return shape;
    }

    // 원본 GIF 의 두 배 RGB 그림이다. 아직 읽지 않았으면 읽기를 시작하고 null 을 돌려준다. 준비되면 ready 가 화면을 다시 그리게 한다.
    picture(path) {
        const key = packPath(path), known = this.#pictures.get(key);
        if (known !== undefined) return known;
        this.#pictures.set(key, null);
        const entry = this.#entry(key);
        if (entry) this.#loadPicture(entry).then(picture => { this.#pictures.set(key, picture); this.#ready(); }, error => this.#failed(error));
        return null;
    }

    // 묶음 목록에서 그림을 찾는다. 원천 GIF 나 팔레트가 현재 게임 자료와 다르면 쓰지 않는다.
    #entry(key) { const entry = this.#manifest.gif.find(gif => gif.source === key); return entry && this.#sources[entry.source] && this.#sources[entry.palette] ? entry : null; }

    // PNG 와 그 그림을 만든 팔레트를 함께 읽는다. 게임 화면처럼 0번은 검정, 255번은 흰색으로 본다.
    async #loadPicture(entry) {
        const [png, palette] = await Promise.all([this.#read('pack', entry.output), this.#read('data', this.#sources[entry.palette])]), image = await this.#decode(png);
        return new EnhancedPicture(image.width, image.height, image.colors, buildRgbaLookup(buildScreenPalette(GamePalette.parse(palette)).rgb), image.canvas ?? null);
    }

    // 구름 그림의 2×2 색 번호다. count 는 원본 버퍼의 칸 수다. 아직 준비되지 않았으면 준비를 시작하고 null 을 돌려준다.
    cells(path, count) {
        const key = packPath(path), known = this.#cells.get(key);
        if (known !== undefined) return known;
        this.#cells.set(key, null);
        const entry = this.#entry(key);
        if (entry) this.#loadCells(entry, count).then(cells => { this.#cells.set(key, cells); this.#ready(); }, error => this.#failed(error));
        return null;
    }

    // 두 배 그림과 원본 GIF 의 색 번호로 구름 칸을 만든다. 크기가 다르면 null 이다.
    async #loadCells(entry, count) {
        const [picture, bytes] = await Promise.all([this.#loadPicture(entry), this.#read('data', this.#sources[entry.source])]), original = decodeBackgroundGif(bytes);
        if (original.indices.length !== count || picture.width !== original.width * ENHANCED_SCALE || picture.height !== original.height * ENHANCED_SCALE) return null;
        return ditherCells(picture, original.indices, () => new Promise(resolve => setTimeout(resolve, 0)));
    }

    // 메뉴 타이틀의 고해상도 BMP 를 그림으로 본다. 같은 BMP 는 한 번만 만든다.
    title(image) {
        let picture = this.#titles.get(image);
        if (!picture) { picture = new EnhancedPicture(image.width, image.height, image.colors); this.#titles.set(image, picture); }
        return picture;
    }
}

// 공유 그리기 소스의 관찰자다. 화면 표면마다 층 하나를 두고 그림의 출처를 기억한다. (2026-12-25 E3015)
export class EnhancedDrawing {
    // 켜져 있는 묶음, 표면(ArrayBuffer)별 층과 크기, 그림 객체/색 번호 배열의 출처, 움직이는 버퍼의 출처다.
    #assets = null; #surfaces = new WeakMap(); #layers = new WeakMap(); #shapes = new WeakMap(); #paths = new WeakMap(); #buffers = new WeakMap(); #redraw; #view;

    // redraw 는 켜고 끌 때와 그림이 준비됐을 때 화면 전체를 다시 그리게 한다.
    constructor(redraw = () => {}) {
        this.#redraw = redraw;
        // 층이 그림을 찾을 때 쓰는 좁은 보기다. 층은 출처 표나 켜짐 상태를 직접 알지 못한다.
        this.#view = Object.freeze({
            shape: image => { const source = this.#shapes.get(image); return source ? this.#assets.shape(source, image) : null; },
            picture: image => { const path = this.#paths.get(image.indices); return path === undefined ? null : this.#assets.picture(path); },
            named: path => this.#assets.picture(path), title: image => this.#assets.title(image),
            cells: buffer => { const source = this.#buffers.get(buffer); if (!source) return null; const values = this.#assets.cells(source.path, source.origin.length); return values ? { values, origin: source.origin } : null; },
        });
    }

    // 켜져 있는 묶음이다. 꺼져 있으면 null 이다.
    get assets() { return this.#assets; }

    // 묶음을 켜거나 null 로 끈다. 이전 층은 버리고 다음 그리기부터 새로 채운다.
    use(assets) { this.#assets = assets ?? null; this.#layers = new WeakMap(); this.#redraw(); }
    // 비동기로 준비한 그림을 쓰도록 화면을 다시 그린다.
    refresh() { if (this.#assets) this.#redraw(); }

    // 실제 화면 표면이 새로 만들어졌다. 층은 켜져 있을 때 처음 그리며 만든다.
    watch(pixels, pitch, height) { this.#surfaces.set(pixels.buffer, { offset: pixels.byteOffset, length: pixels.length, pitch, height }); }

    // 켜져 있고 실제 화면 표면이면 그 층이다.
    layerFor(pixels) {
        if (this.#assets === null) return null;
        const known = this.#layers.get(pixels.buffer);
        const surface = this.#surfaces.get(pixels.buffer);
        if (!surface || surface.offset !== pixels.byteOffset || surface.length !== pixels.length) return null;
        if (known) return known;
        const layer = new EnhancedLayer(this.#view, surface.pitch, surface.height); this.#layers.set(pixels.buffer, layer);
        return layer;
    }

    // 표면 사이의 사각형 복사를 층에도 한다.
    copy(source, sourcePitch, target, targetPitch, rect) {
        const from = this.layerFor(source), to = this.layerFor(target);
        if (from && to) to.copyFrom(from, rect); else to?.cover(rect);
    }

    // 해독한 그림의 출처를 기억한다. 그림이 사라지면 함께 사라진다. 커서처럼 색 번호 배열이 없는 그림은 객체로 찾는다.
    nameImage(image, path) { this.#paths.set(image.indices ?? image, packPath(path)); }
    // 해독한 셰이프의 블록·프레임과 저장소 크기를 기억한다. 글꼴 등 다른 저장소의 그림은 묶음이 크기로 걸러 낸다.
    nameShape(image, database, block, frame) { this.#shapes.set(image, { block, frame, size: database.bytes.length }); }
    // 자리를 옮기는 색 번호 버퍼를 등록하고 칸마다의 처음 위치를 돌려준다.
    trackBuffer(buffer, path, length) {
        const origin = new Int32Array(length);
        // 처음에는 모든 칸이 제자리에 있다.
        for (let i = 0; i < length; i += 1) origin[i] = i;
        this.#buffers.set(buffer, { path: packPath(path), origin });
        return origin;
    }

    // 그림 대신 표시할 두 배 캔버스다. 꺼져 있거나 아직 준비되지 않았으면 null 이다.
    pictureFor(image) { const path = this.#paths.get(image.indices); return this.#assets && path !== undefined ? this.#assets.picture(path)?.canvas ?? null : null; }
    // 해독한 커서의 두 배 그림이다. 꺼져 있거나 묶음에 없으면 null 이다.
    cursorFor(cursor) { const number = this.#assets ? /rt_cursor_(\d+)\.bin$/u.exec(this.#paths.get(cursor) ?? '') : null; return number ? this.#assets.cursor(Number(number[1])) : null; }
}

// 메인 프로세스가 검증을 마친 묶음을 앱 전용 주소로 읽는다. host.load() 는 { usable, reason, sources }를 준다. 쓸 수 없으면 오류를 던진다. (2026-12-25 E3015)
export async function loadEnhancedAssets(document, host, { ready, failed }) {
    const view = document.defaultView, verified = await host.load();
    if (!verified.usable) throw new Error(verified.reason);
    // 묶음은 enhanced/, 게임 자료는 data/ 아래에서만 읽는다.
    const read = async (kind, path) => {
        const response = await view.fetch(new URL((kind === 'pack' ? 'enhanced/' : 'data/') + path, document.baseURI));
        if (!response.ok) throw new Error('향상 묶음 파일 읽기 실패: ' + path);
        return new Uint8Array(await response.arrayBuffer());
    };
    // 색 보정과 알파 곱하기 없이 PNG 의 원래 색을 얻는다.
    const decode = async png => {
        const bitmap = await view.createImageBitmap(new view.Blob([png], { type: 'image/png' }), { colorSpaceConversion: 'none', premultiplyAlpha: 'none' });
        const canvas = document.createElement('canvas'); canvas.width = bitmap.width; canvas.height = bitmap.height;
        const context = canvas.getContext('2d', { willReadFrequently: true }); context.drawImage(bitmap, 0, 0); bitmap.close();
        return { width: canvas.width, height: canvas.height, colors: new Uint32Array(context.getImageData(0, 0, canvas.width, canvas.height).data.buffer), canvas };
    };
    const [manifest, shapes, cursors] = await Promise.all([read('pack', 'manifest.json'), read('pack', 'shapes.nsep'), read('pack', 'cursors.nsep')]);
    return new EnhancedAssets({ manifest: JSON.parse(new TextDecoder().decode(manifest)), shapes, cursors, sources: verified.sources, read, decode, ready, failed });
}
