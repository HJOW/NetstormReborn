// 실제 메인 메뉴의 NewFort 이름 모달을 같은 Client 문자 입력 큐·Gump·Tell·보호 파일 장치에 연결한다.
import { ClientFortNameDialog } from './client-fort-name-dialog.js';
import { READ_FORT } from './fort-selection.js';
import { ClientGumpBackground } from '../../../webpj/www/ui/client-gump-background.js';
import { ClientGumpDecoration, createClientDecorationState } from '../../../webpj/www/ui/client-gump-decoration.js';
import { ClientTextGump } from '../../../webpj/www/ui/client-text-gump.js';
import { GumpHelp, GumpHelpState } from '../../../webpj/www/ui/gump-help.js';
import { GumpDrawState, GumpPixelTarget, setGumpDrawClip } from '../../../webpj/www/render/gump-draw.js';
import { sortRenderEntries } from '../../../webpj/www/render/draw-submission.js';
import { RENDER_ENTRY_BYTES } from '../../../webpj/www/core/raw-render-collection.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { ScriptStringRing } from '../../../webpj/www/ui/script-command.js';
import { createTellWindow } from '../../../webpj/www/ui/tell-window.js';
import { CURSOR_NORMAL } from '../../../webpj/www/ui/cursor.js';

// 원문 NewFort 일반 입력 번호와 현재 UI 최대 노드 수다. mode0은 신규, 비영 mode는 Save as다.
const NEW_FORT = 0x02000079, MAX_GUMPS = 1000;

// 같은 앱 수명의 이름 창/명령 문자열을 보유한다. 파일 생성·World 설치는 실제 State 부모에 맡긴다.
export class NetstormEditorNameUi {
    // 실제 앱/보호 workspace/다음 State 요청과 원문80칸 문자열 고리다.
    #app; #files; #request; #strings;
    // Save as 확인 시점에만 빌리는 현재 헤더/전체 이름 저장 장치다.
    #controls;
    // 현재 UI 소유자·가려 둔 목록/실제 Tell 질문과 프레임 재진입 관문이다.
    #dialog = null; #previous = null; #notice = null; #running = false;
    // MainMenuScreen이 읽는 현재 논리 화면 영역이다.
    screen;

    // 최초 NewFort 명령까지 문자/파일/창 효과를 만들지 않는다.
    constructor(app, files, request, controls = {}) { this.#app = app; this.#files = files; this.#request = request; this.#controls = { ...controls }; this.#strings=controls.strings??new ScriptStringRing(); this.screen = { width: app._mainMenu.width, height: app._mainMenu.height }; }

    // HTML 원문 NewFort는 실제 일반 입력 큐에 mode를 보존해 예약한다. Save as는 실제 Editor 밖에서 거부한다.
    queue(mode) {
        const selected = Number(mode) >>> 0;
        if (selected && (!this.#app._campaignWorld || !this.#app._clientGameplay.world.editor)) throw new Error('실제 Editor 밖의 Save as 파일 장치 미연결');
        this.#app._clientInputQueue.pushCommand(NEW_FORT, 0, selected);
    }

    // 현재 같은 실제 모달 토큰이다. 이름 창 위 Tell도 월드 입력을 독점한다.
    current() { return this.#dialog?.current() ?? 0; }

    // 월드 입력이 메뉴 선택 중에 예약한 같은 Native 명령도 이미 꺼낸 사건으로 실행한다. 큐를 다시 예약하지 않는다.
    command(event) {
        const code = (event.code & 0x03ffffff) >>> 0;
        if (code !== NEW_FORT && code !== READ_FORT) throw new Error('이름 UI의 선택되지 않은 Native 명령');
        if (event.code & InputCode.release) return;
        if (code === NEW_FORT) this.#open(event.y >>> 0); else this.#request(this.#strings.resolve(event.y >>> 0));
    }

    // 실제 장식/글자/기본 Help와 동일한 이름 위젯을 처음 선택할 때 조립한다.
    #open(mode) {
        if (this.current()) return;
        const app = this.#app, root = app._clientGump, game = app._gameAssets, screen = app._clientPaletteScreen;
        if (mode && (!app._campaignWorld || !app._clientGameplay.world.editor)) throw new Error('실제 Editor 밖의 Save as 파일 장치 미연결');
        const help = new GumpHelp(root.createState(), new GumpHelpState(), { node: (token) => root.node(token) });
        const base = (...args) => help.handle(...args), changed = () => { app._displayDirty = true; app._mainMenu.dirty = true; };
        const background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base), backgroundType = game.find('fortGump').block + 70;
        const decoration = new ClientGumpDecoration(root, game, background, createClientDecorationState(backgroundType), base, (rect) => app._clientRenderer.invalidate(rect, 0));
        const text = new ClientTextGump(root, app._resources.fonts, base);
        const dialog = new ClientFortNameDialog(root, game, app._resources.fonts, screen, { text, decoration, background, backgroundType }, {
            now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: (name) => app._audio?.playSound(name), baseHandle: base,
            translate: (value) => app._resources.translate(value), changed, currentName: () => app._clientFort.current(),
            alnum: (byte) => (byte >= 48 && byte <= 57) || (byte >= 65 && byte <= 90) || (byte >= 97 && byte <= 122),
            path: (name) => { app._clientFort.fileSpec().selectFort(); app._clientFort.selectFileSpec(); return this.#files.resolve(app._gameData.pathSpec(app._clientFort.selectedFileSpec(), name)); },
            exists: (path) => this.#controls.taken ? this.#controls.taken(path) : this.#files.work.exists(path) || (!this.#files.deleted(path) && this.#files.source.tryRead(path) !== null), // 같은 이름의 nsmap이나 기존 맵이 있으면 새 이름으로 쓰지 않는다. (2026-12-31 EL-NSMAP-2)
            tell: (name) => this.#tell(name),
            readFort: (name) => { const token = this.#strings.store(name); app._clientInputQueue.pushCommand(READ_FORT, token, token); },
            header: this.#controls.header, setName: this.#controls.setName,
            clipboardRead: (bytes) => app._chatClipboardRead(bytes), clipboardWrite: (bytes) => app._chatClipboardWrite(bytes),
            reportError: (message) => app._runScriptCommand({ name: 'Warning', argument: message }),
        });
        try { dialog.open(mode); } catch (error) { dialog.close(); throw error; }
        this.#dialog = dialog; this.#previous = app._mainMenu.dialog; this.#notice = null; app._mainMenu.setDialog(this); changed();
    }

    // 이름 중복/빈 이름의 원본 Tell을 같은 모달 위에 열고 Blank 확인만 이 모달로 돌아온다.
    #tell(name) {
        const app = this.#app;
        const result = createTellWindow({ gameData: app._gameData, resources: app._resources, name, screen: this.screen, now: () => app._frameSeconds,
            // 원문 NameRequired의 OK는 DoNothing,0이다. Tell이 닫힌 뒤 같은 이름 모달을 다시 입력 대상으로 삼는다.
            onCommand: (command) => { this.#notice = null; const action = String(command.name).toLowerCase(); if (action !== 'donothing' && !(action === 'tell' && String(command.argument).toLowerCase() === 'blank')) app._runScriptCommand(command); app._displayDirty = true; },
            onSound: () => app._audio?.playSound('button.wav') });
        if (!result.window || result.inlineCommands.length) throw new Error('이름 질문의 실제 Tell 창 계약:' + name);
        this.#notice = result.window; app._displayDirty = true;
    }

    // 전투 설명 입력은 같은 모달 관문에 단일 행 입력 부모를 쓴다. 원문 전용 200×100 창 대신 Scenario 입력 창을 빌린 적응이다(2026-12-18 E2777).
    // request는 { title, initial }(UTF-8)이며 확인하면 표시 바이트 문자열을 confirm에 넘긴다. 취소는 아무것도 보내지 않는다.
    openDescription(request, confirm) {
        if (this.current()) return false;
        const app = this.#app, root = app._clientGump, game = app._gameAssets, screen = app._clientPaletteScreen;
        const help = new GumpHelp(root.createState(), new GumpHelpState(), { node: (token) => root.node(token) });
        const base = (...args) => help.handle(...args), changed = () => { app._displayDirty = true; app._mainMenu.dirty = true; };
        const background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base), backgroundType = game.find('fortGump').block + 70;
        const decoration = new ClientGumpDecoration(root, game, background, createClientDecorationState(backgroundType), base, (rect) => app._clientRenderer.invalidate(rect, 0));
        const text = new ClientTextGump(root, app._resources.fonts, base);
        const dialog = new ClientFortNameDialog(root, game, app._resources.fonts, screen, { text, decoration, background, backgroundType, scenario: true }, {
            now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: (name) => app._audio?.playSound(name), baseHandle: base,
            translate: (value) => app._resources.translate(value), changed, clipboardRead: (bytes) => app._chatClipboardRead(bytes), clipboardWrite: (bytes) => app._chatClipboardWrite(bytes),
            accept: (value) => { confirm(value); return true; }, cancel: () => {},
        });
        try { dialog.openScenario({ title: request.title, maximum: 41, multiline: false, initial: request.initial }); } catch (error) { dialog.close(); throw error; }
        this.#dialog = dialog; this.#previous = app._mainMenu.dialog; this.#notice = null; app._mainMenu.setDialog(this); changed(); return true;
    }

    // 설명 인자의 문자열 고리 토큰이 가리키는 값을 빌린다.
    strings() { return this.#strings; }

    // 원문 입력 단계에서만 NewFort/같은 문자열의 ReadFort와 모달 사건을 소비한다. State Poll은 이 단계보다 앞이다.
    frame() {
        if (this.#running) throw new Error('이름 UI 입력 프레임 재진입');
        const app = this.#app, queue = app._clientInputQueue;
        if (!this.#dialog && (queue.empty || (queue.peek().code & 0x03ffffff) !== NEW_FORT)) return false;
        this.#running = true;
        try {
            // 새 이름 창이 예약한 ReadFort도 같은 실제40칸 큐에서 순서대로 받는다.
            while (!queue.empty) {
                const next = queue.peek(), code = (next.code & 0x03ffffff) >>> 0;
                if (!this.#dialog && code !== NEW_FORT) break;
                const event = queue.pop(false);
                if (!(event.code & InputCode.release) && code === NEW_FORT) { this.#open(event.y >>> 0); continue; }
                if (!(event.code & InputCode.release) && code === READ_FORT) { this.#request(this.#strings.resolve(event.y >>> 0)); break; }
                if (this.#notice) { if (!(event.code & InputCode.release) && (code === 13 || code === 27)) this.#notice = null; continue; }
                if (this.current()) app._clientGump.input().route(event.code, event.x, event.y);
            }
            if (this.#dialog && !this.current()) this.close();
            app._displayDirty = true; return true;
        } finally { this.#running = false; }
    }

    // MainMenuScreen의 논리 크기 갱신 시 실제 부모와 Tell을 다시 배치한다.
    fit() { if (this.#previous) { this.#previous.screen = this.screen; this.#previous.fit(); } if (this.#notice) { this.#notice.screen = this.screen; this.#notice.fit(); } }
    // 이름 모달은 원래 같은 Root의 화면 중앙에 붙인다.
    place() { this.#previous?.place(); const token = this.current(); if (token) { const root = this.#app._clientGump, node = root.node(token); if (!(node.flags & 8)) root.tree().push(token); root.attach(token, Math.fround((this.screen.width - node.baseWidth) * 0.5), Math.fround((this.screen.height - node.baseHeight) * 0.5), root.createState().entries[0], 0); } this.#notice?.place(); }
    // 기존 목록 위에 같은 수집/CRT 정렬/8비트 가상 Draw로 이름 창을 합성한다.
    draw(surface) {
        this.#previous?.draw(surface);
        const token = this.current(); if (!token) return;
        const root = this.#app._clientGump, bytes = new Uint8Array(MAX_GUMPS * RENDER_ENTRY_BYTES), state = new GumpDrawState(), clip = surface.bounds;
        const count = root.collection().collectNode(token, clip, bytes, MAX_GUMPS), entries = bytes.subarray(0, count * RENDER_ENTRY_BYTES), view = new DataView(entries.buffer, entries.byteOffset, entries.byteLength);
        sortRenderEntries(entries); setGumpDrawClip(state, clip); const target = new GumpPixelTarget(surface.pixels, surface.width, surface.height, state);
        // 같은 제품 수집기가 visible 부모/자식·위치를 결정하며 가상 Draw가 실제 문자를 출력한다.
        for (let index = 0; index < count; index++) root.draw(view.getUint32(index * RENDER_ENTRY_BYTES + 8, true), state, target);
        this.#notice?.draw(surface);
    }
    // 실제 마우스 누름/뗌을 같은 원문 큐에 넣는다. 위 Tell은 제품 돌 버튼이 직접 받는다.
    pointerDown(x, y) { if (this.#notice) return this.#notice.pointerDown(x, y); this.#app._clientInputQueue.push(InputCode.leftButton, x | 0, y | 0); return true; }
    // 포인터 폴링은 같은 Gump의 실제 방송/캡처를 갱신한다.
    pointerMove(x, y) { if (this.#notice) return this.#notice.pointerMove(x, y); this.#app._clientGump.notifyPointer({ code: 0, x: x | 0, y: y | 0 }, 0, false, true); return true; }
    // 실제 버튼 뗌/질문 확인이다.
    pointerUp(x, y) { if (this.#notice) return this.#notice.pointerUp(x, y); this.#app._clientInputQueue.push((InputCode.leftButton | InputCode.release) >>> 0, x | 0, y | 0); return true; }
    // 원문 입력 창의 커서는 기본 화살표다.
    cursorAt(x, y) { return this.#notice?.cursorAt(x, y) ?? CURSOR_NORMAL; }
    // MainMenu의 누름 취소는 이름 창 종료로 해석하지 않는다.
    cancel() { return false; }
    // 실제 Gump 프레임에서 커서 깜빡임과 지연 삭제를 처리한다.
    update(now) { this.#notice?.update(now); this.#app._clientGump.lifetime().cleanup(); this.#app._clientGump.idle(); return true; }
    // 진단·실제 UI 시험에 같은 표시 버튼의 중심을 제공한다.
    controlPoint(label) { if (this.#notice) return this.#notice.controlPoint(label); const token = this.current(); if (!token || !['OK', 'Cancel'].includes(label)) return null; const node = this.#app._clientGump.node(token), bounds = this.#app._clientGump.collection().bounds(label === 'OK' ? node.ok : node.cancel); return { x: (bounds.left + bounds.right) >> 1, y: (bounds.top + bounds.bottom) >> 1 }; }
    describeWindow(...args) { this.#previous?.describeWindow?.(...args); } // 뒤에 남은 맵 목록 창도 MCP의 창 조회에 알린다. (2027-01-01 EL-MAPLIST-2)
    // Client 최종 종료의 예비 검사다. 이름 입력 프레임이 복귀하기 전 UI를 닫지 않는다.
    assertCanDispose() { if(this.#running)throw new Error('이름 UI callback 실행 중 Client 반납'); }
    // 모달을 닫고 자신이 가린 같은 목록만 복원한다. 다른 창을 뒤늦게 덮어쓰지 않는다.
    close() { const app = this.#app; this.#dialog?.close(); this.#dialog = null; this.#notice = null; if (app._mainMenu.dialog === this) app._mainMenu.setDialog(this.#previous?.closed ? null : this.#previous); this.#previous = null; app._displayDirty = true; this.#controls.closed?.(); } // 이름 창이 가렸던 화면을 복원한 뒤 다른 이름으로 저장한 맵의 알림을 보인다.
}
