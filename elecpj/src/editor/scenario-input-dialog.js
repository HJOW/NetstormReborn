// cpppj SaveFortNameDialog::ShowScenarioInput의 큰 단일/다중 줄 모달이다. 공통 버튼/입력 처리기를 재사용한다.
import { SaveFortNameDialog } from '../../../webpj/www/ui/save-fort-name-dialog.js';

// 도달한 원문 장치만 호출하며 부분 생성 실패를 빈 성공으로 바꾸지 않는다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('Scenario 입력창의 실제 장치 미연결:' + name); return hooks[name](...args); }
// 화면보다 작은 최소/최대 모달 크기의 C++ 정수 clamp다.
const clamp = (value, lower, upper) => Math.max(lower, Math.min(upper, value));

// 실제 같은 Gump 등록표/파생 노드·두 버튼·가상 Handle을 사용하는 Scenario 입력 부모다.
export class ScenarioInputDialog extends SaveFortNameDialog {
    // 현재 화면/루트와 값으로 복사한 실제 작성 장치다.
    #state; #hooks;
    // 생성 자체는 Gump/파일/World를 만들지 않는다.
    constructor(state, hooks) { const saved = { ...hooks }; super(state, saved); this.#state = state; this.#hooks = saved; }
    // 원문 이름/숫자 창의 기하를 바꾸지 않고 Scenario 전용0x128 부모를 조립한다.
    showInput(title, maximum, multiline) {
        if (!Number.isInteger(maximum) || maximum < 2 || maximum > 16384) throw new RangeError('Scenario 입력 BYTE 상한 범위');
        const h = this.#hooks, state = this.#state, width = clamp(state.screenWidth - 40, 240, 620), height = multiline ? clamp(state.screenHeight - 100, 160, 360) : 120;
        const token = need(h, 'allocate', 0x128); need(h, 'decoration', token, width, height);
        const root = this.node(token); root.vtable = 0x00517d00; root.command = 68; root.fortMode = 1; root.canCancel = 1;
        root.entry = need(h, 'allocate', 0x110); need(h, 'textEntry', root.entry, width - 36, multiline ? height - 98 : 18, '');
        const entry = need(h, 'entry', root.entry); if (!entry) throw new Error('Scenario 실제 편집 자식 없음');
        entry.maxLength = maximum; entry.multiline = multiline ? 1 : 0; entry.showVertical = multiline ? 1 : 0; entry.showHorizontal = 1;
        need(h, 'attach', root.entry, 18, 42, token, 0);
        const border = need(h, 'allocate', 0xb8); need(h, 'background', border, this.base(root.entry).baseWidth + 8, this.base(root.entry).baseHeight + 4); need(h, 'attach', border, 14, 40, token, 0);
        root.title = need(h, 'allocate', 0xa4); need(h, 'inputTitle', root.title, width - 28, need(h, 'translate', title)); need(h, 'attach', root.title, 14, 10, token, 0);
        this.buttons(token, height - 34);
        need(h, 'attach', token, Math.fround((state.screenWidth - width) * 0.5), Math.fround((state.screenHeight - height) * 0.5), state.entries[0], 0);
        need(h, 'depth', token, ((root.depth | 0) - 76) | 0); need(h, 'modal', token); return token;
    }
}
