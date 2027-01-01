// AI가 화면 그림 없이 게임을 읽고 창을 닫게 하는 조회 모듈이다(AGENTS 4차, WB-MCP-2-01·02). 게임 상태·난수·시각을 바꾸지 않는다.
// 사용:
//   describeDialog(app) → netstorm_dialog 응답(떠 있는 메시지 창·정지 여부·단추).
//   findDialogButton(dialog, { id, index|label|key }) → { error } 또는 { found: { dialogId, button } }.
//   describeView(app, { owner, relation, type, area, on_screen, terrain, limit }) → netstorm_view 응답(객체·덱·메뉴·커서 등).
// 이름과 응답 형식은 docs/mcp-dialog-play-contract-20261229.md 이며 cpppj CP1591·dotnetpj 2.502 와 같다. WebMCP(webpj)와 elecpj 로컬 MCP 가 같은 함수를 쓴다.
// (2026-12-29 WB04-E3063 에서 추가)
import { gameMenuScriptCode } from '../core/game-menu-commands.js';
import { knowledgeScriptCode } from '../core/raw-knowledge-menu.js';
import { RawCursorPosition } from '../core/raw-cursor-position.js';
import { RawFactoryDraw } from '../core/raw-factory-draw.js';
import { isPatchTemple } from '../core/raw-temple-draw.js';
import { isThunderCannonCapture, thunderCannonCaptureMainFrame } from '../core/raw-thunder-cannon-capture.js';
import { sendMoneyScriptCode } from '../core/send-money-input.js';
import { HelpWindow } from '../ui/help-window.js';
import { MainMenuKnowledge } from '../ui/main-menu-knowledge.js'; // 메인 메뉴의 지식 창이다. (2026-12-30 WB04-E3072)
import { InventoryItemNode } from '../ui/inventory-gump.js';
import { ImageGumpNode } from '../ui/image-gump.js';
import { MenuGumpNode } from '../ui/menu-gump.js';
import { SaveFortNameDialogNode } from '../ui/save-fort-name-dialog.js';
import { ScrollGumpNode } from '../ui/scroll-gump.js';
import { StoneButtonGumpNode } from '../ui/stone-button-gump.js';
import { TellWindow } from '../ui/tell-window.js';
import { TextEntryGumpNode } from '../ui/text-entry-gump.js';
import { TextGumpNode } from '../ui/text-gump.js';
import { styledTextBytes } from '../ui/style-text-fragments.js';

// 노드가 보이는 비트와 닫히는 중인 비트다.
const VISIBLE = 0x1, DELETING = 0x10000;
// 파일 자산의 첫 TYPE 번호와 간헐천 TYPE 번호다.
const FIRST_ASSET_TYPE = 70, GEYSER_TYPE = 122;
// 객체 수의 기본값과 상한이다.
const OBJECT_LIMITS = Object.freeze({ limit: 200, maxLimit: 1000 });
// 창 단추가 쓰지만 게임 메뉴 이름표에는 없는 대본 명령의 번호다(cpppj DialogScriptCode 와 같은 값).
const DIALOG_CODES = Object.freeze({ tell: 0x02000095, donothing: 0x02000089, startdemo: 0x020000c0, config: 0x0200006d, warning: 0x02000102, viewspot: 0x020000d9, movedialog: 0x020000ed,
    setowner: 0x020000cc, connect: 0x020000c4, gomultiplayer: 0x020000c4, salvage: 0x0200005d, askeditfort: 0x020000c9, readfort: 0x020000ca, scrollmaplist: 0x02000134,
    missionbegin: 0x0200008b, missionrestart: 0x0200008d, missionabort: 0x0200008c, leavebattle: 0x020000c5, missionfork: 0x0200008e, missionend: 0x0200008f });

// 창마다 붙이는 번호다. 원본 창 번호가 없는 웹 창 객체를 구별한다.
const windowIds = new WeakMap(); let nextWindowId = 1;
// 창 객체의 번호를 돌려주고 처음 보면 새로 붙인다.
function windowId(window) { if (!windowIds.has(window)) { windowIds.set(window, nextWindowId); nextWindowId += 1; } return windowIds.get(window); }

// 명령 번호와 인자 글자로 언어와 무관한 단추 이름을 만든다. 예: 0x02000089, 0x02000095:TryAgain.
function agentKey(code, argument = '') { const text = `0x${(code >>> 0).toString(16).padStart(8, '0')}`; return argument ? `${text}:${argument}` : text; }
// 창 단추의 { name, argument } 를 이름으로 바꾼다. 숫자 인자는 글자가 아니므로 붙이지 않는다. 번호를 모르는 웹 전용 명령은 이름을 그대로 쓴다.
function scriptKey(command) {
    if (!command) return ''; if (typeof command === 'string') return command; if (typeof command.name !== 'string') return '';
    const name = command.name.trim(), lower = name.toLowerCase(), argument = String(command.argument ?? '').trim(), text = /^\d/u.test(argument) ? '' : argument;
    let code = DIALOG_CODES[lower] ?? 0xffffffff;
    // 원본 이름표를 차례로 조회한다.
    for (const lookup of [sendMoneyScriptCode, knowledgeScriptCode, gameMenuScriptCode]) if (code === 0xffffffff) code = lookup(name) >>> 0;
    return code === 0xffffffff ? (text ? `${name}:${text}` : name) : agentKey(code, text);
}

// 글꼴 부호(유니코드 단위 또는 원본 바이트)를 화면 글자로 바꾼다. 줄바꿈과 탭은 빈칸으로 바꾼다.
function decodeText(app, codes) {
    if (!codes?.length) return ''; const end = codes.indexOf(0), part = end < 0 ? codes : codes.subarray(0, end); let text;
    if (part instanceof Uint16Array) text = String.fromCharCode(...part); else text = app._campaignChatClient().decodeDisplayText(part);
    return text.replace(/[\n\r\t]/gu, ' ');
}
// 글자 조각 배열(메시지 창·목록)의 글자를 이어 붙인다. 그림 조각은 뺀다.
function fragmentsText(app, fragments) { return fragments.map((fragment) => (fragment.picture ? '' : decodeText(app, fragment.bytes))).join(''); }
// 이어지는 빈 줄은 하나로 줄이고 줄 끝 빈칸을 뺀다.
function joinLines(lines) {
    let text = '', blank = 0;
    // 그림 자리를 채우던 빈 줄이 이어지면 한 줄만 남긴다.
    for (const line of lines.map((value) => value.trimEnd())) { if (!line) { blank += 1; continue; } if (text) text += blank ? '\n\n' : '\n'; text += line; blank = 0; }
    return text;
}
// 사각형의 가운데를 누를 좌표로 넣는다.
function withPoint(item, rect) { item.x = Math.trunc((rect.left + rect.right) / 2); item.y = Math.trunc((rect.top + rect.bottom) / 2); return item; }

// 메시지 창·펼침 메뉴의 목록(MenuList) 줄을 순서대로 넣는다. clip 이 있으면 그 세로 범위 밖으로 스크롤된 줄은 뺀다.
function listItems(app, list, output, clip = null) {
    const bounds = list.bounds();
    // 구분선은 글자가 없어 넣지 않는다.
    list.items.forEach((item, index) => {
        const label = fragmentsText(app, item.fragments); if (item.kind === 'separator' || !label) return;
        const top = Math.trunc(list.y + list.offsets[index] * list.scale), entry = { index: output.length, kind: 'menuItem', label, key: scriptKey(item.command), enabled: !item.disabled && Boolean(item.command || item.child) };
        if (item.child) entry.submenu = true;
        withPoint(entry, { left: bounds.left, right: bounds.right, top, bottom: top + Math.trunc(list.heights[index] * list.scale) }); if (!clip || (entry.y >= clip.top && entry.y < clip.bottom)) output.push(entry);
    });
}
// 원본식 메뉴 노드(객체 메뉴·메뉴막대·지식 카드)의 줄을 순서대로 넣는다.
// root 를 주면 그 트리에서 읽는다(메인 메뉴의 지식 창은 자기 트리를 쓴다, 2026-12-30 WB04-E3072).
function menuItems(app, token, output, root = app._clientGump) {
    const menu = root.node(token), position = root.collection().position(token);
    // 실제 항목 수만큼 읽는다.
    for (let index = 0; index < menu.itemCount && index < menu.items.length; index += 1) {
        const item = menu.items[index], label = item.styled ? styledTextBytes(item, 'styled').map((codes) => decodeText(app, codes)).join('') : decodeText(app, item.label); if (!label) continue;
        const top = position.y + Math.trunc(menu.offsets[index]);
        const rect = menu.menuFlags & 0x40000 ? { left: position.x + Math.trunc(index * menu.itemWidth), right: position.x + Math.trunc((index + 1) * menu.itemWidth), top: position.y, bottom: position.y + Math.trunc(menu.height) }
            : { left: position.x, right: position.x + Math.trunc(menu.width), top, bottom: top + Math.trunc(menu.heights[index]) };
        const entry = { index: output.length, kind: 'menuItem', label, key: item.command ? agentKey(item.command) : '', enabled: Boolean(item.command || item.childId) && !(item.flags & 0x200) };
        if (item.childId) entry.submenu = true; // 하위 메뉴를 여는 줄도 누를 수 있다.
        output.push(withPoint(entry, rect));
    }
}

// 화면 트리에 붙어 있고 보이며 닫히는 중이 아닌 노드인지 본다.
function shown(node) { return Boolean(node?.parent) && (node.flags & VISIBLE) !== 0 && !(node.flags & DELETING); }

// 메시지 창(TellWindow)을 읽는다. 단추는 원본처럼 화면 오른쪽 것부터, 목록 줄은 그 뒤에 온다.
function tellWindow(app, window) {
    const buttons = [], lines = [...window.body.hardLines, ...(window.body.pending.length ? [window.body.pending] : [])].map((line) => fragmentsText(app, line)), inputs = [];
    // 창의 버튼을 저장 역순으로 훑어 번호·글자·명령 키·좌표를 가진 목록을 만든다.
    for (const button of [...window.buttons].reverse()) buttons.push(withPoint({ index: buttons.length, kind: 'button', label: button.text, key: scriptKey(button.command), enabled: true }, button.bounds()));
    if (typeof window.menu?.visibleColumns === 'function') for (const column of window.menu.visibleColumns()) listItems(app, column.list, buttons, column); // 호스트가 만든 여러 열 목록이다.
    else if (window.menu?.items) listItems(app, window.menu, buttons);
    const text = joinLines(lines), loading = window === app._missionLoadingWindow || window === app._menuLoadingWindow;
    return { id: windowId(window), kind: loading ? 'loading' : 'message', modal: true, title: text.split('\n')[0], text, buttons, inputs };
}
// 유닛 설명 창(HelpWindow)을 읽는다.
function helpWindow(app, window) {
    // 설명 칸과 본문의 글자를 차례로 읽는다.
    const lines = [window.information, window.body].filter(Boolean).flatMap((body) => [...body.hardLines, ...(body.pending.length ? [body.pending] : [])]).map((line) => fragmentsText(app, line)), text = joinLines(lines);
    const buttons = [window.okButton, window.backButton].map((button, index) => withPoint({ index, kind: 'button', label: button.text, key: String(button.command), enabled: true }, button.bounds()));
    return { id: windowId(window), kind: 'help', modal: true, title: text.split('\n')[0], text, buttons, inputs: [] };
}
// 그 밖의 창(모드 관리·설정 옮기기 등)은 단추와 글자가 있으면 읽는다.
function otherWindow(window) {
    const buttons = (window.buttons ?? []).filter((button) => typeof button?.bounds === 'function').map((button, index) => withPoint({ index, kind: 'button', label: button.text ?? button.label ?? '', key: scriptKey(button.command), enabled: button.enabled !== false }, button.bounds()));
    return { id: windowId(window), kind: 'window', modal: true, title: '', text: '', buttons, inputs: [] };
}
// 화면 트리의 입력 창(금액·이름 입력, elecpj의 접속·편집 창)을 읽는다.
function gumpWindow(app, root, token, active) {
    const node = root.node(token), save = node instanceof SaveFortNameDialogNode ? node : null, buttons = [], inputs = [], captions = [], pending = [token]; let visited = 0;
    // 부모에서 자식으로, 형제는 원래 순서로 내려간다.
    while (pending.length) {
        const current = pending.pop(), part = root.node(current); if ((visited += 1) > 4096) throw new Error('창 조회의 자식 연결 순환');
        if (!part || (current !== token && !shown(part))) continue;
        if (part instanceof StoneButtonGumpNode && current !== token) {
            const label = decodeText(app, part.label); if (!label || root.node(part.parent) instanceof ScrollGumpNode) continue; // 스크롤 막대의 화살표는 창의 단추가 아니다.
            buttons.push(withPoint({ index: buttons.length, kind: 'button', label, key: save ? (current === save.ok ? 'ok' : current === save.cancel ? 'cancel' : '') : '', enabled: active }, root.collection().bounds(current))); continue;
        }
        if (part instanceof MenuGumpNode) menuItems(app, current, buttons);
        if (part instanceof TextGumpNode && part.head && !(root.node(part.parent) instanceof MenuGumpNode)) { const at = root.collection().position(current); captions.push({ x: at.x, y: at.y, text: styledTextBytes(part, 'head').map((codes) => decodeText(app, codes)).join('') }); }
        if (part instanceof TextEntryGumpNode) inputs.push(withPoint({}, root.collection().bounds(current)));
        // 현재 Gump 노드의 형제 연결을 따라 자식 토큰을 모두 모은다.
        const children = []; for (let child = part.child; child; child = root.node(child).next) children.push(child);
        pending.push(...children.reverse());
    }
    captions.sort((left, right) => left.y - right.y || left.x - right.x); // 한 줄 글자는 화면 위에서 아래로 놓는다.
    // 창이 활성 상태가 아니면 모은 버튼을 모두 누를 수 없음으로 표시한다.
    const text = joinLines(captions.map((caption) => caption.text)); if (!active) for (const button of buttons) button.enabled = false;
    return { id: node.serial >>> 0, kind: save ? 'saveName' : 'window', modal: true, title: text.split('\n')[0], text, buttons, inputs };
}

// 지식 화면을 닫는 단추 하나만 가진 창으로 만든다. 카드 내용은 메뉴 목록에 있다.
// 카드 밖을 누르면 닫힌다. 화면 끝은 틀이라 안쪽에서 카드와 겹치지 않는 첫 높이를 고른다. Esc 는 미션에서 위쪽 메뉴를 함께 열어 정지가 남으므로 쓰지 않는다.
function knowledgeWindow(app, root, cards, id) {
    const x = app._layout.logicalWidth - 120; let y = app._layout.logicalHeight - 120;
    // 화면 오른쪽 아래에서 위로 올라가며 카드와 겹치지 않는 닫기 누름 위치를 찾는다.
    for (let at = y; at > 48; at -= 16) if (!cards.some((token) => { const r = root.collection().bounds(token); return x >= r.left && x < r.right && at >= r.top && at < r.bottom; })) { y = at; break; }
    return { id, kind: 'knowledge', modal: false, title: '', text: '', buttons: [{ index: 0, kind: 'outside', label: '', key: 'close', enabled: true, x, y }], inputs: [] };
}

// 게임 위에 뜬 웹 창(스커미시 설정·시나리오 편집)을 읽는다. 좌표는 게임의 논리 좌표로 바꿔, 다른 창과 같은 방법으로 누를 수 있게 한다. (2027-01-01 WB04-E3095, WB-PANEL-1)
function webPanelWindow(app, panel) {
    const canvas = app.canvas.getBoundingClientRect(), { logicalWidth, logicalHeight } = app._layout;
    const place = (rect) => ({ x: Math.trunc((rect.left + rect.width / 2 - canvas.left) * logicalWidth / canvas.width), y: Math.trunc((rect.top + rect.height / 2 - canvas.top) * logicalHeight / canvas.height) });
    return { id: windowId(panel), kind: 'panel', modal: true, ...panel.describe(place) };
}

// 떠 있는 창을 맨 위부터 읽는다. 지식 화면은 닫는 단추 하나만 가진 창으로 넣는다.
function describeWindows(app) {
    if (app._webPanel?.open) return [webPanelWindow(app, app._webPanel)]; // 뒤의 창과 메뉴는 누를 수 없다.
    const root = app._clientGump, dialog = app._mainMenu?.dialog ?? null, windows = [];
    if (dialog instanceof MainMenuKnowledge && !dialog.closed) return [knowledgeWindow(app, dialog.root(), dialog.tokens(), windowId(dialog))]; // 뒤의 메뉴는 가려져 있어 이 창만 알린다.
    if (root) {
        const life = root.lifetimeState();
        // 입력을 막는 트리 창을 위에서부터 모은다.
        for (let index = life.dialogCount - 1; index >= 0; index -= 1) if (shown(root.node(life.dialogs[index]))) windows.push(gumpWindow(app, root, life.dialogs[index], windows.length === 0));
    }
    if (typeof dialog?.describeWindow === 'function' && !dialog.closed) { dialog.describeWindow(windows, { listItems: (list, output) => listItems(app, list, output), withPoint, tellWindow: (window) => tellWindow(app, window) }); return windows; } // 화면 트리의 창에 자기 목록과 버튼을 더하는 호스트 창이다. (2027-01-01 EL-MAPLIST-2)
    if (dialog && !dialog.closed) {
        const window = dialog instanceof TellWindow ? tellWindow(app, dialog) : dialog instanceof HelpWindow ? helpWindow(app, dialog) : otherWindow(dialog);
        if (windows.length) for (const button of window.buttons) button.enabled = false; // 위 창에 가려 누를 수 없다.
        windows.push(window);
    }
    const knowledge = app._campaignProduction?.ui?.knowledge?.();
    if (!windows.length && knowledge?.isOpen()) {
        const cards = knowledge.tokens().filter((token) => shown(root.node(token)));
        windows.push(knowledgeWindow(app, root, cards, root.node(cards[0]).serial >>> 0));
    }
    return windows;
}
// 미션 안내 창이 스스로 게임을 멈춰 두었는지다. 그 창이 닫히면 풀린다.
function scriptHeld(app) { return Boolean(app._clientGuide?.current()?.runtime?.gate?.scriptPaused); }

// 떠 있는 메시지 창, 그 창 때문에 멈췄는지, 맨 위 창의 섹션 이름을 돌려준다.
export function describeDialog(app) {
    const dialogs = describeWindows(app), open = dialogs.length > 0, paused = Boolean(app._gameClock?.paused());
    const section = open && dialogs[0].kind === 'message' && app._mainMenu?.dialog === app._tellDialog ? String(app._gameData?.currentTell ?? '') : ''; // 다른 종류의 창이면 앞서 연 섹션이라 넣지 않는다.
    return { open, pausesGame: open && paused && (scriptHeld(app) || dialogs[0].kind === 'loading'), gamePaused: paused, section, dialogs };
}

// 창 조회 응답에서 요청이 가리키는 단추를 찾는다. 오류면 { error }, 찾으면 { found } 이다. 규칙과 문구는 cpppj McpProtocol::FindDialogButton 과 같다.
export function findDialogButton(dialog, input = {}) {
    const selectors = ['index', 'label', 'key'].filter((name) => input[name] !== undefined);
    if (selectors.length !== 1) return { error: 'index, label, key 중 하나만 넣어야 합니다' };
    if (!dialog.dialogs.length) return { error: '떠 있는 창이 없습니다' };
    const window = input.id === undefined ? dialog.dialogs[0] : dialog.dialogs.find((candidate) => candidate.id === input.id), name = selectors[0];
    if (!window) return { error: '그 번호의 창이 없습니다' };
    const matches = window.buttons.filter((button) => button[name] === input[name] && (name !== 'key' || button.key !== ''));
    if (matches.length > 1) return { error: '같은 단추가 둘 이상입니다. index로 고르세요' };
    if (!matches.length) return { error: '그 단추가 창에 없습니다' };
    return matches[0].enabled ? { found: { dialogId: window.id, button: matches[0] } } : { error: '지금 누를 수 없는 단추입니다' };
}

// 보이는 메뉴를 연 순서로 읽는다. 메인 메뉴의 단추도 메뉴 하나로 넣는다.
function describeMenus(app, mainMenu) {
    const root = app._clientGump, menus = [], menu = app._mainMenu;
    if (root) {
        // 토큰은 만든 순서라서 하위 메뉴가 뒤에 온다.
        for (const token of [...root.createState().entries].filter(Boolean).sort((left, right) => left - right)) {
            const node = root.node(token); if (!(node instanceof MenuGumpNode) || !node.parent) continue;
            let visible = true;
            // 닫혔거나 숨긴 조상이 있으면 뺀다.
            for (let current = token; visible && current; current = root.node(current).parent) visible = (root.node(current).flags & (VISIBLE | DELETING)) === VISIBLE;
            if (!visible) continue;
            const items = []; menuItems(app, token, items); menus.push({ object: node.object >>> 0, items });
        }
    }
    // 메인 메뉴의 지식 창은 자기 트리에 카드를 둔다. (2026-12-30 WB04-E3072)
    if (menu?.dialog instanceof MainMenuKnowledge) for (const token of menu.dialog.tokens()) { const items = []; menuItems(app, token, items, menu.dialog.root()); menus.push({ object: 0, items }); }
    // 메인 메뉴 위에 펼친 도움말·옵션 메뉴의 단계들이다.
    for (const level of menu?.popup?.levels ?? []) { const items = []; listItems(app, level.list, items); menus.push({ object: 0, items }); }
    if (mainMenu && menu?.buttons.length) menus.push({ object: 0, items: menu.buttons.map((button, index) => withPoint({ index, kind: 'button', label: button.text, key: button.label, enabled: !menu.popup }, button.bounds())) }); // key 는 언어와 무관한 영어 이름이다.
    return menus;
}

// 객체 몸통 그림의 화면 영역을 구한다. 공장·썬더 캐논·간헐천은 작은 추가 그림 대신 본체 프레임을 쓴다. 그림이 없으면 null 이다.
// 간헐천은 누른 칸이 맞아야 채집 명령이 되므로 cpppj GameWorld::Bounds 와 같은 영역을 쓴다.
function bodyBounds(core, assets, factory, camera, sid, raw) {
    const type = raw[10], asset = assets.types()[type - FIRST_ASSET_TYPE], view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); if (!asset) return null;
    let frame = Math.max(view.getInt32(36, true), 0); const pictures = assets.shapes.blocks[asset.block].frames, x = view.getFloat32(14, true), y = view.getFloat32(18, true);
    if (asset.assetName.toLowerCase() === 'noisland' || frame >= pictures.length || pictures[frame].special) return null;
    const whole = factory.handles(sid); // 공장과 신전은 애니메이션 조각이 작으므로 표시 헤더의 전체 영역을 쓴다.
    if (whole) frame = factory.mainFrame(sid); else if (isThunderCannonCapture(raw)) frame = thunderCannonCaptureMainFrame(raw, core.frames[type]); else if (type === GEYSER_TYPE) frame = asset.definition.baseFrame;
    if (whole || isPatchTemple(raw)) return core.display.bounds(type, frame, x, y);
    const picture = pictures[frame]?.rect; if (!picture) return null;
    const record = core.types[type], left = Math.trunc(x * 16 + 0.5) - camera.x - record.hotspotX, top = Math.trunc(y * 11 + 0.5) - camera.y - record.hotspotY;
    return { left: left + picture.left, top: top + picture.top, right: left + picture.right + 1, bottom: top + picture.bottom + 1 };
}

// 정수 선택 값을 기본값·범위로 자른다.
function clampInteger(value, fallback, low, high) { return Number.isInteger(value) ? Math.min(high, Math.max(low, value)) : fallback; }

// 현재 월드의 객체를 번호 순서로 거르고 읽는다. 상대의 스톰파워나 AI 판단은 넣지 않는다.
function describeObjects(app, session, input, translate) {
    const world = app._campaignWorld, core = session.core(), assets = app._gameAssets, factory = new RawFactoryDraw(core.pool, core.frames), camera = app._clientGameplay.camera().snapshot().pixels, view = world.mapView();
    const local = session.localOwner() >>> 0, alliances = session.alliances(), paused = Boolean(app._gameClock?.paused()), limit = clampInteger(input.limit, OBJECT_LIMITS.limit, 1, OBJECT_LIMITS.maxLimit), objects = [];
    const wantedType = typeof input.type === 'string' ? input.type.toLowerCase() : '', area = input.area ?? null, hp = session.hitPoints(); let truncated = false;
    // 살아 있는 파일 자산 객체만 번호 순서로 본다.
    for (const { sid } of [...session.world().objects()].sort((left, right) => left.sid - right.sid)) {
        const raw = core.pool.slot(sid), type = raw[10], record = core.types[type]; if ((raw[11] & 3) || type < FIRST_ASSET_TYPE || !record) continue;
        const data = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), name = record.assetName || record.name, owner = raw[34];
        const ground = (record.flags1 & 0x8000000) !== 0 || type === core.bridgeState.bridgeType || (record.flags2 & 4) !== 0 || record.name === 'edgeFarm' || record.name === 'bridgeConnector'; // 섬 바닥, 섬 가장자리 장식, 다리와 그 이음이다.
        if (ground && input.terrain !== true) continue;
        const relation = owner === 0 ? 'neutral' : owner === local ? 'self' : owner < 9 && local < 9 && alliances[local * 9 + owner] ? 'ally' : 'enemy';
        if ((input.owner !== undefined && input.owner !== owner) || (wantedType && name.toLowerCase() !== wantedType) || (input.relation && input.relation !== relation)) continue;
        const cellX = data.getFloat32(14, true), cellY = data.getFloat32(18, true);
        if (area && (cellX < (area.left ?? 0) || cellX > (area.right ?? 256) || cellY < (area.top ?? 0) || cellY > (area.bottom ?? 256))) continue;
        const rect = bodyBounds(core, assets, factory, camera, sid, raw); if (!rect) continue;
        const onScreen = rect.right > view.left && rect.left < view.right && rect.bottom > view.top && rect.top < view.bottom; if (input.on_screen === true && !onScreen) continue;
        if (objects.length >= limit) { truncated = true; break; }
        const item = { sid, typeId: type, type: name, name: translate(record.description), owner, relation, cellX, cellY, mobile: (record.flags2 & 0x10000) !== 0, onScreen };
        if (hp.hasHitPoints(sid)) { item.hp = data.getInt32(26, true); item.maxHp = hp.maxHitPoints(sid); }
        if (record.flags2 & 0x10000000) item.resource = data.getUint16(12, true); // 간헐천에 남은 양이다.
        if (record.flags2 & 0x230000) { const content = session.priests().carrier.findContained(sid, 0x20, 0, 0); if (content) { const held = core.pool.slot(content); item.carrying = core.types[held[18] | (held[19] << 8)]?.name ?? ''; } }
        // 누르면 이 객체가 골라지는 점을 가운데부터 찾는다. 다른 객체에 가려 있으면 넣지 않는다.
        if (onScreen) {
            const middle = withPoint({}, rect), stepX = Math.max(2, Math.trunc((rect.right - rect.left) / 8)), stepY = Math.max(2, Math.trunc((rect.bottom - rect.top) / 8)); let point = paused || world.pick(middle.x, middle.y) === sid ? middle : null; // 정지 중에는 아무것도 고를 수 없으므로 가운데를 알려 주기만 한다.
            for (let y = rect.top + 1; y < rect.bottom && !point; y += stepY) for (let x = rect.left + 1; x < rect.right && !point; x += stepX) if (world.pick(x, y) === sid) point = { x, y }; // 8칸 격자로 훑는다.
            if (point) { item.x = point.x; item.y = point.y; }
        }
        objects.push(item);
    }
    return { objects, truncated };
}

// 왼쪽 생산 목록의 항목을 만든 순서로 읽는다.
function describeDeck(app, session, translate) {
    const root = app._clientGump, ui = app._campaignProduction?.ui, core = session.core(), owner = session.localOwner(), deck = []; if (!ui || !root) return deck;
    // 같은 그림의 항목도 내용물마다 하나씩 넣는다.
    for (const token of [...root.createState().entries].filter(Boolean).sort((left, right) => left - right)) {
        const node = root.node(token); if (!(node instanceof InventoryItemNode) || (node.flags & (VISIBLE | DELETING)) !== VISIBLE) continue;
        const raw = core.pool.slot(node.content), type = raw[18] | (raw[19] << 8), record = core.types[type]; if (!record) continue;
        const bounds = root.collection().bounds(token), width = bounds.right - bounds.left, height = bounds.bottom - bounds.top;
        // 그림이 있는 점만 눌리므로 자식 그림의 픽셀을 본다.
        const picture = (x, y) => { for (let child = node.child; child; child = root.node(child).next) if (root.node(child) instanceof ImageGumpNode && ui.pictureHit(child, x, y)) return true; return false; };
        let point = picture(Math.trunc(width / 2), Math.trunc(height / 2)) ? { x: bounds.left + Math.trunc(width / 2), y: bounds.top + Math.trunc(height / 2) } : null;
        for (let y = 1; y < height && !point; y += 1) for (let x = 1; x < width && !point; x += 1) if (picture(x, y)) point = { x: bounds.left + x, y: bounds.top + y }; // 가운데가 비면 첫 점을 쓴다.
        if (!point) continue;
        const cost = session.hitPoints().typeCostUnits(type);
        deck.push({ typeId: type, type: record.assetName || record.name, name: translate(record.description), cost, enabled: session.sp(owner) >= cost, shape: raw[12] | (raw[13] << 8), x: point.x, y: point.y });
    }
    return deck;
}

// 다음 행동을 정하는 데 필요한 상태를 화면에 보이는 범위에서 돌려준다.
export function describeView(app, input = {}) {
    if (!input || typeof input !== 'object' || Array.isArray(input)) throw new TypeError('상태 조회 입력 객체가 필요합니다.');
    const windows = describeWindows(app), top = windows[0]?.kind ?? '', world = app._campaignWorld ?? null, session = world?.session() ?? null, held = scriptHeld(app), clock = app._gameClock, time = clock?.time();
    const phase = top === 'loading' ? 'loading' : top === 'message' ? (held ? 'briefing' : 'dialog') : session ? 'mission' : 'menu';
    const view = { phase, frame: time?.number ?? 0, gameSeconds: time?.game ?? 0, paused: Boolean(clock?.paused()), mission: session ? app._clientGuide?.current()?.script.name ?? null : null, dialogOpen: windows.length > 0,
        menus: describeMenus(app, phase === 'menu'), screen: { width: app._layout.logicalWidth, height: app._layout.logicalHeight } };
    if (!session?.loaded || top === 'loading' || !app._campaignDisplayActive()) return { ...view, objects: [], deck: [], truncated: false };
    const cache = new Map(), owner = session.localOwner() >>> 0, snapshot = app._clientGameplay.camera().snapshot(), data = snapshot.data, pointer = app._input.pointer, drop = session.cursorDropSettings();
    const translate = (text) => { if (!text) return ''; if (!cache.has(text)) cache.set(text, app._resources.translate(text)); return cache.get(text); };
    const cell = RawCursorPosition.screenToWorld(pointer.x, pointer.y, [data.getUint32(0, true), data.getUint32(4, true)]), map = world.mapView(), held2 = !drop.lockDepth && drop.preview ? session.core().types[drop.type >>> 0] : null;
    const { objects, truncated } = describeObjects(app, session, input, translate);
    return { ...view, localOwner: owner, stormPower: owner >= 1 && owner <= 8 && session.spStorage().initialized ? session.sp(owner) : null, camera: { x: snapshot.pixels.x, y: snapshot.pixels.y },
        mapRect: { left: map.left, top: map.top, right: map.right, bottom: map.bottom }, pointer: { x: pointer.x, y: pointer.y, cellX: cell[0], cellY: cell[1] }, selected: world.selected(),
        holding: held2 ? { typeId: drop.type >>> 0, type: held2.assetName || held2.name, name: translate(held2.description), legal: Boolean(drop.legal) } : null, objects, truncated, deck: describeDeck(app, session, translate) };
}
