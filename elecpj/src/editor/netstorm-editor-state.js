import { pollNetstormBattleCompletion } from '../../../webpj/www/core/netstorm-menu-frame.js'; // 원문의 같은 Client 종료 프레임을 전투 부모에 연결한다.
// 실제 앱의 편집 State1/2 설치와 다음 Poll4를 같은 Native 분배기/Client 수명에 연결한다. 프레임 호출 위치는 플랫폼이 제공한다.
import { tryNetworkClient } from './startup-recovery-read.js'; // 네트워크 Client가 없을 수 있는 조회다(2026-12-25 E3021).
import { CampaignGameWorld } from '../../../webpj/www/core/campaign-game-world.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../../webpj/www/core/raw-local-mission-state.js';
import { cleanupNetstormStateWorld } from '../../../webpj/www/core/netstorm-state-world.js';
import { makeNetstormEditorClient } from './netstorm-editor-client.js';
import { makeNetstormEditorServices, makeNetstormEditorCheckpoint, makeEditorFortPaths } from './netstorm-editor-install.js';
import { makeNetstormEditorUi } from './netstorm-editor-ui.js';
import { prepareNativeFortState } from './native-fort-state.js';
import { requestFortEdit, requestFortRead, setPendingFortName } from './fort-selection.js';
import { NetstormEditorMaps } from './netstorm-editor-maps.js'; // 편집 맵을 nsmap으로 읽고 저장하는 저장소다. (2026-12-31 EL-NSMAP-2)
import { installNetstormEditorMainMenu, installNetstormEditorIntro, reinstallNetstormEditorPlayers } from './netstorm-editor-main-menu.js';
import { dispatchEditorSaveGoMain, snapshotCurrentMap } from './editor-save-go-main.js';
import { RawFileName } from '../../../webpj/www/core/raw-file-name.js';
import { FortTypeConversionStorage } from '../../../webpj/www/core/fort-type-conversion-storage.js'; // 냉시작 재접속의 Fort 변환표(EL-9-85)
import { deleteClientSavedState } from './client-saved-state-delete.js';
import { makeNetstormStartupUi } from './netstorm-startup-ui.js';
import { makeSessionBridgeEditor } from './session-bridge-editor.js';
import { finishNetstormEditorPrimarySelection } from './netstorm-editor-primary-selection.js';
import { setSessionObjectOwner, followSessionObjectOwner } from './session-object-owner.js';
import { ClientEditorIslandWindow } from './client-editor-island-window.js';
import { makeSessionEditorIslands } from './session-editor-islands.js';
import { registerMetaImageSession } from '../network/session-meta-participant-image.js';
import { dispatchEditorTestBattle } from './editor-test-battle.js';
import { makeNetstormEditorTestGuide, runNetstormEditorTestBattleStarting } from './netstorm-editor-test-battle.js';
import { runCampaignRequestFrame } from '../../../webpj/www/core/campaign-request-frame.js';
import { makeEditorBattleReturnSelection } from './editor-battle-return.js';
import { NetstormEditorScenarioUi } from './netstorm-editor-scenario-ui.js';
import { isExistingFortEntry } from './existing-fort-entry.js';
import { canOpenEditorFort } from './fort-edit-guard.js';
import { requestNetstormGuideFort, runNetstormPreparedGuideFortStarting } from './netstorm-guide-fort-request.js';
import { netstormNativeTitle } from './netstorm-native-title.js';
import { installNetstormMetaState } from '../network/netstorm-meta-state.js';
import { changeSessionFortSubscriber } from './session-fort-subscriber-change.js'; // 같은 일반 Fort의 실제 Subscriber writer/통지를 빌린다.
import { NetstormMultiplayerFortUi } from './netstorm-multiplayer-fort-ui.js'; // 일반 Fort의 실제 입력/옵션 토큰 수명이다.
import { installNetstormMultiplayerFortState } from './netstorm-multiplayer-fort-state.js'; // 결과/출처를 보관하는 State6 실제 준비 부모다.
import { assertClientConnectionIdle } from '../network/client-disposal-guard.js';
import { prepareGeneralBattleStartPrefix } from '../network/general-battle-start-prefix.js'; // 같은 일반 Fort를 State7 캡처/정리 경계에 인계한다.
import { runNetstormLanBattleStarting } from '../network/netstorm-general-battle-start.js'; // 제품 일반 World/전송과 실제 State7/8 준비 API다.
import { abortNetstormGeneralBattle, leaveNetstormGeneralBattle } from '../network/netstorm-general-battle-abort.js'; // 같은 Native 중단/이탈·저장 삭제다.
import { dispatchBattleRetreatConfirmation } from '../../../webpj/www/core/raw-battle-leave.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { dispatchViewMetaInput } from '../../../webpj/www/core/vortex-command-input.js';
import { finishNetstormLanBattleWorld } from '../network/netstorm-general-battle-finish.js'; // 같은 일반 Ready 뒤의 실제 입력/HUD 공개 부모다.
import { ClientLoginWindow } from '../network/client-login-window.js'; // 같은 일반 전투의 실제 HTML serial·타이머/단추 수명이다.
import { ClientPhase } from '../../../webpj/www/core/client-state.js'; // 복구 거절도 같은 호스트 단계/큐를 사용한다.
import { originalLanguageNumber } from '../../../webpj/www/platform/language-choice.js'; // 실제 선택 언어를 복구 안내의 원문 번호로 읽는다.
import { dispatchBattleReconnectInput, STATE_RECONNECT, FORCE_SERVER_DEATH } from '../network/battle-reconnect-input.js';
import { requestLanBattleReconnect, pollLanBattleReconnect } from '../network/netstorm-lan-reconnect.js';
import { makeNetstormReconnectDevices } from '../network/netstorm-reconnect-devices.js';
import { lanRecoveryFailureBody } from '../network/lan-recovery-text.js'; // 기술 원인을 노출하지 않는 원문 여섯 언어 안내다.
import { lanHtmlText } from './netstorm-lan-choice.js'; // MOD 입장 거절 원인을 HTML 본문에 안전하게 넣는다. (2026-12-23 E2976)
import { lanErrorText } from '../network/netstorm-lan-lobby-ui.js'; // 대기실과 같은 원인 코드→현재 언어 문장 변환이다. (2026-12-23 E2976)

// 맵을 저장하지 못했을 때 화면을 바꾸지 않고 안내로 바꾸는 전용 오류다. message는 화면 언어의 설명이고 원래 원인은 cause로 보존한다.
class EditorScenarioPrepareError extends Error {}

// 같은 장기 앱과 workspace를 빌린다. 생성 시 파일/World/상태 요청을 만들지 않는다.
export class NetstormEditorState {
    // 실제 앱·보호 파일·고정 사용자 reader·선택된 외부 UI/Guide 장치다.
    #app; #files; #savedState; #controls;
    // 다음 편집 설치에도 유지하는 전송/변환표/이름 고리와 같은 실제 Client 묶음이다.
    #editor = {}; #context; #devices; #state; #maps;
    // 현재 한 번의 checkpoint/UI·World 수명과 재진입/반납 관문이다.
    #active = null; #polling = false; #disposed = false;
    // 월드 없는 State3 후반이 직접 예약한 다음4만 같은 분배기가 확정한다.
    #mainMenuPending = false;
    // 원문의 현재 Fort 선택 모드이며 Test Battle 복귀 부모가2를 기록한다.
    #selection = { mode: 2 };
    #multiplayer; // 같은 앱의 일반 Fort 입력/옵션 장치이며 World를 소유하지 않는다.
    #lanStarting=null;#lanWorld=null; // 명시 일반 시작 API의 실제 비동기 준비와 자신이 게시한 전체 World다.
    #reconnectNotice=false; // NotRestart가 게시한 Native Tell의 일반 입력/Idle 수명이다.
    #reconnectTask=null; #healthTask=null; // 실제 OS 인수/프레임 타이머가 끝날 때까지 입력과 반납을 보류하는 작업이다.
    #healthFrame=null; // 같은 Client 프레임의 감시/로그인 타이머를 한 번만 실행하는 번호다.
    #lanProgress=null; // 앞단 정리 뒤 새 HUD에 조립한 같은 일반 로그인 창 소유자다.

    // 앱 초기화 뒤 생성한다. 실제 State1/2·4에 필요한 현재 메타 Poll 필드만 같은 owner에서 조회한다.
    constructor(app, files, savedState, controls = {}) {
        this.#app = app; this.#maps = controls.maps ?? new NetstormEditorMaps(app, files); this.#files = this.#maps.files; this.#savedState = savedState; // controls.maps는 이름 창·사용자 캠페인과 함께 쓰는 저장소다.
        this.#multiplayer = new NetstormMultiplayerFortUi(app, (name) => this.requestMultiplayer(name), (name) => { const active=this.#active;if(!active||active.world!==app._campaignWorld||!active.world.session().loaded||app._clientGameplay.world.editor)throw new Error('이름 확정의 같은 실제 일반 Fort Session 누락');changeSessionFortSubscriber(active.owner,app._clientSubscriber.mySubscriber().value,name); }, controls.fortSelectionStrings);
        this.#controls = { ...controls, startup: { ...makeNetstormStartupUi(app), ...controls.startup } }; // 두 Native 부모가 같은 실제 번역/Html 장치를 빌리며 명시 주입은 보존한다.
        const { context, devices } = makeNetstormEditorClient(app, this.#editor); this.#context = context; this.#devices = devices;
        const originalCleanup = devices.cleanupWorld; devices.cleanupWorld = reason => this.#lanWorld && app._campaignWorld === this.#lanWorld ? this.#cleanupLanWorld(reason) : originalCleanup(reason); // 현재 일반 전투만 같은 Native 저장/방 수명으로 반납한다.
        const local = context.local, storage = context.storage;
        const globals = { player: context.gameplay.player, get metamap() { return storage.ownerMode.challenge; }, get metaRebuild() { return local.metaRebuild().value; }, get metaRefresh() { return local.metaRefresh().value; } };
        this.#state = new RawLocalMissionState(local.state(), globals, { logState: (value) => console.info('State ' + value),
            parentState: (selected) => this.#install(selected), invalidState: (value) => { throw new Error('편집 앱의 선택된 다른 Native State 미연결:' + value); } });
    }

    // 반납 뒤 같은 앱/Client를 다음 세대의 편집 owner로 사용하지 못하게 한다.
    #live() { if (this.#disposed) throw new Error('반납한 앱 편집 State'); if(this.#app._clientLocal!==this.#context.local)throw new Error('교체한 앱 편집 State'); return this.#app; }

    // 원문 pending/next 예약만 수행한다. 실제 파일 읽기/World 교체는 후속 Poll까지 지연한다.
    request(name) {
        const app = this.#live(), encoded = new TextEncoder().encode(String(name) + '\0'), pending = app._clientFort.pendingBytes();
        // 기존 물리 이름 검사를 임시 버퍼에서 먼저 끝내고 거부 시 현재 pending/State를 보존한다.
        const checked = new Uint8Array(pending.length); setPendingFortName(checked, encoded, () => { throw new Error('편집 이름에 확장자를 넣을 수 없습니다'); });
        const value = new TextDecoder().decode(checked.subarray(0, checked.indexOf(0)));
        if (value && !this.#maps.check(value)) return false; // 상태를 바꾸기 전에 nsmap을 열 수 있는지 본다. 손상되면 기존 맵을 대신 열지 않는다. (2026-12-31 EL-NSMAP-2)
        if (value && !canOpenEditorFort(value, { pathSpec: (selected) => app._gameData.pathSpec('SOLOSpec', selected), readFile: (file) => this.#files.readMap(file), typeCount: app._surfaceStorage.types.length, mayEditMissions: app._gameData.getInt('mayEditMissions') })) {
            app._runScriptCommand({ name: 'Warning', argument: 'This fortress cannot be opened in the map editor.' }); return false;
        }
        app._clientFort.selectionMode().value=2; setPendingFortName(pending, encoded, () => { throw new Error('편집 이름에 확장자를 넣을 수 없습니다'); });
        this.#requestEdit();
        return true;
    }

    // 실제 일반 Fort 선택은 pending과 next6만 쓰고 파일/World 설치는 다음 Poll에 남긴다.
    requestMultiplayer(name) { this.#maps.store.close();const app=this.#live(),state=this.#context.local.state();app._clientFort.selectionMode().value=0;setPendingFortName(app._clientFort.pendingBytes(),new TextEncoder().encode(String(name)+'\0'),()=>{throw new Error('일반 Fort 이름의 확장자 진단');});requestFortRead({set nextState(value){state.next[0]=value;}}); }
    // 실제 HTML 행은 원문 문자열/40칸 입력 큐로 예약한다.
    queueMultiplayerRead(name) { this.#live();this.#multiplayer.queueRead(name); }
    // HTML/메인 메뉴의 Connect 인자는 같은 공통 parser와 입력 큐에만 예약한다.
    queueMultiplayerConnect(argument){this.#live();this.#multiplayer.queueConnect(argument);}
    // World의 Guide/Gump 뒤 또는 World 없는 같은 입력 위치에서만 실제 사건을 소비한다.
    multiplayerEvent(event) { this.#live();return this.#multiplayer.event(event); }
    multiplayerFrame() { this.#live();return this.#multiplayer.frame(); } // 미선택 큐 머리는 원래 부모에 남긴다.
    // 같은 일반 Fort의 현재 HTML 입력 모달을 빌린다. 생성은 명시 선택에서만 수행한다.
    multiplayerInput(server){this.#live();return this.#multiplayer.openInput(server);}
    multiplayerInputToken(){this.#live();return this.#multiplayer.inputToken();} // 문자 입력 경계의 실제 모달 토큰이다.
    // 실제 옵션 선택을 같은 현재 Client 수명에 전달한다.
    multiplayerAction(value) { this.#live();return this.#multiplayer.action(value); }
    multiplayerToken() { this.#live();return this.#multiplayer.current(); } // 실제 마지막 창의 비소유 토큰만 빌린다.

    // 일반 LAN Fort 또는 같은 Client의 복구 요청에서 현재7 앞단만 실행한다. 후속 Session 설치/공통 State 확정은 전투 부모가 맡는다.
    prepareLanBattlePrefix(request,source={}) {
        const app=this.#live(),active=this.#active,context=this.#context,previousWorld=app._campaignWorld;this.#maps.store.close(); // 멀티플레이 요새는 기존 `.fort`를 그대로 쓴다.
        const meta=source.meta??null,metaWorld=Boolean(previousWorld&&!active&&context.storage.ownerMode.challenge); // 메타 장면 World는 편집 설치 없이 메타 owner가 게시한다.
        if(context.gameplay.world.editor||(meta&&!request.nativeState))throw new Error('LAN State7 앞단의 실제 일반 Fort/비메타 요청 필요');
        if(request.reconnect){
            // 복구는 현재 자기 전투/일반 Fort 또는 cold의 World 부재를 정리한다. 다른 owner의 World는 빌리지 않는다.
            if(previousWorld&&previousWorld!==this.#lanWorld&&previousWorld!==active?.world)throw new Error('LAN 복구의 이전 World 소유자 불일치');
        }else if(request.nativeState){
            // 1ah/1bh 인계는 메타·일반 Fort World 또는 World 부재에서 온다(cpppj CleanupNativeStateWorld의 handoff).
            if(previousWorld&&!metaWorld&&(!active||active.world!==previousWorld))throw new Error('Native 전투 State7의 이전 World 소유자 불일치');
        }else if(!active||active.world!==previousWorld||!active.world.session().loaded||!context.storage.ownerMode.fort)throw new Error('LAN State7 앞단의 실제 일반 Fort/비메타 요청 필요');
        return prepareGeneralBattleStartPrefix(context,request,source,{
            hasMission:()=>Boolean(app._clientGuide?.current()),loading:()=>{app._displayDirty=true;},
            cleanupWorld:(reason)=>{
                if(app._campaignWorld?.session().connectionCallbackActive())throw new Error('패킷 콜백 실행 중 LAN State7 정리 금지');
                if(!request.nativeState)assertClientConnectionIdle(context.connections); // 1bh 인계는 원문처럼 수신 callback 안에서 메타를 정리한다.
                this.#multiplayer.close();
                if(previousWorld&&previousWorld===this.#lanWorld)return this.#cleanupLanWorld(reason);
                if(active&&active.world===previousWorld){active.islandUi?.close();active.scenarioUi?.dispose();active.install.dispose();}
                const network=app.platform.extensions.invoke('network.client',()=>{throw new Error('LAN 정리의 같은 Native 저장 장치 미연결');},app);
                try{cleanupNetstormStateWorld(app,reason,{saveFort:(slot)=>network.saveFortSnapshot(slot,false),saveBattle:(slot)=>network.saveFortSnapshot(slot,true)});}
                finally{if(this.#active?.world!==app._campaignWorld)this.#active=null;}
            },
            // 광학 드라이브/CD 확인은 Electron 제외 정책이다(PORT_MAP CdPresence). 미제공 기능을 성공으로 표시하지 않는다.
            cdPresent:()=>0,commandGump:this.#devices.commandGump,bubbleGump:this.#devices.bubbleGump,
            // UberLan 앞단의 선택적 Audio() 호출이다. 공통 정리의 WorldAudio()는 무출력에서도 별도로 실행된다.
            startScene:()=>{if(app._audio&&!app._audio.closed&&app.options.audio)app._beginSceneMusic();},currentWorld:()=>app._campaignWorld,
            ensureFortFiles:()=>this.#ensureColdFortDevices(app), // 시작 복구 질문의 Yes로 온 냉시작 재접속은 편집 checkpoint가 없어 같은 Client 장치를 여기서 만든다. (2026-12-23 EL-9-85)
        });
    }

    // 편집 checkpoint 없이 LAN State7에 들어온 경우(시작 복구 질문의 Yes로 바로 재접속) Fort 파일 장치·변환표·이름 고리를 같은 Client 소유로 만든다.
    // 사용법: 이미 있으면 그대로 돌려주며 checkpoint 경로와 같은 객체를 공유한다. 반환값은 Fort 파일 장치(EditorFortFileDevices)다.
    // CPP는 이 셋이 Client 수명 전역이라 항상 있다. 2026-12-23 EL-9-85에서 재기동한 remote2의 재접속이 장치 누락으로 종료해 추가했다.
    #ensureColdFortDevices(app){
        this.#editor.fortTypeConversion??=new FortTypeConversionStorage();this.#editor.fileNames??=new RawFileName();
        return this.#editor.paths??makeEditorFortPaths(app,this.#files,this.#editor).paths;
    }

    // CPP Execute(ModRecoveryFailed)의 MainMenu→Html 안내를 실제 정리와 같은 메뉴에 연결한다. Native 상태를 State3으로 합성하지 않는다.
    // reason이 있으면 CPP Execute(ModLanAdmissionFailed)처럼 같은 MOD LAN 창에 입장 거절 원인을 보인다. 원인 코드는 대기실과 같은 현재 언어 문장(lanErrorText)으로 바꾼다. (2026-12-23 E2976 EL-9-14)
    showRecoveryFailure(reason){
        this.assertCanDispose();
        const app=this.#live(),active=this.#active; // 같은 제품 owner의 UI/World만 먼저 반납한다.
        this.#multiplayer.close();active?.islandUi?.close();active?.scenarioUi?.dispose();active?.install.dispose();
        if(app._campaignWorld)this.#devices.cleanupWorld(0);
        this.#active=null;this.#mainMenuPending=false;
        app._closeCampaignPopups();app._clientGuide.close();
        this.#context.storage.ownerMode.fort=true;this.#context.gameplay.player.fortMode=true;
        app._mainMenu.setDialog(null);app._mainMenu.closePopup();app._setState('mainMenu');app._ensureSurface();app._refreshFortWindowTitle();
        // 원문 고정 제목/본문/Back 단추이며 세부 실패는 기존 진단에 남긴다.
        const text=reason===undefined?lanRecoveryFailureBody(originalLanguageNumber(app._gameData.language??app.options.language)):lanHtmlText(lanErrorText(reason,(value)=>app._resources.translate(value)));
        const body='<h2>MOD LAN</h2><p>'+text+'\n$Button='+app._resources.translate('Back')+',Tell,Blank\n';
        this.#controls.startup.tell(body,440,0);app._clientGuide.pending().phase=ClientPhase.Dialog;app._displayDirty=true;return true;
    }

    // 실제 예약한 일반 next7을 준비한다. 메뉴 Poll과 직접 호출은 같은 비동기 부모와 재진입 관문을 사용한다.
    startLanBattle(request,source){
        const app=this.#live();if(this.#lanStarting||this.#polling)throw new Error('제품 일반 State7 준비 재진입');
        const network=app.platform.extensions.invoke('network.client',()=>{throw new Error('제품 일반 시작의 현재 네트워크 Client 미연결');},app);
        const pending=runNetstormLanBattleStarting(app,this.#context,this.#files,this.#savedState,request,network,(value,source)=>this.prepareLanBattlePrefix(value,source),world=>{this.#lanWorld=world;},()=>{this.#lanProgress?.dispose();return this.#lanProgress=new ClientLoginWindow(app);},{source,abortBattle:()=>this.abortLanBattle()});this.#lanStarting=pending;
        pending.then(()=>{if(this.#lanStarting===pending)this.#lanStarting=null;},()=>{if(this.#lanStarting===pending)this.#lanStarting=null;});return pending;
    }

    // 1ah/1bh가 선택한 실제 Source로 같은 State7 부모를 시작한다(cpppj LoadNativeBattleWorldBody). 대기실 요청/경로/MOD는 없다. (2026-12-18 WB04-E2801)
    startNativeBattle(source){
        const request={nativeState:true,textAddress:true,handle:'',storedZone:false,zoneToken:0,zone:new Uint8Array(0),routes:null,consumed:false};
        return this.startLanBattle(request,source);
    }

    // 자신이 게시한 실제 일반 World의 Ready만 소비한다. 다른 미션/편집 World는 기존 완료 부모에 남긴다.
    finishLanConnection() {
        const app = this.#live(), world = this.#lanWorld;
        if (!world || app._campaignWorld !== world || !world.connecting || !world.session().localConnectionReady()) return false;
        if (this.#lanStarting || this.#polling) throw new Error('제품 일반 완료의 준비 callback 재진입');
        return finishNetstormLanBattleWorld(app, world);
    }

    // 진행 창(미션 로딩 창)의 LeaveBattle 단추를 일반 Fort·메타 World에서는 원문처럼 입력 큐의 LeaveBattle(인자, 인자)로 보낸다. 보냈으면 true, 그 밖이면 false(웹 단독 미션 이탈 경로 유지)다.
    // 사용: 대화상자 명령 확장(editor.command)이 이름 LeaveBattle일 때 부른다. (2026-12-23 E2968 EL-9-36: 메타 검색 진행 창 Cancel이 World만 반납하고 네트워크 State는 계속 돌아 매 프레임 오류를 내던 결함 수정)
    queueGeneralLeave(argument) {
        const app = this.#live(); if (!this.#generalFortWorld() && !this.#metaWorld()) return false;
        const value = Number.parseInt(String(argument ?? '').trim(), 10) | 0; app._clientInputQueue.pushCommand(0x020000c5, value, value); return true;
    }

    // 지금 게시한 World가 메타 소유자가 게시한 메타(challenge) World인지 읽는다. 편집 상태가 설치한 World·LAN World·편집기·Guide 미션·전투는 아니다.
    // 메타 접속 중 진행 창 Cancel의 일반 이탈 부모 선택에 쓴다. (2026-12-23 E2968 EL-9-36)
    #metaWorld() {
        const app = this.#live(), world = app._campaignWorld, mode = app._surfaceStorage.ownerMode;
        return Boolean(world && !this.#active && world !== this.#lanWorld && !app._clientGameplay.world.editor && !app._clientGuide?.current() && mode.challenge && !mode.battle);
    }

    // 지금 게시한 World가 편집/미션/LAN 전투가 아닌 일반 Fort인지 읽는다(State6 설치 결과). (2026-12-18 WB04-E2796)
    #generalFortWorld() {
        const app = this.#live(), world = app._campaignWorld;
        return Boolean(world && world === this.#active?.world && world !== this.#lanWorld && !app._clientGameplay.world.editor && !app._clientGuide?.current() && app._surfaceStorage.ownerMode.fort && !app._surfaceStorage.ownerMode.battle);
    }

    // 준비한 같은 일반 World의 대기 모달과 선택된 일반 명령만 같은 입력 순서로 소비한다.
    lanWaitingInput() { const app = this.#live(), world = this.#lanWorld; return (this.#reconnectNotice || (world && app._campaignWorld === world && world.connecting)) ? this.#lanProgress.inputFrame(world?.inputMode() ?? 0, event => this.generalBattleCommand(event)) : false; }
    // 활성 게임 Kernel을 열지 않고 원래 Gump 정리/Idle 단계만 대기 창에 전달한다.
    lanWaitingIdle() { const app = this.#live(), world = this.#lanWorld; if (!this.#reconnectNotice && (!world || app._campaignWorld !== world || !world.connecting)) return false; this.#lanProgress.idleFrame(); return true; }

    // 준비된 같은 일반 World의 명령 부모만 선택한다. 큐 제거/Guide·Gump 위임은 실행 위치까지 지연한다.
    generalBattleCommand(event) {
        const app = this.#live(), world = this.#lanWorld, code = (event.code & 0x03ffffff) >>> 0;
        const reconnect = code === STATE_RECONNECT || code === FORCE_SERVER_DEATH, noticeLeave = this.#reconnectNotice && code === 0x020000c5; // 복구 실패 안내는 cold/Fort에서도 원문 일반 Leave를 선택할 수 있다.
        // 일반 Fort(State6)의 선택 창 Cancel이 예약한 LeaveBattle(2)은 전투/LAN World가 없어도 같은 일반 이탈 부모가 받아 next3만 예약한다. (2026-12-18 WB04-E2796)
        // 메타 접속 중(검색34/35·서버 실행37/38·로그인20~29) 진행 창의 Cancel(`$ButtonInstant=Cancel,LeaveBattle,3`)도 메타 World에서 같은 부모가 이유3으로 받아 cpppj처럼 State3→4로 돌아간다. (2026-12-23 E2968 EL-9-36)
        if (code === 0x020000c5 && ((event.y | 0) === 2 || (event.y | 0) === 3) && (this.#generalFortWorld() || this.#metaWorld())) return () => {
            if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y) || (event.code & InputCode.release)) return;
            leaveNetstormGeneralBattle(app, this.#context, event.y | 0, () => this.deleteSavedState()); app._displayDirty = true;
        };
        if (this.#reconnectNotice && (code === 0x02000095 || code === 0x02000089)) return () => {
            if (event.code & InputCode.release) return;
            const target = code === 0x02000095 ? app._clientChatWindows.strings.get(event.y) : 'Blank';
            this.#lanProgress.dismissTell(); this.#reconnectNotice = false; if (target && target.trim().toLowerCase() !== 'blank') app._openTell(target);
        }; // 실제 Native 단추가 먼저 Kill한 창의 문자열 인자를 같은 일반 Tell 부모에 넘긴다.
        if (!reconnect && !noticeLeave && (!world || app._campaignWorld !== world || (code !== 0x020000f5 && code !== 0x020000c5))) return null;
        return () => {
            if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
            if (reconnect) {
                dispatchBattleReconnectInput(event, reloadFile => {
                    const network = app.platform.extensions.invoke('network.client', () => { throw new Error('재접속 입력의 현재 Client 미연결'); }, app);
                    const pending = requestLanBattleReconnect({ ...this.#reconnectOptions(network), reloadFile }); // 입력 호출도 실제 OS 완료를 다음 프레임 관문으로 인계한다.
                    if (pending?.then) this.#trackConnectionWork(pending, 'reconnect');
                });
                app._displayDirty = true; return;
            }
            if (code === 0x020000f5) { if (!(event.code & InputCode.release)) this.#context.local.begin().value = 1; return; } // 원문은 Begin만 쓰고 실제 Ready 송신은 다음 타이머에 남긴다.
            if (noticeLeave && !(event.code & InputCode.release)) { this.#lanProgress.dismissTell(); this.#reconnectNotice = false; } // 실제 안내 단추의 Kill/일반 이탈 뒤 입력을 다시 공개한다.
            if (dispatchBattleRetreatConfirmation(event, section => app._openTell(section))) return;
            leaveNetstormGeneralBattle(app, this.#context, event.y | 0, () => this.deleteSavedState()); app._displayDirty = true;
        };
    }
    // 일반 입력과 프레임 감시는 같은 실제 파일·Client·현재 World/안내 장치를 빌린다.
    #reconnectOptions(network) {
        const app = this.#live(), devices = makeNetstormReconnectDevices(app, network, () => { this.#lanProgress ??= new ClientLoginWindow(app); const serial = this.#lanProgress.tell('NotRestart'); this.#reconnectNotice = Boolean(serial); return serial; });
        devices.status = (kind, owner) => { app._campaignLoginServices().status(kind, owner, 0); app._displayDirty = true; }; // 감시1/2는 현재 실제 MessageBoard에 표시한다.
        return { app, network, world: app._campaignWorld, savedState: { fileNames: this.#context.editor.fileNames, device: this.#savedState }, devices };
    }
    // CPP ClientMain 입력 뒤의 LAN 감시/로그인 타이머다. 같은 프레임의 재호출은 앞 효과를 반복하지 않는다.
    // 미완료 작업은 종료/초기화와 공유하며 완료 뒤에만 같은 입력 큐를 재개한다.
    pendingConnectionWork() { return this.#healthTask ?? this.#reconnectTask; }
    // 원래 Promise의 성공/실패를 보존하고 추적 참조만 같은 작업일 때 반납한다.
    #trackConnectionWork(pending, kind) {
        const key = kind === 'health'; // 프레임 전체와 입력에서 시작한 인수의 수명을 구분한다.
        const task = Promise.resolve(pending).finally(() => { if (key) { if (this.#healthTask === task) this.#healthTask = null; } else if (this.#reconnectTask === task) this.#reconnectTask = null; });
        if (key) this.#healthTask = task; else this.#reconnectTask = task;
        void task.catch(() => {}); // 실제 프레임/종료 caller가 거절을 받으며 추적만 한 호출은 미처리 거절을 만들지 않는다.
        return task;
    }
    // 입력에서 시작한 실제 인수 완료 뒤 같은 프레임의 감시/타이머를 계속한다.
    pollLanConnectionHealth() {
        if (this.#healthTask) return this.#healthTask;
        const pending = this.#reconnectTask ? this.#reconnectTask.then(() => this.#pollLanConnectionHealth()) : this.#pollLanConnectionHealth();
        return pending?.then ? this.#trackConnectionWork(pending, 'health') : pending;
    }
    // 원문 프레임 번호를 소비하는 본문이며 모든 OS 인수는 이 호출의 반환값에 포함된다.
    #pollLanConnectionHealth() {
        const app = this.#live(), world = this.#lanWorld;
        if (!world || app._campaignWorld !== world) return false;
        if (world.session().connectionCallbackActive()) throw new Error('연결 감시의 callback 재진입'); // 잘못된 재진입은 정상 프레임의 감시 기회를 소비하지 않는다.
        const frame = app._gameClock.time().number >>> 0;
        if (this.#healthFrame === frame) return false;
        this.#healthFrame = frame;
        const command = app._clientGuide.pending().pendingCommand(); // 실제 공통 큐가 이미 소유한 복구/거절 인계만 확인한다.
        const local = app._clientLocal, state = local.state(); // 실제 전투14가 이미 예약한 다음 Native 상태도 새 소유자에게 인계한다.
        if (local.abortPending().value || (state.phase[0] === 14 && state.next[0] !== 0) || command === 'LoadLanBattleWorld' || command === 'ModRecoveryFailed') return false; // 이탈·복구 인계 중인 이전 World의 타이머/자동 요청이 다음 상태를 덮어쓰지 않는다.
        const network = app.platform.extensions.invoke('network.client', () => { throw new Error('연결 감시의 현재 Client 미연결'); }, app);
        return pollLanBattleReconnect(this.#reconnectOptions(network));
    }
    // CPP UberGump::CurrentNativeBattleSource의 제품 선택이다. 현재 World 전송이 있으면 그 Source를 그대로 쓴다. 에디터 meta/전송 대체는 EL-9d에 없으므로 실제 TCP가 없으면 명시 오류다. (2026-12-09 WB04-E1856)
    currentNativeBattleSource() {
        const app = this.#live(), world = app._campaignWorld;
        if (world) {
            const transport = world.session().sharedConnectionTransport?.();
            if (transport) {
                const network = typeof transport.sharedNetwork === 'function' ? transport.sharedNetwork() : null;
                if (network?.tcp) return { network, meta: typeof transport.metaSource === 'function' ? transport.metaSource() ?? null : null, device: transport };
            }
        }
        // 메타 장면은 같은 장기 Meta Runtime의 SharedNetwork를 Source로 쓰고, 편집 전송만 있으면 그 장치를 넘긴다(cpppj 2026-12-18 E2774 대조).
        const meta = app.platform.extensions.invoke('network.client', () => null, app)?.metaRuntime() ?? null;
        if (meta) return { network: meta.sharedNetwork(), meta, device: meta };
        if (this.#editor.transport) return { network: { tcp: null, editor: this.#editor.transport }, meta: null, device: this.#editor.transport };
        // 원문은 Source가 없으면 Meta Runtime을 동기로 만들지만 브라우저 소켓 준비는 비동기라 명시 오류를 유지한다.
        throw new Error('Native 전투의 실제 TCP/Meta Source 미연결(EL-9d)');
    }
    // CPP UberGump::Event의 JoinTestBattle 분기다. Guide/Gump 우선은 caller가 맡고 여기서는 실제 선행 저장·이름 관문·1bh·현재 Source 선택을 연결한다. Run의 실제 State 부모는 EL-9d다. (2026-12-09 WB04-E1856)
    joinTestBattleInput(event) {
        const app = this.#live();
        const network = app.platform.extensions.invoke('network.client', () => { throw new Error('JoinTestBattle 입력의 실제 자연 Client 미연결'); }, app);
        return network.testBattleInput(event, () => this.currentNativeBattleSource());
    }
    // CPP UberGump::Event의 ViewMeta 분기다. 실제 서버 목록 검증·잘못된 서버 안내·지역 Descend를 연결한다. Descend의 실제 메타 부모는 EL-9d다. (2026-12-09 WB04-E1856)
    viewMetaInput(event) {
        const app = this.#live(), chat = app._campaignChatClient();
        return dispatchViewMetaInput(event, app._clientLocal.viewMetaCommand().value, {
            serverCount: () => chat.nsInfoGlobals().servers.length,
            invalidServer: () => { chat.writeDiagnosticLog(19, 'An invalid server is selected. Forcing number 0.\n'); chat.configuration().set('curServer', '0'); },
            // cpppj RequestFortDescend(004b3760): 같은 Fort의 지역 준비·저장 뒤 next19·6BYTE·현재 서버 선택을 예약한다. (E2774)
            descend: territory => {
                if (!app._campaignWorld) throw new Error('Descend 저장의 실제 현재 Session 없음');
                const network = app.platform.extensions.invoke('network.client', () => { throw new Error('Descend의 실제 자연 Client 미연결'); }, app);
                const record = network.prepareFortDescendSnapshot(territory), next = app._clientLocal.state().next, view = new DataView(record.buffer, record.byteOffset, record.byteLength);
                next[0] = 19; next[0x48 / 4] = view.getUint32(0, true); next[0x4c / 4] = ((next[0x4c / 4] & 0xffff0000) | view.getUint16(4, true)) >>> 0;
                next[0x44 / 4] = chat.nsInfoGlobals().serverSelection >>> 0;
            },
        });
    }
    // 실제 타이머가 선택하는 중단도 같은 상태/삭제를 사용하며 호출 중 World를 반납하지 않는다.
    abortLanBattle() { const app = this.#live(); if (!this.#lanWorld || app._campaignWorld !== this.#lanWorld || this.#lanStarting) throw new Error('일반 타이머 중단의 같은 실제 World/준비 수명'); abortNetstormGeneralBattle(app, this.#context, () => this.deleteSavedState()); }
    // CPP ClientMain 00439b39의 전투 주기 재접속 저장이다. 전투 World에서만 실제 Session/Login 주기 저장을 예약한다. (2026-12-09 WB04-E1857)
    pollBattleReconnectSave() {
        const app = this.#live(), world = app._campaignWorld;
        if (!world || !app._surfaceStorage.ownerMode.battle) return false;
        world.session().pollReconnectSave(); return true;
    }
    // CPP 자원/주기 저장 뒤의 일반 전투 종료 판정이다. 입력/Callback 안에서 반복 실행하지 않는다.
    pollBattleCompletion() {
        const app=this.#live(),world=app._campaignWorld;if(!world||!app._surfaceStorage.ownerMode.battle)return false;
        if(world.session().connectionCallbackActive())throw new Error('전투 종료 프레임의 수신 callback 재진입');
        const resultState={ // 같은 Client 수명의 원래 결과 DWORD를 복사하지 않고 빌린다.
            get value(){return app._clientSceneMusicState.resultState;}, // 현재 장면 결과를 선택 지점에서 읽는다.
            set value(value){app._clientSceneMusicState.resultState=value;}, // 원문 종료 판정의 실제 결과 쓰기를 같은 장면에 반영한다.
        };
        pollNetstormBattleCompletion(app,{resultState,currentDialog:()=>app._clientGump.lifetimeState().currentDialog,deleteSavedState:()=>this.deleteSavedState()});
        return true;
    }
    // Native State가 반납한 같은 Session의 실제 방도 닫아 다음 시작의 listener를 남기지 않는다.
    #cleanupLanWorld(reason) {
        const app = this.#live(), world = this.#lanWorld, wire = world.session().sharedConnectionTransport(), network = app.platform.extensions.invoke('network.client', () => { throw new Error('일반 World 저장의 현재 Native Client 누락'); }, app);
        this.#lanProgress?.dispose(); this.#lanProgress = null; this.#reconnectNotice = false;
        try { return cleanupNetstormStateWorld(app, reason, { saveFort: slot => network.saveFortSnapshot(slot, false), saveBattle: slot => network.saveFortSnapshot(slot, true) }); }
        finally { if (app._campaignWorld !== world) { if (!this.#context.connections.deviceShutdown) wire.closeRoom(); this.#lanWorld = null; } } // 최종 Client Source Shutdown은 앞서 수행된 실제 장치 종료를 그대로 사용한다.
    }

    // pending 기록 뒤 현재 Battle/State14 분기에서만 실제 파일을 다시 읽고 원문 State 비트/시각을 보존한다.
    #requestEdit() {
        const app = this.#live(), context = this.#context, state = context.local.state();
        let devices = null; // 원문 next1 기록 뒤 선택된 첫 하위에서만 실제 Battle/파일 장치를 검사한다.
        const selected = () => (devices ??= makeEditorBattleReturnSelection(app, this.#files, this.#editor.paths));
        const selection = this.#controls.battleSelection ?? { currentFortPath: () => selected().currentFortPath(), loadFort: (...args) => selected().loadFort(...args), core: (slot) => selected().core(slot), gameSeconds: () => selected().gameSeconds(), ownedIslands: (owner) => selected().ownedIslands(owner), notify: (slot) => selected().notify(slot) };
        requestFortEdit({ set nextState(value) { state.next[0] = value; }, get inBattle() { return context.storage.ownerMode.battle; }, get currentState() { return state.phase[0]; },
            get owner() { return context.gameplay.player.battleOwner; }, get templateOwner() { return context.gameplay.player.templateOwner; } }, selection);
    }

    // 실제 State 부모가 Native 정리→같은 World→파일 전 HUD→checkpoint→후반 UI를 실행한다. 공통 State 확정은 분배기만 수행한다.
    #install(selected) {
        const app = this.#live();
        if(selected!==4)this.#multiplayer.close(); // 같은 World보다 먼저 보류 입력/자기 LAN 창 참조를 반납한다.
        if (selected !== 4) this.#active?.islandUi?.close(); // 같은 Session을 반납하기 전에 창의 비소유 지도/이미지 참조를 정리한다.
        if (selected !== 4) this.#active?.scenarioUi?.dispose(); // Scenario의 보류 문서/모달도 같은 World보다 먼저 반납한다.
        if (selected >= 39 && selected <= 42 && this.#polling) {
            try { return installNetstormEditorIntro(app, this.#context, this.#devices, this.#state, this.#controls); }
            finally { if (this.#active?.world !== app._campaignWorld) this.#active = null; }
        }
        if (selected === 3 && this.#polling) {
            const active = this.#active; active?.install.dispose(); this.#mainMenuPending = false;
            try {
                const result = installNetstormEditorMainMenu(app, this.#context, this.#devices, this.#state, this.#savedState, { ...this.#controls,
                    installPreparedFort: () => this.#installPreparedFort(false), editorPlayers: () => reinstallNetstormEditorPlayers(app, this.#active) });
                this.#mainMenuPending = this.#context.local.state().next[0] === 4;
                return result;
            } finally { if (this.#active?.world !== app._campaignWorld) this.#active = null; this.#maps.store.close(); } // 메인 메뉴에서는 열어 둔 편집 맵이 없다.
        }
        if (selected === 6 && this.#polling) {
            this.#active?.install.dispose(); this.#mainMenuPending=false;
            try { return installNetstormMultiplayerFortState(app,this.#context,this.#devices,this.#savedState,(battleOver)=>this.#installPreparedFort(true,battleOver),{...this.#controls,multiplayerOptions:()=>this.#multiplayer.showOptions()}); }
            finally { if(this.#active?.world!==app._campaignWorld)this.#active=null; }
        }
        if ((selected !== 1 && selected !== 2) || !this.#polling) throw new Error('편집 앱의 실제 State1/2 Poll 부모 계약');
        this.#active?.install.dispose(); this.#active = null; this.#mainMenuPending = false;
        prepareNativeFortState(true, this.#context, this.#devices);
        return this.#installPreparedFort(true);
    }

    // 이미 실행한 Native prefix/HUD를 반복하지 않고 같은 준비 Client의 파일·World·UI 꼬리만 설치한다.
    #installPreparedFort(prefixHud, battleOver = null) {
        const app = this.#live(), selected = this.#context.local.state().current[0], ordinary = !prefixHud || selected === 6;
        if (!this.#polling || app._campaignWorld || !isExistingFortEntry(selected, ordinary)) throw new Error('준비된 Fort 설치의 실제 State1/2/6·빈 World 계약');
        this.#active = null; if (ordinary) this.#maps.store.close(); // 메인 메뉴와 멀티플레이 요새는 기존 `.fort`를 그대로 쓴다.
        const services = makeNetstormEditorServices(app, this.#context, ordinary), configure = services.worldInstall.configureOwner; let owner;
        services.worldInstall.configureOwner = (current) => { configure(current); owner = current; };
        services.editorPrimarySelection = (control) => finishNetstormEditorPrimarySelection(app, owner, control); // 실제 설치된 같은 owner만 후속 포인터 입력 시 빌린다.
        const world = new CampaignGameWorld(app._gameAssets, app._gameData.files, { sections: [] }, app._clientFort.pending(), services, { x: app._layout.logicalWidth, y: app._layout.logicalHeight });
        app._campaignWorld = world; app._campaignWorldMissionToken = 0; this.#context.gameplay.bindRuntimeOwner(world.session(), world);registerMetaImageSession(world.session(),owner);
        const install = makeNetstormEditorCheckpoint(app, owner, services.worldInstall.state, this.#files, { ...this.#controls, editor: this.#editor, savedState: this.#savedState,
            openMap: () => { if (app._clientGameplay.world.editor) this.#maps.store.open(app._clientFort.current()); }, // 설치 중인 이름의 nsmap이나 기존 맵을 연다. 파일은 만들지 않는다.
            requestMission: this.#controls.requestMission ?? ((session) => requestNetstormGuideFort(app, this.#active, session)) });
        const ui = makeNetstormEditorUi(app, owner, install.checkpoint); this.#active = { world, owner, install, ui };
        if (prefixHud) ui.preparePrefix();
        if (!install.install()) return LocalMissionParentResult.ReturnWithoutCommit;
        if (app._clientGameplay.world.editor) {
            try { this.#maps.store.finishOpening(); } // 새 맵만 이때 파일이 생긴다. 기존 맵은 저장할 때까지 파일을 만들지 않는다.
            catch (error) { this.#maps.show(this.#maps.errorText(this.#maps.store.name, error)); }
        }
        ui.prepare(() => {}, battleOver); return LocalMissionParentResult.Commit;
    }

    // 자연 메타 상태 분배기의 current19가 선택한 실제 준비를 같은 편집 장기 문맥·보호 파일로 수행한다(3차 LAN, E2768).
    installMetaState(network, request) {
        const app = this.#live();
        // 다른 State 부모처럼 보류 입력/LAN 창과 이전 Fort 편집 설치를 같은 World 교체 전에 반납한다.
        this.#multiplayer.close(); this.#active?.install.dispose(); this.#active = null; this.#mainMenuPending = false; this.#maps.store.close();
        // cpppj CleanupNativeStateWorld는 Native 전송 장치를 쓰는 Client의 Fort/전투를 전체 파일로 저장한 뒤 반납한다. 메타 진입도 같은 저장을 쓴다(EL-9-30, 2026-12-18 E2802).
        const devices = this.#context.storage.usesNativeTransmissionDevices?.() && !(this.#lanWorld && app._campaignWorld === this.#lanWorld) ? { ...this.#devices,
            cleanupWorld: reason => cleanupNetstormStateWorld(app, reason, { saveFort: slot => network.saveFortSnapshot(slot, false), saveBattle: slot => network.saveFortSnapshot(slot, true) }) } : this.#devices;
        // 직접 서버 접속이면 State19의 검색(34) 요청 대신 입력 주소를 같은 36 블록에 쓰고 36을 요청한다(cpppj UberEditor.inc hooks.request, 2026-12-24 EL-MPIP-1).
        const direct = network.directMeta?.(), local = this.#context.local;
        // 직접 서버 접속이면 검색 요청을 입력 주소 기록과 36번 요청으로 바꾸는 함수이다.
        const metaRequest = next => {
            if (next !== 34 || !direct?.active) return request(next);
            direct.writeFound(local.state().immediate, network.client().configuration().getInt('rootServerBasePort'));
            return request(36);
        };
        return installNetstormMetaState(app, this.#context, this.#files, devices, network, { request: metaRequest, diagnostic: (kind, message) => console.info('Netstorm Meta State:', kind, message) });
    }

    // 직접 서버 접속 실패(State20) 뒤 메인 메뉴가 공개되면 번역한 안내를 한 번만 띄운다. cpppj UberGump의 directMetaFailed 소비와 같다(2026-12-24 EL-MPIP-1).
    #showDirectMetaFailure() {
        const app = this.#live(), direct = tryNetworkClient(app)?.directMeta?.(); // 네트워크 Client가 아직 없는 실행(지역 Edit만 여는 구성)에서는 안내할 실패도 없다(2026-12-25 E3021).
        if (!direct?.takeFailure()) return;
        const tr = value => app._resources.translate(value);
        this.#controls.startup.tell('<p>' + lanHtmlText(tr('Multiplayer server connection failed. Check the address and port.')) + '\n$Button=' + tr('OK') + ',Tell,Blank\n', 440, 0);
        app._clientGuide.pending().phase = ClientPhase.Dialog; app._displayDirty = true;
    }

    // Save as는 지금 게시한 같은 편집 Session/정상 checkpoint만 빌린다. 다른 World의 저장 장치를 재사용하지 않는다.
    #editable() {
        const app = this.#live(), active = this.#active;
        if (!active || active.world !== app._campaignWorld || !app._clientGameplay.world.editor || !active.install.checkpoint.state.ready || !active.world.session().loaded) throw new Error('Save as의 같은 실제 편집 World 수명 누락');
        return active;
    }

    // 확인 시점의 실제 현재 Template owner 헤더20BYTE다. 다른 슬롯이나 manager를 합성하지 않는다.
    fortNameHeader() {
        const active = this.#editable(), owner = this.#app._clientGameplay.player.templateOwner, headers = active.owner.templateStorage.headers();
        if (!Number.isInteger(owner) || owner < 0 || owner >= 9 || headers.length < (owner + 1) * 20) throw new RangeError('Save as의 실제 Template 헤더 범위');
        return headers.subarray(owner * 20, (owner + 1) * 20);
    }

    // 새 이름의 nsmap을 만들고 원래 맵은 그대로 둔다. 저장하지 않은 시나리오도 함께 담는다. 실패하면 화면 언어의 설명을 던져 이름 창이 보이게 한다.
    saveAs(name) {
        const active = this.#editable(), current = this.#app._clientFort.current();
        const store = this.#maps.store, ui = active.scenarioUi, pending = ui?.map() === current ? ui.document() : null;
        try { store.saveAs(name, pending, () => active.install.names.set(name)); } catch (error) { throw new EditorScenarioPrepareError(this.#maps.errorText(name, error), { cause: error }); }
        ui?.close(true);
    }

    // 미뤄 둔 맵 저장 알림을 지금 화면에 보인다. 이름 창이 닫힌 뒤에 부른다.
    flushMapNotice() { this.#live(); this.#maps.flush(); }

    // 저장이 끝난 뒤에만 다음3을 예약한다. 저장하지 못하면 이유를 알리고 편집 화면에 남아 고친 내용을 잃지 않는다. 다른 알림은 메인 메뉴가 열린 뒤에 보인다.
    saveGoMain(event) {
        this.#editable();
        try { return dispatchEditorSaveGoMain(event, this.#context.local.state().next, () => this.#saveMap()); }
        catch (error) { if (!(error instanceof EditorScenarioPrepareError)) throw error; this.#maps.show(error.message); return true; }
    }

    // 지금 지도를 받아 둔 뒤 보류한 시나리오와 함께 nsmap 한 파일로 쓴다. 저장하지 못하면 EditorScenarioPrepareError를 던진다. 지도 snapshot 자체의 오류는 상위 진단에 남긴다. (2026-12-31 EL-NSMAP-2)
    #saveMap() {
        this.#snapshotCurrentMap(); const store = this.#maps.store, ui = this.#active.scenarioUi;
        try { store.throwFailure(); if (ui?.map() === store.name && ui.dirty()) ui.save(); else store.save(); }
        catch (error) { throw new EditorScenarioPrepareError(this.#maps.errorText(store.active ? store.name : '', error), { cause: error }); }
    }

    // 저장/테스트 시작의 같은 manager 관문과 독립 Battle/Fort snapshot을 공유한다.
    #snapshotCurrentMap() {
        const active = this.#editable(), context = this.#context, owner = active.owner;
        return snapshotCurrentMap({ owner: () => context.gameplay.player.templateOwner,
            manager: (slot) => { const bytes = owner.templateStorage.headers(); if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('현재 맵 저장의 Template9 범위'); return new DataView(bytes.buffer, bytes.byteOffset + slot * 20, 20).getUint32(0, true); },
            battle: () => context.storage.ownerMode.battle, fort: () => context.storage.ownerMode.fort }, { battle: (slot) => owner.snapshotBattle(slot), fort: (slot) => owner.snapshotFort(slot) });
    }

    // 실제 메뉴 명령을 원문 저장→Guide 공장→mode1 순서로 수행한다. 월드 교체는 다음 State7 Poll까지 지연한다.
    testBattle(event) {
        const app = this.#live();
        try { return dispatchEditorTestBattle(event, this.#selection, {
            snapshot: () => this.#saveMap(), // 지도와 시나리오를 저장한 뒤에만 Guide를 바꾼다.
            currentFortName: () => app._clientFort.currentBytes(), guide: makeNetstormEditorTestGuide(app, () => this.#maps.store.testReader()),
            pending: (name) => setPendingFortName(app._clientFort.pendingBytes(), name, () => { throw new Error('편집 복귀 이름의 확장자 진단'); }), requestEdit: () => this.#requestEdit(),
        }); } catch (error) {
            if (!(error instanceof EditorScenarioPrepareError)) throw error;
            this.#maps.show(error.message); return true;
        }
    }

    // 새 Guide의 First/Init 동안에는 아직 남아 있는 Editor 입력을 보류한다. 실제 Tutorial 입력은 새 전투 설치 뒤 준비된다.
    testBattleStarting() {
        const app = this.#live(), current = app._clientGuide?.current();
        return Boolean(this.#active?.world === app._campaignWorld && app._clientGameplay.world.editor && current?.runtime.mode64 === 1 && !current.runtime.tutorial);
    }

    // 입력 부모가 누름을 선택한 뒤 같은 Client 고리와 고정 파일만 사용한다. Session·다음 State는 만들지 않는다.
    // 자연 Client가 있으면 Native/기록 삭제 거래로 묶고 없으면 원래 직접 삭제를 유지한다. (2026-12-09 WB04-E1870: EL-9e2c3d)
    deleteSavedState() {
        this.#live(); const fileNames = this.#editor.fileNames ??= new RawFileName();
        let network = null;
        try { network = this.#app.platform.extensions.invoke('network.client', () => null, this.#app); } catch { void 0; }
        if (network) return network.deleteSavedStateCheckpoint(fileNames, this.#savedState);
        return deleteClientSavedState(fileNames, this.#savedState, { retireRecovery: () => this.#app._campaignWorld?.session().retireRecovery() });
    }

    // 같은 실제 편집 Session의 풀/프레임/공유 난수와 NotifySurface/+88만 빌려 전체 품질을 바꾼다. 파일 저장/재설치를 추가하지 않는다.
    setAllBridgeQuality(quality) {
        const { owner } = this.#editable();
        if (!Number.isInteger(quality) || quality < 0 || quality > 0xffffffff) throw new RangeError('편집 다리 품질의 DWORD 범위');
        makeSessionBridgeEditor(owner).setAll(quality);
    }

    // 우클릭 메뉴가 보관한 y=SID와 고정 품질을 같은 실제421f20 부모에 넘긴다. 선택 SID로 바꾸거나 파일을 저장하지 않는다.
    setBridgeQuality(sid, quality) {
        const { owner } = this.#editable(); makeSessionBridgeEditor(owner).setOne(owner.globals.editor, sid, quality);
    }

    // 일반 SetOwner 부모가 보관한 SID/전체 owner 인자를 같은 실제 가상 변경에 넘긴다.
    setObjectOwner(sid, target) { setSessionObjectOwner(this.#editable().owner, sid, target); }

    // 가상 변경 뒤 같은 현재 객체의 실제 owner/Core만 따른다. 선택된 SID를 다시 읽어 바꾸지 않는다.
    followObjectOwner(sid) { followSessionObjectOwner(this.#editable().owner, sid); }

    // Add Island의 누름이 선택한 같은 설치 owner에 전용 실제 창을 지연 생성한다.
    openIslandWindow() {
        const active = this.#editable(), app = this.#app;
        active.islandUi ??= new ClientEditorIslandWindow(app, active.owner, { drop: (preview, record) => makeSessionEditorIslands(active.owner).drop(preview, record), camera: (x, y) => active.world.centerCamera(x, y),
            revision: () => { const revision = app._clientGameplay.mapRevision(); revision.value = (revision.value + 1) >>> 0; } });
        return active.islandUi.open();
    }

    // 포인터 폴링은 현재 열린 창의 Motion만 전달하며 새 Session이나 창을 만들지 않는다.
    moveIslandPointer(x, y) { this.#active?.islandUi?.motion(x, y); }

    // 실제 Scenario 명령에서만 현재 설치 owner의 페이지/입력 수명을 지연 생성한다.
    scenarioEvent(event) {
        const active = this.#editable(); active.scenarioUi ??= new NetstormEditorScenarioUi(this.#app, this.#maps, () => this.#editable(), () => this.#saveMap()); return active.scenarioUi.event(event);
    }

    // 열린 Scenario만 같은 큐를 모달 우선순위로 분배하며 닫힌 경우 원래 World 입력에 남긴다.
    scenarioFrame() { return this.#active?.scenarioUi?.frame() ?? false; }

    // 실제 창 검사에 열린 시나리오 메뉴의 행 글자나 label 행의 화면 좌표를 준다. 게임 동작은 쓰지 않는다. (2026-12-31 EL-NSMAP-4)
    scenarioView(label = null) { const ui = this.#active?.scenarioUi; return label === null ? ui?.labels() ?? [] : ui?.controlPoint(label) ?? null; }

    // 실제 진단/IME 경계는 같은 현재 모달의 토큰만 읽는다.
    scenarioDialog() { return this.#active?.scenarioUi?.current() ?? 0; }

    // 선택한 next6만 같은 Native Poll로 소비하며 일반 메뉴 요청/State를 새로 합성하지 않는다.
    pollMultiplayerFort() { const app=this.#live();if(app._clientLocal.state().next[0]!==6)throw new Error('일반 Fort 복귀의 실제 next6 계약');return this.poll(); }

    // 메타 실패가 예약한 실제 next3을 같은 Native 메뉴 부모에 맡긴다. 별도 State 요청이나 공통 확정을 만들지 않는다.
    pollMainMenu() {
        const app=this.#live();if(this.#polling)throw new Error('앱 메뉴 State Poll 재진입');
        if(this.#context.local.state().next[0]!==3)throw new Error('메타 복귀의 실제 next3 계약');
        if(app._campaignWorld?.session().connectionCallbackActive())return false;
        this.#mainMenuPending=true;return this.poll();
    }

    // 실제 메뉴/Fort 전환이 선택됐을 때만 마지막 MOD 사건을 기다린다. 같은 World/Native 요청을 보존한 뒤 기존 Poll을 재개한다.
    #endBeforeStatePoll(next) {
        const app = this.#live(), local = app._clientLocal, state = local.state(), world = app._campaignWorld, mods = app._mods;
        const names = ['old', 'phase', 'immediate', 'current', 'next'], blocks = names.map(name => state[name]), pending = mods?.end('leave');
        if (!pending) return null;
        this.#polling = true;
        return Promise.resolve(pending).then(() => {
            if (this.#disposed || app._clientLocal !== local || local !== this.#context.local || app._campaignWorld !== world || app._mods !== mods || mods.disposed || local.state() !== state || state.next[0] !== next || names.some((name, index) => state[name] !== blocks[index])) throw new Error('MOD 이탈 완료 뒤 World/Client/State 소유자 교체');
            if (world) void world.session().loaded;
            this.#polling = false; return this.poll(); // 실제 종료 작업이 없어졌으므로 다음 호출은 원래 동기 Native 부모를 실행한다.
        }).finally(() => { this.#polling = false; });
    }

    // 주 루프의 State Poll 위치에서만 호출한다. 미션 Login/다른 상태와 수신 callback 재진입은 기존 소비자에게 남긴다.
    poll() {
        const app = this.#live(), next = this.#context.local.state().next[0];
        if (this.#polling) throw new Error('앱 편집 State Poll 재진입');
        if (this.#lanWorld && this.#lanWorld === app._campaignWorld && [8, 9, 10, 13, 14].includes(next)) {
            if (app._campaignWorld.session().connectionCallbackActive()) return false;
            this.#polling = true;
            try { const pending = app._campaignWorld.session().pollLocalConnectionStateAsync(); return pending?.then ? pending.finally(() => { this.#polling = false; }) : (this.#polling = false, pending); }
            catch (error) { this.#polling = false; throw error; }
        }
        if (next === 7) { // 1ah가 예약한 같은 next7은 현재 World 종류와 관계없이 같은 State7 부모가 처리한다(cpppj PollEditorState의 metaBattle).
            const network = app.platform.extensions.invoke('network.client', () => null, app);
            if (network?.pendingNativeBattle?.()) return app._campaignWorld?.session().connectionCallbackActive() ? false : network.startPendingNativeBattle();
        }
        if (next === 3 && this.#lanWorld && this.#lanWorld === app._campaignWorld) this.#mainMenuPending = true; // 실제 연결 만료가 예약한 메뉴 복귀도 같은 Native 정리 부모가 소비한다.
        if (next === 7 && this.#active?.world === app._campaignWorld && (this.#active.guideRequest || app._clientGuide?.current()?.runtime.mode64 === 1)) {
            if (app._campaignWorld.session().connectionCallbackActive()) return false;
            this.#polling = true;
            try {
                return runCampaignRequestFrame(app._clientGuide, () => {}, (request) => {
                    const active = this.#active; // 부분 Fort 요청과 기존 Test Battle의 같은 이전 수명을 구별한다.
                    active.islandUi?.close(); active.scenarioUi?.dispose(); active.install.dispose();
                    try { if (active.guideRequest) runNetstormPreparedGuideFortStarting(app, request, active); else runNetstormEditorTestBattleStarting(app, request); }
                    finally { if (this.#active?.world !== app._campaignWorld) this.#active = null; }
                });
            } finally { this.#polling = false; }
        }
        if (next === 7 && this.#active?.world === app._campaignWorld && this.#context.storage.ownerMode.fort && !this.#context.gameplay.world.editor && !app._clientGuide?.current()) {
            if (app._campaignWorld.session().connectionCallbackActive()) return false;
            const network = app.platform.extensions.invoke('network.client', () => { throw new Error('일반 State7의 같은 네트워크 Client 누락'); }, app), request = network.pendingLanBattle();
            if (request && !request.consumed) return this.startLanBattle(request); // next/current/Zone의 검증과 확정은 원래 State7 부모만 수행한다.
        }
        if (next !== 1 && next !== 2 && next !== 6 && !(next >= 39 && next <= 42) && !(next === 3 && (this.#mainMenuPending || this.#active?.world === app._campaignWorld)) && !(next === 4 && (this.#mainMenuPending || this.#active?.world === app._campaignWorld))) return false;
        if (app._campaignWorld?.session().connectionCallbackActive()) return false;
        const ending = next === 4 ? null : this.#endBeforeStatePoll(next); if (ending) return ending; // State4는 같은 World의 UI 마무리이므로 현재 VM을 종료하지 않는다.
        this.#polling = true;
        try {
            this.#state.poll();
            if (next === 4) { this.#mainMenuPending = false; this.#maps.flush(); this.#showDirectMetaFailure(); } // 메뉴 공개 뒤 직접 접속 실패 안내(2026-12-24 EL-MPIP-1)
            const active = this.#active; // State3 continuation이 실제 current1/2로 바뀌어 확정된 경우도 같은 UI 공개를 이어 받는다.
            if (active?.world === app._campaignWorld && active?.install.checkpoint.state.ready && active.ui.state.tailReady && !active.ui.state.committed) { active.ui.complete(); if (app._clientGameplay.world.editor) this.#maps.flush(); } // Test Battle을 시작하며 저장한 맵의 알림은 편집 화면으로 돌아온 뒤에 보인다.
            return true;
        } finally { this.#polling = false; }
    }

    // UI/World를 닫기 전 실제 Poll·World callback·Native 연결표 대여만 검사한다.
    assertCanDispose() {
        if(this.#disposed)return;const app=this.#live();
        if(this.#polling||this.#lanStarting||this.pendingConnectionWork()||app._campaignWorld?.session().connectionCallbackActive())throw new Error('앱 편집 State callback 실행 중 반납');
        assertClientConnectionIdle(this.#context.connections);
    }

    // 명시 종료 시 자신이 게시한 실제 World만 전체 정리하고 자체 파일 조회/전송 수명을 반납한다.
    dispose() {
        if (this.#disposed) return; this.assertCanDispose(); const app = this.#live();
        netstormNativeTitle(app)?.dispose(); this.#multiplayer.close(); // 같은 World/Root를 반납하기 전에 현재 모달/자기 LAN 창을 먼저 정리한다.
        this.#lanProgress?.dispose();this.#reconnectNotice=false; this.#lanProgress=null; // 실패한 부분 생성도 World/Root보다 먼저 실제 HTML 인스턴스와 자식을 반납한다.
        this.#active?.islandUi?.close();
        this.#active?.scenarioUi?.dispose();
        if (this.#active?.world === app._campaignWorld) cleanupNetstormStateWorld(app, 0);
        if(this.#lanWorld&&this.#lanWorld===app._campaignWorld)this.#cleanupLanWorld(0);this.#lanWorld=null; // 같은 Native 저장/방 반납을 최종 종료에서도 사용한다.
        this.#active?.install.dispose(); this.#active = null; this.#multiplayer.dispose(); this.#editor.transport?.closeListener(); this.#disposed = true;
    }
}
