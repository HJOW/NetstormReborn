// 개발자 CreateHelpList의 일반 입력·같은 실제 Help 창·고정 사용자 파일을 조립한다.
import { HelpWindow } from '../../../webpj/www/ui/help-window.js';
import { CREATE_HELP_LIST_COMMAND } from '../../../webpj/www/core/game-menu-commands.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { createHelpListWriter } from './help-list-file.js';
import { createQuickHelpList } from './quick-help-list.js';

// 원시 예외나 OS 경로를 HTML로 삽입하지 않는 여섯 언어 안내다.
const TEXT = Object.freeze({
    english: ['Piece list', 'The list was saved in your Netstorm user folder:', 'Open the generated file', 'The piece list could not be created or opened. See the log for details.', 'OK'],
    korean: ['조각 목록', 'Netstorm 사용자 폴더에 목록을 저장했습니다:', '생성된 파일 열기', '조각 목록을 만들거나 열지 못했습니다. 자세한 내용은 로그를 확인하세요.', '확인'],
    japanese: ['ピース一覧', 'Netstormのユーザーフォルダーに保存しました:', '作成したファイルを開く', '一覧を作成または開けませんでした。詳細はログを確認してください。', '確認'],
    german: ['Elementliste', 'Die Liste wurde im Netstorm-Benutzerordner gespeichert:', 'Erstellte Datei öffnen', 'Die Liste konnte nicht erstellt oder geöffnet werden. Details stehen im Protokoll.', 'OK'],
    french: ['Liste des éléments', 'La liste a été enregistrée dans votre dossier utilisateur Netstorm :', 'Ouvrir le fichier créé', 'Impossible de créer ou ouvrir la liste. Consultez le journal.', 'OK'],
    spanish: ['Lista de piezas', 'La lista se guardó en tu carpeta de usuario de Netstorm:', 'Abrir el archivo generado', 'No se pudo crear o abrir la lista. Consulta el registro.', 'Aceptar'],
});

// 완료 링크는 임의 file: 주소 대신 고정 파일만 여는 Electron 명령을 사용한다.
export function pieceListBody(language, failed = false) {
    const [title, saved, open, error, ok] = TEXT[language] ?? TEXT.english;
    return `<h2>${title}</h2><p>${failed ? error : `${saved}<br><b>Cache/NetStormPieceList.html</b><p><a href="cmd:OpenPieceList">${open}</a>`}</p>\n$Button=${ok},DoNothing,0\n`;
}

// 원래 Warning/파일 로그를 보존하고 캠페인에서도 닫을 수 있는 오류를 표시한다.
function reportFailure(app, error) {
    console.warn('CreateHelpList failed:', error);
    app._runScriptCommand({ name: 'Warning', argument: error.message });
    app._openTell('pieceDumpFailure', { serverBody: pieceListBody(app._gameData.language, true) });
}

// 실제 열린 Help를 직접 Show하며 원문 목록의 모든 TYPE/cleanup·지역파일 수명을 따른다.
export function generatePieceList(app, host) {
    try {
        const table = () => app._surfaceStorage.types;
        return createQuickHelpList({
            construct: () => createHelpListWriter(host), typeCount: () => table().length,
            flags2: type => table()[type].flags2, typeName: type => table()[type].name,
            cleanup: () => app._clientGump.lifetime().cleanup(),
            tell: section => app._openTell(section, { serverBody: pieceListBody(app._gameData.language) }),
        }, {
            openEmpty: () => {
                app._mainMenu.closePopup?.();
                if (app._mainMenu.dialog && !(app._mainMenu.dialog instanceof HelpWindow)) return null;
                return app._openHelp('') ? app._mainMenu.dialog : null;
            },
            attachStream: (help, stream) => { help.outputStream = stream; },
            detachStream: help => { help.outputStream = null; },
            abandonStream: help => { help.outputStream = () => { throw new Error('반납된 조각 목록 스트림'); }; },
            show: (help, type, topic) => { const display = type ? app._helpTypeDisplay(type) : null; help.show(topic, display?.information ?? null, display?.picture ?? null); },
            kill: help => help.closeWindow(),
        });
    } catch (error) { reportFailure(app, error); return false; }
}

// 정지/Console/편집/미션 관문을 추가하지 않고 원문 Guide→Gump→뗌 순서만 적용한다.
export function pieceListInput(app, event, create) {
    if (((event.code & 0x03ffffff) >>> 0) !== CREATE_HELP_LIST_COMMAND) return null;
    return () => { if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y) || (event.code & InputCode.release)) return; create(); };
}

// 사용자가 완료 안내의 링크를 선택한 경우에만 OS 기본 HTML 뷰어를 요청한다.
export async function openPieceList(app, host) {
    try { await host.pieceList.openGenerated(); } catch (error) { reportFailure(app, error); }
}
