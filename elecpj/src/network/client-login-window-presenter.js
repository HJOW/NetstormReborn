// 실제 HTML Gump를 기존 메뉴 Canvas·포인터 경계에 공개한다. 별도 표시 모형이나 버튼을 만들지 않는다.
import { GumpDrawState, GumpPixelTarget, setGumpDrawClip } from '../../../webpj/www/render/gump-draw.js';
import { sortDrawEntries } from '../../../webpj/www/render/draw-sort.js';
import { queueBrowserMouseEvent } from '../../../webpj/www/platform/browser-mouse-events.js';
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { originalLanguageNumber } from '../../../webpj/www/platform/language-choice.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';

// 같은 Native 창과 Root의 실제 수집/정렬/출력·입력 큐를 메뉴의 표시 인터페이스에 연결한다.
export class ClientLoginWindowPresenter {
    #app; #root; #window; #width; #height; #view = ''; #detached = false; // 현재 Client/창과 마지막 실제 배치 크기다.
    screen = null; // 메뉴 인터페이스의 보기 메타데이터이며 실제 배치는 Native HTML Fit이 계산한다.
    // 생성은 표시/배치/입력 효과를 수행하지 않는다.
    constructor(app, root, window) { this.#app = app; this.#root = root; this.#window = window; }
    // 닫힘은 실제 Native serial의 생존 여부다. 반납한 표시기의 조회는 이미 닫힌 것으로 반환한다.
    get closed() { return this.#detached || this.#app._clientGump !== this.#root || !this.#window.currentToken(); }
    // 메뉴의 읽기 인터페이스에 현재 Native 제어행만 공개한다.
    get buttons() { this.#live(); return this.#window.buttons(); }
    // 기존 크기 조회도 별도 호스트 사각형이 아닌 같은 Native 요청 필드다.
    get requested() { this.#live(); return this.#window.requested(); }
    // 기존 메뉴 진단의 styleText 이름에는 실제 본문 문자만 제공한다. 별도 표시 모형/스타일을 소유하지 않는다.
    get content() { this.#live(); return { styleText: this.#window.textContent() }; }
    // 메뉴의 닫기도 같은 Native Kill/후속 Cleanup을 사용하고 OnExit를 미리 실행하지 않는다.
    close() { if (this.#detached) return null; this.#live(); this.#window.dismissTell(); return null; }
    // 명시 스크립트/조회한 Native 명령은 같은 큐로 예약한다. 물리 누름/뗌은 원래 포인터 경로만 사용한다.
    onCommand(command) {
        if (this.closed) return; this.#live(); const app = this.#app; this.close();
        if (Number.isInteger(command?.code)) { const parameter = command.parameter | 0; app._clientInputQueue.pushCommand(command.code, parameter, parameter); }
        else app._runDialogCommand(command);
    }
    // 반납한 Client/Root를 표시기로 재사용하지 않는다.
    #live() { if (this.#detached || this.#app._clientGump !== this.#root) throw new Error('반납/교체한 로그인 표시기'); }
    // 현재 화면과 Native 지도 영역이 바뀐 경우만 가상 Fit을 다시 요청한다.
    #geometry() { const app = this.#app, view = this.#root.mapView(); return { width: app._layout.logicalWidth, height: app._layout.logicalHeight, view: [view.left, view.top, view.right, view.bottom].join(',') }; }
    // cf570이 이미 배치를 마친 크기를 기록하고 기존 메뉴의 실제 모달 슬롯에 공개한다.
    present() { this.#live(); const size = this.#geometry(); this.#width = size.width; this.#height = size.height; this.#view = size.view; this.#app._mainMenu.setDialog(this); }
    // 메뉴 resize의 fit/place 두 호출은 원문의 하나인 가상 Attach에 모인다. 최초 공개에서 중복 Attach하지 않는다.
    fit() { this.#live(); const size = this.#geometry(); if (size.width !== this.#width || size.height !== this.#height || size.view !== this.#view) { this.#window.fitForViewport(); this.#width = size.width; this.#height = size.height; this.#view = size.view; } }
    // Native Fit이 위치도 함께 계산하므로 별도 호스트 좌표를 쓰지 않는다.
    place() { this.#live(); }
    // Native Kill 뒤에는 메뉴/Tell 표시 슬롯만 반납한다. 실제 기한/소멸은 원래 Client 프레임이 처리한다.
    update() { this.#live(); if (!this.#window.currentToken()) { this.#window.dismissTell(); return true; } this.fit(); return true; }
    // 실제 공통 수집 목록을 원문 CRT 정렬로 정렬한 뒤 같은 클립·8비트 출력기에 제출한다.
    draw(surface) {
        this.#live(); const root = this.#root, view = { left: 0, top: 0, right: surface.width, bottom: surface.height }, bytes = new Uint8Array(1000 * 16), count = root.collection().collect(view, bytes, 1000), data = new DataView(bytes.buffer), entries = [];
        // Native UI 목록의 x/y·signed 깊이·토큰을 그대로 읽으며 별도 표시 좌표를 계산하지 않는다.
        for (let index = 0; index < count; index += 1) { const at = index * 16; if (data.getUint8(at + 14) !== 2) throw new Error('로그인 표시의 실제 UI 종류 불일치'); entries.push({ x: data.getFloat32(at, true), y: data.getFloat32(at + 4, true), token: data.getUint32(at + 8, true), depth: data.getInt16(at + 12, true) }); }
        sortDrawEntries(entries); const state = new GumpDrawState(), target = new GumpPixelTarget(surface.pixels, surface.width, surface.height, state); setGumpDrawClip(state, view);
        // 실제 가상 Draw만 호출하며 살아 있는 트리의 원문 수집/정렬 결과를 보존한다.
        for (const entry of entries) root.draw(entry.token, state, target);
    }
    // 같은 포인터 위치의 raw 사건을 기존40칸 큐에 보낸다. Native DOM 경로가 이미 예약했으면 중복하지 않는다.
    #button(x, y, released) {
        this.#live(); if (!this.#window.currentToken() && !released) return false;
        const app = this.#app, poll = app._clientInputPoll; // 같은 Client 폴링 결과의 해제 비트로 실제 수정 키를 판정한다.
        const down = key => !(poll.poll(key << InputCode.virtualKeyShift).code & InputCode.release);
        if (!app._clientNativeInputEnabled) queueBrowserMouseEvent(app._clientInputQueue, { button: 0, shiftKey: down(16), ctrlKey: down(17), altKey: down(18) }, { x, y }, released);
        return true;
    }
    // 메뉴 아래 버튼 대신 Native 모달이 같은 누름/뗌을 받는다. 실제 소비는 Client 입력 프레임까지 지연한다.
    pointerDown(x, y) { return this.#button(x, y, false); }
    // 포인터 이동은 원래 Client 폴링의 위치를 사용하며 DOM 시점에 가상 입력을 앞당기지 않는다.
    pointerMove() { this.#live(); return false; }
    // 뗌도 원래 순서로 큐에 남겨 Native 버튼의 붙잡기 해제를 처리한다.
    pointerUp(x, y) { return this.#button(x, y, true); }
    // 포커스 상실은 호스트 누름을 실행하지 않는다. Native 붙잡기는 같은 실제 입력/수명 장치가 관리한다.
    cancel() { return false; }
    // MCP/검사도 현재 실제 돌 버튼의 라벨과 경계를 사용한다.
    controlPoint(label) {
        this.#live(); const token = this.#window.currentToken(), node = token ? this.#root.node(token) : null; if (!node) return null; const expected = this.#app._resources.translate(String(label));
        const item = this.#window.menuItems().find(row => row.label === expected); if (item) return { x: item.x, y: item.y }; // 창 안 메뉴 열의 행도 같은 라벨로 찾는다(2026-12-25 E3023).
        // Native 메타가 만든 현재 행만 순서대로 조회한다.
        for (let index = 0; index < node.controlCount; index += 1) { const child = node.controls[index].child, button = this.#root.node(child); if (!button || button.flags & 0x10000) continue; const end = button.label.indexOf(0), text = displayTextCodec.decode(button.label.subarray(0, end < 0 ? button.label.length : end)); if (text !== expected) continue; const rect = this.#root.collection().bounds(child); return { x: Math.trunc((rect.left + rect.right) / 2), y: Math.trunc((rect.top + rect.bottom) / 2) }; }
        return null;
    }
    // 원시 사건은 Native Gump로, 선택된 일반 명령은 같은 상태 부모로 순서대로 보낸다. 미선택 머리는 남긴다.
    inputFrame(mode, command) {
        this.#live(); const app = this.#app, root = this.#root, queue = app._clientInputQueue; if (app._modPanel) return true;
        if (this.#window.currentToken()) root.notifyPointer(app._prepareClientPointer(originalLanguageNumber(app._gameData.language ?? app.options.language)), mode, false, true);
        // 버튼이 같은 큐에 예약한 Leave/Start도 명시 선택한 실제 부모가 있을 때만 소비한다.
        for (;;) { const next = queue.peek(); if (!next) break; if (next.code & InputCode.command) { const selected = command?.(next); if (!selected) break; queue.pop(false); selected(); if (app.platform.extensions.invoke('input.suspended', () => false, app)) break; } else { const event = queue.pop(false); root.input().route(event.code, event.x, event.y); } }
        app._displayDirty = true; return true;
    }
    // Client의 원래 Gump Cleanup/Idle 위치에서만 실제 기한/소멸을 실행한다.
    idleFrame() { this.#live(); this.#root.lifetime().cleanup(); this.#root.idle(); }
    // 같은 메뉴 슬롯만 반납하며 Native 창/다른 대화상자를 여기서 닫지 않는다.
    detach() { if (this.#detached) return; if (this.#app._mainMenu?.dialog === this) this.#app._mainMenu.setDialog(null); if (this.#app._tellDialog === this) { this.#app._tellDialog = null; this.#app._tellBriefing = false; } this.#detached = true; }
}
