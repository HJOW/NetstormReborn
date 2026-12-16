// 같은 Client 전역·공유 메뉴·화면 장치로 NSInfo 생성과 출력을 조립한다.
import {ClientNsCreateControls} from './client-ns-create-controls.js';
import {ClientPlayerButtonOutput} from './client-player-button-output.js';
import {ClientNsInput} from './client-ns-input.js';
import {ClientNsMetaLayout} from './client-ns-meta-layout.js';
import {readClientNsInfo} from './client-ns-info-read.js';
import {displayTextCodec} from '../../../webpj/www/assets/display-text.js';
import {formatPlayerMenuText} from '../../../webpj/www/core/raw-player-menu.js';
import {GumpGlyphColorState} from '../../../webpj/www/render/gump-text-draw.js';
import {createMixedGumpTextDrawer} from '../../../webpj/www/ui/client-text-entry-draw.js';

// 원문 정적 문자열은 표시 문자열로 변환하며 이외의 현재 문자열은 Client 저장소에서 조회한다.
function sourceText(app, token) {
    const fixed = {0x50c894: '~w~E%s\nPlayers in Zone %d\n', 0x50cd3c: '~r~EBATTLEMASTER', 0x50cd2c: 'Start Battle'};
    if (Object.hasOwn(fixed, token)) return fixed[token];
    const value = app._clientChatWindows?.strings.get(token >>> 0);
    if (typeof value !== 'string') throw new Error('NSInfo의 현재 문자열 토큰 미연결');
    return value;
}

// 실제 앱과 메뉴 대여물, 선택된 가상 입력·메타 배치 장치를 하나의 수명으로 묶는다.
export class ClientNsHud {
    // 직접 소유 생성기와 현재 메뉴 대여 수명이다.
    #controls; #disposed = false;
    // 입력과 메타 배치는 호출자가 같은 Client의 실제 장치를 제공한다.
    constructor(app, root, ui, input) {
        if (!app || !root || !ui || (!input?.devices && typeof input?.handle !== 'function') || (input.metamapLayout !== undefined && typeof input.metamapLayout !== 'function')) throw new TypeError('NSInfo HUD의 실제 입력·메타 장치 필요');
        const parts = ui.borrowNsInfoParts(), stones = parts.stones, ns = app._clientNsInfo, storage = app._surfaceStorage;
        // 별도 장치가 없으면 같은 Client의 실제 CS와 공유 메뉴를 메타 배치에 사용한다.
        const meta = input.metamapLayout ? null : new ClientNsMetaLayout(app, root, parts);
        // 실제 공유 ScrollingText 사건 전역을 원본 Client 초기값으로 설정한다.
        Object.assign(parts.titleState, {cursorEvent: 0x0200003b, leftTagEvent: 0x02000025, rightTagEvent: 0x02000026});
        // 실제 종류별 장치가 있으면 같은 공유 버튼과 등록표의 분배기를 사용한다.
        const dispatcher = input.devices ? new ClientNsInput(root, stones, input.devices) : input;
        const read = address => readClientNsInfo(app, parts.buttonState, parts.titleState, address);
        const buttonOutput = new ClientPlayerButtonOutput(root, parts.background, app._gameAssets, storage, app._clientPaletteScreen, read);
        const glyphs = new GumpGlyphColorState();
        // 현재 번역과 서버 이름을 표시 문자열로 사용하고 원문 256BYTE 형식 경계를 유지한다.
        const devices = {
            read,
            type: value => { if (value >= storage.types.length) throw new RangeError('NSInfo의 실제 TYPE 범위'); return (0x100000 + value) >>> 0; },
            translate: token => app._menuLabel(sourceText(app, token)),
            serverName: () => displayTextCodec.decode(ns.resolveServerName(source => displayTextCodec.encode(app._menuLabel(source)))),
            formatZone: (format, server, zone) => { const text = formatPlayerMenuText(format, [server, zone]); if (displayTextCodec.encode(text).length >= 256) throw new RangeError('NSInfo 제목의 실제 256BYTE 범위'); return text; },
            assertion: line => { throw new Error('NSInfo 원본 진단: ' + line); },
            handle: (...args) => dispatcher.handle(...args), metamapLayout: (...args) => meta ? meta.layout(...args) : input.metamapLayout(...args),
            // 공통 Gump는 빈 출력이고 배경·특수 버튼·돌 버튼만 같은 현재 표면에 그린다.
            draw: (kind, token, target, clip) => {
                if (kind === 'background') parts.background.draw(token, target, clip);
                else if (kind === 'button') buttonOutput.draw(token, target, clip);
                else if (kind === 'stone') stones.backend().draw(token, root.collection(), createMixedGumpTextDrawer(app._resources.fonts, target, glyphs), target);
            },
        };
        this.#controls = new ClientNsCreateControls(root, parts, stones, ns, devices);
    }
    // 같은 Client 등록표에 숨긴 NSInfo와 전체 자식을 생성한다.
    create() { if (this.#disposed) throw new Error('반납된 NSInfo HUD'); return this.#controls.create(); }
    // 직접 소유 자식만 반납하고 빌린 메뉴 공장은 닫지 않는다.
    dispose() { if (this.#disposed) return; this.#controls.dispose(); this.#disposed = true; }
}
