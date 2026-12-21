// 캠페인의 일반 Warning 억제와 별개로 녹화 실패를 실제 Tell 창에 표시한다.
import { prepareDialogContent } from '../../../webpj/www/ui/html-text.js';
import { TellWindow } from '../../../webpj/www/ui/tell-window.js';
import { BUTTON_SOUND_NAME } from '../../../webpj/www/assets/menu-assets.js';

// 오류 원문은 로그에 남기고 화면에는 실행 명령/파일 경로가 없는 고정 안내만 제공한다.
const TEXT = Object.freeze({
    english: ['Capture failed', 'Recording could not be started or saved. See the log for details.', 'OK'],
    korean: ['녹화 오류', '녹화를 시작하거나 저장하지 못했습니다. 자세한 내용은 로그를 확인하세요.', '확인'],
    japanese: ['録画エラー', '録画を開始または保存できませんでした。詳細はログを確認してください。', '確認'],
    german: ['Aufnahmefehler', 'Die Aufnahme konnte nicht gestartet oder gespeichert werden. Details stehen im Protokoll.', 'OK'],
    french: ['Erreur d’enregistrement', 'Impossible de démarrer ou de sauvegarder l’enregistrement. Consultez le journal.', 'OK'],
    spanish: ['Error de grabación', 'No se pudo iniciar o guardar la grabación. Consulte el registro.', 'Aceptar'],
});

// 고정 언어 표를 원래 Tell 파서의 단일 닫기 단추와 함께 구성한다.
export function captureFailureBody(language) {
    const [title, body, button] = TEXT[language] ?? TEXT.english;
    return `<h2>${title}</h2><p>${body}</p>\n$Button=${button},DoNothing,0\n`;
}

// 기존 화면·글꼴·입력 수명을 빌리며 공통 Warning 억제나 게임 시계를 바꾸지 않는다.
export function openCaptureFailure(app) {
    if (!app?._mainMenu || !app._resources || !app._gameData) return false;
    const view = app._campaignDisplayActive() ? app._campaignWorld.mapView() : null;
    const screen = view ? { left: view.left, top: view.top, width: view.right - view.left, height: view.bottom - view.top } : { width: app._mainMenu.width, height: app._mainMenu.height };
    const content = prepareDialogContent(captureFailureBody(app._gameData.language ?? app.options.language), { substitute: text => text });
    const dialog = new TellWindow({ resources: app._resources, content, screen, requested: { width: 440, height: 0 }, nowSeconds: app._frameSeconds, now: () => app._frameSeconds,
        onCommand: command => app._onDialogCommand(command), onSound: () => app._audio?.playSound(BUTTON_SOUND_NAME) });
    dialog.fit(); dialog.place(); app._mainMenu.setDialog(dialog); app._tellDialog = dialog; app._tellBriefing = false; app._displayDirty = true; return true;
}
