// 외부 실행기 대신 같은 게임 화면에 표시할 기술 도움말이다.
import { prepareDialogContent } from '../../../webpj/www/ui/html-text.js';
import { TellWindow } from '../../../webpj/www/ui/tell-window.js';
import { BUTTON_SOUND_NAME } from '../../../webpj/www/assets/menu-assets.js';

// 사용자가 설정·로그의 위치와 기본 문제 해결 방법을 찾을 수 있는 언어별 안내다.
const HELP = Object.freeze({
    english: ['Technical Help', 'If the game fails, restart it and check the log. Windows: Saved Games/Netstorm/logs. Linux and macOS: ~/.netstorm/logs.', 'OK'],
    korean: ['기술 도움말', '게임에 문제가 생기면 다시 실행하고 로그를 확인하세요. Windows: Saved Games/Netstorm/logs. Linux와 macOS: ~/.netstorm/logs.', '확인'],
    japanese: ['テクニカルヘルプ', '問題が発生した場合はゲームを再起動し、ログを確認してください。Windows: Saved Games/Netstorm/logs。Linux と macOS: ~/.netstorm/logs。', '確認'],
    german: ['Technische Hilfe', 'Starten Sie das Spiel bei Problemen neu und prüfen Sie das Protokoll. Windows: Saved Games/Netstorm/logs. Linux und macOS: ~/.netstorm/logs.', 'OK'],
    french: ['Aide technique', 'En cas de problème, redémarrez le jeu et consultez le journal. Windows : Saved Games/Netstorm/logs. Linux et macOS : ~/.netstorm/logs.', 'OK'],
    spanish: ['Ayuda técnica', 'Si surge un problema, reinicia el juego y consulta el registro. Windows: Saved Games/Netstorm/logs. Linux y macOS: ~/.netstorm/logs.', 'Aceptar'],
});

// 현재 언어의 고정 본문만 선택하므로 파일 경로나 임의 HTML을 입력받지 않는다.
export function technicalHelpBody(language) {
    const [title, body, button] = HELP[language] ?? HELP.english;
    return `<h2>${title}</h2><p>NetStorm 11.01</p><p>${body}</p>\n$Button=${button},Tell,Blank\n`;
}

// 기존 Tell 창과 입력 수명으로 기술 정보를 열며 별도 프로세스는 시작하지 않는다.
export function openTechnicalHelp(app) {
    if (!app?._mainMenu || !app._resources || !app._gameData) return false;
    const view = app._campaignDisplayActive() ? app._campaignWorld.mapView() : null;
    const screen = view ? { left: view.left, top: view.top, width: view.right - view.left, height: view.bottom - view.top } : { width: app._mainMenu.width, height: app._mainMenu.height };
    const content = prepareDialogContent(technicalHelpBody(app._gameData.language ?? app.options.language), { substitute: text => text });
    const dialog = new TellWindow({ resources: app._resources, content, screen, requested: { width: 440, height: 0 }, nowSeconds: app._frameSeconds, now: () => app._frameSeconds,
        onCommand: command => app._onDialogCommand(command), onSound: () => app._audio?.playSound(BUTTON_SOUND_NAME) });
    dialog.fit(); dialog.place(); app._mainMenu.setDialog(dialog); app._tellDialog = dialog; app._tellBriefing = false; app._displayDirty = true; return true;
}

// 메뉴 입력은 기존 Guide/Gump가 먼저 소비하고 누름일 때만 도움말을 연다.
export function technicalHelpInput(app, event) {
    if (((event.code & 0x03ffffff) >>> 0) !== 0x02000049) return null;
    return () => { if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return; if (!(event.code & 0x80000000)) openTechnicalHelp(app); };
}
