// 실제 Edit 목록/ReadFort와 같은 앱의 Native State Poll을 연결한다. 파일 장치는 첫 선택 때만 만든다.
import { createEditorCatalogExtensions } from './editor-catalog.js';
import { createEditorFiles } from './editor-files.js';
import { NetstormEditorMaps } from '../editor/netstorm-editor-maps.js'; // 편집 화면·이름 창·사용자 캠페인이 함께 쓰는 nsmap 저장소다. (2026-12-31 EL-NSMAP-2)
import { dispatchClientMetaCommand, openClientMetaDescription } from '../network/client-meta-command.js'; // 메타 항해/영역 명령의 현재 Client 분배다.
import { ScriptStringRing } from '../../../webpj/www/ui/script-command.js'; // 신규 이름과 일반 목록이 같은 원문80칸 문자열을 빌린다.
import { NetstormEditorState } from '../editor/netstorm-editor-state.js';
import { NetstormEditorNameUi } from '../editor/netstorm-editor-name-ui.js';
import { NetstormMapListUi } from '../editor/netstorm-map-list-ui.js'; // 메인 메뉴 Edit의 맵 목록 창이다. (2027-01-01 EL-MAPLIST-1)
import { EditorGameMenus, EditorTestBattleGameMenus } from '../editor/editor-game-menus.js';
import { NativeGeneralGameMenus } from '../editor/general-game-menus.js'; // 비미션 Players의 현재 Client 장치다.
import { SAVE_GO_MAIN } from '../editor/editor-save-go-main.js';
import { DELETE_SAVED_STATE, dispatchSavedStateDelete } from '../editor/saved-state-delete-command.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { dispatchObjectOwner, SET_OBJECT_OWNER_COMMAND } from '../../../webpj/www/core/object-owner-commands.js';
import { ADD_ISLAND_COMMAND, dispatchEditorIslandDialog } from '../editor/editor-island-dialog.js';
import { EDITOR_TEST_BATTLE } from '../editor/editor-test-battle.js';
import { EditorScenarioCommand, isEditorScenarioCommand } from '../editor/editor-scenario-controller.js';
import { prepareScenarioFonts } from '../editor/scenario-fonts.js';
import { MULTIPLAYER_CONNECT } from '../editor/netstorm-multiplayer-fort-ui.js'; // 같은 일반 Connect 입력의 선택된0/뗌만 맡는다.
import { READ_FORT } from '../editor/fort-selection.js'; // 일반 Fort도 기존 원문 ReadFort 번호/문자열 고리를 사용한다.
import { STATE_RECONNECT, FORCE_SERVER_DEATH } from '../network/battle-reconnect-input.js';
import { netstormNativeTitle } from '../editor/netstorm-native-title.js';
import { nativeMainMenuActivityNow } from '../editor/native-main-menu-activity.js'; // 실제 메인 부모만 생성과 같은 벽시계로 Idle한다.
import { editorIceDeleteInput } from '../editor/ice-tower-delete-input.js';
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

// 원본 일반 입력의 전체 다리 품질 명령이다. y의 DWORD0/1/2는 Cracked/Normal/Hard다.
// 메타 상태에서만 소비하는 항해·영역 요청 명령이다(NativeMetaSail·NativeMetaZoneInput, E2770).
// 9b(Player 정보)는 cpppj에도 소비자가 없어 Guide/Gump 전달 뒤 버린다(E2772).
const META_COMMANDS = new Set([0x0200006b, 0x0200006c, 0x020000e3, 0x020000fe, 0x020000e8, 0x0200009b, 0x020000a4, 0x020000c6, 0x020000f3,
    // NSInfo 메뉴의 추방·정렬·설정·제외·복원 명령은 Gump 전달만으로 현재 정보창 노드가 소비한다(ClientLanNsInfoGlobals, 2026-12-18 E2779).
    0x020000ba, 0x0200012d, 0x0200012e, 0x020000bb, 0x020000bc]);
// 메타 Tell 단추의 원본 명령 이름이다. 선택한 숫자 인자를 두 인자에 같게 싣는다(cpppj QueueScriptCommand, 2026-12-18 E2775).
const META_TELL_NAMES = new Set(['chalsailpos', 'chalsailjoinbattle', 'chalforcejoinbattle', 'chaljoinbattlenowarning', 'decendtochallevel', 'metarefresh']);
export const SET_ALL_BRIDGE = 0x020000d6;
// 원문 개별 Cracked/Normal/Hard 세 명령은 연속 ID이며 y는 메뉴가 보관한 SID다.
export const SET_BRIDGE_CRACKED = 0x02000125, SET_BRIDGE_NORMAL = 0x02000126, SET_BRIDGE_HARD = 0x02000127;

// 목록만 제공하는 호스트는 기존 목록 기능을 유지한다. 실제 파일/저장 장치가 있는 호스트만 편집 진입을 제공한다.
export function createEditorExtensions(host) {
    const complete = typeof host?.editorFiles?.root === 'function' && typeof host?.savedState?.path === 'function', catalog = createEditorCatalogExtensions(host, complete ? { mapWindow: (app, rows) => state(app).mapList.show(rows) } : {});
    if (!complete) return catalog;
    const states = new WeakMap(); // 앱별 장기 Native owner이며 별도 전역 World/Player를 만들지 않는다.
    const missionCommands = createMissionScriptCommands(); // 앱별 대본 명령 예약 목록이다. (2026-12-25 E3020)
    const capture = createScreenCapture(); // 앱별 WebM 녹화 수명이다. 편집 장치를 만들지 않아도 동작한다.
    const mapStores = new WeakMap(), maps = (app) => { let current = mapStores.get(app); if (!current) { current = new NetstormEditorMaps(app, createEditorFiles(host)); mapStores.set(app, current); } return current; }; // 앱별 맵 저장소다. 편집을 연 적이 없어도 사용자 캠페인이 쓴다. (2026-12-31 EL-NSMAP-2)
    // 첫 실제 파일/편집 명령까지 root/카탈로그/State 분배기를 만들지 않는다.
    const state = (app) => {
        let current = states.get(app);
        if (!current) {
            const store = maps(app), files = store.files, strings=new ScriptStringRing(), native = new NetstormEditorState(app, files, host.savedState, {fortSelectionStrings:strings,maps:store});
            const mapList = new NetstormMapListUi(app, { open: (name) => { // 상태를 바꾸기 전에 열 수 있는지 본다. 열 수 없으면 목록 위에 이유를 보인다.
                try { store.store.check(name); } catch (error) { return { opened: false, notice: store.noticeBody(store.errorText(name, error)) }; }
                return { opened: native.request(name), notice: null };
            } });
            current = { state: native, mapList, nameUi: new NetstormEditorNameUi(app, files, (name) => { if (catalog['editor.readMode']?.() === 0) return native.requestMultiplayer(name); const opened = native.request(name); if (opened) mapList.close(); return opened; }, { strings, header: () => native.fortNameHeader(), setName: (name) => native.saveAs(name), taken: (path) => store.store.takenPath(path), closed: () => { if (app._clientGameplay?.world.editor) native.flushMapNotice(); } }), audioTask: null, error: null }; states.set(app, current);
        }
        return current;
    };
    // 최종 Client 종료에서만 기존 소비자를 조회한다. 정리 때문에 새 파일/State를 생성하지 않는다.
    const assertCanDispose = (app) => { const current=states.get(app);current?.state.assertCanDispose();current?.nameUi.assertCanDispose(); };
    // 같은 Root의 모달과 실제 편집 World를 반납한 뒤에만 이전 Client 참조를 장부에서 제거한다.
    const dispose = (app) => { pageInputs.get(app)?.close(); capture.dispose(app)?.catch?.(error => console.error('녹화 반납 실패:', error));const current=states.get(app);if(!current)return;assertCanDispose(app);current.nameUi.close();current.mapList.close();current.state.dispose();states.delete(app);mapStores.delete(app); };
    // 뗌은 Native 파일 owner를 만들기 전 소비하며 누름일 때만 실제 장치를 선택한다.
    const deleteCommand = (app, event) => dispatchSavedStateDelete(event, () => state(app).state.deleteSavedState());
    // release/미허용 모드/선택0은 파일·World owner를 만들지 않는다. 선택된 가상 변경만 실제 편집 Session을 요구한다.
    const objectOwnerCommand = (app, event) => dispatchObjectOwner(event, app._clientKencloud.worldRedraw(), {
        editor: () => app._clientGameplay.world.editor, missionPost: () => app._clientGameplay.world.missionPost, selected: () => app._clientGameplay.selection.selected,
        owner: (sid, target) => {
            if (!app._clientGameplay.world.editor) throw new Error('일반 미션 후처리의 실제 owner 변경 Session 미연결');
            state(app).state.setObjectOwner(sid, target);
        }, follow: (sid) => state(app).state.followObjectOwner(sid),
    });
    // 서버·관리자 페이지의 $Input 모달이다. 요청한 앱에만 만든다. (2026-12-25 E3019)
    const pageInputs = new WeakMap(), pageInput = app => { let input = pageInputs.get(app); if (!input) { input = new HtmlPageInput(app); pageInputs.set(app, input); } return input; };
    // 목록 훅에 HTML $Zsend를 더한다. 창 파서의 유니코드 인자를 표시 부호화해 현재 Client에 넘긴다. (2026-12-18 WB04-E2800)
    const tellHooks = (app, target) => ({ ...(catalog['editor.tellHooks']?.(app, target) ?? {}),
        ...(target.toLowerCase().startsWith('sacrificemenu') ? { expandSpecialMenu: (label, _command, argument) => sacrificeMenuItems(app, label, argument) } : {}),
        input: (title, mode, continuation) => pageInput(app).queue(title, mode, continuation), // $Input은 다음 입력 프레임에 한 줄 입력 모달로 연다. (2026-12-25 E3019)
        zsend: (...fields) => app.platform.extensions.invoke('network.client', () => null, app)?.sendHtmlZsend(...fields.map(value => displayTextCodec.encode(value))) });
    // 서버가 보낸 시스템 페이지(41h 뉴스 경로)를 원문처럼 HTML 창으로 연다. 본문은 표시 BYTE 문자열이다. (2026-12-18 WB04-E2800)
    const serverPage = (app, text) => app._openTell('ServerPage', { serverBody: displayTextCodec.decode(Uint8Array.from(text, character => character.charCodeAt(0))) });
    return { ...catalog, 'editor.tellHooks': tellHooks, 'presentation.serverPage': serverPage,
        // 명시 Native 시작 재생은 같은 지연 부모를 준비한다. next/phase/World/시각은 생성 때문에 앞당기지 않는다.
        'client.prepareNativeState': app => { state(app); },
        'client.assertCanDispose': assertCanDispose,
        'client.awaitCallbacks': app => states.get(app)?.state.pendingConnectionWork(), // 실제 State15 OS 완료도 Client 반납 전에 기다린다.
        'input.suspended': app => Boolean(states.get(app)?.state.pendingConnectionWork()), // 새 입력은 미완료 상태를 앞질러 실행하지 않는다.
        'client.dispose': dispose,
        'client.prepareQuit': dispose,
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
        'battle.finishConnection': app => states.get(app)?.state.finishLanConnection() ?? false,
        // 원본 00439b39: Kernel 뒤/시간 안내 앞의 전투 주기 재접속 저장이다. 전투 World에서만 실제 Session/Login 주기 저장을 예약한다. (2026-12-09 WB04-E1857)
        'battle.pollReconnectSave': app => states.get(app)?.state.pollBattleReconnectSave() ?? false,
        // 같은 실제 장기 State의 포획 기한/승패 대기 프레임을 주기 저장 뒤 갱신한다.
        'battle.pollCompletion': app => states.get(app)?.state.pollBattleCompletion() ?? false,
        // 같은 입력 뒤의 실제 LAN World만 감시한다. 조회 때문에 편집/파일 owner를 새로 만들지 않는다.
        'battle.pollConnectionHealth': app => states.get(app)?.state.pollLanConnectionHealth() ?? false,
        // 실제 일반 대기의 Gump 기한은 공통 프레임의 원래 Idle 위치에서만 처리한다.
        'battle.idleWaiting': app => states.get(app)?.state.lanWaitingIdle() ?? false,
        // 최초 시작 제목은 기존 경로에 남기고 실제 Native42가 보유한 표시/캡처만 계속한다.
        'title.complete': (app) => netstormNativeTitle(app)?.finish() ?? false,
        'mainMenu.activityNow': (app) => nativeMainMenuActivityNow(app), // 메인 부모가 현재 HUD에 있으면 실제 벽시계로 활동을 판정한다.
        'title.frameExclusive': (app) => netstormNativeTitle(app)?.waiting() ?? false,
        'title.suspendFrame': (app) => netstormNativeTitle(app)?.suspendFrame(),
        'frame.continueCapture': (app) => netstormNativeTitle(app)?.continueCapture() ?? false,
        // 메타의 World Session은 전투처럼 설치(loaded)되지 않으므로 채팅은 현재 메타 연결표로 바로 보낸다(cpppj ConnectionGlobals()->SendMutable, 2026-12-18 E2777).
        'chat.send': (app, target, bytes) => {
            if (!app._surfaceStorage?.ownerMode.challenge) return false;
            const client = app.platform.extensions.invoke('network.client', () => { throw new Error('메타 채팅의 현재 Client 미준비'); }, app).client();
            client.connectionGlobals().sendMutable(target, bytes, client.playerRecords().records()); return true;
        },
        // 공식 목록 밖의 미션(사용자 제작 캠페인)은 설치·사용자 폴더의 대본과 섬 파일로 시작한다. (2026-12-25 E3020)
        'campaign.missionSource': (app, name) => maps(app).missionSource(name, (path) => host.editorFiles.peek(path), (read) => userMissionSource(app, read, name)), // 같은 이름의 nsmap이 있으면 지도와 대본을 그 파일에서 읽는다. 미션을 시작하기만 해서는 사용자 폴더에 파일을 복사하지 않는다. (2026-12-31 EL-NSMAP-2)
        'editor.command': (app, command) => {
            if (catalog['editor.command']?.(app, command)) return true;
            const name = String(command.name).toLowerCase();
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
            if (name === 'newfort') { state(app).nameUi.queue(command.argument ?? 0); return true; }
            if (name === 'savegomain') { app._clientInputQueue.pushCommand(SAVE_GO_MAIN, 0, Number(command.argument) >>> 0); return true; }
            if (name === 'statereconnect' || name === 'forceserverdeath') { app._clientInputQueue.pushCommand(name === 'statereconnect' ? STATE_RECONNECT : FORCE_SERVER_DEATH, 0, 0); return true; } // 시작 질문 Yes도 같은 입력 큐/일반 부모에 보낸다.
            if (name === 'delstatefile') { app._clientInputQueue.pushCommand(DELETE_SAVED_STATE, 0, 0); return true; }
            if (name === 'setallbridge') { app._clientInputQueue.pushCommand(SET_ALL_BRIDGE, 0, Number(command.argument) | 0); return true; }
            if (name === 'setowner') { app._clientInputQueue.pushCommand(SET_OBJECT_OWNER_COMMAND, 0, Number(command.argument) | 0); return true; }
            if (META_TELL_NAMES.has(name) && app._surfaceStorage?.ownerMode.challenge) { const value = Number.parseInt(String(command.argument ?? '').trim(), 10) | 0; app._clientInputQueue.pushCommand(gameMenuScriptCode(name), value, value); return true; }
            // RequestMenu·RefreshPlayers는 입력 큐의 문자열 토큰 대신 같은 인자를 바로 현재 메타 owner에 넘긴다(cpppj 011c/011e, 2026-12-18 E2780).
            if ((name === 'requestmenu' || name === 'refreshplayers') && app._surfaceStorage?.ownerMode.challenge) { const network = app.platform.extensions.invoke('network.client', () => { throw new Error('메타 대화 명령의 현재 Client 미준비'); }, app); if (name === 'requestmenu') network.requestMetaMenu(String(command.argument ?? '')); else network.refreshMetaPlayers(); return true; }
            if (name !== 'readfort') return false;
            if(catalog['editor.readMode']?.()===0)state(app).state.queueMultiplayerRead(String(command.argument??''));else state(app).state.request(String(command.argument??'')); return true;
        },
        // 실제 창 검사용 조회다. 편집 상태를 새로 만들지 않는다. (2026-12-31 EL-NSMAP-4)
        'editor.scenarioView': (app, label = null) => states.get(app)?.state.scenarioView(label) ?? (label === null ? [] : null),
        // 같은 입력 단계와 문자/붙여넣기 경계만 빌린다. World/Guide를 만들어 모달을 가장하지 않는다.
        'input.dialog': (app) => states.get(app)?.state.scenarioDialog() || states.get(app)?.state.multiplayerInputToken() || states.get(app)?.nameUi.current() || states.get(app)?.mapList.current() || pageInputs.get(app)?.current() || 0,
        'input.frame': (app) => {
            missionCommands.run(app); // 대본이 예약한 명령을 미션 World의 입력 단계 처음에 실행한다. (2026-12-25 E3020)
            const current = states.get(app), queue = app._clientInputQueue; let handled = false;
            if (current?.state.pendingConnectionWork()) return true; // listener/내부 접속 대기 중 큐를 보존한다.
            if (current?.state.lanWaitingInput()) return true; // 대기 중에는 아직 World 입력기를 공개하지 않는다.
            current?.state.moveIslandPointer(app._input.pointer.x | 0, app._input.pointer.y | 0); // 같은 실제 포인터 폴링으로 열린 섬 창의 미리보기만 갱신한다.
            if (current?.state.testBattleStarting()) return true; // 원문 LoadingMission 구간의 이전 Editor 입력은 새 Tutorial 장치를 요구하지 않는다.
            if (current?.state.scenarioFrame()) return true; // Scenario 확장 명령/ESC는 같은 입력 큐의 일반 모달보다 먼저 분배한다.
            if (!app._modPanel && !app._campaignWorld && !current?.nameUi.current() && queue) {
                // World 없는 메뉴도 같은 큐 머리의 목록/삭제/owner 명령을 원래 순서로 처리한다. Guide/Gump와 owner의 미선택 관문은 실제 Client에 맡긴다.
                while (!current?.state.pendingConnectionWork() && queue.peek() && [CREATE_HELP_LIST_COMMAND, DELETE_SAVED_STATE, SET_OBJECT_OWNER_COMMAND, STATE_RECONNECT, FORCE_SERVER_DEATH].includes((queue.peek().code & 0x03ffffff) >>> 0)) {
                    const event = queue.pop(false); if (((event.code & 0x03ffffff) >>> 0) === CREATE_HELP_LIST_COMMAND) pieceListInput(app, event, () => generatePieceList(app, host))(); else if (((event.code & 0x03ffffff) >>> 0) === SET_OBJECT_OWNER_COMMAND) objectOwnerCommand(app, event); else if ([STATE_RECONNECT, FORCE_SERVER_DEATH].includes((event.code & 0x03ffffff) >>> 0)) state(app).state.generalBattleCommand(event)(); else deleteCommand(app, event); handled = true;
                }
            }
            return (pageInputs.get(app)?.frame() ?? false) || (states.get(app)?.nameUi.frame() ?? false) || (states.get(app)?.mapList.frame() ?? false) || (states.get(app)?.state.multiplayerFrame() ?? false) || handled;
        },
        // 메뉴가 월드 입력 도중 예약한 명령은 같은 루프가 꺼낸 뒤 실행한다. 미선택 사건은 기존 부모에 남긴다.
        // cpppj ClientMetaPointerInput의 빈 바다 우클릭 조건(참가 확인·전투 미참가)을 길게 누르기 대상에 쓴다(EL-LPRC-2-01, E2771).
        'input.metaSailMenu': app => {
            const game=app._clientGameplay,player=game?.player;if(!app._surfaceStorage?.ownerMode.challenge||!player?.playerKnown)return false;
            const cs=app.platform.extensions.invoke('network.client',()=>null,app)?.client().challengeGlobals();if(!cs?.current)return false;
            const record=cs.participant(player.battleOwner);return !new DataView(record.buffer,record.byteOffset,record.byteLength).getUint32(0xa4,true);
        },
        'input.command': (app, event) => {
            const code = (event.code & 0x03ffffff) >>> 0;
            const pieceList = pieceListInput(app, event, () => generatePieceList(app, host)); if (pieceList) return pieceList;
            // 큐로 들어온 Capture 사건은 Guide/Gump 뒤 누름만 처리한다.
            if (code === CAPTURE_COMMAND) return () => { if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y) || (event.code & InputCode.release)) return; capture.command(app, event.y); };
            const help = technicalHelpInput(app, event); if (help) return help;
            const iceDelete = editorIceDeleteInput(app, event); if (iceDelete) return iceDelete;
            const battle = ([STATE_RECONNECT, FORCE_SERVER_DEATH].includes(code) ? state(app) : states.get(app))?.state.generalBattleCommand(event); if (battle) return battle; // 실제 일반 이탈/강제 시작은 같은 Guide/Gump 뒤 Native 부모에 맡긴다.
            if(code===MULTIPLAYER_CONNECT)return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;state(app).state.multiplayerEvent(event);}; // 일반 Connect와 LAN1~6 모두 Guide/Gump 뒤 같은 실제 큐에서 소비한다.
            // 메타 항해(6b/6c/e3/fe)·영역 요청(e8)은 원문 UberGump처럼 Guide/Gump 뒤 현재 메타 Client가 소비한다. (2026-12-18 E2770)
            if(app._surfaceStorage?.ownerMode.challenge&&META_COMMANDS.has(code))return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;const network=app.platform.extensions.invoke('network.client',()=>{throw new Error('메타 명령의 현재 Client 미준비');},app);if(code===0x020000f3){if(!((event.code>>>0)&0x80000000))openClientMetaDescription(app,network,state(app).nameUi,event.y>>>0);return;}dispatchClientMetaCommand(app,network.client(),event,network);};
            if(code===0x020000b9)return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;state(app).state.multiplayerEvent(event);}; // 원문 큐 머리의 이름 요청도 Guide/Gump 뒤에서만 연다.
            // 원본 개발자 JoinTestBattle(0x0200002b, PE542ce0→5427a4)이다. Guide/Gump 뒤 실제 선행 저장·이름 관문·1bh·현재 Source 선택을 잇는다. Run의 실제 State 부모는 EL-9d다. (2026-12-09 WB04-E1856)
            if(code===0x0200002b)return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;return state(app).state.joinTestBattleInput(event);};
            // 원본 ViewMeta(0x02000013, PE542c20)다. Guide/Gump 뒤 실제 서버 목록 검증·잘못된 서버 안내·지역 Descend를 잇는다. Descend의 실제 메타 부모는 EL-9d다. (2026-12-09 WB04-E1856)
            if(code===0x02000013)return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;return state(app).state.viewMetaInput(event);};
            if(code===READ_FORT&&catalog['editor.readMode']?.()===0&&!states.get(app)?.nameUi.current())return()=>{if(app._clientGuide?.current()?.runtime.tutorial?.event(event)||app._clientGump.input().route(event.code,event.x,event.y))return;state(app).state.multiplayerEvent(event);};
            if (isEditorScenarioCommand(code)) return () => {
                if (event.code & InputCode.release || !app._clientGameplay.world.editor || !app._campaignWorld?.session().loaded) return;
                const current = state(app);
                if (code !== EditorScenarioCommand.Open || app._resources.fonts.unicode) { current.state.scenarioEvent(event); return; }
                const world = app._campaignWorld, map = app._clientFort.current(); // 준비 중 다른 맵/World로 옮기면 늦은 열기를 버린다.
                const live = () => app._campaignWorld === world && app._clientGameplay.world.editor && app._clientFort.current() === map; // 실패 안내도 같은 실제 수명에만 남긴다.
                current.scenarioFonts ??= prepareScenarioFonts(app).catch((error) => { current.scenarioFonts = null; throw error; });
                current.scenarioFonts.then(() => { if (live()) current.state.scenarioEvent(event); })
                    .catch((error) => { if (live()) app._runScriptCommand({ name: 'Warning', argument: error.message }); });
            };
            if (code === EDITOR_TEST_BATTLE && (app._clientGameplay.world.editor || app._clientGuide?.current()?.runtime.mode64 === 1)) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                state(app).state.testBattle(event);
            };
            if (code === ADD_ISLAND_COMMAND && app._clientGameplay.world.editor) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                dispatchEditorIslandDialog(event, () => state(app).state.openIslandWindow());
            };
            if (code === SET_OBJECT_OWNER_COMMAND) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                objectOwnerCommand(app, event);
            };
            if (code === DELETE_SAVED_STATE) return () => {
                // World 일반 명령은 원문 Guide/Gump 우선 전달을 거친다. 모달 우선 처리는 공유 입력 루프가 이미 수행한다.
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                deleteCommand(app, event);
            };
            if (code === SAVE_GO_MAIN && app._clientGameplay.world.editor) return () => state(app).state.saveGoMain(event);
            if (code === SET_ALL_BRIDGE && app._clientGameplay.world.editor) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                if (!(event.code & InputCode.release)) state(app).state.setAllBridgeQuality(event.y >>> 0);
                app._displayDirty = true;
            };
            if (code >= SET_BRIDGE_CRACKED && code <= SET_BRIDGE_HARD && app._clientGameplay.world.editor) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                if (!(event.code & InputCode.release)) state(app).state.setBridgeQuality(event.y >>> 0, code - SET_BRIDGE_CRACKED);
                app._displayDirty = true;
            };
            return code === 0x02000079 || code === 0x020000ca ? () => state(app).nameUi.command(event) : null;
        },
        // 같은 실제 Editor만 추가 부모를 쓴다. Save as/메인 메뉴 복귀를 활성화하고 미연결 편집 명령은 기존 가용성 판정을 지킨다.
        'gameMenu.parents': (app, hooks) => {
            if (!app._clientGameplay.world.editor) {
                if (app._clientGuide?.current()?.runtime.mode64 === 1) return new EditorTestBattleGameMenus({ ...hooks, editingMission: () => app._clientGuide?.current()?.runtime.mode64 === 1 });
                return app._clientGameplay.world.missionPost ? null : new NativeGeneralGameMenus(app, hooks);
            }
            return new EditorGameMenus({ ...hooks, scenarioCommand: EditorScenarioCommand.Open, global: (address) => address === 0x59507c ? app._clientGameplay.denyAscend().value : hooks.global(address),
                // 원문 작성기의 고정 하위 제목은 실제 제품 표시 경계에서만 번역해 원문 관측 계약을 유지한다.
                submenu: (text, ...args) => hooks.submenu(text === 'Set All Bridge' ? app._resources.translate(text) : text, ...args),
                editorEnabled: (code) => code === EDITOR_TEST_BATTLE || code === 0x02000079 || code === 0x02000095 || code === ADD_ISLAND_COMMAND || code === SET_ALL_BRIDGE || (code === 0x02000094 && hooks.enabled(code)) });
        },
        'state.poll': (app) => {
            const current = states.get(app); if (!current) return false;
            if (current.error) throw current.error;
            if (!app._clientSoundPlayer) {
                if (![1, 2, 6].includes(app._clientLocal.state().next[0])) return false;
                // 웹 음향의 실제 비동기 준비가 끝날 때까지 같은 next 요청을 보존한다. Game/State 효과를 먼저 실행하지 않는다.
                current.audioTask ??= app._prepareCampaignAudio().catch((error) => { current.error = error; });
                return true;
            }
            return current.state.poll();
        },
    };
}
