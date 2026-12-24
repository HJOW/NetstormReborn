// 선택된 Electron 표시 프레임만 WebGL2 확대 장치로 보내고 실패 시 기존 표시 경로에 남긴다.
import { createAdaptiveUpscaler } from './adaptive-upscaler.js';

// 표시기 수명과 같은 출력 장치다. 선택 여부·오류 보고·GPU 생성은 외부에서 주입할 수 있다.
export class ElectronAdaptiveOutput {
    // 같은 앱 문서와 현재 선택/생성/보고 경계이며 기본 웹에는 설치되지 않는다.
    #document; #enabled; #create; #report; #options; #device = null; #state = 'unprobed';
    // 생성만으로 그래픽 컨텍스트나 화면을 만들지 않는다.
    // options는 현재 FSR/안티앨리어싱 선택이며 생략하면 기존처럼 FSR 확대만 한다(8차, E2759).
    constructor(document, { enabled, create = createAdaptiveUpscaler, report = () => {}, options = null }) {
        if (!document || typeof enabled !== 'function' || typeof create !== 'function' || typeof report !== 'function' || (options !== null && typeof options !== 'function')) throw new TypeError('업스케일 표시 장치의 현재 문서와 경계가 필요합니다.');
        this.#document = document; this.#enabled = enabled; this.#create = create; this.#report = report; this.#options = options;
    }
    // 메뉴가 요청할 때만 WebGL2와 셰이더 생성을 시험하며 실패한 장치는 다시 시도하지 않는다.
    probe() {
        if (this.#state === 'disposed') throw new Error('반납한 업스케일 표시 장치입니다.');
        if (this.#state !== 'unprobed') return this.#state === 'supported';
        try { this.#device = this.#create(this.#document); this.#state = this.#device ? 'supported' : 'unsupported'; }
        catch (error) { this.#fail(error); }
        return this.#state === 'supported';
    }
    // 명시된 출력 크기의 GPU 한도를 확인하며 조회 오류도 기존 fallback으로 연결한다.
    supportsOutput(width, height) {
        if (!this.probe()) return false;
        try { return this.#device.supportsOutput(width, height); }
        catch (error) { this.#fail(error); return false; }
    }
    // 초기화 또는 표시 중 오류는 한 번 기록하고 소유 장치를 반납한다.
    #fail(error) {
        const device = this.#device; this.#device = null; this.#state = 'failed';
        try { device?.dispose(); } catch { /* 정리 실패가 기존 화면 fallback을 막지 않는다. */ }
        try { this.#report(error); } catch { /* 진단 실패도 기존 화면 fallback을 막지 않는다. */ }
    }
    // 선택되지 않았거나 지원하지 않으면 Canvas를 건드리지 않고 false를 돌려준다.
    // sharpen=false 는 입력이 이미 출력 크기의 완성된 두 배 화면이라 FSR 을 건너뛴다(18차, E3015).
    present(context, source, layout, { sharpen = true } = {}) {
        if (this.#state === 'disposed') throw new Error('반납한 업스케일 표시 장치입니다.');
        if (!this.#enabled() || this.#state === 'unsupported' || this.#state === 'failed') return false;
        // FSR은 원본보다 작은 출력에 쓰지 않는다. 안티앨리어싱만 남으면 C++처럼 논리 화면에 적용한 뒤 쌍선형으로 맞춘다.
        const selected = this.#options?.() ?? { fsr: true, antiAliasing: false };
        const fsr = sharpen && Boolean(selected.fsr) && layout.canvasWidth >= source.width && layout.canvasHeight >= source.height, antiAliasing = Boolean(selected.antiAliasing);
        if (!fsr && !antiAliasing) return false;
        try {
            if (!this.probe()) return false;
            const image = fsr && !antiAliasing ? this.#device.render(source, layout.canvasWidth, layout.canvasHeight) : this.#device.render(source, layout.canvasWidth, layout.canvasHeight, { fsr, antiAliasing });
            context.setTransform(1, 0, 0, 1, 0, 0); context.imageSmoothingEnabled = false; context.drawImage(image, 0, 0, layout.canvasWidth, layout.canvasHeight); return true;
        } catch (error) {
            this.#fail(error);
            return false;
        }
    }
    // 현재 장치 판정만 조회하며 미선택 상태에서 GPU를 만들지 않는다.
    get state() { return this.#state; }
    // 소유한 GPU 자원만 한 번 반납한다.
    release() { if (this.#state === 'disposed') return; this.#device?.dispose(); this.#device = null; this.#state = 'disposed'; }
}
