// 메인 메뉴 Edit의 커스텀 맵 목록 창이다. 한 줄에 맵 하나, 검색 칸, 화살표 페이지 버튼이 있다. 규칙은 docs/editor-map-list-contract-20270101.md다. (2027-01-01 EL-MAPLIST-1)
// 사용: const ui = new NetstormMapListUi(app, { open, createMap }); ui.show(rows). rows는 { name, label, checked, enabled } 배열이고 창이 떠 있는 동안 파일을 다시 읽지 않는다.
import { ClientFortNameDialog } from '../../../webpj/www/editor/client-fort-name-dialog.js';
import { MapListDialog } from './map-list-dialog.js'; // 커스텀 맵 목록 창의 틀이다.
import { mapListPageRows, mapListPhrase, mapListView } from './map-list-model.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { sortRenderEntries } from '../../../webpj/www/render/draw-submission.js';
import { RENDER_ENTRY_BYTES } from '../../../webpj/www/core/raw-render-collection.js';
import { GumpDrawState, GumpPixelTarget, setGumpDrawClip } from '../../../webpj/www/render/gump-draw.js';
import { ClientGumpBackground } from '../../../webpj/www/ui/client-gump-background.js';
import { ClientGumpDecoration, createClientDecorationState } from '../../../webpj/www/ui/client-gump-decoration.js';
import { ClientTextGump } from '../../../webpj/www/ui/client-text-gump.js';
import { CURSOR_NORMAL } from '../../../webpj/www/ui/cursor.js';
import { GumpHelp, GumpHelpState } from '../../../webpj/www/ui/gump-help.js';
import { prepareDialogContent } from '../../../webpj/www/ui/html-text.js';
import { MenuList } from '../../../webpj/www/ui/menu-list.js';
import { TellWindow } from '../../../webpj/www/ui/tell-window.js';

const MAX_GUMPS = 1000, NEW_FORT = 0x02000079; // 한 번에 그리는 화면 요소의 한도와, 새 맵 이름 창을 여는 원래 명령이다.
// 글자가 없는 두 화살표를 자동 입력이 찾을 때 쓰는 이름이다. 순서는 이전, 다음이다.
const ARROWS = [['previous', 'Previous Page', 'previousPage'], ['next', 'Next Page', 'nextPage']];

// 한 앱의 목록 창과 그 위의 안내를 소유한다. 파일 읽기와 편집 진입은 actions가 맡는다.
export class NetstormMapListUi {
    // 앱과 동작, 창의 장치, 현재 목록과 검색 상태, 맨 위에 뜬 안내다.
    #app; #actions; #dialog = null; #rows = []; #names = []; #query = ''; #view = null; #size = 0; #list = null; #notice = null; #running = false;
    // MainMenuScreen이 넣는 현재 논리 화면 영역이다.
    screen;
    // actions.open(이름)은 { opened, notice }를 준다. 만들기만 해서는 창을 열지 않는다.
    constructor(app, actions) { this.#app = app; this.#actions = actions; this.screen = { width: 0, height: 0 }; }
    // 그 문구의 지금 게임 언어 글자다.
    #say(name) { return mapListPhrase(name, String(this.#app._gameData.language ?? 'english').toLowerCase()); }

    // 읽어 둔 행으로 창을 연다. 검색 칸은 비어 있고 첫 페이지를 보인다.
    show(rows) {
        this.close(); const app = this.#app, root = app._clientGump, game = app._gameAssets, screen = app._clientPaletteScreen;
        this.screen = { width: app._mainMenu.width, height: app._mainMenu.height }; this.#rows = rows; this.#names = rows.map((row) => row.name); this.#query = ''; this.#size = mapListPageRows(this.screen.height);
        const help = new GumpHelp(root.createState(), new GumpHelpState(), { node: (token) => root.node(token) }), base = (...args) => help.handle(...args), backgroundType = game.find('fortGump').block + 70;
        const background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base), decoration = new ClientGumpDecoration(root, game, background, createClientDecorationState(backgroundType), base, (rect) => app._clientRenderer.invalidate(rect, 0));
        const dialog = new ClientFortNameDialog(root, game, app._resources.fonts, screen, { text: new ClientTextGump(root, app._resources.fonts, base), decoration, background, backgroundType, mapList: MapListDialog }, {
            now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: (name) => app._audio?.playSound(name), baseHandle: base, translate: (value) => value, changed: () => this.#changed(),
            event: (name, value) => this.#event(name, value), clipboardRead: (bytes) => app._chatClipboardRead(bytes), clipboardWrite: (bytes) => app._chatClipboardWrite(bytes),
        });
        try { dialog.openMapList({ title: this.#say('Title'), search: this.#say('Search'), create: this.#say('Create'), cancel: this.#say('Cancel'), rows: this.#size }); } catch (error) { dialog.close(); throw error; }
        this.#dialog = dialog; this.#fill(0); app._mainMenu.setDialog(this); this.#changed(); return true;
    }
    // 화면을 다시 그리게 한다.
    #changed() { this.#app._displayDirty = true; this.#app._mainMenu.dirty = true; }
    // 열려 있는 창의 토큰이다. 없으면 0이다. 글자 입력을 이 창으로 보내는 데 쓴다.
    current() { return this.#dialog?.current() ?? 0; }
    get closed() { return !this.#dialog; } // 닫힌 창이면 참이다. 위에 있던 이름 창이 닫힐 때 되살리지 않게 한다.

    // 지금 검색어로 page번째 페이지를 보인다. 창과 검색 칸은 그대로 둔다.
    #fill(page) {
        const app = this.#app; this.#view = mapListView(this.#names, this.#query, page, this.#size); this.#dialog.showMapPage(this.#view, this.#say('Empty')); this.#list = null;
        if (this.#view.rows.length) {
            this.#list = new MenuList({ fonts: app._resources.fonts, colors: app._resources.colors });
            for (const index of this.#view.rows) { const row = this.#rows[index]; this.#list.addChecked(row.label, { name: 'ReadFort', argument: row.name }, row.checked, row.enabled !== false); } // 한 줄에 맵 하나다.
            this.#place();
        }
        this.#changed();
    }
    // 목록을 창 안의 자리에 놓는다. 이름 길이와 관계없이 줄의 너비를 같게 한다.
    #place() { const token = this.current(); if (!token || !this.#list) return; const at = this.#app._clientGump.collection().position(token), { list } = this.#dialog.mapParts(); Object.assign(this.#list, { x: at.x + list.x, y: at.y + list.y, baseWidth: list.width, width: list.width }); }
    // 창의 버튼과 키를 처리한다.
    #event(name, value) {
        const app = this.#app;
        if (name === 'create') app._clientInputQueue.pushCommand(NEW_FORT, 0, 0); // 이름을 취소하면 뒤에 남은 이 목록으로 돌아온다.
        else if (name === 'page') { const page = this.#view.page + value; if (page >= 0 && page < this.#view.pages) this.#fill(page); }
        else if (name === 'text') { const query = this.#dialog.text() ?? ''; if (query !== this.#query) { this.#query = query; this.#fill(0); } } // 커서만 움직인 통지에서는 목록을 다시 만들지 않는다.
        else if (name === 'cancel') this.#changed(); // 창은 이미 닫히는 중이고 frame이 메인 메뉴를 되살린다.
    }
    // 고른 맵을 연다. 열 수 없으면 이유를 알리고 목록을 그대로 둔다.
    #open(name) { const { opened, notice } = this.#actions.open(name); if (notice) this.#tell(notice); if (opened) this.close(); }
    // 확인 버튼이 있는 안내를 목록 위에 보인다. body는 창의 본문이다.
    #tell(body) {
        const app = this.#app, data = app._gameData, content = prepareDialogContent(body, { substitute: (text) => data.substitute(text), okButton: data.get('OkButton') ?? undefined });
        this.#notice = new TellWindow({ resources: app._resources, content, screen: this.screen, requested: { width: 440, height: 0 }, nowSeconds: app._frameSeconds, now: () => app._frameSeconds, onCommand: () => { this.#notice = null; this.#changed(); }, onSound: () => app._audio?.playSound('button.wav') });
        this.#notice.fit(); this.#notice.place(); this.#changed();
    }

    // 글자와 버튼 사건을 이 창에 전달한다. 위에 이름 창이 있으면 아무것도 꺼내지 않는다.
    frame() {
        if (!this.#dialog || this.#app._mainMenu.dialog !== this) return false; if (this.#running) throw new Error('맵 목록 입력 프레임 재진입'); const app = this.#app, queue = app._clientInputQueue; this.#running = true;
        try {
            while (!queue.empty && this.#dialog) { // 쌓인 입력을 순서대로 처리한다.
                if (((queue.peek().code & 0x03ffffff) >>> 0) === NEW_FORT) return false; // 새 맵 이름 창이 받을 명령이다.
                const event = queue.pop(false); if (this.#notice) { if (!(event.code & InputCode.release) && [13, 27].includes(event.code & 0x03ffffff)) this.#notice = null; continue; }
                if (this.current()) app._clientGump.input().route(event.code, event.x, event.y);
            }
            if (this.#dialog && !this.current()) this.close();
            this.#changed(); return true;
        } finally { this.#running = false; }
    }
    // 논리 화면이 바뀌면 줄 수부터 다시 정해야 하므로 같은 행으로 새로 연다.
    fit() { if (this.#dialog && this.#app._mainMenu.dialog === this && this.#size !== mapListPageRows(this.screen.height)) { const rows = this.#rows; this.#app._mainMenu.dialog = null; this.show(rows); } if (this.#notice) { this.#notice.screen = this.screen; this.#notice.fit(); } }
    // 창을 화면 가운데에 놓고 목록을 맞춘다.
    place() { const token = this.current(); if (token) { const root = this.#app._clientGump, node = root.node(token); if (!(node.flags & 8)) root.tree().push(token); root.attach(token, Math.fround((this.screen.width - node.baseWidth) * 0.5), Math.fround((this.screen.height - node.baseHeight) * 0.5), root.createState().entries[0], 0); this.#place(); } this.#notice?.place(); }
    // 창 틀을 그린 뒤 목록과 안내를 위에 그린다.
    draw(surface) {
        const token = this.current(); if (!token) return; const root = this.#app._clientGump, bytes = new Uint8Array(MAX_GUMPS * RENDER_ENTRY_BYTES), state = new GumpDrawState(), clip = surface.bounds;
        const count = root.collection().collectNode(token, clip, bytes, MAX_GUMPS), entries = bytes.subarray(0, count * RENDER_ENTRY_BYTES), view = new DataView(entries.buffer, entries.byteOffset, entries.byteLength);
        sortRenderEntries(entries); setGumpDrawClip(state, clip); const target = new GumpPixelTarget(surface.pixels, surface.width, surface.height, state);
        for (let index = 0; index < count; index++) root.draw(view.getUint32(index * RENDER_ENTRY_BYTES + 8, true), state, target); // 깊이 순서로 그린다.
        this.#list?.draw(surface, this.#app._resources); this.#notice?.draw(surface);
    }
    // 목록의 줄을 누르면 바로 열고, 그 밖의 누름은 창의 버튼과 검색 칸에 보낸다.
    pointerDown(x, y) {
        if (this.#notice) return this.#notice.pointerDown(x, y); const command = this.#list?.pointerDown(x, y); if (command) { this.#app._audio?.playSound('openSubGump.wav'); this.#open(command.argument); return true; }
        this.#app._clientInputQueue.push(InputCode.leftButton, x | 0, y | 0); return true;
    }
    // 가리킨 줄을 강조하고 버튼의 눌림을 갱신한다.
    pointerMove(x, y) { if (this.#notice) return this.#notice.pointerMove(x, y); this.#list?.pointerMove(x, y); this.#app._clientGump.notifyPointer({ code: 0, x: x | 0, y: y | 0 }, 0, false, true); return true; }
    // 버튼을 뗀 것을 전달한다.
    pointerUp(x, y) { if (this.#notice) return this.#notice.pointerUp(x, y); this.#app._clientInputQueue.push((InputCode.leftButton | InputCode.release) >>> 0, x | 0, y | 0); return true; }
    cursorAt(x, y) { return this.#notice?.cursorAt(x, y) ?? CURSOR_NORMAL; } // 이 창의 커서는 기본 화살표다.
    cancel() { return false; } // 메인 메뉴의 누름 취소로는 닫지 않는다.
    update(now) { this.#notice?.update(now); this.#app._clientGump.lifetime().cleanup(); this.#app._clientGump.idle(); return true; } // 검색 칸의 커서 깜빡임과 지연 삭제를 처리한다.
    // 버튼 토큰의 화면 사각형이다.
    #bounds(token) { return this.#app._clientGump.collection().bounds(token); }
    // 글자나 화살표 이름으로 누를 자리를 찾는다. 자동 입력과 시험이 쓴다.
    controlPoint(label) {
        if (this.#notice) return this.#notice.controlPoint(label); const token = this.current(); if (!token) return null; const node = this.#app._clientGump.node(token), parts = this.#dialog.mapParts();
        const found = label === this.#say('Create') ? node.ok : label === this.#say('Cancel') ? node.cancel : parts[ARROWS.find(([, name]) => name === label)?.[0]]; if (!found) return this.#list?.controlPoint(label) ?? null;
        const box = this.#bounds(found); return { x: (box.left + box.right) >> 1, y: (box.top + box.bottom) >> 1 };
    }
    queryLength() { return this.#query.length; } // 검색 칸의 글자 수다. 시험이 칸을 비울 때 쓴다.
    // 이름이 같은 맵의 줄 가운데다. 지금 페이지에 없으면 null이다.
    rowPoint(name) { const list = this.#list, row = list ? list.items.findIndex((item) => item.command.argument.toLowerCase() === name.toLowerCase()) : -1; if (row < 0) return null; const box = list.bounds(); return { x: (box.left + box.right) >> 1, y: Math.trunc(list.y + list.offsets[row] + list.heights[row] / 2) }; }
    // MCP의 창 조회에 이 창의 목록·화살표·페이지·검색어를 더한다. windows는 위에서부터의 창 배열이다.
    describeWindow(windows, { listItems, withPoint, tellWindow }) {
        const token = this.current(); if (!token) return; const root = this.#app._clientGump, serial = root.node(token).serial >>> 0, found = windows.findIndex((window) => window.id === serial); if (found < 0) return;
        const window = windows[found], buttons = [], parts = this.#dialog.mapParts(); if (this.#list) listItems(this.#list, buttons);
        for (const [name, label, key] of ARROWS) buttons.push(withPoint({ index: 0, kind: 'button', label, key, enabled: !(root.node(parts[name]).buttonFlags & 1) }, this.#bounds(parts[name]))); // 글자가 없는 버튼이라 이름을 붙여 준다.
        window.kind = 'mapList'; window.buttons = [...buttons, ...window.buttons].map((button, index) => ({ ...button, index, enabled: button.enabled && found === 0 && !this.#notice })); window.inputs = window.inputs.map((input) => ({ value: this.#query, ...input }));
        Object.assign(window, { page: this.#view.page + 1, pages: this.#view.pages, found: this.#view.found }); if (this.#notice) windows.unshift(tellWindow(this.#notice));
    }
    // 창을 닫고 메인 메뉴로 돌아간다. 다른 창이 메뉴를 쓰고 있으면 그 창은 건드리지 않는다.
    close() { const app = this.#app, dialog = this.#dialog; if (!dialog) return; this.#dialog = null; this.#list = null; this.#notice = null; dialog.close(); if (app._mainMenu.dialog === this) app._mainMenu.setDialog(null); this.#changed(); }
}
