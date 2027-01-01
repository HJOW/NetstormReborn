// 게임 화면 위에 띄우는 웹 창의 공통 틀이다. 스커미시 설정과 시나리오 편집이 쓰고, 설정 복사·모드 창도 입력 막기를 함께 쓴다.
// 사용:
//   bindPanelInput(배경 요소, { signal, onEscape }) → 키·마우스·글자가 게임에 전달되지 않게 막고 Tab 초점을 창 안에서 돌린다.
//   element(document, 'button', { class, text, title, on: { click } , ... }, 자식...) → DOM 요소 하나다. 글자는 글자로만 넣고 HTML로 해석하지 않는다.
//   const panel = new WebPanel({ parent, language, name, title, dirty, onClose }); panel.body.append(...); panel.footer.append(panel.button('저장', 동작, { primary: true }));
//   panel.requestClose()는 저장하지 않은 변경이 있으면 먼저 묻고, panel.close()는 바로 닫는다. panel.describe()·press()는 WebMCP의 창 조회와 누르기다.
// 게임 난수와 시계는 쓰지 않는다. (2027-01-01 WB04-E3095, WB-PANEL-1)
import { panelPhrase } from './web-panel-text.js';

// 창 안에서 끝나고 게임으로 전달하지 않을 사건이다.
const GUARDED_EVENTS = Object.freeze(['pointerdown', 'pointerup', 'pointermove', 'mousedown', 'mouseup', 'click', 'dblclick', 'contextmenu', 'wheel', 'touchstart', 'touchend', 'touchmove', 'keyup', 'keypress', 'beforeinput', 'input', 'change', 'paste', 'copy', 'cut', 'compositionstart', 'compositionupdate', 'compositionend']);
// 초점을 받을 수 있는 요소를 찾는 선택자다.
const FOCUSABLE = 'button,input,select,textarea,[tabindex="0"]';
// 창 조회에서 단추로 알릴 요소다.
const PRESSABLE = 'button,select,input,textarea';

// 지금 초점을 받을 수 있는 요소를 화면 순서로 준다.
export function focusableIn(container) { return [...container.querySelectorAll(FOCUSABLE)].filter((node) => !node.matches(':disabled') && !node.hidden && node.getClientRects().length); }

// 창 안의 입력이 게임에 전달되지 않게 막는다. ESC는 onEscape를 부르고 Tab은 창 안에서만 돈다.
export function bindPanelInput(overlay, { signal, onEscape }) {
    for (const name of GUARDED_EVENTS) overlay.addEventListener(name, (event) => event.stopPropagation(), { signal }); // 창 밖의 게임 리스너까지 올라가지 않게 한다.
    overlay.addEventListener('keydown', (event) => {
        event.stopPropagation(); if (event.isComposing) return; // 한글 조합 중의 ESC와 Tab은 입력기가 쓴다.
        if (event.key === 'Escape') { event.preventDefault(); onEscape(); return; }
        if (event.key !== 'Tab') return;
        const scope = overlay.querySelector('[data-panel-confirm]') ?? overlay, items = focusableIn(scope); if (!items.length) { event.preventDefault(); return; } // 확인을 묻는 동안에는 그 안에서만 돈다.
        const index = items.indexOf(overlay.ownerDocument.activeElement);
        if (event.shiftKey ? index <= 0 : index < 0 || index === items.length - 1) { event.preventDefault(); items[event.shiftKey ? items.length - 1 : 0].focus(); }
    }, { signal });
}

// DOM 요소 하나를 만든다. text는 글자, on은 사건, data는 data- 값이고 나머지는 속성이다. 값이 null이나 false인 속성은 넣지 않는다.
export function element(document, tag, options = {}, ...children) {
    const node = document.createElement(tag), { class: names, text, on = {}, data = {}, style = null, value, checked, ...attributes } = options;
    if (names) node.className = names; if (text !== undefined && text !== null) node.textContent = text; if (style) Object.assign(node.style, style);
    for (const [name, item] of Object.entries(attributes)) if (item !== null && item !== undefined && item !== false) node.setAttribute(name, item === true ? '' : String(item)); // 접근성 이름과 상태도 여기로 들어온다.
    for (const [name, item] of Object.entries(data)) if (item !== null && item !== undefined) node.dataset[name] = String(item); // 시험과 초점 되찾기가 쓰는 이름이다.
    for (const [name, run] of Object.entries(on)) node.addEventListener(name, run); // 요소와 함께 사라지는 사건이다.
    node.append(...children.flat().filter((child) => child !== null && child !== undefined && child !== false)); // 조건에 따라 빠지는 자식을 허용한다.
    if (value !== undefined) node.value = value; if (checked !== undefined) node.checked = checked; // 선택 목록은 항목을 넣은 뒤에 값을 정해야 한다.
    return node;
}

// 두 창의 모양이다. 게임 안내 창의 돌과 금빛 테두리를 따르고, 좁은 화면에서는 한 줄로 접는다.
const STYLE = `
.nsp{position:absolute;inset:0;z-index:1000;display:grid;place-items:center;padding:10px;box-sizing:border-box;background:#000b;color:#f4e8cc;color-scheme:dark;font-size:14px;line-height:1.45;touch-action:auto;user-select:text}
.nsp *,.nsp *::before{box-sizing:border-box}
.nsp[lang=ko]{font-family:Galmuri11,sans-serif;font-size:12px;line-height:1.5;word-break:keep-all}
.nsp strong{font-weight:600;color:#ffe2a0}.nsp[lang=ko] strong{font-weight:400}
.nsp[lang=ja]{font-family:"Noto Sans JP",sans-serif}
.nsp:not([lang=ko]):not([lang=ja]){font-family:"Segoe UI",system-ui,sans-serif}
.nsp-window{position:relative;display:flex;flex-direction:column;width:min(1120px,100%);height:min(760px,100%);border:2px solid #c9a45c;outline:1px solid #3b2c14;border-radius:3px;background:#2e2a25 var(--nsp-stone,none);box-shadow:0 0 0 4px #0006,0 12px 40px #000c;overflow:hidden}
.nsp-window.nsp-fit{height:auto;max-height:100%}
.nsp-head{display:flex;align-items:center;gap:10px;padding:8px 12px;border-bottom:1px solid #8d7443;background:#0006}
.nsp-head h2{flex:1;min-width:0;margin:0;font:inherit;font-size:1.5em;color:#ffe2a0;overflow-wrap:anywhere}
.nsp-body{flex:1;min-height:0;overflow:auto;padding:12px;background:#17130fb8;overscroll-behavior:contain}
.nsp-foot{display:flex;flex-wrap:wrap;align-items:center;gap:8px;padding:8px 12px;border-top:1px solid #8d7443;background:#0006}
.nsp-status{flex:1 1 200px;min-width:0;margin:0;color:#e9d7a8;overflow-wrap:anywhere}
.nsp-status[data-tone=bad]{color:#ffb09c}
.nsp button,.nsp select,.nsp input,.nsp textarea{font:inherit;color:inherit}
.nsp button{min-height:28px;padding:4px 12px;border:1px solid #9c8350;border-radius:3px;background:linear-gradient(#5b4b30,#40341f);color:#fff0ca;cursor:pointer;overflow-wrap:anywhere}
.nsp button:hover:not(:disabled){background:linear-gradient(#75613d,#544427)}
.nsp button:disabled{opacity:.45;cursor:default}
.nsp button.nsp-primary{border-color:#f0cd7d;background:linear-gradient(#9a7224,#6d4d12);color:#fff6dc;font-weight:600}
.nsp[lang=ko] button.nsp-primary{font-weight:400}
.nsp button.nsp-icon{min-width:28px;padding:2px 6px}
.nsp button[aria-pressed=true],.nsp button[aria-selected=true]{border-color:#ffd988;background:linear-gradient(#a57d2d,#765517);color:#fff6dc}
.nsp button[aria-pressed=true]:hover:not(:disabled),.nsp button[aria-selected=true]:hover:not(:disabled){background:linear-gradient(#b98d37,#87631f)}
.nsp :focus-visible{outline:2px solid #8fd3ff;outline-offset:1px}
.nsp input:not([type=range]):not([type=checkbox]),.nsp select,.nsp textarea{min-height:28px;padding:3px 7px;border:1px solid #7d6a44;border-radius:2px;background:#100d0a;color:#fdf3dc;min-width:0;max-width:100%}
.nsp input::placeholder,.nsp textarea::placeholder{color:#a8987a;font-style:italic}
.nsp [aria-invalid=true]{border-color:#ff8d73 !important;background:#361510 !important}
.nsp textarea{display:block;width:100%;resize:vertical;line-height:1.5}
.nsp h3{margin:0 0 8px;font:inherit;font-size:1.17em;color:#ffdf9a}
.nsp p{margin:0}
.nsp .nsp-note{color:#cbbd9c}
.nsp .nsp-error{color:#ffb09c}
.nsp-row{display:flex;flex-wrap:wrap;align-items:center;gap:8px}
.nsp-card{padding:10px;border:1px solid #6f5d3a;border-radius:3px;background:#0d0a07a6}
.nsp-group{display:inline-flex;flex-wrap:wrap;gap:0}
.nsp-group button{border-radius:0;margin-left:-1px}
.nsp-units{display:grid;grid-template-columns:repeat(auto-fill,minmax(92px,1fr));gap:6px}
.nsp button.nsp-unit{position:relative;display:flex;flex-direction:column;align-items:center;justify-content:flex-end;gap:3px;min-height:86px;padding:5px 3px;background:#1d1812;line-height:1.25;text-align:center}
.nsp button.nsp-unit img{max-width:80px;max-height:52px;margin:auto 0;image-rendering:pixelated}
.nsp button.nsp-unit[data-state=banned]{border-color:#ff8d73;background:#4a1c14}
.nsp button.nsp-unit[data-state=banned]::after{content:"\\2715";position:absolute;top:1px;right:5px;color:#ffb09c;font-size:17px}
.nsp button.nsp-unit[data-state=on]{border-color:#ffd988;background:#4d3b17}
.nsp button.nsp-unit[data-state=on]::after{content:"\\2713";position:absolute;top:1px;right:5px;color:#ffe7a8;font-size:16px}
.nsp button.nsp-unit[data-state=off]{opacity:.62}
.nsp-confirm{position:absolute;inset:0;display:grid;place-items:center;padding:16px;background:#000a;z-index:5}
.nsp-confirm>div{max-width:460px;padding:16px;border:2px solid #c9a45c;border-radius:3px;background:#2e2a25}
.nsp-confirm .nsp-row{justify-content:flex-end;margin-top:14px}
@media (max-width:640px),(max-height:520px){.nsp{padding:0}.nsp-window{width:100%;height:100%;border-width:1px;box-shadow:none}.nsp-window.nsp-fit{height:100%}.nsp-body{padding:8px}.nsp-head,.nsp-foot{padding:5px 8px}.nsp-units{grid-template-columns:repeat(auto-fill,minmax(80px,1fr))}}
`;
// 언어 이름을 lang 속성 값으로 바꾼다.
const LANGUAGE_CODES = Object.freeze({ english: 'en', korean: 'ko', japanese: 'ja', german: 'de', french: 'fr', spanish: 'es' });
const BASE = Object.freeze({ width: 1280, height: 720, limit: 4 }); // 창을 본래 크기로 보이는 화면 크기와 가장 크게 키울 배율이다.
let nextId = 1; // 제목과 입력 칸을 잇는 요소 번호다.

// 창 하나의 배경·제목·본문·아래 단추줄과 수명을 소유한다.
export class WebPanel {
    // 배경 요소, 사건 묶음, 닫을 때 부를 함수, 변경이 있는지 묻는 함수, 열기 전의 초점이다.
    #overlay; #window; #abort; #onClose; #dirty; #previous; #closed = false; #status;
    // 제목 아래의 본문과 아래 단추줄이다. 쓰는 쪽이 내용을 채운다.
    body; footer;
    // parent는 게임 루트다. name은 시험과 도구가 찾는 이름, dirty는 저장하지 않은 변경이 있는지 묻는 함수, style은 이 창만의 CSS, fit은 내용만큼만 높게 할지, onPress는 단추를 누를 때마다 부를 함수다.
    constructor({ parent, language, name, title, texture = null, style = '', fit = false, dirty = () => false, onPress = null, onClose = null }) {
        const document = this.document = parent.ownerDocument; this.language = Object.hasOwn(LANGUAGE_CODES, language) ? language : 'english'; this.name = name;
        this.#abort = new document.defaultView.AbortController(); this.#onClose = onClose; this.#dirty = dirty; this.#previous = document.activeElement;
        const id = 'nsp-' + nextId++, heading = this.element('h2', { text: title, id });
        this.body = this.element('div', { class: 'nsp-body' }); this.#status = this.element('p', { class: 'nsp-status', role: 'status', 'aria-live': 'polite' }); this.footer = this.element('div', { class: 'nsp-foot' }, this.#status);
        this.#window = this.element('section', { class: 'nsp-window' + (fit ? ' nsp-fit' : ''), role: 'dialog', 'aria-modal': 'true', 'aria-labelledby': id, style: texture ? { backgroundImage: `url("${texture}")` } : null },
            this.element('div', { class: 'nsp-head' }, heading, this.button('\u00d7', () => this.requestClose(), { class: 'nsp-icon', label: this.say('Close'), data: { action: 'close' } })), this.body, this.footer);
        this.#overlay = this.element('div', { class: 'nsp', lang: LANGUAGE_CODES[this.language], data: { netstormPanel: name } }, this.element('style', { text: STYLE + style }), this.#window);
        if (onPress) this.#overlay.addEventListener('click', (event) => { if (event.target.closest?.('button')) onPress(); }, { signal: this.#abort.signal }); // 게임의 단추와 같은 소리를 낸다.
        bindPanelInput(this.#overlay, { signal: this.#abort.signal, onEscape: () => { const asking = this.#overlay.querySelector('[data-panel-confirm]'); if (asking) asking.querySelector('[data-action=stay]').click(); else this.requestClose(); } }); // 묻는 중의 ESC는 계속 편집이다.
        parent.append(this.#overlay); this.#fit(); document.defaultView.addEventListener('resize', () => this.#fit(), { signal: this.#abort.signal }); this.#window.tabIndex = -1; this.#window.focus({ preventScroll: true });
    }
    // 큰 화면에서는 게임 그림처럼 창도 키운다. 글꼴이 흐려지지 않게 반 배씩만 바꾼다.
    #fit() { const { width, height } = this.#overlay.getBoundingClientRect(), scale = Math.min(BASE.limit, Math.max(1, Math.floor(Math.min(width / BASE.width, height / BASE.height) * 2) / 2)); this.#window.style.zoom = scale === 1 ? '' : String(scale); }
    // 열려 있는지다.
    get open() { return !this.#closed; }
    // 창과 함께 사라져야 하는 사건에 쓰는 신호다.
    get signal() { return this.#abort.signal; }
    // 이 창의 언어로 공통 문구를 준다.
    say(name) { return panelPhrase(name, this.language); }
    // 같은 문서의 요소를 만든다.
    element(tag, options, ...children) { return element(this.document, tag, options, ...children); }
    // 단추 하나다. primary는 주된 단추, label은 글자가 그림일 때의 접근성 이름, pressed는 켜짐 표시다.
    button(text, action, { class: names = '', primary = false, label = null, title = null, pressed = null, disabled = false, data = {}, ...attributes } = {}, ...children) {
        return this.element('button', { type: 'button', text, class: [names, primary ? 'nsp-primary' : ''].filter(Boolean).join(' '), 'aria-label': label, title: title ?? label, 'aria-pressed': pressed === null ? null : String(Boolean(pressed)), disabled, data, on: { click: action }, ...attributes }, ...children);
    }
    // 아래줄의 안내 글이다. bad면 오류 색으로 보인다.
    status(text, bad = false) { this.#status.textContent = text; if (bad) this.#status.dataset.tone = 'bad'; else delete this.#status.dataset.tone; }
    // 창 안의 요소를 찾는다.
    find(selector) { return this.#overlay.querySelector(selector); }
    // 내용을 다시 만들고, 초점이 있던 칸(data-key가 같은 요소)과 글자 위치·스크롤을 되찾는다.
    redraw(container, ...children) {
        const active = this.document.activeElement, key = container.contains(active) ? active.dataset.key : undefined, start = active?.selectionStart, end = active?.selectionEnd, top = this.body.scrollTop, left = this.body.scrollLeft;
        const scrolled = [...container.querySelectorAll('[data-scroll]')].map((node) => [node.dataset.scroll, node.scrollTop, node.scrollLeft]); // 안에서 따로 스크롤하는 표와 목록이다.
        container.replaceChildren(...children.flat().filter(Boolean)); this.body.scrollTop = top; this.body.scrollLeft = left;
        for (const [name, down, across] of scrolled) { const node = container.querySelector(`[data-scroll="${name}"]`); if (node) { node.scrollTop = down; node.scrollLeft = across; } } // 같은 이름의 칸을 보던 자리로 되돌린다.
        if (key === undefined) return; const next = [...container.querySelectorAll('[data-key]')].find((node) => node.dataset.key === key && !node.disabled); if (!next) { this.#window.focus({ preventScroll: true }); return; }
        next.focus({ preventScroll: true }); if (typeof start === 'number' && typeof next.setSelectionRange === 'function' && /^(?:text|textarea|search)$/u.test(next.type)) next.setSelectionRange(start, end);
    }
    // 창 안에서 묻는다. choices는 { action, text, primary }이고 고른 action을 run에 준다. stay는 아무것도 하지 않고 돌아간다.
    ask(text, choices, run) {
        if (this.find('[data-panel-confirm]')) return; const before = this.document.activeElement, id = 'nsp-' + nextId++;
        const settle = (action) => { layer.remove(); if (before?.isConnected) before.focus({ preventScroll: true }); else this.#window.focus({ preventScroll: true }); if (action !== 'stay') run(action); };
        const buttons = choices.map((choice) => this.button(choice.text, () => settle(choice.action), { primary: choice.primary, data: { action: choice.action } }));
        const layer = this.element('div', { class: 'nsp-confirm', data: { panelConfirm: '' } }, this.element('div', { role: 'alertdialog', 'aria-modal': 'true', 'aria-labelledby': id }, this.element('p', { text, id }), this.element('div', { class: 'nsp-row' }, buttons)));
        this.#window.append(layer); (buttons.find((button, index) => choices[index].primary) ?? buttons[0]).focus({ preventScroll: true });
    }
    // 닫기·취소·ESC다. 저장하지 않은 변경이 있으면 한 번 묻는다.
    requestClose() {
        if (this.#closed) return; if (!this.#dirty()) { this.close({ cancelled: true }); return; }
        this.ask(this.say('Unsaved'), [{ action: 'stay', text: this.say('KeepEditing'), primary: true }, { action: 'discard', text: this.say('DiscardChanges') }], () => this.close({ cancelled: true }));
    }
    // 바로 닫는다. 여러 번 불러도 한 번만 반납한다. onClose는 { cancelled }를 받는다.
    close({ cancelled = false, restoreFocus = true } = {}) {
        if (this.#closed) return; this.#closed = true; this.#abort.abort(); this.#overlay.remove(); const done = this.#onClose, previous = this.#previous; this.#onClose = null; this.#previous = null;
        done?.({ cancelled }); if (restoreFocus && previous?.isConnected && this.document.activeElement === this.document.body) previous.focus?.({ preventScroll: true });
    }
    // 처음 초점을 둘 요소를 정한다. 게임의 메뉴는 마우스를 누르는 순간 창을 여는데, 그 뒤에 브라우저가 초점을 옮기므로 누름이 끝난 다음 한 번 더 준다.
    focusFirst(node) { node?.focus({ preventScroll: true }); this.document.defaultView.setTimeout(() => { if (!this.#closed && node?.isConnected && !this.#overlay.contains(this.document.activeElement?.closest?.(FOCUSABLE) ?? null)) node.focus({ preventScroll: true }); }, 0); }
    // 초점을 창으로 돌린다.
    focus() { if (!this.#closed) this.#window.focus({ preventScroll: true }); }

    // 지금 누를 수 있는 요소다. 묻는 중이면 그 안의 단추만이다.
    #controls() { return [...(this.find('[data-panel-confirm]') ?? this.#window).querySelectorAll(PRESSABLE)].filter((node) => !node.hidden && node.getClientRects().length); }
    // WebMCP의 창 조회에 줄 제목·글자·단추다. place(DOM 사각형)은 게임의 논리 좌표를 준다. 글자를 쓰는 칸은 inputs에 이름·값과 함께 넣는다.
    describe(place) {
        const scope = this.find('[data-panel-confirm]') ?? this.#window, buttons = [], inputs = [];
        for (const node of this.#controls()) { // 화면 순서로 번호를 매긴다.
            const label = node.getAttribute('aria-label') ?? (node.tagName === 'BUTTON' ? node.textContent.trim() : node.labels?.[0]?.textContent.trim() ?? ''), point = place(node.getBoundingClientRect());
            if (node.tagName === 'BUTTON') buttons.push({ index: buttons.length, kind: 'button', label, key: node.dataset.action ?? node.dataset.key ?? '', enabled: !node.disabled, ...(node.hasAttribute('aria-pressed') ? { checked: node.getAttribute('aria-pressed') === 'true' } : {}), ...point });
            else inputs.push({ label, key: node.dataset.key ?? '', value: node.type === 'checkbox' ? String(node.checked) : node.value, enabled: !node.disabled, ...(node.tagName === 'SELECT' ? { options: [...node.options].map((option) => option.value) } : {}), ...point });
        }
        return { title: this.#window.querySelector('h2').textContent, text: (scope.innerText ?? scope.textContent).trim().slice(0, 4000), buttons, inputs };
    }
    // 조회한 번호의 단추를 사람이 누른 것처럼 누른다.
    press(index) { const node = this.#controls().filter((item) => item.tagName === 'BUTTON')[index]; if (!node || node.disabled) throw new RangeError('지금 누를 수 없는 단추입니다'); node.scrollIntoView({ block: 'nearest', inline: 'nearest' }); node.focus({ preventScroll: true }); node.click(); }
    // 도구가 보낸 화면 좌표의 누름을 그 자리의 요소에 전한다.
    pressAt(x, y) { const node = this.document.elementFromPoint(x, y); if (!node || !this.#overlay.contains(node)) return false; const target = node.closest(PRESSABLE) ?? node; target.focus?.({ preventScroll: true }); target.click?.(); return true; }
    // 도구가 보낸 글자를 초점이 있는 칸에 넣는다. 쓸 수 있는 칸이 아니면 거짓이다.
    type(text) { const node = this.document.activeElement; if (!this.#overlay.contains(node) || node.disabled || node.readOnly || typeof node.setRangeText !== 'function' || node.selectionStart === null) return false; node.setRangeText(text, node.selectionStart, node.selectionEnd, 'end'); node.dispatchEvent(new this.document.defaultView.Event('input', { bubbles: true })); return true; }
    // 도구가 보낸 키를 초점이 있는 요소에 전한다. ESC는 닫기이고 Enter는 단추를 누른다.
    key(name) { const node = this.#overlay.contains(this.document.activeElement) ? this.document.activeElement : this.#window; node.dispatchEvent(new this.document.defaultView.KeyboardEvent('keydown', { key: name, bubbles: true, cancelable: true })); if (name === 'Enter' && node.tagName === 'BUTTON') node.click(); }
}
