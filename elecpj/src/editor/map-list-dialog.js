// 커스텀 맵 목록 창의 틀이다. 새 맵 이름 창과 같은 장식·입력 칸·돌 버튼을 쓰고, 화살표 페이지 버튼과 목록 자리를 더한다. (2027-01-01 EL-MAPLIST-1)
// 사용: ClientFortNameDialog가 만든다. showList({ title, search, create, cancel, rows })로 열고 showPage(token, view, empty)로 페이지 숫자와 화살표를 바꾼다. 맵 이름 줄은 NetstormMapListUi가 그린다.
import { SaveFortNameDialog } from '../../../webpj/www/ui/save-fort-name-dialog.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { MAP_LIST_ROW_HEIGHT } from './map-list-model.js';

const PRESSED = 0x0200002c, ENTER = 0x02000038, CHANGED = 0x020000bf, PAGE_UP = 0x210000, PAGE_DOWN = 0x220000, ESCAPE = 27; // 돌 버튼, 입력 칸의 두 통지, 세 키다.
const BUTTON_DISABLED = 1; // 돌 버튼의 비활성 비트다.
// 도달한 장치만 호출하며 없으면 멈춘다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('맵 목록 창의 실제 장치 미연결:' + name); return hooks[name](...args); }

// 창의 자식과 목록 자리를 소유한다. 버튼과 키는 event(이름, 값)로 알린다.
export class MapListDialog extends SaveFortNameDialog {
    // 화면 크기를 읽는 등록표, 실제 장치, 열린 창의 자식 토큰과 좌표다.
    #state; #hooks; #parts = null;
    // 만들기만 해서는 아무것도 열지 않는다.
    constructor(state, hooks) { const saved = { ...hooks }; super(state, saved); this.#state = state; this.#hooks = saved; }
    // 창을 만들어 화면 가운데에 놓는다. 크기와 버튼 자리는 닫을 때까지 바뀌지 않는다.
    showList({ title, search, create, cancel, rows }) {
        const h = this.#hooks, state = this.#state, width = Math.max(240, Math.min(380, state.screenWidth - 40)), listHeight = rows * MAP_LIST_ROW_HEIGHT;
        const token = need(h, 'allocate', 0x128); need(h, 'decoration', token, width, listHeight + 154); const root = this.node(token); root.vtable = 0x00517d00; root.command = 68; root.canCancel = 1;
        const caption = (text, room, font) => { const child = need(h, 'allocate', 0xa4); need(h, 'caption', child, room, text, font); need(h, 'fitTitle', child); return child; }; // 한 줄 글자다.
        root.title = caption(title, width - 40, 3); need(h, 'attach', root.title, (width - this.base(root.title).baseWidth) * 0.5, 11, token, 0);
        const label = caption(search, 120, 0); need(h, 'attach', label, 20, 42 + (18 - this.base(label).baseHeight) * 0.5, token, 0);
        const entryX = 20 + this.base(label).baseWidth + 12; // 이름표 길이에 맞춰 검색 칸을 남은 너비로 채운다.
        root.entry = need(h, 'allocate', 0x110); need(h, 'textEntry', root.entry, Math.trunc(width - 24 - entryX), 18, ''); const entry = need(h, 'entry', root.entry); if (!entry) throw new Error('맵 검색 칸 없음');
        entry.maxLength = 0x29; entry.multiline = 0; entry.changeNotice = 1; need(h, 'attach', root.entry, entryX, 42, token, 0); // 글자가 바뀐 것을 창이 받는다. 칸이 쓰지 않는 Page Up/Down과 Esc는 원래 부모 창으로 올라온다.
        const border = need(h, 'allocate', 0xb8); need(h, 'background', border, entry.baseWidth + 8, entry.baseHeight + 4); need(h, 'attach', border, entryX - 4, 40, token, 0);
        const list = { x: 20, y: 70, width: width - 40, height: listHeight }, pagerY = list.y + listHeight + 9, box = need(h, 'allocate', 0xb8);
        need(h, 'background', box, list.width + 4, listHeight + 4); need(h, 'attach', box, list.x - 2, list.y - 2, token, 0); // 줄이 적은 페이지에서도 목록 자리가 그대로 보이게 한다.
        const previous = need(h, 'arrow', 3), next = need(h, 'arrow', 1); need(h, 'attach', previous, width * 0.5 - 82, pagerY, token, 0); need(h, 'attach', next, width * 0.5 + 50, pagerY, token, 0);
        const button = (text) => { const child = need(h, 'allocate', 0x170); need(h, 'stone', child, text); need(h, 'fitStone', child); const node = this.base(child); node.width = node.baseWidth = Math.max(node.baseWidth, 70); return child; }; // 짧은 글의 버튼도 누르기 쉽게 최소 너비를 둔다.
        root.ok = button(create); root.cancel = button(cancel); const first = this.base(root.ok).baseWidth, left = (width - first - this.base(root.cancel).baseWidth - 15) * 0.5;
        need(h, 'attach', root.ok, left, pagerY + 32, token, 0); need(h, 'attach', root.cancel, left + first + 15, pagerY + 32, token, 0);
        this.#parts = { list, pagerY, previous, next, pager: 0, empty: 0 };
        need(h, 'attach', token, (state.screenWidth - width) * 0.5, (state.screenHeight - root.baseHeight) * 0.5, state.entries[0], 0); need(h, 'depth', token, -76); need(h, 'modal', token); return token;
    }
    // 페이지 숫자를 다시 쓰고 첫·마지막 페이지의 화살표를 끈다. 맞는 맵이 없으면 목록 자리에 empty를 보인다.
    showPage(token, view, empty) {
        const h = this.#hooks, parts = this.#parts, root = this.node(token), caption = (text, room) => { const child = need(h, 'allocate', 0xa4); need(h, 'caption', child, room, text, 0); need(h, 'fitTitle', child); return child; };
        for (const name of ['pager', 'empty']) { if (parts[name]) need(h, 'drop', parts[name]); parts[name] = 0; } // 이전 페이지의 글을 닫는다.
        parts.pager = caption(`${view.page + 1} / ${view.pages}`, 120); need(h, 'attach', parts.pager, (root.baseWidth - this.base(parts.pager).baseWidth) * 0.5, parts.pagerY + (20 - this.base(parts.pager).baseHeight) * 0.5, token, 0);
        if (!view.rows.length) { parts.empty = caption(empty, parts.list.width); need(h, 'attach', parts.empty, parts.list.x + (parts.list.width - this.base(parts.empty).baseWidth) * 0.5, parts.list.y + parts.list.height * 0.5 - 10, token, 0); }
        this.#enable(parts.previous, view.page > 0); this.#enable(parts.next, view.page + 1 < view.pages);
    }
    // 화살표 버튼을 켜거나 끈다. 꺼진 버튼은 흐리게 그리고 누를 수 없다.
    #enable(token, enabled) { const node = this.base(token); node.buttonFlags = (enabled ? node.buttonFlags & ~BUTTON_DISABLED : node.buttonFlags | BUTTON_DISABLED) >>> 0; node.textContext[2] = need(this.#hooks, 'arrowColor', enabled); }
    // 목록 자리(창 안 좌표)와 두 화살표 토큰이다.
    parts() { return this.#parts; }
    // 버튼, 글자 변경, 페이지 키를 알린다. 키를 뗀 사건은 구분해서, 한 번 누르면 한 페이지만 움직인다. 나머지는 창의 기본 동작에 맡긴다.
    handle(token, event, first, second) {
        const h = this.#hooks, code = (event & (InputCode.release | 0x03ffffff)) >>> 0, root = this.node(token), parts = this.#parts, pressed = (button) => code === PRESSED && first === this.base(button).serial;
        if (pressed(root.cancel) || code === ESCAPE) { need(h, 'kill', token); need(h, 'event', 'cancel'); return 1; }
        if (pressed(root.ok)) { need(h, 'event', 'create'); return 1; }
        if (pressed(parts.previous) || code === PAGE_UP) { need(h, 'event', 'page', -1); return 1; }
        if (pressed(parts.next) || code === PAGE_DOWN) { need(h, 'event', 'page', 1); return 1; }
        if (code === CHANGED) { need(h, 'event', 'text'); return 1; }
        return code === ENTER ? 1 : need(h, 'baseHandle', token, event, first, second); // Enter로는 아무것도 열지 않는다.
    }
}
