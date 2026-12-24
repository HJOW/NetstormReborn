// Electron의 저장된 확대 선택과 WebGL 표시 장치의 수명을 하나로 묶는다.
import { ElectronAdaptiveOutput } from './adaptive-output.js';
import { createFsrUpscaler } from './fsr-upscaler.js';

// 초기 저장값·지원 판정·원자 저장을 실제 표시기와 공유한다.
export class ElectronUpscaleController {
    // 저장 경계와 선택 상태는 이 표시기 수명에만 속한다.
    #output; #write; #changed; #selected = false; #antiAliasing = false; #writeAntiAliasing; #enhanced;
    // 저장 선택을 읽되 읽기 오류에는 기본 꺼짐으로 시작한다.
    // readAntiAliasing·writeAntiAliasing은 8차 안티앨리어싱 선택의 저장 경계이며 없으면 항상 꺼짐이다(E2759).
    // enhanced는 18차 향상된 에셋의 두 배 화면(EnhancedOutput)이며 없으면 논리 화면만 출력한다(E3015).
    constructor(document, { read, write, readAntiAliasing = () => false, writeAntiAliasing = null, changed = () => {}, report = () => {}, create, enhanced = null } = {}) {
        if (typeof read !== 'function' || typeof write !== 'function' || typeof readAntiAliasing !== 'function' || (writeAntiAliasing !== null && typeof writeAntiAliasing !== 'function') || typeof changed !== 'function' || typeof report !== 'function') throw new TypeError('업스케일 선택의 저장·알림 경계가 필요합니다.');
        this.#write = write; this.#writeAntiAliasing = writeAntiAliasing; this.#changed = changed; this.#enhanced = enhanced;
        // 읽기 진단 실패도 기본 꺼짐을 막지 않는다.
        const restore = reader => { try { return reader() === true; } catch (error) { try { report(error); } catch { /* 진단 실패는 무시한다. */ } return false; } };
        this.#selected = restore(read); this.#antiAliasing = restore(readAntiAliasing);
        this.#output = new ElectronAdaptiveOutput(document, { enabled: () => this.#selected || this.#antiAliasing, options: () => ({ fsr: this.#selected, antiAliasing: this.#antiAliasing }), report, create: create || createFsrUpscaler });
    }
    // 현재 프레임은 같은 출력 장치에 위임한다. 향상된 에셋이 켜져 있으면 두 배 화면을 대신 출력한다.
    present(context, source, layout, frame = null) {
        const doubled = frame && this.state !== 'disposed' ? this.#enhanced?.compose(source, layout, frame) ?? null : null;
        if (!doubled) return this.#output.present(context, source, layout);
        if (this.#output.present(context, doubled.canvas, layout, { sharpen: !doubled.exact })) return true;
        context.setTransform(1, 0, 0, 1, 0, 0); context.imageSmoothingEnabled = !doubled.exact; context.imageSmoothingQuality = 'high';
        context.drawImage(doubled.canvas, 0, 0, layout.canvasWidth, layout.canvasHeight); return true;
    }
    // 18차 향상된 에셋의 선택과 상태다. 제공하지 않는 표시기에서는 null 이며 옵션 행도 없다(E3015).
    get enhanced() { return this.#enhanced; }
    // 명시 지원 확인은 화면과 저장 선택을 바꾸지 않는다.
    probe() { return this.#output.probe(); }
    // 출력 크기별 하드웨어 한도 판정을 같은 장치에 위임한다.
    supportsOutput(width, height) { return this.#output.supportsOutput(width, height); }
    // 실패한 장치는 실제로 사용 중이라고 표시하지 않는다.
    get selected() { return this.#selected && !['unsupported', 'failed', 'disposed'].includes(this.#output.state); }
    // 장치가 고장 났더라도 저장된 선택을 해제할 수 있도록 원래 선택을 제공한다.
    get requested() { return this.#selected; }
    // 8차 안티앨리어싱의 저장 선택이다. 장치가 고장 나도 해제할 수 있게 원래 선택을 돌려준다(E2759).
    get antiAliasingRequested() { return this.#antiAliasing; }
    // 켜기는 WebGL2 지원 뒤 저장 성공을 확인하고, 끄기는 지원 여부와 무관하게 저장한다(E2759).
    setAntiAliasing(enabled) {
        if (typeof enabled !== 'boolean') throw new TypeError('안티앨리어싱 선택은 불리언이어야 합니다.');
        if (this.state === 'disposed') throw new Error('반납한 업스케일 표시 장치입니다.');
        if (enabled && !this.probe()) return false;
        if (!this.#writeAntiAliasing) throw new Error('안티앨리어싱 설정 저장 장치가 없습니다.');
        this.#writeAntiAliasing(enabled); this.#antiAliasing = enabled; this.#changed(); return true;
    }
    // 실제 장치의 판정 상태를 그대로 제공한다.
    get state() { return this.#output.state; }
    // 해상도 거래가 파일에 이미 저장한 선택을 중복 게시 없이 같은 표시기에 반영한다.
    adoptSelected(enabled) {
        if (typeof enabled !== 'boolean') throw new TypeError('업스케일 선택은 불리언이어야 합니다.');
        if (this.state === 'disposed') throw new Error('반납한 업스케일 표시 장치입니다.');
        this.#selected = enabled; this.#changed();
    }
    // 켜기는 장치 지원 뒤 저장 성공을 확인하고, 끄기는 지원 여부와 무관하게 저장한다.
    setSelected(enabled) {
        if (typeof enabled !== 'boolean') throw new TypeError('업스케일 선택은 불리언이어야 합니다.');
        if (this.state === 'disposed') throw new Error('반납한 업스케일 표시 장치입니다.');
        if (enabled && !this.probe()) return false;
        this.#write(enabled); this.#selected = enabled; this.#changed(); return true;
    }
    // 표시기의 반납을 같은 GPU 장치에 전달한다.
    release() { this.#output.release(); this.#enhanced?.dispose(); }
}
