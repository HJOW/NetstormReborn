// 제한된 목록 IPC와 원본 LoadEditable Tell을 연결한다. 파일 경로와 Node API는 렌더러에 노출하지 않는다.
import { appendTellMapMenus } from '../editor/tell-map-menus.js';
import { MenuColumns } from '../editor/menu-columns.js';
import { runEditorImport, runWithMenuLoading } from './editor-import-loading.js';
import { reportGameError } from '../../../webpj/www/platform/error-reporting.js';
import { createUserCampaignTellHooks } from './user-campaign-list.js';

// 원본 지시문·버튼 명령은 보존하고 사용자에게 보이는 문구만 현지화한다.
const COPY = Object.freeze({
    korean: ['전투 지도 불러오기', '불러올 전투를 목록에서 선택하십시오.', '새 지도 만들기', '취소', '이전', '다음', '/'],
    japanese: ['戦闘マップの読み込み', '一覧から読み込む戦闘を選んでください。', '新しいマップ', 'キャンセル', '前へ', '次へ', '/'],
    german: ['Kampfkarte laden', 'Wähle die zu ladende Schlacht aus der Liste.', 'Neue Karte', 'Abbrechen', 'Zurück', 'Weiter', 'von'],
    french: ['Charger une carte', 'Choisissez la bataille à charger dans la liste.', 'Nouvelle carte', 'Annuler', 'Précédent', 'Suivant', 'sur'],
    spanish: ['Cargar mapa de batalla', 'Selecciona la batalla que deseas cargar de la lista.', 'Crear mapa', 'Cancelar', 'Anterior', 'Siguiente', 'de'],
    english: ['Load Battle Map', 'Select the battle you wish to load from the list below.', 'Create New Map', 'Cancel', 'Previous', 'Next', 'of'],
});

// 편집을 끝낼 때 저장할지 묻는 창의 한국어 본문이다. 웹 판본의 한국어 Tell에는 편집기 창이 없어 영어로 나왔다. 문장은 assets/lang/korean/d/tell.korean과 같다. (2026-12-31 EL-NSMAP-4에서 발견)
const LEAVE_EDITOR = '<h2>{H2}편집 모드 나가기</h2>\n<p>{Text}\n지금 이 맵을 저장하시겠습니까?\n\n$Button=예,SaveGoMain,1\n$Button=아니오,SaveGoMain,0\n$Button=취소,DoNothing,0\n';

// 목록의 첫 행/일회 캐시 유지 표식은 한 renderer 수명에만 존재한다. 세션/저장은 별도 편집 장치가 맡는다.
// mapWindow(app, 행)를 주면 메인 메뉴의 Edit 목록을 그 전용 창으로 연다. 멀티플레이 저장 요새 목록과 미션 안에서 대본이 여는 목록은 원래 안내 창을 쓴다. (2027-01-01 EL-MAPLIST-1)
export function createEditorCatalogExtensions(host, { mapWindow = null } = {}) {
    if (typeof host?.editorCatalog?.list !== 'function') return {};
    let first = 0, keepCache = false, fortMode = false; // 현재 목록이 고른 원문 Fort0/Edit2만 같은 렌더러 수명에 보유한다.
    // 로딩 중의 중복 Edit 요청은 같은 작업을 빌리며 새 이관/목록을 끼워 넣지 않는다.
    let opening = null;
    // 사용자 캠페인의 등록 객체는 같은 게임 데이터 수명 동안만 재사용한다.
    let campaignData = null, campaignHooks = null;
    // 현재 언어/필터는 요청 시작 때 읽고 이관 뒤 같은 값으로 목록 캐시를 사용한다.
    // 일반 Fort의 사용자 이름은 같은 실제64BYTE 버퍼이며 편집 목록의 기존 설정 조회는 유지한다.
    const userName = (app) => { if (!fortMode) return String(app._gameData.get('handle') ?? ''); const bytes=app._clientSubscriber?.handle(); if (!(bytes instanceof Uint8Array)) throw new Error('일반 Fort 목록의 실제 사용자 이름 미연결'); const end=bytes.indexOf(0); return String.fromCharCode(...bytes.subarray(0,end<0?bytes.length:end)); };
    const request = (app, refresh) => ({ refresh, includeMissions: Number(app._gameData.get('mayEditMissions') ?? 0) !== 0, userName: userName(app), corruptFormat: app._resources.translate('%s (~rCORRUPT~.)'), ...(fortMode ? {listMode: 0, current: app._clientFort.current()} : {}) });
    // 로딩창을 거친 열기 작업 하나를 보유한다. 실패는 진단으로 남기고 거짓을 돌려주며 끝나면 다음 요청을 받는다.
    const hold = (app, task) => { opening = task.catch((error) => { reportGameError('editor-import', error, { language: app._gameData?.language }); return false; }).finally(() => { opening = null; }); return opening; };
    // 새 진입은 다시 열거하고 스크롤 명령은 같은 캐시를 소비한다.
    const open = (app, fresh, multiplayer = false) => {
        if (opening) return opening;
        fortMode = Boolean(multiplayer); const target = fortMode ? 'LoadMultiplayer' : 'LoadEditable';
        if (app._clientFort) { app._clientFort.selectionMode().value = fortMode ? 0 : 2; if (fortMode) { app._clientFort.fileSpec().selectFort(); app._clientFort.selectFileSpec(); } }
        const present = (refresh) => { // 목록을 한 번 읽어 알맞은 창으로 보인다. refresh가 거짓이면 방금 가져온 목록을 다시 쓴다.
            if (!mapWindow || fortMode || app._campaignWorld) { keepCache = !refresh; return app._openTell(target); }
            const { rows } = host.editorCatalog.list(request(app, refresh)); if (app._clientFort) { app._clientFort.fileSpec().selectFort(); app._clientFort.selectFileSpec(); } return mapWindow(app, rows);
        };
        if (fresh) {
            first = 0; keepCache = false;
            if (typeof host.editorCatalog.needsImport === 'function' && host.editorCatalog.needsImport()) {
                return hold(app, runEditorImport(app, host, request(app, true)).then(() => present(false)));
            }
            // 이관이 끝난 뒤에도 Edit 목록은 모든 지도를 다시 읽는 동안 화면이 멈추므로 안내를 먼저 그린다. 멀티플레이 저장 게임 목록은 해당하지 않는다.
            if (!fortMode && typeof host.editorCatalog.needsImport === 'function') return hold(app, runWithMenuLoading(app, () => present(true)));
            return present(true);
        }
        return app._openTell(target);
    };
    return {
        'editor.openList': (app) => open(app, true),
        'multiplayer.openFortList': (app) => open(app, true, true),
        'editor.readMode': () => fortMode ? 0 : 2,
        'presentation.editor': (body, target, language) => {
            if (target.toLowerCase() === 'leaveeditmode' && language === 'korean') return LEAVE_EDITOR;
            if (target.toLowerCase() !== 'loadeditable' || language === 'english') return body;
            const [title, text, create, cancel] = COPY[language] ?? COPY.english;
            return `<h2>{H2}${title}</h2>\n<p>{Text}\n${text}\n$Menu=*SOLOLIST*,DoNothing,0\n$Button=${create},tell,LOADLOADFORT\n$Button=${cancel},Tell,Blank\n`;
        },
        'editor.tellHooks': (app, target) => {
            const section = target.toLowerCase();
            if ((section === 'ucampaign' || section === 'offical6.overview') && typeof host.editorCatalog.userCampaigns === 'function') {
                if (campaignData !== app._gameData) { campaignData = app._gameData; campaignHooks = createUserCampaignTellHooks(campaignData, language => host.editorCatalog.userCampaigns(language)); }
                return section === 'ucampaign' ? { expandMenu: campaignHooks.expandMenu } : { inlineList: campaignHooks.inlineList };
            }
            const multiplayer = section === 'loadmultiplayer';
            if (!multiplayer && section !== 'loadeditable') return {}; fortMode = multiplayer;
            const scrolling = keepCache; // 이번 Tell의 갱신 정책을 일회 표식 소비 전에 보존한다.
            return {
                createMenu: (input) => new MenuColumns(input),
                expandSpecialMenu: (label) => {
                    if (label.toLowerCase() !== (multiplayer ? '*fortlist*' : '*sololist*')) return null;
                    const items = [], menuCount = { value: 0 }, words = COPY[app._gameData.language] ?? COPY.english;
                    let rows = []; // 현재 표시 행 사본이며 호스트 캐시의 소유권을 갖지 않는다.
                    appendTellMapMenus(label, menuCount, {
                        beginVertical: () => { if (menuCount.value) items.push({ kind: 'column' }); },
                        takeKeepCache: () => { const saved = keepCache; keepCache = false; return saved; },
                        invalidate: () => {}, reuseCache: () => {}, selectFileSpec: (solo) => { if (app._clientFort) { if (solo) app._clientFort.fileSpec().selectSolo(); else app._clientFort.fileSpec().selectFort(); app._clientFort.selectFileSpec(); } },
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
            if (name === 'tell' && String(command.argument).toLowerCase() === 'loadeditable') { open(app, true, fortMode); return true; } // 신규 이름의 인라인 목록 복귀는 기존 Fort0/Edit2 선택을 유지한다.
            if (name === 'askeditfort') { open(app, true); return true; }
            if (name !== 'scrollmaplist') return false;
            first = Math.max(0, first + (Number.parseInt(command.argument, 10) | 0)); keepCache = true; open(app, false, fortMode); return true;
        },
    };
}
