// 선택된 Electron 표시 프레임만 WebGL2 확대 장치로 보내고 실패 시 기존 표시 경로에 남긴다.
import { createAdaptiveUpscaler } from './adaptive-upscaler.js';

// 표시기 수명과 같은 출력 장치다. 선택 여부·오류 보고·GPU 생성은 외부에서 주입할 수 있다.
export class ElectronAdaptiveOutput {
    // 같은 앱 문서와 현재 선택/생성/보고 경계이며 기본 웹에는 설치되지 않는다.
    #document; #enabled; #create; #report; #device = null; #state = 'unprobed';
    // 생성만으로 그래픽 컨텍스트나 화면을 만들지 않는다.
    constructor(document, { enabled, create = createAdaptiveUpscaler, report = () => {} }) {
        if (!document || typeof enabled !== 'function' || typeof create !== 'function' || typeof report !== 'function') throw new TypeError('업스케일 표시 장치의 현재 문서와 경계가 필요합니다.');
        this.#document = document; this.#enabled = enabled; this.#create = create; this.#report = report;
    }
    // 선택되지 않았거나 지원하지 않으면 Canvas를 건드리지 않고 false를 돌려준다.
    present(context, source, layout) {
        if (this.#state === 'disposed') throw new Error('반납한 업스케일 표시 장치입니다.');
        if (!this.#enabled() || this.#state === 'unsupported' || this.#state === 'failed' || layout.canvasWidth < source.width || layout.canvasHeight < source.height) return false;
        try {
            if (!this.#device) { this.#device = this.#create(this.#document); if (!this.#device) { this.#state = 'unsupported'; return false; } this.#state = 'supported'; }
            const image = this.#device.render(source, layout.canvasWidth, layout.canvasHeight);
            context.setTransform(1, 0, 0, 1, 0, 0); context.imageSmoothingEnabled = false; context.drawImage(image, 0, 0, layout.canvasWidth, layout.canvasHeight); return true;
        } catch (error) {
            const device = this.#device; this.#device = null; this.#state = 'failed';
            try { device?.dispose(); } catch { /* 정리 실패가 기존 화면 fallback을 막지 않는다. */ }
            try { this.#report(error); } catch { /* 진단 실패도 기존 화면 fallback을 막지 않는다. */ }
            return false;
        }
    }
    // 현재 장치 판정만 조회하며 미선택 상태에서 GPU를 만들지 않는다.
    get state() { return this.#state; }
    // 소유한 GPU 자원만 한 번 반납한다.
    release() { if (this.#state === 'disposed') return; this.#device?.dispose(); this.#device = null; this.#state = 'disposed'; }
}
