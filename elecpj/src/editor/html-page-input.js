// HTML 페이지의 $Input 지시문(서버 길드·관리자·공지 페이지의 이름·암호·글 입력)을 원문 한 줄 입력 모달로 연다. 확정하면 후속 Tell 섹션을 "섹션(입력)"으로 이어 연다.
// 사용: const input = new HtmlPageInput(app); 파서 훅에서 input.queue(안내, 형식, 후속 섹션), 매 프레임 input.frame(), 입력 분배에 input.current().
// (cpppj UberGump ShowInput·client/HtmlInputDialog, dotnetpj 2.461과 같은 동작. 2026-12-25 E3019 추가: 서버의 길드 만들기·관리 로그인 단추가 아무 일도 하지 않았음)
import { GumpHelp, GumpHelpState } from '../../../webpj/www/ui/gump-help.js';
import { ClientGumpBackground } from '../../../webpj/www/ui/client-gump-background.js';
import { ClientGumpDecoration, createClientDecorationState } from '../../../webpj/www/ui/client-gump-decoration.js';
import { ClientTextGump } from '../../../webpj/www/ui/client-text-gump.js';
import { ClientFortNameDialog } from '../../../webpj/www/editor/client-fort-name-dialog.js';

// 현재 Client의 실제 Gump·글꼴·시계·클립보드로 HTML 입력 모달 하나를 조립한다. tell은 확정 때 후속 섹션 문자열을 받는다. 사용: createHtmlInputDialog(app, section => {}).openHtml(...)
export function createHtmlInputDialog(app, tell) {
    const root = app._clientGump, game = app._gameAssets, screen = app._clientPaletteScreen, help = new GumpHelp(root.createState(), new GumpHelpState(), { node: token => root.node(token) });
    const base = (...args) => help.handle(...args), backgroundType = game.find('fortGump').block + 70;
    const background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base);
    const decoration = new ClientGumpDecoration(root, game, background, createClientDecorationState(backgroundType), base, rect => app._clientRenderer.invalidate(rect, 0));
    return new ClientFortNameDialog(root, game, app._resources.fonts, screen, { text: new ClientTextGump(root, app._resources.fonts, base), decoration, background, backgroundType, html: true }, {
        now: () => app._gameClock.wallSeconds(), poll: code => app._clientInputPoll.poll(code), sound: name => app._audio?.playSound(name), baseHandle: base,
        translate: value => app._resources.translate(value), changed: () => { app._displayDirty = true; },
        clipboardRead: bytes => app._chatClipboardRead(bytes), clipboardWrite: bytes => app._chatClipboardWrite(bytes), tell,
    });
}

// 페이지가 요청한 입력 하나의 대기·표시·확정 수명이다.
export class HtmlPageInput {
    // 현재 Client, 아직 열지 않은 요청, 열린 모달, 확정된 후속 섹션, 열기 전 문자 입력 상태, 모달을 연 World다.
    #app; #pending = null; #dialog = null; #section = null; #previous = null; #world = null; #create;
    // create는 시험에서 모달 조립을 바꿔 끼울 때만 준다.
    constructor(app, create = createHtmlInputDialog) { this.#app = app; this.#create = create; }
    // 파서가 지시문을 만난 순간에는 앞 창이 아직 닫히는 중일 수 있으므로 다음 frame()에서 연다. mode 1은 글자, 그 밖은 숫자다. 뒤 요청이 앞 요청을 바꾼다. 원문 무늬의 셋째 칸은 줄바꿈 뒤까지 잡으므로 첫 줄만 쓴다.
    queue(title, mode, continuation) { this.#pending = { title: String(title).trim(), mode: Number.parseInt(mode, 10) | 0, continuation: String(continuation).trim().split(/[\r\n]/u, 1)[0] }; }
    // 열린 모달의 Gump 토큰이다. 없으면 0이며, 토큰이 있는 동안 키보드·마우스 사건은 모두 이 창이 받는다.
    current() { return this.#dialog?.current() ?? 0; }
    // 한 프레임을 진행한다. 닫힌 모달을 반납한 뒤 후속 섹션을 열고, 대기 요청이 있으면 새 모달을 연다. 모달이 살아 있거나 방금 처리했으면 true다.
    frame() {
        const app = this.#app;
        if (this.#dialog) {
            if (!app._clientGump || app._campaignWorld !== this.#world) { this.close(); return false; } // 메타를 떠나면 입력도 버린다.
            const queue = app._clientInputQueue;
            // 모달이 열려 있는 동안 남은 사건을 순서대로 모달에만 보낸다.
            while (this.current() && queue.peek()) { const event = queue.pop(false); app._clientGump.input().route(event.code, event.x, event.y); }
            if (this.current()) return true;
            const section = this.#section; this.#release(); if (section !== null) app._openTell(section); app._displayDirty = true;
            return true;
        }
        if (!this.#pending) return false;
        const request = this.#pending; this.#pending = null; if (!app._campaignWorld) return false;
        this.#world = app._campaignWorld; this.#section = null; this.#dialog = this.#create(app, section => { this.#section = section; });
        try {
            const token = this.#dialog.openHtml(request.mode, request.title, request.continuation);
            this.#previous = app._clientNativeInputEnabled; app._clientNativeInputEnabled = true;
            if (app._canvas && app._layout.visible) { const bounds = app._clientGump.collection().bounds(app._clientGump.node(token).entry); app._activateClientTextInput(bounds.left, bounds.top); }
        } catch (error) { this.#release(); throw error; }
        return true;
    }
    // 모달과 문자 입력 상태만 되돌린다.
    #release() {
        if (this.#previous !== null) { if (this.#app._canvas && this.#app._layout.visible) this.#app._deactivateClientTextInput(); this.#app._clientNativeInputEnabled = this.#previous; this.#previous = null; }
        this.#dialog?.close(); this.#dialog = null; this.#section = null; this.#world = null;
    }
    // 대기 요청과 열린 모달을 모두 버린다(World 반납·Client 종료).
    close() { this.#pending = null; this.#release(); }
}
