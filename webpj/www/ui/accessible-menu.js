// 메인 메뉴와 도움말 화면의 웹 접근성 층이다. 게임 그림(Canvas) 위에 투명한 실제 HTML 버튼·메뉴·대화상자를 겹쳐 키보드와 스크린 리더가 쓰게 한다.
// 마우스와 터치는 이 층을 통과해 지금처럼 Canvas 가 받는다. 보이는 것은 키보드 초점의 테두리뿐이고, 시스템 고대비 모드에서만 실제 글자와 단색 배경으로 바뀐다.
// 사용: const layer = new AccessibleMenu({ root, canvas, view, decode, opensMenu, keyDown, keyUp, gesture }); 매 프레임 layer.update(); 끝나면 layer.destroy().
//   view() → { kind, language, menu(MainMenuScreen), dialog, width, height, scale }. kind 는 화면 종류이며
//     'loading'·'start'·'error'·'notice'(범위 밖 안내 창)·'game'(미션)·'other'(다른 HTML 창)는 이름만 알리고, 'menu'·'help'·'knowledge' 는 조작 요소를 만든다.
//   decode(글자 바이트) → 문자열, opensMenu(명령) → 그 버튼이 펼침 메뉴를 여는지, keyDown/keyUp(사건) → 이 층이 쓰지 않는 키를 게임에 넘긴다, gesture() → 조작이 있었음을 알린다.
// 범위는 사용자가 메인 메뉴와 도움말 화면까지로 정했다. (2026-12-30 WB04-E3074, WB-A11Y-1~3)

// 게임 언어 이름과 HTML lang 값의 대응이다.
const LANGUAGE_CODES = Object.freeze({ english: 'en', korean: 'ko', japanese: 'ja', german: 'de', french: 'fr', spanish: 'es' });

// 스크린 리더가 읽는 문구다. 화면에 보이는 버튼·메뉴·본문의 글자는 게임의 번역을 그대로 쓰므로 여기에 없다.
const TEXTS = Object.freeze({
    english: { menu: 'Main menu', start: 'NetStorm. Press Enter to start.', error: 'NetStorm. Failed to load game data. Press Enter to retry.', loading: 'NetStorm. Loading.', help: 'Help', knowledge: 'Knowledge', close: 'Close',
        notice: 'NetStorm. A message window is open in the game picture. Press Escape to close it.', game: 'NetStorm. The game is running. This screen does not support screen readers.', picture: 'NetStorm game picture' },
    korean: { menu: '메인 메뉴', start: '넷스톰. 시작하려면 Enter 키를 누르세요.', error: '넷스톰. 게임 데이터를 불러오지 못했습니다. 다시 시도하려면 Enter 키를 누르세요.', loading: '넷스톰. 불러오는 중입니다.', help: '도움말', knowledge: '지식', close: '닫기',
        notice: '넷스톰. 게임 그림 안에 안내 창이 열렸습니다. 닫으려면 Escape 키를 누르세요.', game: '넷스톰. 게임이 진행 중입니다. 이 화면은 스크린 리더를 지원하지 않습니다.', picture: '넷스톰 게임 그림' },
    japanese: { menu: 'メインメニュー', start: 'NetStorm。Enterキーで開始します。', error: 'NetStorm。ゲームデータを読み込めませんでした。Enterキーで再試行します。', loading: 'NetStorm。読み込み中です。', help: 'ヘルプ', knowledge: '知識', close: '閉じる',
        notice: 'NetStorm。ゲーム画面にメッセージが開いています。Escapeキーで閉じます。', game: 'NetStorm。ゲーム進行中です。この画面はスクリーンリーダーに対応していません。', picture: 'NetStorm ゲーム画面' },
    german: { menu: 'Hauptmenü', start: 'NetStorm. Zum Starten die Eingabetaste drücken.', error: 'NetStorm. Die Spieldaten konnten nicht geladen werden. Eingabetaste für einen neuen Versuch drücken.', loading: 'NetStorm. Wird geladen.', help: 'Hilfe', knowledge: 'Wissen', close: 'Schließen',
        notice: 'NetStorm. Im Spielbild ist ein Meldungsfenster geöffnet. Zum Schließen Escape drücken.', game: 'NetStorm. Das Spiel läuft. Dieser Bildschirm unterstützt keine Screenreader.', picture: 'NetStorm-Spielbild' },
    french: { menu: 'Menu principal', start: 'NetStorm. Appuyez sur Entrée pour commencer.', error: 'NetStorm. Impossible de charger les données du jeu. Appuyez sur Entrée pour réessayer.', loading: 'NetStorm. Chargement.', help: 'Aide', knowledge: 'Connaissances', close: 'Fermer',
        notice: 'NetStorm. Une fenêtre de message est ouverte dans le jeu. Appuyez sur Échap pour la fermer.', game: 'NetStorm. La partie est en cours. Cet écran ne prend pas en charge les lecteurs d’écran.', picture: 'Image du jeu NetStorm' },
    spanish: { menu: 'Menú principal', start: 'NetStorm. Pulsa Intro para empezar.', error: 'NetStorm. No se pudieron cargar los datos del juego. Pulsa Intro para reintentar.', loading: 'NetStorm. Cargando.', help: 'Ayuda', knowledge: 'Conocimiento', close: 'Cerrar',
        notice: 'NetStorm. Hay una ventana de mensaje abierta en el juego. Pulsa Escape para cerrarla.', game: 'NetStorm. La partida está en curso. Esta pantalla no es compatible con lectores de pantalla.', picture: 'Imagen del juego NetStorm' },
});

// 조작 요소를 만드는 화면 종류와, Canvas 가 Enter 를 받는 화면 종류다.
const CONTROL_KINDS = new Set(['menu', 'help', 'knowledge']), PRESS_KINDS = new Set(['start', 'error']);
// 초점 테두리다. 밝은 배경과 어두운 배경 모두에서 보이도록 노란 선 바깥에 검은 선을 더한다.
const RING = { outline: '2px solid #ffe14d', outlineOffset: '0', boxShadow: '0 0 0 3px #000' };
// 화면에는 보이지 않고 스크린 리더만 읽는 요소의 스타일이다.
const READER_ONLY = Object.freeze({ position: 'absolute', width: '1px', height: '1px', margin: '-1px', padding: '0', border: '0', overflow: 'hidden', clipPath: 'inset(50%)', whiteSpace: 'nowrap' });
// 게임의 스크롤 키다. 고대비 모드의 본문은 브라우저가 직접 스크롤한다.
const SCROLL_KEYS = new Set(['ArrowUp', 'ArrowDown', 'PageUp', 'PageDown', 'Home', 'End']);

// 언어 이름을 HTML lang 값으로 바꾼다. 모르는 언어는 영어다.
export function languageCode(language) { return LANGUAGE_CODES[language] ?? 'en'; }
// 언어의 읽기 문구다. 모르는 언어는 영어다.
export function accessibleTexts(language) { return TEXTS[language] ?? TEXTS.english; }

// 화면 순서(위에서 아래, 왼쪽에서 오른쪽)로 세우는 비교 함수다.
const byPosition = (first, second) => first.bounds.top - second.bounds.top || first.bounds.left - second.bounds.left;

// ScrollingText 본문을 줄마다 [{ text, tag }] 로 바꾼다. 이어지는 같은 링크 조각은 하나로 합치고 빈 줄은 뺀다. 그림 조각은 글자가 없다.
export function textLines(body, decode) {
    const lines = [];
    // 본문의 확정된 줄과 아직 끝나지 않은 줄을 차례로 읽어 글자 줄로 바꾼다.
    for (const fragments of [...body.hardLines, body.pending]) {
        const runs = [];
        // 같은 줄 안에서 서식만 바뀐 조각을 이어 붙인다.
        for (const fragment of fragments) {
            const text = fragment.picture ? '' : decode(fragment.bytes).replace(/[\n\r\t]/gu, ' '); if (!text) continue;
            const last = runs[runs.length - 1]; if (last && last.tag === fragment.tag) last.text += text; else runs.push({ text, tag: fragment.tag });
        }
        if (runs.some((run) => run.text.trim())) lines.push(runs);
    }
    return lines;
}

// 투명한 HTML 층 하나를 소유한다. 화면이 바뀔 때만 요소를 다시 만들고 초점을 이어 준다.
export class AccessibleMenu {
    // 장치 묶음, 문서, 캔버스, HTML 층의 요소들과 사건 해제 제어기를 담는다.
    #devices; #document; #canvas; #layer; #content; #status; #abort = new AbortController();
    // 고대비 모드 조회와 지금 켜져 있는지, 원래 문서 언어다.
    #contrast; #forced = false; #savedLanguage;
    // 지금 화면의 서명·종류·펼침 단계 수·언어다.
    #signature = []; #structure = []; #kind = ''; #levels = 0; #language = '';
    // 이름표(key)로 찾는 초점 요소와 마지막 초점, 메뉴·지식 창으로 돌아올 때의 자리다.
    #elements = new Map(); #focusKey = ''; #opener = ''; #card = ''; #parentRows = [];
    // 마지막 조작이 키보드였는지, Canvas 테두리를 그렸는지다.
    #keyboard = false; #canvasRing = false;
    // 도움말 본문의 링크 요소와 본문 안 사각형, 마지막 스크롤 위치다.
    #links = []; #scroll = -1;

    // 필요한 장치 함수를 확인하고 캔버스 위에 접근성용 HTML 층을 만든다.
    constructor(devices) {
        // 접근성 층이 요구하는 장치 함수가 모두 있는지 확인한다.
        for (const name of ['view', 'decode', 'opensMenu', 'keyDown', 'keyUp', 'gesture']) if (typeof devices?.[name] !== 'function') throw new TypeError(`접근성 층의 장치가 없습니다: ${name}`);
        const doc = this.#document = devices.root.ownerDocument, signal = this.#abort.signal; this.#devices = devices; this.#canvas = devices.canvas;
        this.#savedLanguage = doc.documentElement.getAttribute('lang');
        this.#layer = this.#make('div', {}, { position: 'absolute', zIndex: '1', pointerEvents: 'none', left: '0', top: '0' }); this.#layer.setAttribute('data-netstorm', 'accessible-menu');
        this.#status = this.#make('div', { role: 'status' }, READER_ONLY); this.#content = this.#make('div'); this.#layer.append(this.#status, this.#content); devices.root.appendChild(this.#layer);
        this.#layer.addEventListener('keydown', (event) => this.#onKeyDown(event), { signal }); this.#layer.addEventListener('keyup', (event) => this.#devices.keyUp(event), { signal });
        this.#layer.addEventListener('focusin', (event) => this.#onFocus(event.target), { signal }); this.#layer.addEventListener('focusout', (event) => this.#ring(event.target, false), { signal });
        // 마지막 조작이 키보드인지 마우스인지에 따라 초점을 옮길지 정한다. 마우스만 쓰는 사람의 화면에는 테두리가 나오지 않는다.
        doc.addEventListener('keydown', (event) => { this.#keyboard = true; this.#enterPopup(event); }, { signal, capture: true }); doc.addEventListener('pointerdown', () => { this.#keyboard = false; }, { signal, capture: true });
        this.#contrast = doc.defaultView?.matchMedia?.('(forced-colors: active)') ?? null; this.#forced = this.#contrast?.matches ?? false;
        this.#contrast?.addEventListener?.('change', () => { this.#forced = this.#contrast.matches; this.#signature = []; this.update(); }, { signal });
    }

    // 층 요소와, 초점이 이 층 안에 있는지다.
    get element() { return this.#layer; }
    // 문서의 초점이 접근성 층의 내용 영역 안에 있는지 돌려준다.
    get focused() { return this.#content.contains(this.#document.activeElement); }

    // 화면이 바뀌었으면 요소를 다시 만들고, 본문이 스크롤됐으면 링크 자리만 옮긴다.
    update() {
        const view = this.#devices.view(), { kind, menu, dialog } = view, controls = CONTROL_KINDS.has(kind), popup = kind === 'menu' && menu.popup?.isOpen ? menu.popup : null;
        const structure = [kind, view.language, controls ? menu : null, controls ? dialog : null, popup, controls ? menu.slots : null, controls ? menu.extras : null, kind === 'help' ? dialog.body : null, ...(popup?.levels.map((level) => level.list) ?? [])];
        const signature = [...structure, view.width, view.height, view.scale, this.#forced], same = (first, second) => first.length === second.length && first.every((value, index) => value === second[index]);
        if (!same(signature, this.#signature)) {
            const moved = !same(structure, this.#structure); this.#signature = signature; this.#structure = structure; this.#rebuild(view, popup, moved);
        }
        if (kind === 'help' && dialog.body.scroll !== this.#scroll) this.#placeLinks(dialog.body);
        const ring = this.#keyboard && !controls && kind !== 'game' && kind !== 'other' && this.#document.activeElement === this.#canvas;
        if (ring !== this.#canvasRing) { this.#canvasRing = ring; Object.assign(this.#canvas.style, ring ? { outline: '4px solid #ffe14d', outlineOffset: '-4px' } : { outline: 'none', outlineOffset: '' }); }
    }

    // 층을 없애고 문서 언어와 Canvas 를 되돌린다.
    destroy() {
        this.#abort.abort(); this.#layer.remove(); this.#elements.clear();
        if (this.#savedLanguage === null) this.#document.documentElement.removeAttribute('lang'); else this.#document.documentElement.setAttribute('lang', this.#savedLanguage);
    }

    // 현재 화면의 요소를 새로 만들고 초점을 옮긴다. moved 는 크기만 바뀐 것이 아니라 화면 구성이 바뀌었는지다.
    #rebuild(view, popup, moved) {
        const { kind, width, height } = view, texts = accessibleTexts(view.language), had = this.focused, previous = { kind: this.#kind, levels: this.#levels, parentRows: this.#parentRows }, controls = CONTROL_KINDS.has(kind);
        if (view.language !== this.#language) { this.#language = view.language; this.#document.documentElement.setAttribute('lang', languageCode(view.language)); }
        this.#content.replaceChildren(); this.#elements.clear(); this.#links = []; this.#scroll = -1; this.#kind = kind; this.#levels = popup?.levels.length ?? 0;
        const rect = this.#canvas.style; Object.assign(this.#layer.style, { left: rect.left, top: rect.top, width: rect.width, height: rect.height });
        // Canvas 의 이름과 역할이다. 조작 요소가 있는 화면에서는 Tab 이 Canvas 를 건너뛰고 버튼으로 간다.
        this.#canvas.setAttribute('role', PRESS_KINDS.has(kind) ? 'button' : 'img'); this.#canvas.setAttribute('aria-label', texts[kind === 'other' || controls ? 'picture' : kind]); this.#canvas.tabIndex = controls ? -1 : 0;
        if (moved && kind !== previous.kind) this.#status.textContent = controls || kind === 'other' ? '' : texts[kind];
        if (kind === 'menu') this.#buildMenu(view.menu, popup, texts, width, height); else if (kind === 'help') this.#buildHelp(view.menu, view.dialog, texts, width, height); else if (kind === 'knowledge') this.#buildKnowledge(view.dialog, texts, width, height);
        this.#moveFocus(had, moved, previous);
    }

    // 다시 만든 뒤의 초점 자리다. 초점이 이 층에 있었거나 키보드로 조작하던 중일 때만 옮긴다. 다른 HTML 창의 초점은 건드리지 않는다.
    #moveFocus(had, moved, previous) {
        const doc = this.#document, active = doc.activeElement, idle = !active || active === doc.body || active === this.#canvas;
        if (!(had || (this.#keyboard && idle))) return;
        if (!CONTROL_KINDS.has(this.#kind)) { if (idle) this.#canvas.focus({ preventScroll: true }); return; }
        const first = [...this.#elements.keys()], pick = (...keys) => keys.find((key) => this.#elements.has(key)) ?? first[0]; let key;
        if (!moved) key = pick(this.#focusKey);
        else if (this.#kind === 'help') key = pick('document');
        else if (this.#kind === 'knowledge') key = pick(this.#card);
        else if (this.#levels === 0) key = pick(this.#opener);
        else if (previous.kind === 'menu' && this.#levels < previous.levels) key = pick(`item:${this.#levels - 1}:${previous.parentRows[this.#levels]}`); // 닫은 하위 메뉴의 부모 줄이다.
        else key = first.find((name) => name.startsWith(`item:${this.#levels - 1}:`)) ?? first[0];
        this.#elements.get(key)?.element.focus({ preventScroll: true });
    }

    // 메인 메뉴의 버튼들과 열린 펼침 메뉴다.
    #buildMenu(menu, popup, texts, width, height) {
        this.#content.append(this.#make('h1', { textContent: 'NetStorm' }, READER_ONLY));
        const group = this.#make('nav', { 'aria-label': texts.menu }), buttons = menu.buttons.map((button) => ({ button, bounds: button.bounds() })).sort(byPosition); let openerText = texts.menu;
        // 화면 순서로 정렬한 메인 메뉴 버튼마다 투명한 HTML 버튼을 만든다.
        for (const { button, bounds } of buttons) {
            const key = `button:${button.label}`, opens = this.#devices.opensMenu(button.command), expanded = opens && popup?.name === button.command.target;
            if (expanded) { this.#opener = key; openerText = button.text; }
            const element = this.#button(key, button.text, bounds, width, height, () => { this.#opener = key; menu.activate(button); }); if (popup) element.tabIndex = -1;
            if (opens) { element.setAttribute('aria-haspopup', 'menu'); element.setAttribute('aria-expanded', String(expanded)); } group.append(element);
        }
        this.#content.append(group); if (!popup) return;
        this.#parentRows = popup.levels.map((level) => level.parentRow ?? -1);
        popup.levels.forEach(({ list }, level) => this.#buildLevel(menu, popup, list, level, level === 0 ? openerText : this.#label(popup.levels[level - 1].list.items[this.#parentRows[level]]), width, height));
    }

    // 펼침 메뉴의 한 단계다. 이름은 연 버튼이나 부모 줄의 글자다. 가장 깊은 단계의 첫 줄만 Tab 으로 닿고 나머지는 방향키로 옮긴다.
    #buildLevel(menu, popup, list, level, name, width, height) {
        const bounds = list.bounds(), element = this.#make('div', { role: 'menu', 'aria-label': name }); let tabbable = level === popup.levels.length - 1;
        list.items.forEach((item, row) => {
            if (item.kind === 'separator') { element.append(this.#make('div', { role: 'separator' })); return; }
            const top = list.y + list.offsets[row] * list.scale, rect = { left: bounds.left, right: bounds.right, top, bottom: top + list.heights[row] * list.scale };
            const entry = this.#button(`item:${level}:${row}`, this.#label(item), rect, width, height, () => { if (!item.disabled) menu.activatePopup(level, row); });
            entry.setAttribute('role', item.kind === 'checked' ? 'menuitemcheckbox' : 'menuitem'); entry.tabIndex = tabbable ? 0 : -1; tabbable = false;
            // 고대비 모드에서는 그림의 켜짐 표시와 하위 메뉴 표시가 가려지므로 글자로 보인다. 읽는 이름에는 넣지 않는다.
            const mark = (text) => { if (this.#forced) entry[text === '✓ ' ? 'prepend' : 'append'](this.#make('span', { 'aria-hidden': 'true', textContent: text })); };
            if (item.kind === 'checked') { entry.setAttribute('aria-checked', String(item.checked)); if (item.checked) mark('✓ '); } if (item.disabled) entry.setAttribute('aria-disabled', 'true');
            if (item.kind === 'submenu') { mark(' >'); entry.setAttribute('aria-haspopup', 'menu'); entry.setAttribute('aria-expanded', String(popup.levels[level + 1]?.parentRow === row)); }
            element.append(entry);
        });
        this.#content.append(element);
    }
    // 메뉴 줄의 글자다.
    #label(item) { return item.fragments.map((fragment) => (fragment.picture ? '' : this.#devices.decode(fragment.bytes))).join('').trim(); }

    // 도움말 창이다. 본문은 글자로 넣고 링크는 그림 속 자리에 겹친 버튼으로 만든다.
    #buildHelp(menu, dialog, texts, width, height) {
        const { decode } = this.#devices, box = this.#make('div', { role: 'dialog', 'aria-modal': 'true', 'aria-label': texts.help }), frame = dialog.body.bounds();
        const text = this.#make('div', { role: 'document', tabIndex: 0 }, { overflow: this.#forced ? 'auto' : 'clip', overflowClipMargin: '4px', color: 'transparent', font: '12px/1.3 sans-serif', userSelect: 'none', ...this.#place(frame, width, height) });
        if (this.#forced) Object.assign(text.style, { background: 'Canvas', color: 'CanvasText', font: '16px/1.4 sans-serif', pointerEvents: 'auto' });
        this.#register('document', text); const rects = dialog.body.tagBounds(), used = new Set(); let heading = true;
        // 본문 줄마다 문단을 만들고 첫 줄은 제목으로 쓴다. 유닛 정보 칸이 있으면 본문 앞에 넣는다.
        const append = (body, linked) => { for (const runs of textLines(body, decode)) {
            const line = this.#make(heading ? 'h2' : 'p', {}, { margin: '0 0 4px', font: 'inherit' }); heading = false;
            // 한 줄의 조각을 차례로 붙이되 링크 자리가 있는 조각은 링크 요소로 만든다.
            for (const run of runs) line.append(linked && run.tag && rects.has(run.tag) ? this.#link(menu, dialog, run, rects.get(run.tag), used, frame) : this.#document.createTextNode(run.text));
            text.append(line);
        } };
        append(dialog.body, true); if (dialog.information) { heading = false; const saved = [...text.childNodes]; text.replaceChildren(); append(dialog.information, false); text.append(...saved); }
        const title = text.querySelector('h2')?.textContent.trim(); text.setAttribute('aria-label', title || texts.help); box.append(text);
        // 대화상자의 Back과 OK 버튼에 대응하는 HTML 버튼을 만든다.
        for (const [key, button] of [['back', dialog.backButton], ['ok', dialog.okButton]]) box.append(this.#button(key, button.text, button.bounds(), width, height, () => { dialog.press(key); menu.dirty = true; }));
        this.#content.append(box); this.#placeLinks(dialog.body);
    }

    // 본문 링크 하나다. 초점을 받으면 그 줄이 보이도록 게임 본문을 스크롤한다.
    #link(menu, dialog, run, rect, used, frame) {
        const link = this.#make('button', { type: 'button', role: 'link', textContent: run.text }, { margin: '0', padding: '0', border: '0', background: 'none', color: 'inherit', font: 'inherit' });
        if (this.#forced) Object.assign(link.style, { color: 'LinkText', textDecoration: 'underline', pointerEvents: 'auto' });
        let key = `link:${run.tag}`; if (used.has(key)) key += `:${used.size}`; used.add(key);
        link.addEventListener('click', () => this.#act(() => { dialog.followLink(run.tag); menu.dirty = true; }));
        this.#register(key, link, this.#forced ? null : () => { if (dialog.body.showRange(rect.top, rect.bottom)) menu.dirty = true; });
        if (!this.#forced) { Object.assign(link.style, { position: 'absolute', overflow: 'hidden', whiteSpace: 'nowrap', textAlign: 'left' }); this.#links.push({ link, rect, width: frame.right - frame.left, height: frame.bottom - frame.top }); }
        return link;
    }

    // 링크 버튼을 현재 스크롤 위치의 그림과 같은 자리에 놓는다.
    #placeLinks(body) {
        this.#scroll = body.scroll;
        // 등록한 모든 링크를 본문 스크롤 값을 뺀 위치로 다시 놓는다.
        for (const { link, rect, width, height } of this.#links) Object.assign(link.style, this.#place({ left: rect.left, right: rect.right, top: rect.top - body.scroll, bottom: rect.bottom - body.scroll }, width, height));
    }

    // 지식 창이다. 원소 머리 넷과 유닛 카드를 화면 순서로 놓고, 초점을 받을 때만 보이는 닫기 버튼을 끝에 둔다.
    #buildKnowledge(dialog, texts, width, height) {
        const box = this.#make('div', { role: 'dialog', 'aria-modal': 'true', 'aria-label': texts.knowledge }), press = (key, bounds) => () => { this.#card = key; dialog.pointerDown(Math.trunc((bounds.left + bounds.right) / 2), Math.trunc((bounds.top + bounds.bottom) / 2)); };
        const cards = [...dialog.themes().map(({ name, bounds }, index) => ({ key: `theme:${index}`, name, bounds })), ...dialog.cards().map((card) => ({ key: `type:${card.type}`, name: card.name, bounds: card.bounds }))].sort(byPosition);
        // 원소 머리와 유닛 카드마다 누를 수 있는 HTML 버튼을 만든다.
        for (const { key, name, bounds } of cards) box.append(this.#button(key, name, bounds, width, height, press(key, bounds)));
        const close = this.#button('close', texts.close, { left: width / 2 - 50, right: width / 2 + 50, top: 8, bottom: 36 }, width, height, () => { this.#card = ''; dialog.close(); });
        close.addEventListener('focus', () => Object.assign(close.style, { color: '#fff', background: '#222' })); close.addEventListener('blur', () => Object.assign(close.style, { color: 'transparent', background: 'none' }));
        box.append(close); this.#content.append(box);
    }

    // 요소 하나를 만든다. attributes 의 textContent·type·tabIndex 는 속성이 아니라 요소의 값으로 넣는다.
    #make(tag, attributes = {}, style = {}) {
        const element = this.#document.createElement(tag); Object.assign(element.style, style);
        // 속성 목록을 돌며 일부는 요소 속성으로, 나머지는 HTML 속성으로 설정한다.
        for (const [name, value] of Object.entries(attributes)) if (['textContent', 'type', 'tabIndex'].includes(name)) element[name] = value; else element.setAttribute(name, value);
        return element;
    }
    // 논리 좌표 사각형을 부모 크기의 비율로 놓는 스타일이다. 창 크기가 바뀌어도 그림과 함께 늘어난다.
    #place(rect, width, height) {
        return { position: 'absolute', left: `${rect.left / width * 100}%`, top: `${rect.top / height * 100}%`, width: `${(rect.right - rect.left) / width * 100}%`, height: `${(rect.bottom - rect.top) / height * 100}%` };
    }
    // 그림의 버튼·줄·카드 위에 겹치는 투명 버튼을 만든다. 고대비 모드에서는 글자와 배경이 보이고 마우스도 직접 받는다.
    #button(key, text, rect, width, height, action) {
        const button = this.#make('button', { type: 'button', textContent: text }, { margin: '0', padding: '0', border: '0', background: 'none', color: 'transparent', font: '12px/1 sans-serif', overflow: 'hidden', whiteSpace: 'nowrap', userSelect: 'none', ...this.#place(rect, width, height) });
        if (this.#forced) Object.assign(button.style, { background: 'ButtonFace', color: 'ButtonText', border: '1px solid ButtonText', boxSizing: 'border-box', pointerEvents: 'auto', whiteSpace: 'normal', font: `${Math.min(16, Math.max(9, Math.round((rect.bottom - rect.top) * this.#devices.view().scale * 0.6)))}px/1.1 sans-serif` });
        button.addEventListener('click', () => this.#act(action)); this.#register(key, button); return button;
    }
    // 초점을 받을 요소를 이름표로 등록한다. shown 은 초점을 받을 때 할 일이다.
    #register(key, element, shown = null) { this.#elements.set(key, { element, shown }); }
    // 조작 하나를 실행하고 바뀐 화면을 바로 반영한다. 스크린 리더가 키 사건 없이 누른 것도 키보드 조작으로 본다.
    #act(action) { this.#keyboard = true; this.#devices.gesture(); action(); this.update(); }

    // 초점 요소의 테두리를 켜거나 끈다.
    #ring(element, on) { if (element?.style) Object.assign(element.style, on ? RING : { outline: 'none', outlineOffset: '', boxShadow: 'none' }); }
    // 초점이 들어온 요소를 기억하고 테두리를 그린다. 스크롤 밖의 링크면 먼저 보이게 한다.
    #onFocus(element) {
        this.#ring(element, true); this.#devices.gesture();
        // 초점을 받은 요소의 키를 찾아 기억하고, 표시 후속 처리가 있으면 실행해 화면을 갱신한다.
        for (const [key, entry] of this.#elements) if (entry.element === element) { this.#focusKey = key; entry.shown?.(); if (entry.shown) this.update(); return; }
    }

    // 마우스로 펼침 메뉴를 연 뒤 방향키를 누르면 초점을 메뉴로 옮긴다.
    #enterPopup(event) {
        if (this.#levels === 0 || this.focused || this.#document.activeElement !== this.#canvas || !['ArrowUp', 'ArrowDown', 'Home', 'End'].includes(event.code)) return;
        const rows = this.#rows(this.#levels - 1); if (rows.length === 0) return;
        event.preventDefault(); event.stopPropagation(); rows[['ArrowUp', 'End'].includes(event.code) ? rows.length - 1 : 0].element.focus({ preventScroll: true });
    }

    // 이 층의 키 처리다: 누르기는 브라우저의 버튼이 하고, 메뉴 이동과 창 안의 Tab 순환은 여기서 하며, 나머지는 게임에 넘긴다.
    #onKeyDown(event) {
        const press = ['Enter', 'NumpadEnter', 'Space'].includes(event.code), plain = !event.altKey && !event.ctrlKey && !event.metaKey;
        if (press && plain) { this.#devices.gesture(); if (event.repeat) event.preventDefault(); return; } // 누르고 있는 Enter 가 새로 열린 메뉴까지 누르지 않게 한다.
        const [type, level, row] = this.#focusKey.split(':');
        if (plain && type === 'item' && this.#levels > 0 && this.#menuKey(event, Number(level), Number(row))) { event.preventDefault(); event.stopPropagation(); this.#devices.gesture(); return; }
        if (event.code === 'Tab') { this.#devices.gesture(); if (this.#kind !== 'menu') this.#cycle(event); return; }
        if (this.#forced && this.#focusKey === 'document' && SCROLL_KEYS.has(event.code)) return;
        this.#devices.keyDown(event); this.update();
    }

    // 펼침 메뉴의 키다: 위·아래·Home·End 이동, 오른쪽으로 하위 메뉴 열기, 왼쪽·ESC 로 한 단계 닫기, Tab 으로 모두 닫기, 글자로 찾기. 처리했으면 true 다.
    #menuKey(event, level, row) {
        const { menu } = this.#devices.view(), rows = this.#rows(level), index = rows.findIndex((entry) => entry.row === row), go = (next) => { rows[(next + rows.length) % rows.length]?.element.focus({ preventScroll: true }); return true; };
        switch (event.code) {
            case 'ArrowDown': return go(index + 1);
            case 'ArrowUp': return go(index - 1);
            case 'Home': return go(0);
            case 'End': return go(rows.length - 1);
            case 'ArrowRight': if (rows[index]?.element.getAttribute('aria-haspopup')) this.#act(() => menu.activatePopup(level, row)); return true;
            case 'ArrowLeft': if (level > 0) { menu.closePopupLevel(level); this.update(); } return true;
            case 'Escape': menu.closePopupLevel(level); this.update(); return true;
            case 'Tab': menu.closePopupLevel(0); this.update(); return true;
            default: break;
        }
        if (event.key?.length !== 1) return false;
        // 누른 글자로 시작하는 다음 줄을 찾는다.
        const letter = event.key.toLocaleLowerCase(), found = [...rows.slice(index + 1), ...rows.slice(0, index + 1)].find((entry) => entry.element.textContent.toLocaleLowerCase().startsWith(letter));
        found?.element.focus({ preventScroll: true }); return true;
    }
    // 한 단계의 초점 줄 목록이다.
    #rows(level) { return [...this.#elements].filter(([key]) => key.startsWith(`item:${level}:`)).map(([key, entry]) => ({ row: Number(key.split(':')[2]), element: entry.element })); }

    // 모달 창 안에서 Tab 을 순환시킨다. 순서는 문서 순서다.
    #cycle(event) {
        const order = [...this.#content.querySelectorAll('[tabindex="0"], button')], at = order.indexOf(this.#document.activeElement); if (order.length === 0) return;
        event.preventDefault(); order[(at + (event.shiftKey ? -1 : 1) + order.length) % order.length].focus({ preventScroll: true });
    }
}
