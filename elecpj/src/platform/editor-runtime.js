// 실제 Edit 목록/ReadFort와 같은 앱의 Native State Poll을 연결한다. 파일 장치는 첫 선택 때만 만든다.
import { createEditorCatalogExtensions } from './editor-catalog.js';
import { createEditorFiles } from './editor-files.js';
import { NetstormEditorMaps } from '../../../webpj/www/editor/netstorm-editor-maps.js'; // 편집 화면·이름 창·사용자 캠페인이 함께 쓰는 nsmap 저장소다. (2026-12-31 EL-NSMAP-2)
import { dispatchClientMetaCommand, openClientMetaDescription } from '../network/client-meta-command.js'; // 메타 항해/영역 명령의 현재 Client 분배다.
import { ScriptStringRing } from '../../../webpj/www/ui/script-command.js'; // 신규 이름과 일반 목록이 같은 원문80칸 문자열을 빌린다.
import { NetstormEditorState } from '../editor/netstorm-editor-state.js';
import { NetstormEditorNameUi } from '../../../webpj/www/editor/netstorm-editor-name-ui.js';
import { NetstormMapListUi } from '../editor/netstorm-map-list-ui.js'; // 메인 메뉴 Edit의 맵 목록 창이다. (2027-01-01 EL-MAPLIST-1)
import { NativeGeneralGameMenus } from '../editor/general-game-menus.js'; // 비미션 Players의 현재 Client 장치다.
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { MULTIPLAYER_CONNECT } from '../editor/netstorm-multiplayer-fort-ui.js'; // 같은 일반 Connect 입력의 선택된0/뗌만 맡는다.
import { READ_FORT } from '../../../webpj/www/editor/fort-selection.js'; // 일반 Fort도 기존 원문 ReadFort 번호/문자열 고리를 사용한다.
import { STATE_RECONNECT, FORCE_SERVER_DEATH } from '../network/battle-reconnect-input.js';
import { technicalHelpInput } from './technical-help.js';
import { SACRIFICE_CHOICES, sacrificeMenuItems } from './sacrifice-menu.js';
import { HtmlPageInput } from '../editor/html-page-input.js'; // 서버 페이지의 $Input 입력 모달이다. (2026-12-25 E3019)
import { gameMenuScriptCode } from '../../../webpj/www/core/game-menu-commands.js';
import { createMissionScriptCommands, userMissionSource } from './mission-script-commands.js'; // 사용자 제작 미션의 본문 명령이다. (2026-12-25 E3020)
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { createScreenCapture } from './screen-capture.js';
import { CAPTURE_COMMAND } from '../../../webpj/www/core/game-menu-commands.js';
import { CREATE_HELP_LIST_COMMAND } from '../../../webpj/www/core/game-menu-commands.js';
import { generatePieceList, pieceListInput, openPieceList } from './piece-list-command.js'; // 원문 개발자 목록 명령의 실제 파일/Help 부모다.
import { createSoloEditorRuntime, SET_ALL_BRIDGE, SET_BRIDGE_CRACKED, SET_BRIDGE_NORMAL, SET_BRIDGE_HARD } from '../../../webpj/www/editor/solo-editor-runtime.js'; // LAN 없이도 쓰는 편집 연결이다. (2027-01-01 E3088 WB-CMAP-1)
export { SET_ALL_BRIDGE, SET_BRIDGE_CRACKED, SET_BRIDGE_NORMAL, SET_BRIDGE_HARD };

// 메타 상태에서만 소비하는 항해·영역 요청 명령이다(NativeMetaSail·NativeMetaZoneInput, E2770).
// 9b(Player 정보)는 cpppj에도 소비자가 없어 Guide/Gump 전달 뒤 버린다(E2772).
const META_COMMANDS = new Set([0x0200006b, 0x0200006c, 0x020000e3, 0x020000fe, 0x020000e8, 0x0200009b, 0x020000a4, 0x020000c6, 0x020000f3,
    // NSInfo 메뉴의 추방·정렬·설정·제외·복원 명령은 Gump 전달만으로 현재 정보창 노드가 소비한다(ClientLanNsInfoGlobals, 2026-12-18 E2779).
    0x020000ba, 0x0200012d, 0x0200012e, 0x020000bb, 0x020000bc]);
// 메타 Tell 단추의 원본 명령 이름이다. 선택한 숫자 인자를 두 인자에 같게 싣는다(cpppj QueueScriptCommand, 2026-12-18 E2775).
const META_TELL_NAMES = new Set(['chalsailpos', 'chalsailjoinbattle', 'chalforcejoinbattle', 'chaljoinbattlenowarning', 'decendtochallevel', 'metarefresh']);

// 목록만 제공하는 호스트는 기존 목록 기능을 유지한다. 실제 파일/저장 장치가 있는 호스트만 편집 진입을 제공한다.
export function createEditorExtensions(host) {
    const complete = typeof host?.editorFiles?.root === 'function' && typeof host?.savedState?.path === 'function', catalog = createEditorCatalogExtensions(host, complete ? { mapWindow: (app, rows) => state(app).mapList.show(rows) } : {});
    if (!complete) return catalog;
    const missionCommands = createMissionScriptCommands(); // 앱별 대본 명령 예약 목록이다. (2026-12-25 E3020)
    const capture = createScreenCapture(); // 앱별 WebM 녹화 수명이다. 편집 장치를 만들지 않아도 동작한다.
    const mapStores = new WeakMap(), maps = (app) => { let current = mapStores.get(app); if (!current) { current = new NetstormEditorMaps(app, createEditorFiles(host)); mapStores.set(app, current); } return current; }; // 앱별 맵 저장소다. 편집을 연 적이 없어도 사용자 캠페인이 쓴다. (2026-12-31 EL-NSMAP-2)
    // 앱의 편집 상태·맵 목록 창·이름 창을 한 번 만든다. 편집 연결이 첫 명령에서 부른다.
    const createState = (app) => {
        const store = maps(app), files = store.files, strings=new ScriptStringRing(), native = new NetstormEditorState(app, files, host.savedState, {fortSelectionStrings:strings,maps:store});
        const mapList = new NetstormMapListUi(app, { open: (name) => { // 상태를 바꾸기 전에 열 수 있는지 본다. 열 수 없으면 목록 위에 이유를 보인다.
            try { store.store.check(name); } catch (error) { return { opened: false, notice: store.noticeBody(store.errorText(name, error)) }; }
            return { opened: native.request(name), notice: null };
        } });
        return { state: native, mapList, nameUi: new NetstormEditorNameUi(app, files, (name) => { if (catalog['editor.readMode']?.() === 0) return native.requestMultiplayer(name); const opened = native.request(name); if (opened) mapList.close(); return opened; }, { strings, header: () => native.fortNameHeader(), setName: (name) => native.saveAs(name), taken: (path) => store.store.takenPath(path), closed: () => { if (app._clientGameplay?.world.editor) native.flushMapNotice(); } }) };
    };
    // 서버·관리자 페이지의 $Input 모달이다. 요청한 앱에만 만든다. (2026-12-25 E3019)
    const pageInputs = new WeakMap(), pageInput = app => { let input = pageInputs.get(app); if (!input) { input = new HtmlPageInput(app); pageInputs.set(app, input); } return input; };
    // 목록 훅에 HTML $Zsend를 더한다. 창 파서의 유니코드 인자를 표시 부호화해 현재 Client에 넘긴다. (2026-12-18 WB04-E2800)
    const tellHooks = (app, target) => ({ ...(catalog['editor.tellHooks']?.(app, target) ?? {}),
        ...(target.toLowerCase().startsWith('sacrificemenu') ? { expandSpecialMenu: (label, _command, argument) => sacrificeMenuItems(app, label, argument) } : {}),
        input: (title, mode, continuation) => pageInput(app).queue(title, mode, continuation), // $Input은 다음 입력 프레임에 한 줄 입력 모달로 연다. (2026-12-25 E3019)
        zsend: (...fields) => app.platform.extensions.invoke('network.client', () => null, app)?.sendHtmlZsend(...fields.map(value => displayTextCodec.encode(value))) });
    // 서버가 보낸 시스템 페이지(41h 뉴스 경로)를 원문처럼 HTML 창으로 연다. 본문은 표시 BYTE 문자열이다. (2026-12-18 WB04-E2800)
    const serverPage = (app, text) => app._openTell('ServerPage', { serverBody: displayTextCodec.decode(Uint8Array.from(text, character => character.charCodeAt(0))) });
    // 편집 연결에 끼우는 호스트 기능이다. 묻는 순서는 solo-editor-runtime.js가 정한다. (2027-01-01 E3088 WB-CMAP-1)
    const solo = createSoloEditorRuntime({ createState, host: {
        beforeDispose: (app) => { pageInputs.get(app)?.close(); capture.dispose(app)?.catch?.(error => console.error('녹화 반납 실패:', error)); },
        disposeParts: (current) => current.mapList.close(),
        afterDispose: (app) => { mapStores.delete(app); },
        // 목록, 희생 보상, 사용자 미션, 녹화, LAN과 메타의 명령이다.
        command: (app, command, name) => {
            if (catalog['editor.command']?.(app, command)) return true;
            if (gameMenuScriptCode(command.name) === CREATE_HELP_LIST_COMMAND) { app._clientInputQueue.pushCommand(CREATE_HELP_LIST_COMMAND, 0, 0); return true; } // 원문 이름표/첫NUL 규칙으로 같은 일반 큐에 보낸다.
            // 희생 보상 창의 기술·업그레이드·스톰 파워 선택(시간이 지난 자동 선택 포함)을 현재 전투 Session의 서버 요청으로 보낸다. (2026-12-25 E3018)
            if (SACRIFICE_CHOICES.has(name)) { const session = app._campaignWorld?.session(); if (!session || app._clientGameplay.world.missionPost) return false; session.dispatchRitualChoice({ code: gameMenuScriptCode(name), x: 0, y: Number.parseInt(command.argument, 10) >>> 0 }); return true; }
            if (missionCommands.queue(app, command)) return true; // 사용자 제작 미션의 AddRandom·DestroyAt·GetTechnology 등이다. (2026-12-25 E3020)
            if (name === 'openpiecelist') { void openPieceList(app, host); return true; }
            // Capture 단추/태그는 원문 CaptureInput 순서로 녹화를 끝내거나 시작한다(2026-12-18 E2803).
            if (name === 'capture') { capture.command(app, Number.parseInt(command.argument, 10)); return true; }
            // 진행 창 Cancel(LeaveBattle)은 일반 Fort·메타 World(메타 접속 중 등)에서 원문 입력 큐로 보내 일반 이탈 부모가 처리한다(2026-12-23 E2968 EL-9-36). 그 밖은 공유 경로(단독 미션 이탈)로 넘긴다.
            if (name === 'leavebattle' && (app._surfaceStorage?.ownerMode.fort || app._surfaceStorage?.ownerMode.challenge) && !app._surfaceStorage.ownerMode.battle && state(app).state.queueGeneralLeave(command.argument)) return true;
            // 원문 GoMultiplayer(전투 결과 BattleOver1~6의 Continue)도 Connect와 같은 0x020000c4다(원본 PE 전역 VA0x542a04). cpppj CP1551처럼 인자1이 LAN 선택으로 간다. (2026-12-24 E2993, EL-CP1551-1)
            if(name==='connect'||name==='gomultiplayer'){state(app).state.queueMultiplayerConnect(command.argument);return true;} // 비숫자 인자도 원문 parser의 문자열 토큰으로 보존한다.
            if (name === 'statereconnect' || name === 'forceserverdeath') { app._clientInputQueue.pushCommand(name === 'statereconnect' ? STATE_RECONNECT : FORCE_SERVER_DEATH, 0, 0); return true; } // 시작 질문 Yes도 같은 입력 큐/일반 부모에 보낸다.
            if (META_TELL_NAMES.has(name) && app._surfaceStorage?.ownerMode.challenge) { const value = Number.parseInt(String(command.argument ?? '').trim(), 10) | 0; app._clientInputQueue.pushCommand(gameMenuScriptCode(name), value, value); return true; }
            // RequestMenu·RefreshPlayers는 입력 큐의 문자열 토큰 대신 같은 인자를 바로 현재 메타 owner에 넘긴다(cpppj 011c/011e, 2026-12-18 E2780).
            if ((name === 'requestmenu' || name === 'refreshplayers') && app._surfaceStorage?.ownerMode.challenge) { const network = app.platform.extensions.invoke('network.client', () => { throw new Error('메타 대화 명령의 현재 Client 미준비'); }, app); if (name === 'requestmenu') network.requestMetaMenu(String(command.argument ?? '')); else network.refreshMetaPlayers(); return true; }
            return false;
        },
        readFort: (app, name) => { if (catalog['editor.readMode']?.() !== 0) return false; state(app).state.queueMultiplayerRead(name); return true; }, // 멀티플레이 저장 요새 목록에서 고른 이름이다.
        dialogBeforeName: (current) => current?.state.multiplayerInputToken() ?? 0,
        dialogAfterName: (app, current) => current?.mapList.current() || pageInputs.get(app)?.current() || 0,
        frameFirst: (app) => {
            missionCommands.run(app); // 대본이 예약한 명령을 미션 World의 입력 단계 처음에 실행한다. (2026-12-25 E3020)
            const open = current(app); if (open?.state.pendingConnectionWork()) return true; // listener/내부 접속 대기 중 큐를 보존한다.
            return open?.state.lanWaitingInput() ?? false; // 대기 중에는 아직 World 입력기를 공개하지 않는다.
        },
        busy: (current) => Boolean(current?.state.pendingConnectionWork()),
        menuCodes: [CREATE_HELP_LIST_COMMAND, STATE_RECONNECT, FORCE_SERVER_DEATH],
        menuEvent: (app, event, code) => { if (code === CREATE_HELP_LIST_COMMAND) pieceListInput(app, event, () => generatePieceList(app, host))(); else state(app).state.generalBattleCommand(event)(); },
        frameBeforeName: (app) => pageInputs.get(app)?.frame() ?? false,
        frameAfterName: (app) => (current(app)?.mapList.frame() ?? false) || (current(app)?.state.multiplayerFrame() ?? false),
        inputFirst: (app, event, code) => {
            const pieceList = pieceListInput(app, event, () => generatePieceList(app, host)); if (pieceList) return pieceList;
            // 큐로 들어온 Capture 사건은 Guide/Gump 뒤 누름만 처리한다.
            if (code === CAPTURE_COMMAND) return () => { if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y) || (event.code & InputCode.release)) return; capture.command(app, event.y); };
            const help = technicalHelpInput(app, event); if (help) return help;
            return null;
        },
        input: (app, event, code) => {
            const battle = ([STATE_RECONNECT, FORCE_SERVER_DEATH].includes(code) ? state(app) : current(app))?.state.generalBattleCommand(event); if (battle) return battle; // 실제 일반 이탈/강제 시작은 같은 Guide/Gump 뒤 Native 부모에 맡긴다.
            if(code===MULTIPLAYER_CONNECT)return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;state(app).state.multiplayerEvent(event);}; // 일반 Connect와 LAN1~6 모두 Guide/Gump 뒤 같은 실제 큐에서 소비한다.
            // 메타 항해(6b/6c/e3/fe)·영역 요청(e8)은 원문 UberGump처럼 Guide/Gump 뒤 현재 메타 Client가 소비한다. (2026-12-18 E2770)
            if(app._surfaceStorage?.ownerMode.challenge&&META_COMMANDS.has(code))return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;const network=app.platform.extensions.invoke('network.client',()=>{throw new Error('메타 명령의 현재 Client 미준비');},app);if(code===0x020000f3){if(!((event.code>>>0)&0x80000000))openClientMetaDescription(app,network,state(app).nameUi,event.y>>>0);return;}dispatchClientMetaCommand(app,network.client(),event,network);};
            if(code===0x020000b9)return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;state(app).state.multiplayerEvent(event);}; // 원문 큐 머리의 이름 요청도 Guide/Gump 뒤에서만 연다.
            // 원본 개발자 JoinTestBattle(0x0200002b, PE542ce0→5427a4)이다. Guide/Gump 뒤 실제 선행 저장·이름 관문·1bh·현재 Source 선택을 잇는다. Run의 실제 State 부모는 EL-9d다. (2026-12-09 WB04-E1856)
            if(code===0x0200002b)return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;return state(app).state.joinTestBattleInput(event);};
            // 원본 ViewMeta(0x02000013, PE542c20)다. Guide/Gump 뒤 실제 서버 목록 검증·잘못된 서버 안내·지역 Descend를 잇는다. Descend의 실제 메타 부모는 EL-9d다. (2026-12-09 WB04-E1856)
            if(code===0x02000013)return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;return state(app).state.viewMetaInput(event);};
            if(code===READ_FORT&&catalog['editor.readMode']?.()===0&&!current(app)?.nameUi.current())return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;state(app).state.multiplayerEvent(event);};
            return null;
        },
        menuParents: (app, hooks) => app._clientGameplay.world.missionPost ? null : new NativeGeneralGameMenus(app, hooks),
        ownsState: (next) => next === 6, // 일반 요새(State6)다.
    } }), { state, current } = solo;
    return { ...catalog, ...solo.entries, 'editor.tellHooks': tellHooks, 'presentation.serverPage': serverPage,
        'client.awaitCallbacks': app => current(app)?.state.pendingConnectionWork(), // 실제 State15 OS 완료도 Client 반납 전에 기다린다.
        'input.suspended': app => Boolean(current(app)?.state.pendingConnectionWork()), // 새 입력은 미완료 상태를 앞질러 실행하지 않는다.
        // 일반 메타 실패의 실제 next3을 기존 메뉴/Fort 준비 부모가 한 번 소비한다. 미선택 때 파일 owner를 만들지 않는다.
        'state.pollMainMenu': (app) => {
            const current=state(app);if(current.error)throw current.error;
            if(!app._clientSoundPlayer){current.audioTask??=app._prepareCampaignAudio().catch((error)=>{current.error=error;});return true;} // 실제 음향 준비 동안 원래 next3과 현재 State를 보존한다.
            return current.state.pollMainMenu();
        },
        // 일반 Fort State6도 실제 음향 준비 동안 같은 next를 유지하고 파일/World를 앞당겨 설치하지 않는다.
        'state.pollMultiplayerFort': (app) => { const current=state(app);if(current.error)throw current.error;if(!app._clientSoundPlayer){current.audioTask??=app._prepareCampaignAudio().catch((error)=>{current.error=error;});return true;}return current.state.pollMultiplayerFort(); },
        // 실제 입력 부모가 예약할 pending/next6이며 메뉴 callback에서 World를 만들지 않는다.
        'multiplayer.openInput':(app,server)=>state(app).state.multiplayerInput(Boolean(server)), // 실제 옵션 서버 선택의 동기 HTML 입력 공장이다.
        'multiplayer.connect':(app)=>state(app).state.queueMultiplayerConnect(0), // 실제 메인 버튼 caller가 사용할 원문0 예약이며 World는 다음 Poll까지 보존한다.
        'multiplayer.requestFort': (app,name) => state(app).state.requestMultiplayer(name),
        // 자연 메타 상태19의 실제 World 준비는 같은 장기 Native owner가 수행한다.
        'multiplayer.installMetaState': (app, network, request) => state(app).state.installMetaState(network, request),
        // State7 전투 부모가 현재 일반 Fort의 실제 캡처/정리 앞단만 소비한다. 이 호출은 World/로그인을 만들지 않는다.
        'battle.prepareLanPrefix':(app,request,source)=>state(app).state.prepareLanBattlePrefix(request,source),
        // 메뉴 Poll과 같은 실제 비동기 State7/8 준비 API다. Ready 뒤 입력/HUD는 별도 완료 위치에서 공개한다.
        'battle.startLan':(app,request)=>state(app).state.startLanBattle(request),
        'battle.startNative':(app,source)=>state(app).state.startNativeBattle(source),
        'battle.currentSource':app=>state(app).state.currentNativeBattleSource(),
        // 공통 큐에서 꺼낸 거절만 같은 실제 메뉴/World 정리와 Html 안내로 표시한다.
        'battle.showRecoveryFailure':(app,reason)=>state(app).state.showRecoveryFailure(reason), // reason이 있으면 MOD 입장 거절(ModLanAdmissionFailed) 원인이다. (2026-12-23 E2976)
        // 완료 때문에 새 Native owner를 만들지 않으며 같은 일반 Ready만 실제 입력/HUD에 공개한다.
        'battle.finishConnection': app => current(app)?.state.finishLanConnection() ?? false,
        // 원본 00439b39: Kernel 뒤/시간 안내 앞의 전투 주기 재접속 저장이다. 전투 World에서만 실제 Session/Login 주기 저장을 예약한다. (2026-12-09 WB04-E1857)
        'battle.pollReconnectSave': app => current(app)?.state.pollBattleReconnectSave() ?? false,
        // 같은 실제 장기 State의 포획 기한/승패 대기 프레임을 주기 저장 뒤 갱신한다.
        'battle.pollCompletion': app => current(app)?.state.pollBattleCompletion() ?? false,
        // 같은 입력 뒤의 실제 LAN World만 감시한다. 조회 때문에 편집/파일 owner를 새로 만들지 않는다.
        'battle.pollConnectionHealth': app => current(app)?.state.pollLanConnectionHealth() ?? false,
        // 실제 일반 대기의 Gump 기한은 공통 프레임의 원래 Idle 위치에서만 처리한다.
        'battle.idleWaiting': app => current(app)?.state.lanWaitingIdle() ?? false,
        // 메타의 World Session은 전투처럼 설치(loaded)되지 않으므로 채팅은 현재 메타 연결표로 바로 보낸다(cpppj ConnectionGlobals()->SendMutable, 2026-12-18 E2777).
        'chat.send': (app, target, bytes) => {
            if (!app._surfaceStorage?.ownerMode.challenge) return false;
            const client = app.platform.extensions.invoke('network.client', () => { throw new Error('메타 채팅의 현재 Client 미준비'); }, app).client();
            client.connectionGlobals().sendMutable(target, bytes, client.playerRecords().records()); return true;
        },
        // 공식 목록 밖의 미션(사용자 제작 캠페인)은 설치·사용자 폴더의 대본과 섬 파일로 시작한다. (2026-12-25 E3020)
        'campaign.missionSource': (app, name) => maps(app).missionSource(name, (path) => host.editorFiles.peek(path), (read) => userMissionSource(app, read, name)), // 같은 이름의 nsmap이 있으면 지도와 대본을 그 파일에서 읽는다. 미션을 시작하기만 해서는 사용자 폴더에 파일을 복사하지 않는다. (2026-12-31 EL-NSMAP-2)
        // cpppj ClientMetaPointerInput의 빈 바다 우클릭 조건(참가 확인·전투 미참가)을 길게 누르기 대상에 쓴다(EL-LPRC-2-01, E2771).
        'input.metaSailMenu': app => {
            const game=app._clientGameplay,player=game?.player;if(!app._surfaceStorage?.ownerMode.challenge||!player?.playerKnown)return false;
            const cs=app.platform.extensions.invoke('network.client',()=>null,app)?.client().challengeGlobals();if(!cs?.current)return false;
            const record=cs.participant(player.battleOwner);return !new DataView(record.buffer,record.byteOffset,record.byteLength).getUint32(0xa4,true);
        },
    };
}
