// 시작 상태 검사에 번역·원문 서식·실제 Html 창 장치를 제공한다. reader/시각/설정은 Native 부모가 빌린다.
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { BUTTON_SOUND_NAME } from '../../../webpj/www/assets/menu-assets.js';
import { prepareDialogContent } from '../../../webpj/www/ui/html-text.js';
import { TellWindow } from '../../../webpj/www/ui/tell-window.js';
import { formatStartupButtons, formatStartupWarning } from './startup-text-format.js';

// 만들 때 창/파일/게임 정지를 생성하지 않는다. 같은 실제 앱의 현재 메뉴/자원을 실행 시점에 조회한다.
export function makeNetstormStartupUi(app) {
    return {
        translate: (key) => { const text = app._resources.translate(key); displayTextCodec.encode(text); return text; },
        formatButtons: formatStartupButtons, formatWarning: formatStartupWarning,
        // 원문 cf550→cf270(text,0,width,height)처럼 별도 MessageBox/정지 없이 같은 Html 부품을 생성한다.
        tell: (body, width, height) => {
            const menu = app._mainMenu, data = app._gameData, resources = app._resources;
            if (!menu || !data || !resources) throw new Error('시작 질문의 실제 메뉴/번역 자원 미설치');
            const view = app._campaignDisplayActive() ? app._campaignWorld.mapView() : null;
            const screen = view ? { left: view.left, top: view.top, width: view.right - view.left, height: view.bottom - view.top } : { width: menu.width, height: menu.height };
            const content = prepareDialogContent(body, { substitute: (text) => data.substitute(text), okButton: data.get('OkButton') ?? undefined });
            if (content.empty) return;
            app._gameClock?.wallSeconds(); // CPP HtmlWindowFactory::Show는 내용이 있는 창에서 벽시각을 한 번 읽는다(마지막 닫기 시각). 같은 조회 순서를 지킨다. (2026-12-23 EL-9-85)
            const dialog = new TellWindow({ resources, content, screen, requested: { width, height }, nowSeconds: app._frameSeconds, now: () => app._frameSeconds,
                onCommand: (command) => app._onDialogCommand(command), onSound: () => app._audio?.playSound(BUTTON_SOUND_NAME) });
            dialog.fit(); dialog.place(); menu.setDialog(dialog); app._tellDialog = dialog; app._tellBriefing = false; app._displayDirty = true;
        },
    };
}
