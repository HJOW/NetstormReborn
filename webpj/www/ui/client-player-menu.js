// 현재 Session의 Player 하위 메뉴를 같은 Client 메뉴 스택에 연결한다.
import { formatPlayerMenuText } from '../core/raw-player-menu.js';

// 통신·채팅 경계는 실제 Client가 제공하고 Player·동맹·SP는 Session에서 조회한다.
export class ClientPlayerMenu {
    // 반환된 메뉴와 두 정적 문자열 토큰의 수명을 유지한다.
    #menu;
    // 선택적 장기 상태가 있으면 같은 Session 메뉴에 빌리고 없으면 기존 기본 상태를 쓴다.
    constructor(session, identity, writer, devices, state = undefined) {
        if (!session?.makePlayerMenu || !writer || !devices ||
            ['beginFancy', 'beginVertical', 'separator', 'title', 'header', 'takeCurrent', 'submenu', 'entry', 'checked'].some((name) => typeof writer[name] !== 'function') ||
            ['translate', 'assertion', 'parseAddress', 'reliability', 'ignored', 'whispered'].some((name) => typeof devices[name] !== 'function')) throw new TypeError('Player 메뉴의 실제 Session·Client 장치 누락');
        this.#menu = session.makePlayerMenu(identity, {
            assertion: devices.assertion, parseAddress: devices.parseAddress, reliability: devices.reliability, ignored: devices.ignored, whispered: devices.whispered,
            allowSend: () => session.battleOption(13), allowOffer: () => session.battleOption(11), allowBreak: () => session.battleOption(12),
            translate: devices.translate, print: formatPlayerMenuText,
            // 선택 장치: Player 이름 바이트(표시 부호화)를 화면 문자열로 해독한다. 한국어·일본어 이름이 제목과 동맹 줄에서 깨지지 않게 한다. (2026-11-23 WB04-E1290)
            ...(typeof devices.decodeName === 'function' ? { decodeName: (value) => devices.decodeName(value) } : {}),
            beginFancy: () => writer.beginFancy(), beginVertical: () => writer.beginVertical(), separator: () => writer.separator(),
            title: (value) => writer.title(value), header: (value) => writer.header(value), takeMenu: () => writer.takeCurrent(),
            submenu: (text, child) => writer.submenu(text, child),
            item: (text, command, parameter, include, enabled) => writer.entry(text, command, parameter, Boolean(include), Boolean(enabled), false),
            checked: (checked, text, command, parameter) => writer.checked(Boolean(checked), text, command, parameter),
        }, state);
    }
    // 대상 subscriber의 현재 Player 정보를 하위 메뉴로 작성해 토큰을 돌려준다.
    open(subscriber) { return this.#menu.open(subscriber); }
    // 자기 참가자 메뉴와 같은 현재 Player 메뉴의 정보 명령을 조회한다.
    viewInfoCommand() { return this.#menu.state.viewInfo >>> 0; }
    // 원본 정적 asksend 토큰은 같은 메뉴의 현재 문자열로 조회한다.
    textParameter(token) { return this.#menu.textParameter(token); }
    // 명령 인자 token 이 두 정적 asksend 토큰 중 하나이면 현재 문자열을, 아니면 undefined 를 돌려준다. 문자열 고리 토큰과 섞인 명령 인자를 가를 때 쓴다.
    // 두 토큰은 문자열 고리에 없으므로 이 조회가 없으면 미션의 `모두 보내기` Tell 이 빈 이름이 된다(cpppj `CampaignObjectMenuClient::StaticText`). (2026-12-10 WB04-E1875)
    staticText(token) {
        const state = this.#menu.state;
        return token === state.missionTextToken || token === state.lobbyTextToken ? this.#menu.textParameter(token) : undefined;
    }
}
