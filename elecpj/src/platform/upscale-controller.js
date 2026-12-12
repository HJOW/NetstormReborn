// Electron의 저장된 확대 선택과 WebGL 표시 장치의 수명을 하나로 묶는다.
import { ElectronAdaptiveOutput } from './adaptive-output.js';
import { createFsrUpscaler } from './fsr-upscaler.js';

// 초기 저장값·지원 판정·원자 저장을 실제 표시기와 공유한다.
export class ElectronUpscaleController {
    // 저장 경계와 선택 상태는 이 표시기 수명에만 속한다.
    #output; #write; #changed; #selected = false;
    // 저장 선택을 읽되 읽기 오류에는 기본 꺼짐으로 시작한다.
    constructor(document, { read, write, changed = () => {}, report = () => {}, create } = {}) {
        if (typeof read !== 'function' || typeof write !== 'function' || typeof changed !== 'function' || typeof report !== 'function') throw new TypeError('업스케일 선택의 저장·알림 경계가 필요합니다.');
        this.#write = write; this.#changed = changed;
        try { this.#selected = read() === true; } catch (error) { try { report(error); } catch { /* 읽기 진단 실패도 기본 꺼짐을 막지 않는다. */ } }
        this.#output = new ElectronAdaptiveOutput(document, { enabled: () => this.#selected, report, create: create || createFsrUpscaler });
    }
    // 현재 프레임은 같은 출력 장치에 위임한다.
    present(context, source, layout) { return this.#output.present(context, source, layout); }
    // 명시 지원 확인은 화면과 저장 선택을 바꾸지 않는다.
    probe() { return this.#output.probe(); }
    // 출력 크기별 하드웨어 한도 판정을 같은 장치에 위임한다.
    supportsOutput(width, height) { return this.#output.supportsOutput(width, height); }
    // 실패한 장치는 실제로 사용 중이라고 표시하지 않는다.
    get selected() { return this.#selected && !['unsupported', 'failed', 'disposed'].includes(this.#output.state); }
    // 장치가 고장 났더라도 저장된 선택을 해제할 수 있도록 원래 선택을 제공한다.
    get requested() { return this.#selected; }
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
    release() { this.#output.release(); }
}
