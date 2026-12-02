// 제한된 목록 IPC와 원본 LoadEditable Tell을 연결한다. 파일 경로와 Node API는 렌더러에 노출하지 않는다.
import { appendTellMapMenus } from '../editor/tell-map-menus.js';
import { MenuColumns } from '../editor/menu-columns.js';
import { runEditorImport } from './editor-import-loading.js';
import { reportGameError } from '../../../webpj/www/platform/error-reporting.js';

// 원본 지시문·버튼 명령은 보존하고 사용자에게 보이는 문구만 현지화한다.
const COPY = Object.freeze({
    korean: ['전투 지도 불러오기', '불러올 전투를 목록에서 선택하십시오.', '새 지도 만들기', '취소', '이전', '다음', '/'],
    japanese: ['戦闘マップの読み込み', '一覧から読み込む戦闘を選んでください。', '新しいマップ', 'キャンセル', '前へ', '次へ', '/'],
    german: ['Kampfkarte laden', 'Wähle die zu ladende Schlacht aus der Liste.', 'Neue Karte', 'Abbrechen', 'Zurück', 'Weiter', 'von'],
    french: ['Charger une carte', 'Choisissez la bataille à charger dans la liste.', 'Nouvelle carte', 'Annuler', 'Précédent', 'Suivant', 'sur'],
    spanish: ['Cargar mapa de batalla', 'Selecciona la batalla que deseas cargar de la lista.', 'Crear mapa', 'Cancelar', 'Anterior', 'Siguiente', 'de'],
    english: ['Load Battle Map', 'Select the battle you wish to load from the list below.', 'Create New Map', 'Cancel', 'Previous', 'Next', 'of'],
});

// 목록의 첫 행/일회 캐시 유지 표식은 한 renderer 수명에만 존재한다. 세션/저장은 별도 편집 장치가 맡는다.
export function createEditorCatalogExtensions(host) {
    if (typeof host?.editorCatalog?.list !== 'function') return {};
    let first = 0, keepCache = false;
    // 로딩 중의 중복 Edit 요청은 같은 작업을 빌리며 새 이관/목록을 끼워 넣지 않는다.
    let importing = null;
    // 현재 언어/필터는 요청 시작 때 읽고 이관 뒤 같은 값으로 목록 캐시를 사용한다.
    const request = (app, refresh) => ({ refresh, includeMissions: Number(app._gameData.get('mayEditMissions') ?? 0) !== 0, userName: String(app._gameData.get('handle') ?? ''), corruptFormat: app._resources.translate('%s (~rCORRUPT~.)') });
    // 새 진입은 다시 열거하고 스크롤 명령은 같은 캐시를 소비한다.
    const open = (app, fresh) => {
        if (importing) return importing;
        if (fresh) {
            first = 0; keepCache = false;
            if (typeof host.editorCatalog.needsImport === 'function' && host.editorCatalog.needsImport()) {
                importing = runEditorImport(app, host, request(app, true)).then(() => { keepCache = true; return app._openTell('LoadEditable'); })
                    .catch((error) => { reportGameError('editor-import', error, { language: app._gameData?.language }); return false; }).finally(() => { importing = null; });
                return importing;
            }
        }
        return app._openTell('LoadEditable');
    };
    return {
        'editor.openList': (app) => open(app, true),
        'presentation.editor': (body, target, language) => {
            if (target.toLowerCase() !== 'loadeditable' || language === 'english') return body;
            const [title, text, create, cancel] = COPY[language] ?? COPY.english;
            return `<h2>{H2}${title}</h2>\n<p>{Text}\n${text}\n$Menu=*SOLOLIST*,DoNothing,0\n$Button=${create},tell,LOADLOADFORT\n$Button=${cancel},Tell,Blank\n`;
        },
        'editor.tellHooks': (app, target) => {
            if (target.toLowerCase() !== 'loadeditable') return {};
            const scrolling = keepCache; // 이번 Tell의 갱신 정책을 일회 표식 소비 전에 보존한다.
            return {
                createMenu: (input) => new MenuColumns(input),
                expandSpecialMenu: (label) => {
                    if (label.toLowerCase() !== '*sololist*') return null;
                    const items = [], menuCount = { value: 0 }, words = COPY[app._gameData.language] ?? COPY.english;
                    let rows = []; // 현재 표시 행 사본이며 호스트 캐시의 소유권을 갖지 않는다.
                    appendTellMapMenus(label, menuCount, {
                        beginVertical: () => { if (menuCount.value) items.push({ kind: 'column' }); },
                        takeKeepCache: () => { const saved = keepCache; keepCache = false; return saved; },
                        invalidate: () => {}, reuseCache: () => {}, selectFileSpec: () => {},
                        refresh: () => { rows = host.editorCatalog.list(request(app, !scrolling)).rows; },
                        count: () => rows.length,
                        windowFirst: () => first, setWindowFirst: (value) => { first = value; },
                        translate: (word) => ({ Previous: words[4], Next: words[5], of: words[6] })[word] ?? word,
                        appendRow: (index) => { const row = rows[index]; if (!row) return false; items.push({ kind: 'checked', label: row.label, checked: row.checked, enabled: row.enabled, command: { name: 'ReadFort', argument: row.name } }); return true; },
                        appendScroll: (text, delta) => items.push({ kind: 'text', label: text, command: { name: 'ScrollMapList', argument: String(delta) } }),
                    });
                    return items;
                },
            };
        },
        'editor.command': (app, command) => {
            const name = String(command.name).toLowerCase();
            // LOADLOADFORT 원문의 첫 인라인 Tell도 같은 실제 목록을 복구한 뒤 NewFort를 예약한다.
            if (name === 'tell' && String(command.argument).toLowerCase() === 'loadeditable') { open(app, true); return true; }
            if (name === 'askeditfort') { open(app, true); return true; }
            if (name !== 'scrollmaplist') return false;
            first = Math.max(0, first + (Number.parseInt(command.argument, 10) | 0)); keepCache = true; open(app, false); return true;
        },
    };
}
