// cpppj UberScenario의 실제 페이지/문자 모달·입력 사건·현재 맵 수명을 같은 Editor HUD에 연결한다.
import { EditorScenarioController, EditorScenarioCommand, isEditorScenarioCommand, SCENARIO_STAY } from './editor-scenario-controller.js';
import { scenarioPhrase } from './editor-scenario-text.js';
import { ScenarioPanel } from './scenario-panel.js'; // 실제 문서가 있으면 메뉴 대신 여는 웹 창이다. (2027-01-01 WB04-E3095)
import { tellPreview } from '../ui/tell-preview.js';
import { resolveEditorScenarioField } from './editor-scenario-files.js';
import { ClientFortNameDialog } from './client-fort-name-dialog.js';
import { makeNetstormScenarioMenuParts } from './netstorm-scenario-menu-parts.js';
import { setModal } from '../ui/client-money-dialog.js';
import { InputCode } from '../core/input-queue.js';
import { displayTextCodec } from '../assets/display-text.js';
import { originalLanguageNumber } from '../platform/language-choice.js';

// 같은 World 하나의 Scenario 보류 문서·페이지/입력 토큰을 소유한다. 생성은 파일/모달을 열지 않는다.
export class NetstormEditorScenarioUi {
    // 현재 앱·맵 저장소·동일 편집 World와 실제 checkpoint 검증 콜백, 지도까지 함께 저장하는 상위 동작이다.
    #app; #maps; #world; #editable; #save;
    // 지연 작성기와 현재 보류 controller·페이지/토큰·입력창이다.
    #parts = null; #panel = null; #controller = null; #page = 0; #token = 0; #dialog = null; #running = false; #disposed = false; #rows = [];
    // 실제 DOM 문자 입력을 이 모달이 활성화했는지 구별한다. 창 없는 Client 검사에는 DOM을 요구하지 않는다.
    #ime = false;
    // Scenario 입력 동안만 원문 브라우저 문자 분배를 빌리고 이전 일반 입력 방식을 복원한다.
    #nativeInputPrevious = null;
    // 첫 Scenario 명령까지 실제 문서/글자 장치를 빌리지 않는다.
    constructor(app, maps, editable, save) { this.#app = app; this.#maps = maps; this.#world = app._campaignWorld; this.#editable = editable; this.#save = save; }
    // 현재 설치된 같은 World와 checkpoint만 빌리며 늦은 콜백의 다른 맵 적용을 차단한다.
    #live() {
        const app = this.#app;
        if (this.#disposed || !this.#world || this.#world !== app._campaignWorld || !app._clientGameplay.world.editor || !this.#world.session().loaded) throw new Error('Scenario는 설치 완료된 같은 Editor에서만 열 수 있습니다');
        this.#editable(); return app;
    }
    // 새 경고도 같은 실제 HUD의 Warning 장치를 사용한다.
    #warning(error) { this.#app._runScriptCommand({ name: 'Warning', argument: error.message }); }
    // 선택 명령이 처음 도달했을 때 같은 HUD 글자/메뉴 장치를 지연 생성한다.
    #writer() { return this.#parts ??= makeNetstormScenarioMenuParts(this.#live(), this.#world); }
    // 이미 행 선택으로 닫힌 토큰은 다시 Kill하지 않는다. discard일 때만 보류 문서도 버린다.
    close(discard) {
        const root = this.#app._clientGump, token = this.#token; this.#token = 0;
        if (this.#ime || this.#nativeInputPrevious !== null) { this.#app._deactivateClientTextInput(); this.#ime = false; }
        if (this.#nativeInputPrevious !== null) { this.#app._clientNativeInputEnabled = this.#nativeInputPrevious; this.#nativeInputPrevious = null; }
        this.#dialog?.close(); this.#dialog = null;
        const node = token ? root.node(token) : null; if (node && !(node.flags & 0x10000)) root.lifetime().kill(token);
        root.lifetime().cleanup();
        if (discard) { this.#controller = null; this.#page = 0; }
        this.#app._displayDirty = true;
    }
    // 지금 맵의 보류 문서를 준비하고 맵 이름을 준다. 같은 맵이면 고치던 문서를 그대로 쓴다.
    #load() {
        const app = this.#live(), current = app._clientFort.current(), session = this.#world.session();
        if (!this.#controller || this.#controller.map() !== current) {
            const defaults = session.missionAiSettings();
            this.#controller = new EditorScenarioController(this.#maps.store, { localOwner: app._clientGameplay.player.battleOwner, startingSp: defaults.startingSp, stuffRefreshRate: defaults.stuffRefreshRate,
                knownTechnology: (name) => app._gameAssets.typeTable.find(name) >= 0, resolve: (document, key) => resolveEditorScenarioField(app._gameData, document, key) }, this.#maps.language());
        }
        return current;
    }
    // 시나리오 편집 웹 창을 연다. 값·검사·저장은 메뉴 화면과 같은 제어기가 맡는다. 창이 떠 있는 동안 게임은 입력을 받지 않는다. (2027-01-01 WB04-E3095, WB-PANEL-3)
    openPanel() {
        const app = this.#live(); if (this.#panel) { this.#panel.panel.focus(); return; } this.close(false); const current = this.#load(), session = this.#world.session(), language = this.#maps.language(), options = app._webPanelOptions();
        this.#panel = new ScenarioPanel({ ...options, language, controller: this.#controller, title: scenarioPhrase('Scenario', language) + ': ' + current, hasPriest: (owner) => session.findPriestParticipation(owner) !== 0,
            preview: (body) => tellPreview(app._root.ownerDocument, { gameData: app._gameData, resources: app._resources }, body), onSave: () => { this.#live(); this.#save(); },
            onClose: ({ cancelled }) => { this.#panel = null; options.onClose(); this.close(true); if (!cancelled && !this.#disposed) this.#maps.flush(); } });
        app._webPanel = this.#panel.panel; app._displayDirty = true;
    }
    // 최초 열기/맵 변경에서만 파일을 열고 페이지 이동은 같은 보류 모델을 유지한다.
    openPage(page) {
        const app = this.#live(), session = this.#world.session(), current = this.#load();
        this.close(false); this.#page = page;
        const rows = this.#controller.page(page, (owner) => session.findPriestParticipation(owner) !== 0), { menu } = this.#writer(), root = app._clientGump;
        this.#rows = rows; // 실제 작성 행의 표시 문자열만 같은 메뉴 토큰의 진단 좌표에 대응시킨다.
        menu.beginFancy(); menu.title(scenarioPhrase('Scenario', this.#maps.language()) + ': ' + current);
        for (const row of rows) menu.entry(row.label, row.command, row.parameter, true, row.enabled, false); // 실제40행 메뉴 상한 안에서 같은 순서로 작성한다.
        const token = menu.takeCurrent(), node = root.node(token); if (!node) throw new Error('Scenario 실제 메뉴 노드 없음');
        this.#token = token; root.attach(token, Math.fround((app._layout.logicalWidth - node.baseWidth) * 0.5), Math.fround((app._layout.logicalHeight - node.baseHeight) * 0.5), root.createState().entries[0], 0);
        setModal(root, token); app._displayDirty = true; return token;
    }
    // 같은 실제 TextEntry/클립보드/IME 경로의 표시 바이트를 보류 문서에만 적용한다.
    openField(field) {
        const app = this.#live(); if (!this.#controller) throw new Error('Scenario 편집 문서 없음');
        const request = this.#controller.edit(field), map = this.#controller.map(); this.close(false);
        const parts = this.#writer(), changed = () => { app._displayDirty = true; };
        const dialog = new ClientFortNameDialog(app._clientGump, app._gameAssets, app._resources.fonts, app._clientPaletteScreen, parts.input, {
            now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: (name) => app._audio?.playSound(name), baseHandle: parts.base,
            translate: (value) => app._resources.translate(value), changed, clipboardRead: (bytes) => app._chatClipboardRead(bytes), clipboardWrite: (bytes) => app._chatClipboardWrite(bytes),
            accept: (bytes) => {
                try {
                    this.#live(); if (!this.#controller || this.#controller.map() !== map || app._clientFort.current() !== map) throw new Error('맵 전환 뒤의 Scenario 입력은 적용할 수 없습니다');
                    const next = this.#controller.apply(field, displayTextCodec.decode(Uint8Array.from(bytes, (letter) => letter.charCodeAt(0)))); app._clientInputQueue.pushCommand(EditorScenarioCommand.Page, 0, next === SCENARIO_STAY ? this.#page : next); return true; // 새 메시지를 만든 입력은 그 메시지 화면으로 이어진다.
                } catch (error) { this.#warning(error); return false; }
            },
            cancel: () => app._clientInputQueue.pushCommand(EditorScenarioCommand.Page, 0, this.#page),
        });
        try {
            this.#token = dialog.openScenario(request); this.#dialog = dialog;
            if (app._canvas && app._layout.visible) {
                const node = app._clientGump.node(this.#token), bounds = app._clientGump.collection().bounds(node.entry);
                this.#nativeInputPrevious = app._clientNativeInputEnabled; app._clientNativeInputEnabled = true;
                app._activateClientTextInput(bounds.left, bounds.top); this.#ime = true;
            }
        } catch (error) { this.close(false); dialog.close(); throw error; }
        changed(); return this.#token;
    }
    // 고치는 중인 맵의 이름이다. 화면을 연 적이 없거나 버렸으면 null이다.
    map() { return this.#controller?.map() ?? null; }
    // 고치는 중인 문서다. 다른 이름으로 저장할 때 함께 담는다.
    document() { return this.#controller?.document ?? null; }
    // 저장하지 않은 시나리오 변경이 있는지다.
    dirty() { return this.#panel?.dirty() ?? this.#controller?.dirty() ?? false; }
    // 보류한 시나리오를 저장소의 지금 지도와 함께 저장한다. 충돌·손상 오류는 호출자에게 남긴다.
    save() { this.#live(); this.#controller.save(); }
    // 원문과 겹치지 않는 확장 명령과 활성 Scenario의 ESC만 모달보다 먼저 처리한다.
    event(event) {
        const code = (event.code & 0x03ffffff) >>> 0, release = Boolean(event.code & InputCode.release);
        if (this.#controller && code === 27) { if (!release) this.close(true); this.#app._displayDirty = true; return true; }
        if (!isEditorScenarioCommand(code)) return false;
        if (release) return true;
        const app = this.#app; if (!app._campaignWorld || !app._clientGameplay.world.editor || !app._campaignWorld.session().loaded) return true;
        try {
            if (code === EditorScenarioCommand.Open) { if (app._webPanelsAvailable()) this.openPanel(); else this.openPage(0); } // 화면 없이 도는 검사는 게임 안 메뉴를 쓴다.
            else if (code === EditorScenarioCommand.Page) this.openPage(event.y >>> 0);
            else if (code === EditorScenarioCommand.Edit) this.openField(event.y >>> 0);
            else if (code === EditorScenarioCommand.Save) { if (!this.#controller) throw new Error('저장할 Scenario 문서 없음'); this.#live(); this.#save(); this.close(true); this.#maps.flush(); }
            else if (code === EditorScenarioCommand.Discard) this.close(true);
            else if (code === EditorScenarioCommand.Action) { if (!this.#controller) throw new Error('동작을 실행할 Scenario 문서 없음'); this.#live(); this.openPage(this.#controller.act(event.y >>> 0)); }
            else if (code === EditorScenarioCommand.Inherit) { if (!this.#controller) throw new Error('상속할 Scenario 문서 없음'); this.#live(); this.#controller.inherit(event.y >>> 0); this.openPage(this.#page); }
        } catch (error) { this.#warning(error); }
        app._displayDirty = true; return true;
    }
    // 같은 입력 큐의 순서를 보존하며 메뉴가 예약한 확장 명령이 일반 모달 처리에 소실되지 않게 한다.
    frame() {
        if (!this.#controller) return false;
        if (this.#running) throw new Error('Scenario 입력 프레임 재진입');
        const app = this.#live(), queue = app._clientInputQueue, root = app._clientGump; this.#running = true;
        try {
            const mouse = app._prepareClientPointer(originalLanguageNumber(app._gameData.language ?? app.options.language));
            root.notifyPointer(mouse, this.#world.inputMode(), this.#world.session().cursorDropSettings().lockDepth === 0, !app._mainMenu?.dialog);
            while (this.#controller && queue.peek()) { // ScenarioEvent를 먼저 시도하고 나머지는 같은 실제 Gump에만 전달한다.
                const event = queue.pop(false); if (!this.event(event)) root.input().route(event.code, event.x, event.y);
            }
            app._displayDirty = true; return true;
        } finally { this.#running = false; }
    }
    // 현재 실제 모달 토큰만 진단/브라우저 입력 경계에 제공한다.
    current() { const node = this.#token ? this.#app._clientGump.node(this.#token) : null; return node && !(node.flags & 0x10000) ? this.#token : 0; }
    // 지금 메뉴의 행 글자다. 실제 창 검사가 화면에 보이는 글자로 행을 고를 때만 쓴다. (2026-12-31 EL-NSMAP-4)
    labels() { return this.current() && !this.#dialog ? this.#rows.map((row) => row.label) : []; }
    // 같은 메뉴의 현재 행/버튼 좌표만 실제 UI 검사에 제공한다.
    controlPoint(label) {
        const root = this.#app._clientGump, token = this.current(); if (!token) return null;
        const node = root.node(token);
        if (this.#dialog) { if (!['OK', 'Cancel'].includes(label)) return null; const bounds = root.collection().bounds(label === 'OK' ? node.ok : node.cancel); return { x: (bounds.left + bounds.right) >> 1, y: (bounds.top + bounds.bottom) >> 1 }; }
        let index = this.#rows.findIndex((row) => row.label === label || row.label.startsWith(label + ' = ')); if (index < 0) index = this.#rows.findIndex((row) => row.label.startsWith(label)); // 뒤에 값이 붙는 행은 앞부분만으로도 찾는다.
        if (index < 0 || index >= node.itemCount || !this.#rows[index].enabled) return null;
        const point = root.collection().position(token); return { x: Math.trunc(point.x + node.baseWidth * 0.5), y: Math.trunc(point.y + node.offsets[index] + node.heights[index] * 0.5) };
    }
    // 원문 World 반납 전에 실제 모달/보류 문서와 비소유 HUD/Session 참조를 반납한다.
    dispose() { if (this.#disposed) return; this.#disposed = true; this.#panel?.panel.close({ cancelled: true, restoreFocus: false }); this.close(true); this.#parts?.close(); this.#parts = null; }
}
