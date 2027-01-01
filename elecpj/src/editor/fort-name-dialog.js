// CPP SaveFortNameDialog의 이름 확정/취소와 이름 창 생성이다. 공유 숫자 창의 실제 두 버튼/가상 입력 부모를 재사용한다.
import { SaveFortNameDialog } from '../../../webpj/www/ui/save-fort-name-dialog.js';

// 원문 이름 창의 입력 금지 문자다. 확정 시의 ASCII 문자 치환과 별도이며 공백/밑줄은 허용한다.
export const FORT_NAME_EXCLUDED = '.?=()[]~"`;:^&%$#@!*-+\'{}|\\/<>,';
// 선택된 실제 장치만 원문 도달 위치에서 요구한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('이름 창의 실제 장치 미연결:' + name); return hooks[name](...args); }
// 같은 현재 header의 비정렬 DWORD만 읽으며 필요하지 않은 뒤 필드는 요구하지 않는다.
function word(bytes, offset) { if (!(bytes instanceof Uint8Array) || bytes.length < offset + 4) throw new RangeError('이름 창 Template header 폭'); return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(offset, true); }
// 원문의 현재 NUL 문자열을 좁은 바이트 문자열로 읽는다. 파일 경로의 UTF-8 해석은 외부 장치가 맡는다.
function text(bytes) { const end = bytes.indexOf(0); if (end < 0) throw new RangeError('이름 창 실제 문자열 NUL 누락'); return String.fromCharCode(...bytes.subarray(0, end)); }

// mode.value는 실제 fortMode 참조다. CopyText/첫LF/치환/존재/현재 mode/readonly 해제/이름 변경 순서를 보존한다.
export function confirmFortName(mode, hooks) {
    const bytes = new Uint8Array(256); need(hooks, 'copyText', bytes);
    const end = bytes.indexOf(0); if (end < 0) throw new RangeError('이름 창 실제 문자열 NUL 누락');
    const newline = bytes.subarray(0, end).indexOf(10); if (newline >= 0) bytes[newline] = 0;
    if (!bytes[0]) return 0;
    // 원문은 signed char의 isalnum을 먼저 호출하고 공백/밑줄을 추가 허용한다. trim/collapse는 실행하지 않는다.
    for (let index = 0; index < bytes.length && bytes[index]; index++) {
        const value = bytes[index]; if (!need(hooks, 'alnum', value > 127 ? value - 256 : value) && value !== 95 && value !== 32) bytes[index] = 32;
    }
    if (!bytes[0]) return 0;
    const name = text(bytes), path = need(hooks, 'path', name);
    if (!need(hooks, 'exists', path)) {
        if (mode.value) {
            const header = need(hooks, 'header');
            if (word(header, 0)) { word(header, 8); header.fill(0, 8, 12); }
            need(hooks, 'setName', name);
        } else need(hooks, 'readFort', name);
        return 1;
    }
    need(hooks, 'tell', 'NameRequired'); return 0;
}

// 같은 canCancel 참조를 읽고 취소 불가이면 안내가 정상 복귀한 뒤0을 반환한다.
export function cancelFortName(canCancel, tell) { if (canCancel.value) return 1; need({ tell }, 'tell', 'NameRequired'); return 0; }

// 원문 float32의 각 저장/산술 경계다. 화면 위치에 임의 반올림/정수 배율을 넣지 않는다.
const mul = (a, b) => Math.fround(Math.fround(a) * Math.fround(b)), add = (a, b) => Math.fround(Math.fround(a) + Math.fround(b)), sub = (a, b) => Math.fround(Math.fround(a) - Math.fround(b));
// 원문 정수 변환의 절삭/indefinite를 현재 GUI float 입력에 적용한다.
function size(value) { return !Number.isFinite(value) || value < -2147483648 || value >= 2147483648 ? -2147483648 : Math.trunc(value) | 0; }

// 같은 공통 부모 노드/버튼/입력 처리기를 사용하는 이름 창 형제다. 생성 자체는 파일/State/UI를 실행하지 않는다.
export class FortNameDialog extends SaveFortNameDialog {
    // 공유 부모와 같은 실제 화면/장치 참조다. 기존 숫자 창의 함수/동작은 바꾸지 않는다.
    #state; #hooks;
    // 외부 장치 함수는 C++의 값형 callable처럼 한 번 복사한다.
    constructor(state, hooks) { const saved = { ...hooks }; super(state, saved); this.#state = state; this.#hooks = saved; }
    // 원문0xdc 이름 창을 만든다. initial=null만 current를 사용하며 빈 초기 문자열은 그대로 유지한다.
    showName(fortMode, canCancel, current, initial = null) {
        const h = this.#hooks, state = this.#state, token = need(h, 'allocate', 0xdc); need(h, 'decoration', token, 200, 100);
        const root = this.node(token); root.vtable = 0x00517bc8; root.command = 32; root.fortMode = fortMode >>> 0; root.canCancel = canCancel >>> 0;
        root.entry = need(h, 'allocate', 0x110); need(h, 'textEntry', root.entry, size(mul(root.baseWidth, 0.8)), 18, initial ?? current);
        need(h, 'excluded', root.entry, FORT_NAME_EXCLUDED);
        const entry = need(h, 'entry', root.entry); if (!entry) throw new Error('이름 창 실제 편집 자식 없음'); entry.maxLength = 0x28; entry.multiline = 0;
        need(h, 'attach', root.entry, mul(sub(root.baseWidth, this.base(root.entry).baseWidth), 0.5), 45, token, 0);
        const border = need(h, 'allocate', 0xb8); need(h, 'background', border, add(this.base(root.entry).baseWidth, 8), add(this.base(root.entry).baseHeight, 4));
        need(h, 'attach', border, sub(this.base(root.entry).x, 4), sub(this.base(root.entry).y, 2), token, 0);
        const title = need(h, 'translate', fortMode ? 'Save Fortress As?' : 'New Save-Game Name?'); root.title = need(h, 'allocate', 0xa4); need(h, 'title', root.title, title);
        this.base(root.title).flags = (this.base(root.title).flags | 4) >>> 0; need(h, 'attach', root.title, this.base(root.entry).x, 10, token, 0); need(h, 'fitTitle', root.title);
        // 원문은 제목 폭의 1.25배를 그대로 창 폭으로 쓴다. 제목이 짧으면 입력 칸이 창 밖으로 나오므로, 입력 칸을 놓은 처음 폭보다 좁히지 않는다. (2027-01-01 E3087, cpppj CP1611)
        root.baseWidth = Math.max(root.baseWidth, mul(this.base(root.title).baseWidth, 1.25)); root.width = mul(root.baseWidth, root.scale);
        this.buttons(token, add(add(this.base(root.entry).y, this.base(root.entry).baseHeight), 15)); root.baseHeight = add(root.baseHeight, 4); root.height = mul(root.baseHeight, root.scale);
        need(h, 'attach', token, mul(sub(state.screenWidth, root.baseWidth), 0.5), mul(sub(state.screenHeight, root.baseHeight), 0.5), state.entries[0], 0);
        need(h, 'depth', token, ((root.depth | 0) - 76) | 0); need(h, 'modal', token); return token;
    }
}
