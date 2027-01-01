// 일반 전투의 실제 HTML 진행 창을 같은 Client Gump·원문 serial·입력 큐에 연결한다.
import { ClientLoginWindowPresenter } from './client-login-window-presenter.js';
import { GumpDecoration, GumpDecorationPixelTarget, bindGumpDecorationAssets } from '../../../webpj/www/ui/gump-decoration.js';
import { ClientGumpDecoration, createClientDecorationState } from '../../../webpj/www/ui/client-gump-decoration.js';
import { ClientGumpBackground } from '../../../webpj/www/ui/client-gump-background.js';
import { GumpHelp, GumpHelpState } from '../../../webpj/www/ui/gump-help.js';
import { ClientScrollControls } from '../../../webpj/www/ui/client-scroll-controls.js';
import { ClientMenuGump } from '../../../webpj/www/ui/client-menu-gump.js';
import { ClientStoneControls } from '../../../webpj/www/ui/client-stone-controls.js';
import { ClientScrollingText } from '../../../webpj/www/ui/client-scrolling-text.js';
import { ButtonGumpState } from '../../../webpj/www/ui/button-gump.js';
import { StoneButtonGumpState } from '../../../webpj/www/ui/stone-button-gump.js';
import { ScrollGumpState } from '../../../webpj/www/ui/scroll-gump.js';
import { ScrollGumpWidgetState } from '../../../webpj/www/ui/scroll-gump-widgets.js';
import { ScrollingTextGumpWidgetState } from '../../../webpj/www/ui/scrolling-text-gump-widgets.js';
import { createMixedGumpTextMeasure } from '../../../webpj/www/ui/client-text-entry-controls.js';
import { createMixedGumpTextDrawer } from '../../../webpj/www/ui/client-text-entry-draw.js';
import { GumpBackgroundAssets } from '../../../webpj/www/render/gump-background-draw.js';
import { GumpGlyphColorState, decodeGumpTextContext } from '../../../webpj/www/render/gump-text-draw.js';
import { HtmlWindowGump, HtmlWindowGumpNode } from '../../../webpj/www/ui/html-window-gump.js';
import { HtmlWindowFit } from '../../../webpj/www/ui/html-window-fit.js';
import { HtmlWindowMetadata } from '../../../webpj/www/ui/html-window-metadata.js';
import { HtmlWindowFactory } from '../../../webpj/www/ui/html-window-factory.js';
import { HtmlTextParser, htmlPictureTextRepaired, bindHtmlBackground } from '../../../webpj/www/ui/html-text-parser.js';
import { RawUberRootLookup } from '../../../webpj/www/ui/raw-uber-root-lookup.js';
import { setModal } from '../../../webpj/www/ui/client-money-dialog.js';
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { hasExtendedDisplayText } from '../../../webpj/www/core/display-text-input.js';
import { gameMenuScriptCode } from '../../../webpj/www/core/game-menu-commands.js';
import { showMissionLoadingMessage } from '../../../webpj/www/core/mission-loading-message.js';
import { missionLoginProgressText } from '../../../webpj/www/ui/mission-loading-window.js';
import { missionControlScriptCode } from '../../../webpj/www/core/mission-guide-input.js';
import { knowledgeScriptCode } from '../../../webpj/www/core/raw-knowledge-menu.js';
import { sendMoneyScriptCode } from '../../../webpj/www/core/send-money-input.js';
import { fortSelectionScriptCode } from '../../../webpj/www/editor/fort-selection.js';
import { VIEW_SPOT_COMMAND } from '../../../webpj/www/core/camera-home.js';
import { MOVE_DIALOG_COMMAND } from '../../../webpj/www/core/move-dialog.js';
import { SET_OBJECT_OWNER_COMMAND } from '../../../webpj/www/core/object-owner-commands.js';
import { Config, asciiLower } from '../../../webpj/www/assets/config.js';
import { parseTellParameters } from '../../../webpj/www/ui/tell-parameters.js';
import { applyHtmlCondition } from '../../../webpj/www/ui/html-text.js';
import { queueScriptCommand, SCRIPT_CONFIG, SCRIPT_WARNING } from '../../../webpj/www/ui/script-command.js';
import { stoneButtonPalette } from '../../../webpj/www/core/palette-colors.js'; // 돌 단추 세 색(외곽선은 명명 색 55,51,54)을 cpppj ButtonColors와 같게 고른다. (2026-12-23 E2979)

// CPP DialogScriptCode의 앞단 고정 이름과 기존 일반 표를 원문 순서로 조회한다. 미등록은0xffffffff다.
export function clientHtmlScriptCode(name) {
    const lower = asciiLower(name), mission = missionControlScriptCode(name);
    switch (lower) {
    case 'tell': return 0x02000095; case 'donothing': return 0x02000089; case 'startdemo': return 0x020000c0;
    case 'config': return SCRIPT_CONFIG; case 'warning': return SCRIPT_WARNING; case 'viewspot': return VIEW_SPOT_COMMAND;
    case 'movedialog': return MOVE_DIALOG_COMMAND; case 'setowner': return SET_OBJECT_OWNER_COMMAND; case 'connect': case 'gomultiplayer': return 0x020000c4; /* GoMultiplayer는 Connect와 같은 번호다(cpppj CP1551, 2026-12-24 E2993 EL-CP1551-1). */ case 'salvage': return 0x0200005d;
    default: break;
    }
    const money = sendMoneyScriptCode(name); if (money !== 0xffffffff) return money;
    const fort = fortSelectionScriptCode(name); if (fort !== 0xffffffff) return fort;
    if (mission !== 0xffffffff) return mission;
    const knowledge = knowledgeScriptCode(name); return knowledge !== 0xffffffff ? knowledge : gameMenuScriptCode(name);
}
// 표시 경계에서만 Unicode와 원문 BYTE 문자열을 변환한다. 제어문자도 같은 표시 codec으로 왕복한다.
function narrow(value) { return Array.from(displayTextCodec.encode(value), byte => String.fromCharCode(byte)).join(''); }
// HTML·다중 줄 스타일 문자열의 실제 BYTE를 현재 표시 문자열로 복원한다.
function wide(value) { return displayTextCodec.decode(Uint8Array.from(value, character => character.charCodeAt(0))); }
// 메타 처리의 고정 버퍼는 첫 NUL까지 보존하며 범위를 넘는 UTF16 입력을 암묵 절단하지 않는다.
function bufferOf(value, capacity) {
    const text = value.split('\0', 1)[0]; if (text.length >= capacity) throw new RangeError('로그인 HTML 실제 버퍼 NUL 범위'); const buffer = new Uint8Array(capacity);
    // 이미 표시 부호화한 BYTE만 원문 위치에 복사한다.
    for (let index = 0; index < text.length; index += 1) { const byte = text.charCodeAt(index); if (byte > 255) throw new RangeError('로그인 HTML 원문 BYTE 필요'); buffer[index] = byte; }
    return buffer;
}

// 같은 Client의 실제 HTML 상태를 빌린다. showRaw는 이미 부호화한 본문, show는 표시 문자열, close는 지연 Kill이다.
export class ClientLoginWindow {
    #app; #root; #background; #decoration; #scroll; #stones; #title; #window; #fit; #metadata; #factory; // 같은 실제 UI 장치다.
    #owned = new Set(); #constructed = new Set(); #output = null; #glyphs = new GumpGlyphColorState(); // 부분 할당·생성 여부와 현재 출력 범위다.
    #menu = null; #menuRows = []; #menuToken = 0; // 창 안 $Menu 열의 작성기(처음 쓸 때 만든다)와 마지막 열의 라벨·명령·토큰이다(2026-12-25 E3023).
    #visibleSerial = null; // 일반 Tell은 진행 창 transientSerial과 별개의 실제 표시 serial을 보관한다.
    #deletingFlags = 0; #disposed = false; #presenter = null; // 파생 소멸의 기본 scalar 반납 인자·최종 수명 관문과 같은 창의 메뉴 합성 어댑터다.

    // 생성 시 Gump/serial/큐를 바꾸지 않으며 같은 현재 HUD의 글자·버퍼·팔레트만 빌린다.
    constructor(app) {
        this.#app = app; this.#root = app._clientGump;
        const root = this.#root, game = app._gameAssets, fonts = app._resources.fonts, screen = app._clientPaletteScreen, sharedText = app._clientChatWindows?.uiOwner;
        if (!sharedText || sharedText.root !== root || sharedText.game !== game || !sharedText.devices) throw new Error('로그인 HTML 창의 같은 실제 HUD 글자/버퍼 미연결');
        const help = new GumpHelp(root.createState(), new GumpHelpState(), { node: (token) => root.node(token) }), base = (...args) => help.handle(...args), colors = screen.colors(), type = game.find('fortGump').block + 70;
        this.#background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base);
        const decorationHooks = { node: (token) => root.node(token), base: (token) => root.node(token), invalidate: (rect) => app._clientRenderer.invalidate(rect, 0),
            shape: (...args) => this.#active().raster.shape(...args) };
        bindGumpDecorationAssets(decorationHooks, game);
        this.#decoration = new GumpDecoration(root.createState(), createClientDecorationState(type), { construct: (token, w, h, flags, _mode, t, frame) => this.#background.construct(token, w, h, flags, t, frame) },
            { draw: (token) => this.#background.draw(token, this.#active().target, this.#active().clip) }, root.collection(), root.lifetime(), decorationHooks);
        const assets = new GumpBackgroundAssets(game), buttonState = new ButtonGumpState(), stoneState = new StoneButtonGumpState(), scrollState = new ScrollGumpState(), widgetState = new ScrollGumpWidgetState();
        Object.assign(buttonState, { valueEvent: 0x02000070, clickEvent: 0x0200002c, rightEvent: 0x02000012, repeatEvent: 0x0200002f, baseColor: 56 });
        Object.assign(scrollState, { clickEvent: 0x0200002c, repeatEvent: 0x0200002f, stepEvent: 0x0200002e, changeEvent: 0x02000036 });
        Object.assign(stoneState, { color: 49, palette: stoneButtonPalette(colors), backgroundType: type, backgroundFrame: 1 }); widgetState.defaultType = type;
        const devices = { buttonState, stoneState, scrollState, widgetState, backgroundColor: () => 35, type: (t) => assets.type(t), frame: (...args) => assets.frame(...args), output: { fonts, background: this.#background },
            now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: () => app._audio?.playSound('button.wav'), baseEvent: base };
        this.#scroll = new ClientScrollControls(root, devices);
        const measure = createMixedGumpTextMeasure(fonts);
        this.#stones = new ClientStoneControls(root, { ...devices, measure: (_token, label, context, out, maximum) => { [out.width, out.height] = measure(label, decodeGumpTextContext(context), maximum | 0); } });
        const titleState = new ScrollingTextGumpWidgetState(); Object.assign(titleState, { changeEvent: 0x02000036, stepEvent: 0x0200002e });
        this.#title = new ClientScrollingText(root, fonts, sharedText.text, sharedText.buffers, this.#scroll, sharedText.markup, titleState, (number) => { app._campaignCursor = number >>> 0; app._applyCursor(); });
        const node = token => root.node(token), lookup = new RawUberRootLookup(root), reference = serial => lookup.reference(serial), attach = (...args) => root.attach(...args),
            kill = token => root.lifetime().kill(token), wallSeconds = () => app._gameClock.wallSeconds(), read = address => this.#read(address),
            queue = (event, first, second) => app._clientInputQueue.pushCommand(event, first | 0, second | 0),
            commands = { lookup: clientHtmlScriptCode, unknown: name => console.info('로그인 HTML 명령 진단:', name) }, strings = { store: value => app._clientChatWindows.store(value) };
        this.#window = new HtmlWindowGump(app._clientHtml.window, { node, base: node, button: node,
            constructDecoration: token => this.#decoration.construct(token, 0, 0), destructBase: token => root.lifetime().deleteScalar(token, this.#deletingFlags),
            allocate: bytes => { if (bytes === 0x170) return this.#own(this.#stones.allocate()); if (bytes === 0xd8) return this.#own(this.#title.allocate()); throw new RangeError('로그인 HTML 실제 자식 할당 크기'); },
            constructButton: (token, label) => { this.#stones.construct(token, 0, 0, bufferOf(label, label.length + 1), colors.named[9].index); root.bindDraw(token, (current, target) => this.#stones.backend().draw(current, root.collection(), createMixedGumpTextDrawer(fonts, target, this.#glyphs), target)); },
            constructBody: token => this.#title.construct(token, 0, 0, 0, colors.basic[7]), parseBody: (token, value) => this.#title.style(token, wide(value)),
            scrollable: (...args) => this.#title.setScrollable(...args), attach, reference, kill, wallSeconds, queue, push: token => root.tree().push(token),
            baseHandle: base }); // 링크·목록/입력 전용 메타는 일반 접속 본문에서 선택하지 않으며 기존 전체 메뉴 조립의 후속 범위다.
        this.#fit = new HtmlWindowFit({ node, base: node, fitButton: token => this.#stones.backend().fitToText(token), push: token => root.tree().push(token),
            fitHeight: token => this.#title.fitHeight(token), fitContent: (...args) => this.#title.fit(...args), slider: (...args) => this.#title.setSlider(...args),
            scrollable: (...args) => this.#title.setScrollable(...args), requestScroll: (...args) => this.#title.requestScroll(...args), attach,
            currentMenu: () => this.#menus().current(), attachMenu: (x, y, parent) => { this.#menuToken = this.#menus().current(); this.#menus().attach({ x, y }, parent); },
            attachBase: (...args) => root.attachBase(...args), reference, read, addDepth: (...args) => root.tree().addDepth(...args) });
        this.#metadata = new HtmlWindowMetadata({ node, clearButtons: token => this.#window.clearButtons(token), addButton: (...args) => this.#window.addButton(...args),
            beginMenu: () => { this.#menuRows = []; this.#menuToken = 0; return this.#menus().beginVertical(0); }, menuText: (label, command, parameter) => this.#menuText(label, command, parameter),
            commands, storeText: value => strings.store(value), wallSeconds, idle: (...args) => root.lifetime().setIdle(...args), read, queue, repairInlineList: true,
            // 이 창의 메타 인자는 이미 표시 BYTE 문자열이므로 그대로 현재 Client의 Zsend에 넘긴다. (2026-12-18 WB04-E2800)
            send: (...fields) => app.platform.extensions.invoke('network.client', () => null, app)?.sendHtmlZsend(...fields.map(value => Uint8Array.from(value, character => character.charCodeAt(0)))) });
        // cpppj ClientMain 처럼 모든 UI 언어에서 유효한 표시 4BYTE(한글 등)를 HTML 변환이 지우지 않게 한다. (2026-12-18 WB04-E2796: LAN 선택·대기실의 한글 '취소' 단추가 본문 글자로 새던 결함)
        app._clientHtml.text.extendedText = true;
        this.#factory = new HtmlWindowFactory(app._clientHtml.window, { create: (width, height) => this.#create(width, height), node,
            substitute: value => narrow(app._gameData.substitute(wide(value))), fallback: () => narrow(app._gameData.pathSpec('OkButton')),
            parse: (state, _token, value, capacity) => { const hooks = { condition: (parser, raw, closing) => applyHtmlCondition(parser, raw, closing, text => narrow(app._gameData.substitute(wide(text)))), picture: (_state, raw) => htmlPictureTextRepaired(raw), command: (_state, raw) => queueScriptCommand(raw, app._clientInputQueue, strings, commands) }; bindHtmlBackground(hooks, app._clientHtml.text); return new HtmlTextParser(state, app._clientHtml.text, hooks).parse(value, capacity); },
            localizedContent: value => hasExtendedDisplayText(Uint8Array.from(value, character => character.charCodeAt(0))),
            metadata: (token, bytes) => this.#metadata.process(token, bytes), body: (token, value) => this.#window.setBody(token, value), wallSeconds, read, attach,
            modal: token => setModal(root, token), kill });
    }
    // 반납·Client 교체 뒤 이전 HTML 장치/등록표를 사용하지 않는다.
    #live() { if (this.#disposed || this.#root !== this.#app._clientGump) throw new Error('반납/교체한 로그인 HTML Client'); }
    // 실제 출력 호출 밖에서 임의 픽셀 표면을 만들지 않는다.
    #active() { if (!this.#output) throw new Error('로그인 HTML 현재 출력 표면 없음'); return this.#output; }
    // 창 안 `$Menu=라벨,명령,인자` 열의 작성기를 처음 쓸 때 만든다. 창과 같은 배경·제목·글자·입력 큐를 쓴다. LAN 선택처럼 고를 것이 많은 창이 화면 밖으로 넘치지 않게 추가했다(2026-12-25 E3023).
    #menus() {
        if (this.#menu) return this.#menu;
        const app = this.#app, root = this.#root, colors = app._clientPaletteScreen.colors(), game = app._gameAssets, type = game.find('fortGump').block + 70, text = app._clientChatWindows.uiOwner.text;
        const invalidate = rect => app._clientRenderer.invalidate(rect, 0), help = new GumpHelp(root.createState(), new GumpHelpState(), { node: token => root.node(token) }), base = (...args) => help.handle(...args);
        const dim = colors.named.find(color => color.red === 47 && color.green === 24 && color.blue === 17); if (!dim) throw new Error('HTML 창 메뉴 음영 팔레트 없음');
        this.#menu = new ClientMenuGump(root, { assets: game, fonts: app._resources.fonts, text, background: this.#background, decoration: new ClientGumpDecoration(root, game, this.#background, createClientDecorationState(type), base, invalidate), title: this.#title,
            formHost: () => { throw new Error('HTML 창 메뉴에는 객체 Form이 없음'); }, config: app._gameData, backgroundType: type, foreground: colors.basic[7], disabled: dim.index, shadow: dim.index,
            inputState: { closedEvent: 0x020000be }, sound: name => app._audio?.playSound(name), command: (...args) => app._clientInputQueue.pushCommand(...args), invalidate }); // 고른 뒤 메뉴 닫힘 사건이 부모 창도 닫는다.
        return this.#menu;
    }
    // 항목 하나를 추가하고 조회용 라벨·명령을 기억한다. label은 이미 표시 부호화한 BYTE 문자열이다.
    #menuText(label, command, parameter) {
        const text = wide(label); this.#menus().entry(text, command, parameter, true, true, false);
        this.#menuRows.push({ label: text, command: { code: command >>> 0, parameter: parameter >>> 0, argument: String(parameter >>> 0) } });
    }
    // 현재 창에 붙어 살아 있는 메뉴 열의 행과 화면 중심점이다. 메뉴가 없거나 닫혔으면 빈 배열이다.
    menuItems() {
        this.#live(); const root = this.#root, node = this.#menuToken ? root.node(this.#menuToken) : null; if (!node || node.flags & 0x10000 || node.parent !== this.currentToken()) return [];
        const rect = root.collection().bounds(this.#menuToken); // 부모 창을 옮긴 뒤에도 현재 화면 사각형을 읽는다.
        return this.#menuRows.map((row, index) => ({ ...row, x: Math.trunc((rect.left + rect.right) / 2), y: Math.trunc(rect.top + node.offsets[index] + node.heights[index] / 2) }));
    }
    // 부분 생성 자식도 같은 최종 반납 목록에 남긴다.
    #own(token) { this.#owned.add(token); return token; }
    // 원문 주소별 현재 논리 화면·지도 영역·루트만 조회한다. 다른 전역은 선택 시 명시 거부한다.
    #read(address) {
        const app = this.#app, view = this.#root.mapView();
        switch (address) {
        case 0x531860: case 0x5c78f0: return app._layout.logicalWidth;
        case 0x531864: case 0x5c78f4: return app._layout.logicalHeight;
        case 0x5ca9b4: return view.right - view.left;
        case 0x5ca9cc: return view.left; case 0x5ca9d0: return view.top; case 0x5ca9d4: return view.right; case 0x5ca9d8: return view.bottom;
        case 0x563e38: return this.#root.createState().entries[0];
        default: throw new Error('로그인 HTML 선택된 전역 미연결:' + address.toString(16));
        }
    }
    // 실제 파생 생성/가상 Fit/출력·idle을 같은 등록 노드에 설치한다. serial은 기본 생성자가 발급한다.
    #create(width, height) {
        const root = this.#root, app = this.#app; let token = 0;
        // HTML의 기본 Broadcast는 CPP RawMenuControls처럼 추가 효과가 없다. idle은 실제 Timeout 처리기로 전달한다.
        token = this.#own(root.allocateDerived(new HtmlWindowGumpNode(), (event, first, second) => this.#window.handle(token, event, first, second),
            (current, flags) => this.#destroy(current, flags), (...args) => this.#fit.attach(...args), () => {}, current => this.#window.idle(current)));
        root.bindDraw(token, (current, target, clip) => { const previous = this.#output; this.#output = { target, clip, raster: new GumpDecorationPixelTarget(target, app._gameAssets).hooks({}) }; try { this.#decoration.draw(current); } finally { this.#output = previous; } });
        root.bindRedraw(token, (current, erase) => this.#decoration.redraw(current, erase)); this.#window.construct(token, width, height); this.#constructed.add(token); return token;
    }
    // HTML 소멸의 마지막 기본 효과에서 한 번만 scalar 반납한다. 미완성 생성자는 인스턴스 수를 감소시키지 않는다.
    #destroy(token, flags) {
        const previous = this.#deletingFlags; this.#deletingFlags = flags;
        try { if (this.#constructed.has(token)) this.#window.destruct(token); else this.#root.lifetime().deleteScalar(token, flags); }
        finally { this.#deletingFlags = previous; }
        this.#constructed.delete(token); if (flags & 1) this.#owned.delete(token); return token;
    }
    // 현재 살아 있는 실제 serial만 찾으며 삭제 예약/반납한 창은 재사용하지 않는다.
    reference(serial) { this.#live(); return new RawUberRootLookup(this.#root).reference(serial); }
    // 이미 표시 부호화한 타이머 본문을 원문 cf570 재사용·두 번 갱신 순서로 표시한다.
    showRaw(value) {
        this.#live(); this.#visibleSerial = null; const root = this.#root, app = this.#app; app._closeMissionLoading();
        const serial = showMissionLoadingMessage(app._clientHtml.window, value, { cancelText: () => narrow(app._resources.translate('Cancel')), findSerial: current => this.reference(current),
            updateDepth: token => { const node = root.node(token); return { get value() { return node.updateDepth; }, set value(depth) { node.updateDepth = depth >>> 0; } }; }, serial: token => root.node(token).serial,
            metadata: (token, box) => { const buffer = bufferOf(box.text, 1024); this.#metadata.process(token, buffer); box.text = String.fromCharCode(...buffer.subarray(0, buffer.indexOf(0))); },
            body: (token, text) => this.#window.setBody(token, text), create: (...args) => this.#factory.show(...args) });
        this.#presenter ??= new ClientLoginWindowPresenter(app, root, this); this.#presenter.present(); app._displayDirty = true; return serial;
    }
    // 일반 HTML은 같은 Native 공장·버튼·모달/serial을 사용한다. 진행 안내의 Cancel이나400×30 크기를 덧붙이지 않는다.
    showHtml(value, width = 0, height = 0) {
        this.#live(); const serial = this.#factory.show(narrow(value), false, width, height);
        if (serial) { this.#visibleSerial = serial; this.#presenter ??= new ClientLoginWindowPresenter(this.#app, this.#root, this); this.#presenter.present(); this.#app._displayDirty = true; }
        return serial;
    }
    // 현재 Native 제어행의 표시/원시 명령만 읽는다. 별도 버튼 상태나 동작 모델은 만들지 않는다.
    buttons() {
        this.#live(); const token = this.currentToken(), node = token ? this.#root.node(token) : null; if (!node) return [];
        const result = this.menuItems().map(({ label, command }) => ({ label, command })); // 메뉴 열이 있으면 먼저 싣는다. 조회 결과만 복사하며 실제 입력/그리기는 같은 Native 노드를 사용한다.
        // 컨트롤을 돌며 살아 있는 단추의 글자와 명령 사본을 모은다.
        for (let index = 0; index < node.controlCount; index++) {
            const row = node.controls[index], button = this.#root.node(row.child); if (!button || button.flags & 0x10000) continue;
            const end = button.label.indexOf(0), label = displayTextCodec.decode(button.label.subarray(0, end < 0 ? button.label.length : end));
            result.push({ label, command: { code: row.command >>> 0, parameter: row.parameter >>> 0, argument: String(row.parameter >>> 0) } });
        }
        return result;
    }
    // 현재 Native HTML의 원문 요청 크기만 조회한다. 실제 배치는 같은 가상 Fit이 계산한다.
    requested() { this.#live(); const token = this.currentToken(), node = token ? this.#root.node(token) : null; return node ? { width: node.requestedWidth, height: node.requestedHeight } : { width: 0, height: 0 }; }
    // 현재 표시 본문의 실제 입력 줄/문자 조각을 읽는다. 줄바꿈·문자만 반환하며 표시 스타일/픽셀을 다시 계산하지 않는다.
    textContent() {
        this.#live(); const token = this.currentToken(), node = token ? this.#root.node(token) : null; if (!node?.body) return '';
        const shared = this.#app._clientChatWindows.uiOwner, body = this.#root.node(node.body), state = shared.buffers.binding(body.buffer).state, fragments = shared.text.styleState().fragments, lines = [];
        for (let index = 0; index <= state.lineCount; index++) { // 실제 hardLines의 소유 순서를 보존한다.
            if (index >= state.hardLines.length) throw new Error('Native HTML 본문 줄 저장소 범위');
            let current = state.hardLines[index], text = ''; const seen = new Set();
            while (current) { // 순환/반납한 조각을 정상 빈 본문으로 바꾸지 않는다.
                if (seen.has(current)) throw new Error('Native HTML 본문 문자 체인 순환'); seen.add(current);
                const fragment = fragments.get(current); if (!fragment) throw new Error('Native HTML 본문 실제 문자 조각 누락');
                if (fragment.text) { const end = fragment.text.indexOf(0), bytes = fragment.text.subarray(0, end < 0 ? fragment.text.length : end); text += bytes instanceof Uint16Array ? Array.from(bytes, code => String.fromCharCode(code)).join('') : displayTextCodec.decode(bytes); }
                current = fragment.next;
            }
            lines.push(text);
        }
        return lines.join('\n');
    }
    // 일반 Tell은 같은 지역 param/현재 설정·미션 본문과 Native HTML 공장을 사용하며 진행 Cancel을 덧붙이지 않는다.
    tell(name) {
        this.#live(); const app = this.#app, data = app._gameData, parameters = new Config(data.registry, 'param');
        try {
            const section = parseTellParameters(name, { substitute: text => data.substitute(text), append: line => parameters.append(line) });
            const body = data.findTellSection(section, key => app._clientGuide?.current()?.script.section(key) ?? null);
            if (body === null) { console.info(`TELL cannot find "${section}".`); return 0; }
            return this.showHtml(data.presentTellBody(section, body));
        } finally { parameters.dispose(); }
    }
    // 일반 Tell의 실제 창/메뉴 표시만 닫으며 로그인 transient serial은 덮어쓰지 않는다.
    dismissTell() { this.#live(); if (this.#visibleSerial !== null) this.close(this.#visibleSerial); this.#visibleSerial = null; this.#presenter?.detach(); this.#presenter = null; }
    // 현재 transient의 실제 토큰이며 삭제 예약/반납한 창은0이다.
    currentToken() { this.#live(); return this.reference(this.#visibleSerial ?? this.#app._clientHtml.window.transientSerial); }
    // 실제 보기 변경 때만 같은 HTML의 가상 Attach로 배치한다.
    fitForViewport() { this.#live(); const token = this.currentToken(); if (token) { const node = this.#root.node(token); this.#root.move(token, node.x, node.y, node.parent); } } // 같은 기존 노드는 원문 Move처럼 Push 뒤 가상 Attach한다.
    // 공개한 Native 모달의 원시 입력과 기한을 각각 원래 Client 프레임 위치에 연결한다.
    inputFrame(mode, command) { this.#live(); return this.#presenter?.inputFrame(mode, command) ?? false; }
    // 대기 중에도 실제 Gump 소멸/Timeout을 같은 원래 위치에서 수행한다.
    idleFrame() { this.#live(); this.#presenter?.idleFrame(); }
    // 표시 문자열은 여기에서만 BYTE로 바꾸며 타이머의 이미 부호화한 본문에는 showRaw를 사용한다.
    show(value) { return this.showRaw(narrow(value)); }
    // Native 로그인 진행 종류/남은 초는 기존 정확한 서식·번역기로 본문을 만든다.
    progress(kind, remaining) { return this.show(missionLoginProgressText(kind, remaining, value => this.#app._resources.translate(value))); }
    // 같은 실제 Client의 일반 로그인/타이머가 선택한 시점의 창·시계·표시 codec을 제공한다.
    services() {
        this.#live(); const app = this.#app;
        return { progress: (kind, remaining) => this.progress(kind, remaining), closeProgress: () => { this.close(); app._clientHtml.window.transientSerial = 0; },
            translate: value => narrow(app._resources.translate(wide(value))), frameWallSeconds: () => app._gameClock.time().wall,
            showTimerProgress: value => this.showRaw(value), closeTimerProgress: () => { this.close(app._clientLocal.loginProgressSerial().value); app._clientLocal.loginProgressSerial().value = 0; },
            creatingIslands: () => this.show(app._resources.translate('Creating Islands.')) };
    }
    // 같은 실제 serial의 Kill을 예약하고 표시 중인 창이 닫혔을 때만 메뉴 입력 슬롯을 반납한다.
    close(serial = this.#app._clientHtml.window.transientSerial) {
        this.#live(); const token = this.reference(serial), visible = this.currentToken();
        if (token) this.#root.lifetime().kill(token); // 실제 메모리 반납/OnExit는 기존 Client Cleanup 위치에서 수행한다.
        if (!visible || visible === token) { this.#presenter?.detach(); this.#presenter = null; } // 다른 살아 있는 Tell의 표시·입력은 보존한다.
        this.#app._displayDirty = true;
    }
    // World/루트 반납 전에 소유한 부분 창·자식을 정리한다. 다른 HTML 창의 serial/상태는 초기화하지 않는다.
    dispose() {
        if (this.#disposed) return; this.#live(); this.#presenter?.detach(); this.#presenter = null; const root = this.#root; root.lifetime().cleanup();
        // 부모가 자식도 반납하므로 매번 현재 등록 여부를 다시 확인한다.
        for (const token of this.#owned) { const node = root.node(token); if (!node) continue; if (root.createState().entries[node.id] === token) root.remove(token); else root.discardUnregistered(token); }
        this.#owned.clear(); this.#constructed.clear(); this.#menu?.close(); this.#menu = null; this.#scroll.close(); this.#stones.close(); this.#disposed = true;
    }
}
