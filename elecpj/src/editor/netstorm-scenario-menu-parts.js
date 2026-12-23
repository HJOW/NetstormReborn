// 현재 HUD의 실제 글자/버퍼·Root·팔레트로 Scenario 전용 메뉴 작성기와 입력 공통 부품을 조립한다.
import { ClientGumpBackground } from '../../../webpj/www/ui/client-gump-background.js';
import { ClientGumpDecoration, createClientDecorationState } from '../../../webpj/www/ui/client-gump-decoration.js';
import { ClientScrollControls } from '../../../webpj/www/ui/client-scroll-controls.js';
import { ClientScrollingText } from '../../../webpj/www/ui/client-scrolling-text.js';
import { ClientMenuGump } from '../../../webpj/www/ui/client-menu-gump.js';
import { GumpHelp, GumpHelpState } from '../../../webpj/www/ui/gump-help.js';
import { GumpBackgroundAssets } from '../../../webpj/www/render/gump-background-draw.js';
import { ButtonGumpState } from '../../../webpj/www/ui/button-gump.js';
import { StoneButtonGumpState } from '../../../webpj/www/ui/stone-button-gump.js';
import { ScrollGumpState } from '../../../webpj/www/ui/scroll-gump.js';
import { ScrollGumpWidgetState } from '../../../webpj/www/ui/scroll-gump-widgets.js';
import { ScrollingTextGumpWidgetState } from '../../../webpj/www/ui/scrolling-text-gump-widgets.js';
import { stoneButtonPalette } from '../../../webpj/www/core/palette-colors.js'; // 돌 단추 세 색(외곽선은 명명 색 55,51,54)을 cpppj ButtonColors와 같게 고른다. (2026-12-23 E2979)

// 같은 Session/HUD를 빌리며 파일·World·Player나 별도 글자 버퍼를 만들지 않는다.
export function makeNetstormScenarioMenuParts(app, world) {
    const root = app._clientGump, game = app._gameAssets, fonts = app._resources.fonts, screen = app._clientPaletteScreen, shared = app._clientChatWindows?.uiOwner;
    if (!shared || shared.root !== root || shared.game !== game || !shared.devices || app._campaignWorld !== world) throw new Error('Scenario의 같은 실제 HUD 글자/World 미연결');
    const help = new GumpHelp(root.createState(), new GumpHelpState(), { node: (token) => root.node(token) }), base = (...args) => help.handle(...args), colors = screen.colors(), backgroundType = game.find('fortGump').block + 70;
    const background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base), invalidate = (rect) => app._clientRenderer.invalidate(rect, 0);
    const decoration = new ClientGumpDecoration(root, game, background, createClientDecorationState(backgroundType), base, invalidate), assets = new GumpBackgroundAssets(game);
    const buttonState = new ButtonGumpState(), stoneState = new StoneButtonGumpState(), scrollState = new ScrollGumpState(), widgetState = new ScrollGumpWidgetState();
    Object.assign(buttonState, { valueEvent: 0x02000070, clickEvent: 0x0200002c, rightEvent: 0x02000012, repeatEvent: 0x0200002f, baseColor: 56 });
    Object.assign(scrollState, { clickEvent: 0x0200002c, repeatEvent: 0x0200002f, stepEvent: 0x0200002e, changeEvent: 0x02000036 });
    Object.assign(stoneState, { color: 49, palette: stoneButtonPalette(colors), backgroundType, backgroundFrame: 1 }); widgetState.defaultType = backgroundType;
    const sound = (name) => app._audio?.playSound(name), scroll = new ClientScrollControls(root, { buttonState, stoneState, scrollState, widgetState, backgroundColor: () => 35,
        type: (type) => assets.type(type), frame: (...args) => assets.frame(...args), output: { fonts, background }, now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: () => sound('button.wav'), baseEvent: base });
    const titleState = new ScrollingTextGumpWidgetState(); Object.assign(titleState, { changeEvent: 0x02000036, stepEvent: 0x0200002e });
    const title = new ClientScrollingText(root, fonts, shared.text, shared.buffers, scroll, shared.markup, titleState, (number) => { app._campaignCursor = number >>> 0; app._applyCursor(); });
    const dim = colors.named.find((color) => color.red === 47 && color.green === 24 && color.blue === 17); if (!dim) throw new Error('Scenario 실제 메뉴 음영 팔레트 없음');
    const menu = new ClientMenuGump(root, { assets: game, fonts, text: shared.text, background, decoration, title, formHost: () => world.session().gumpFormHost(), config: app._gameData, backgroundType,
        foreground: colors.basic[7], disabled: dim.index, shadow: dim.index, sound, command: (...args) => app._clientInputQueue.pushCommand(...args), invalidate });
    return { menu, input: { text: shared.text, decoration, background, backgroundType, scenario: true }, base, close: () => { menu.close(); scroll.close(); } };
}
