// 「향상된 에셋 사용」의 저장 선택·묶음 읽기·두 배 화면 합성을 한 앱 수명으로 묶는다(elecpj 전용). dotnetpj ClientHostGame.EnhancedAssets.cs 와 같은 규칙이다.
// 사용: const enhanced = new EnhancedOutput(document, 장치); enhanced.start(); 표시기는 compose()가 준 캔버스를 논리 화면 대신 출력하고, 앱을 닫을 때 dispose()를 부른다.
// 두 배 화면은 출력이 논리 크기보다 클 때만 만든다. 기본은 꺼짐이며 묶음이 없거나 손상되면 원본 그림을 쓴다. (2026-12-25 E3015 EL-14-02·03 에서 추가)
import { drawLayerFor, setDrawObserver } from '../../../webpj/www/render/draw-observer.js';
import { menuTitleLayer } from '../../../webpj/www/render/menu-title-color.js';
import { EnhancedDrawing, loadEnhancedAssets } from './enhanced-assets.js';
import { ENHANCED_SCALE } from './enhanced-layer.js';

// 합성 시간 표본의 최대 수다. 오래 실행해도 늘어나지 않게 한다. (2026-12-25 E3015)
const TIMING_SAMPLES = 512;

// 한 앱 문서의 향상 묶음 선택과 두 배 출력이다. (2026-12-25 E3015)
export class EnhancedOutput {
    // 문서·호스트 장치·다시 그리기·오류 보고·묶음 읽기, 관찰자와 교체 전 관찰자, 저장된 선택과 실패 여부다.
    #document; #host; #redraw; #report; #load; #drawing; #previous = null; #installed = false; #wanted = false; #failed = false; #generation = 0;
    // 두 배 화면 캔버스와 그 픽셀, 합성한 논리 표면, 작은 출력용 캔버스, 합성 시간 표본이다.
    #canvas = null; #context = null; #image = null; #words = null; #composed = null; #reduced = null; #timings = [];

    // host 는 { available(), read(), write(켬), load() }이다. redraw 는 화면 전체를 다시 그리게 한다. load 는 시험에서 묶음을 바꿔 넣을 때 쓴다.
    constructor(document, { host, redraw = () => {}, report = () => {}, load = loadEnhancedAssets }) {
        if (typeof host?.available !== 'function' || typeof host.read !== 'function' || typeof host.write !== 'function' || typeof host.load !== 'function') throw new TypeError('향상된 에셋의 호스트 장치가 필요합니다.');
        this.#document = document; this.#host = host; this.#redraw = redraw; this.#report = report; this.#load = load;
        this.#drawing = new EnhancedDrawing(() => { this.#composed = null; this.#redraw(); });
    }

    // 게임 자료를 읽기 전에 불러 그림의 출처를 처음부터 기억하고, 저장된 선택이 켜짐이면 묶음을 읽기 시작한다. 읽는 동안은 원본 그림을 쓴다.
    start() {
        if (!this.#installed) { this.#previous = setDrawObserver(this.#drawing); this.#installed = true; }
        try { this.#wanted = this.#host.read() === true; } catch (error) { this.#report(error); this.#wanted = false; }
        return this.#wanted ? this.#apply() : Promise.resolve();
    }

    // 저장된 선택이다. 묶음을 쓸 수 없게 돼도 해제할 수 있도록 원래 선택을 돌려준다.
    get requested() { return this.#wanted; }
    // 묶음을 실제로 쓰고 있는지다.
    get active() { return this.#drawing.assets !== null; }
    // 옵션 행을 고를 수 있는지다. 묶음이 있고 읽기에 실패한 적이 없어야 한다.
    get available() { if (this.#failed) return false; try { return this.#host.available() === true; } catch (error) { this.#report(error); return false; } }
    // 지금까지의 합성 시간(밀리초) 표본이다. 성능 확인에 쓴다.
    get timings() { return this.#timings.slice(); }

    // 선택을 저장하고 바로 적용한다. 저장이 실패하면 선택을 바꾸지 않고 오류를 던진다. 돌려준 약속은 묶음 읽기까지 기다린다.
    setEnabled(enabled) {
        if (typeof enabled !== 'boolean') throw new TypeError('향상된 에셋 선택은 불리언이어야 합니다.');
        if (enabled && !this.available) return Promise.resolve(false);
        this.#host.write(enabled); this.#wanted = enabled;
        return this.#apply().then(() => this.active === enabled);
    }

    // 현재 선택에 맞춰 묶음을 켜거나 끈다. 읽는 동안 선택이 다시 바뀌면 늦게 끝난 결과를 버린다.
    async #apply() {
        const generation = ++this.#generation;
        if (!this.#wanted) { this.#drawing.use(null); this.#canvas = this.#context = this.#image = this.#words = this.#reduced = null; return; }
        if (this.active) return;
        try {
            const assets = await this.#load(this.#document, this.#host, { ready: () => this.#drawing.refresh(), failed: error => this.#report(error) });
            if (generation === this.#generation && this.#installed) this.#drawing.use(assets);
        } catch (error) { if (generation === this.#generation) this.#failed = true; this.#report(error); }
    }

    // 표시기의 한 프레임을 두 배 화면으로 만든다. 꺼져 있거나 출력이 논리 크기보다 크지 않으면 null 이다.
    // source 는 논리 화면 캔버스, frame 은 { surface, lookup, changed, dirty }다. 반환 { canvas, exact }의 exact 는 출력이 정확히 두 배라 더 가공하지 않아도 됨을 뜻한다.
    compose(source, layout, { surface, lookup, changed, dirty }) {
        const layer = drawLayerFor(surface.pixels), { canvasWidth, canvasHeight } = layout, width = surface.width * ENHANCED_SCALE, height = surface.height * ENHANCED_SCALE;
        if (!layer || canvasWidth <= source.width || canvasHeight <= source.height) { this.#composed = null; return null; }
        const started = this.#document.defaultView?.performance?.now?.() ?? 0;
        if (this.#canvas?.width !== width || this.#canvas.height !== height) {
            this.#canvas = this.#document.createElement('canvas'); this.#canvas.width = width; this.#canvas.height = height; this.#composed = null;
            this.#context = this.#canvas.getContext('2d'); this.#image = this.#context.createImageData(width, height); this.#words = new Uint32Array(this.#image.data.buffer);
        }
        const full = { left: 0, top: 0, right: surface.width, bottom: surface.height }, rect = this.#composed !== surface.pixels ? full : !changed ? null : dirty ?? full; // 바뀐 영역만 다시 합성한다.
        if (rect) {
            layer.compose(surface.pixels, surface.width, lookup, menuTitleLayer(surface.pixels), this.#words, rect);
            this.#context.putImageData(this.#image, 0, 0, rect.left * ENHANCED_SCALE, rect.top * ENHANCED_SCALE, (rect.right - rect.left) * ENHANCED_SCALE, (rect.bottom - rect.top) * ENHANCED_SCALE);
        }
        this.#composed = surface.pixels;
        const exact = canvasWidth === width && canvasHeight === height; let canvas = this.#canvas;
        // 1920×1080처럼 두 배보다 작은 출력은 먼저 그 크기로 줄인다. FSR 확대는 줄이는 데 쓰지 않는다.
        if (!exact && canvasWidth <= width && canvasHeight <= height) {
            if (this.#reduced?.width !== canvasWidth || this.#reduced.height !== canvasHeight) { this.#reduced = this.#document.createElement('canvas'); this.#reduced.width = canvasWidth; this.#reduced.height = canvasHeight; }
            const context = this.#reduced.getContext('2d'); context.imageSmoothingEnabled = true; context.imageSmoothingQuality = 'high'; context.drawImage(this.#canvas, 0, 0, canvasWidth, canvasHeight); canvas = this.#reduced;
        }
        if (rect) { if (this.#timings.length === TIMING_SAMPLES) this.#timings.shift(); this.#timings.push((this.#document.defaultView?.performance?.now?.() ?? 0) - started); }
        return { canvas, exact };
    }

    // 원본 커서의 두 배 그림이다. 꺼져 있으면 null 이다.
    cursorFor(cursor) { return this.#drawing.cursorFor(cursor); }

    // 관찰자를 빼고 화면 자원을 놓는다. 이미 다른 관찰자로 바뀌었으면 건드리지 않는다.
    dispose() {
        this.#generation += 1; this.#wanted = false;
        if (this.#installed) { const current = setDrawObserver(this.#previous); if (current !== this.#drawing) setDrawObserver(current); this.#installed = false; }
        this.#canvas = this.#context = this.#image = this.#words = this.#reduced = this.#composed = null;
    }
}
