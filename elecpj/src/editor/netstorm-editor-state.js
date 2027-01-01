// 단독 편집 상태(solo-editor-state.js)에 일반 요새(State6)·LAN 전투·재접속·메타를 더한다. Electron 호스트가 쓰는 전체 편집 상태다.
// LAN 모듈은 이 파일에서만 편집 상태에 연결한다. 편집 기능은 기반 클래스에 둔다. (2027-01-01 E3088 WB-CMAP-1: 파일을 둘로 나눔)
import { SoloEditorState } from '../../../webpj/www/editor/solo-editor-state.js';
import { hostDisplayShadow } from '../platform/host-display-shadow.js'; // CPP 호스트 화면 등록 노드다.
import { installNativeFortPacketReceivers } from '../network/native-fort-packet-receivers.js'; // 편집 전송에 까는 Native 수신기다.
import { pollNetstormBattleCompletion } from '../../../webpj/www/core/netstorm-menu-frame.js'; // 원문의 같은 Client 종료 프레임을 전투 부모에 연결한다.
import { tryNetworkClient } from '../../../webpj/www/editor/startup-recovery-read.js'; // 네트워크 Client가 없을 수 있는 조회다(2026-12-25 E3021).
import { cleanupNetstormStateWorld } from '../../../webpj/www/core/netstorm-state-world.js';
import { makeEditorFortPaths } from '../../../webpj/www/editor/netstorm-editor-install.js';
import { requestFortRead, setPendingFortName } from '../../../webpj/www/editor/fort-selection.js';
import { RawFileName } from '../../../webpj/www/core/raw-file-name.js';
import { FortTypeConversionStorage } from '../../../webpj/www/core/fort-type-conversion-storage.js'; // 냉시작 재접속의 Fort 변환표(EL-9-85)
import { registerMetaImageSession } from '../network/session-meta-participant-image.js';
import { installNetstormMetaState } from '../network/netstorm-meta-state.js';
import { changeSessionFortSubscriber } from '../../../webpj/www/editor/session-fort-subscriber-change.js'; // 같은 일반 Fort의 실제 Subscriber writer/통지를 빌린다.
import { NetstormMultiplayerFortUi } from './netstorm-multiplayer-fort-ui.js'; // 일반 Fort의 실제 입력/옵션 토큰 수명이다.
import { installNetstormMultiplayerFortState } from './netstorm-multiplayer-fort-state.js'; // 결과/출처를 보관하는 State6 실제 준비 부모다.
import { assertClientConnectionIdle } from '../../../webpj/www/editor/client-disposal-guard.js';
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

// 같은 장기 앱과 workspace를 빌린다. 생성 시 파일/World/상태 요청을 만들지 않는다.
export class NetstormEditorState extends SoloEditorState {
    #multiplayer; // 같은 앱의 일반 Fort 입력/옵션 장치이며 World를 소유하지 않는다.
    #lanStarting=null;#lanWorld=null; // 명시 일반 시작 API의 실제 비동기 준비와 자신이 게시한 전체 World다.
    #reconnectNotice=false; // NotRestart가 게시한 Native Tell의 일반 입력/Idle 수명이다.
    #reconnectTask=null; #healthTask=null; // 실제 OS 인수/프레임 타이머가 끝날 때까지 입력과 반납을 보류하는 작업이다.
    #healthFrame=null; // 같은 Client 프레임의 감시/로그인 타이머를 한 번만 실행하는 번호다.
    #lanProgress=null; // 앞단 정리 뒤 새 HUD에 조립한 같은 일반 로그인 창 소유자다.

    // 기반 편집 상태를 만든 뒤 같은 Client에 일반 요새 입력과 LAN World 정리를 더한다.
    constructor(app, files, savedState, controls = {}) {
        super(app, files, savedState, { displayShadow: hostDisplayShadow, ...controls }); // 화면 노드의 등록 순서도 cpppj와 같게 한다(EL-9-74).
        this.#multiplayer = new NetstormMultiplayerFortUi(app, (name) => this.requestMultiplayer(name), (name) => { const active=this._active;if(!active||active.world!==app._campaignWorld||!active.world.session().loaded||app._clientGameplay.world.editor)throw new Error('이름 확정의 같은 실제 일반 Fort Session 누락');changeSessionFortSubscriber(active.owner,app._clientSubscriber.mySubscriber().value,name); }, controls.fortSelectionStrings);
        const devices = this._devices; devices.installNativePacketReceivers = installNativeFortPacketReceivers;
        const originalCleanup = devices.cleanupWorld; devices.cleanupWorld = reason => this.#lanWorld && app._campaignWorld === this.#lanWorld ? this.#cleanupLanWorld(reason) : originalCleanup(reason); // 현재 일반 전투만 같은 Native 저장/방 수명으로 반납한다.
    }

    // 실제 일반 Fort 선택은 pending과 next6만 쓰고 파일/World 설치는 다음 Poll에 남긴다.
    requestMultiplayer(name) { this._maps.store.close();const app=this._live(),state=this._context.local.state();app._clientFort.selectionMode().value=0;setPendingFortName(app._clientFort.pendingBytes(),new TextEncoder().encode(String(name)+'\0'),()=>{throw new Error('일반 Fort 이름의 확장자 진단');});requestFortRead({set nextState(value){state.next[0]=value;}}); }
    // 실제 HTML 행은 원문 문자열/40칸 입력 큐로 예약한다.
    queueMultiplayerRead(name) { this._live();this.#multiplayer.queueRead(name); }
    // HTML/메인 메뉴의 Connect 인자는 같은 공통 parser와 입력 큐에만 예약한다.
    queueMultiplayerConnect(argument){this._live();this.#multiplayer.queueConnect(argument);}
    // World의 Guide/Gump 뒤 또는 World 없는 같은 입력 위치에서만 실제 사건을 소비한다.
    multiplayerEvent(event) { this._live();return this.#multiplayer.event(event); }
    multiplayerFrame() { this._live();return this.#multiplayer.frame(); } // 미선택 큐 머리는 원래 부모에 남긴다.
    // 같은 일반 Fort의 현재 HTML 입력 모달을 빌린다. 생성은 명시 선택에서만 수행한다.
    multiplayerInput(server){this._live();return this.#multiplayer.openInput(server);}
    multiplayerInputToken(){this._live();return this.#multiplayer.inputToken();} // 문자 입력 경계의 실제 모달 토큰이다.
    // 실제 옵션 선택을 같은 현재 Client 수명에 전달한다.
    multiplayerAction(value) { this._live();return this.#multiplayer.action(value); }
    multiplayerToken() { this._live();return this.#multiplayer.current(); } // 실제 마지막 창의 비소유 토큰만 빌린다.

    // 일반 LAN Fort 또는 같은 Client의 복구 요청에서 현재7 앞단만 실행한다. 후속 Session 설치/공통 State 확정은 전투 부모가 맡는다.
    prepareLanBattlePrefix(request,source={}) {
        const app=this._live(),active=this._active,context=this._context,previousWorld=app._campaignWorld;this._maps.store.close(); // 멀티플레이 요새는 기존 `.fort`를 그대로 쓴다.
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
                finally{if(this._active?.world!==app._campaignWorld)this._active=null;}
            },
            // 광학 드라이브/CD 확인은 Electron 제외 정책이다(PORT_MAP CdPresence). 미제공 기능을 성공으로 표시하지 않는다.
            cdPresent:()=>0,commandGump:this._devices.commandGump,bubbleGump:this._devices.bubbleGump,
            // UberLan 앞단의 선택적 Audio() 호출이다. 공통 정리의 WorldAudio()는 무출력에서도 별도로 실행된다.
            startScene:()=>{if(app._audio&&!app._audio.closed&&app.options.audio)app._beginSceneMusic();},currentWorld:()=>app._campaignWorld,
            ensureFortFiles:()=>this.#ensureColdFortDevices(app), // 시작 복구 질문의 Yes로 온 냉시작 재접속은 편집 checkpoint가 없어 같은 Client 장치를 여기서 만든다. (2026-12-23 EL-9-85)
        });
    }

    // 편집 checkpoint 없이 LAN State7에 들어온 경우(시작 복구 질문의 Yes로 바로 재접속) Fort 파일 장치·변환표·이름 고리를 같은 Client 소유로 만든다.
    // 사용법: 이미 있으면 그대로 돌려주며 checkpoint 경로와 같은 객체를 공유한다. 반환값은 Fort 파일 장치(EditorFortFileDevices)다.
    // CPP는 이 셋이 Client 수명 전역이라 항상 있다. 2026-12-23 EL-9-85에서 재기동한 remote2의 재접속이 장치 누락으로 종료해 추가했다.
    #ensureColdFortDevices(app){
        this._editor.fortTypeConversion??=new FortTypeConversionStorage();this._editor.fileNames??=new RawFileName();
        return this._editor.paths??makeEditorFortPaths(app,this._files,this._editor).paths;
    }

    // CPP Execute(ModRecoveryFailed)의 MainMenu→Html 안내를 실제 정리와 같은 메뉴에 연결한다. Native 상태를 State3으로 합성하지 않는다.
    // reason이 있으면 CPP Execute(ModLanAdmissionFailed)처럼 같은 MOD LAN 창에 입장 거절 원인을 보인다. 원인 코드는 대기실과 같은 현재 언어 문장(lanErrorText)으로 바꾼다. (2026-12-23 E2976 EL-9-14)
    showRecoveryFailure(reason){
        this.assertCanDispose();
        const app=this._live(),active=this._active; // 같은 제품 owner의 UI/World만 먼저 반납한다.
        this.#multiplayer.close();active?.islandUi?.close();active?.scenarioUi?.dispose();active?.install.dispose();
        if(app._campaignWorld)this._devices.cleanupWorld(0);
        this._active=null;this._mainMenuPending=false;
        app._closeCampaignPopups();app._clientGuide.close();
        this._context.storage.ownerMode.fort=true;this._context.gameplay.player.fortMode=true;
        app._mainMenu.setDialog(null);app._mainMenu.closePopup();app._setState('mainMenu');app._ensureSurface();app._refreshFortWindowTitle();
        // 원문 고정 제목/본문/Back 단추이며 세부 실패는 기존 진단에 남긴다.
        const text=reason===undefined?lanRecoveryFailureBody(originalLanguageNumber(app._gameData.language??app.options.language)):lanHtmlText(lanErrorText(reason,(value)=>app._resources.translate(value)));
        const body='<h2>MOD LAN</h2><p>'+text+'\n$Button='+app._resources.translate('Back')+',Tell,Blank\n';
        this._controls.startup.tell(body,440,0);app._clientGuide.pending().phase=ClientPhase.Dialog;app._displayDirty=true;return true;
    }

    // 실제 예약한 일반 next7을 준비한다. 메뉴 Poll과 직접 호출은 같은 비동기 부모와 재진입 관문을 사용한다.
    startLanBattle(request,source){
        const app=this._live();if(this.#lanStarting||this._polling)throw new Error('제품 일반 State7 준비 재진입');
        const network=app.platform.extensions.invoke('network.client',()=>{throw new Error('제품 일반 시작의 현재 네트워크 Client 미연결');},app);
        const pending=runNetstormLanBattleStarting(app,this._context,this._files,this._savedState,request,network,(value,source)=>this.prepareLanBattlePrefix(value,source),world=>{this.#lanWorld=world;},()=>{this.#lanProgress?.dispose();return this.#lanProgress=new ClientLoginWindow(app);},{source,abortBattle:()=>this.abortLanBattle()});this.#lanStarting=pending;
        pending.then(()=>{if(this.#lanStarting===pending)this.#lanStarting=null;},()=>{if(this.#lanStarting===pending)this.#lanStarting=null;});return pending;
    }

    // 1ah/1bh가 선택한 실제 Source로 같은 State7 부모를 시작한다(cpppj LoadNativeBattleWorldBody). 대기실 요청/경로/MOD는 없다. (2026-12-18 WB04-E2801)
    startNativeBattle(source){
        const request={nativeState:true,textAddress:true,handle:'',storedZone:false,zoneToken:0,zone:new Uint8Array(0),routes:null,consumed:false};
        return this.startLanBattle(request,source);
    }

    // 자신이 게시한 실제 일반 World의 Ready만 소비한다. 다른 미션/편집 World는 기존 완료 부모에 남긴다.
    finishLanConnection() {
        const app = this._live(), world = this.#lanWorld;
        if (!world || app._campaignWorld !== world || !world.connecting || !world.session().localConnectionReady()) return false;
        if (this.#lanStarting || this._polling) throw new Error('제품 일반 완료의 준비 callback 재진입');
        return finishNetstormLanBattleWorld(app, world);
    }

    // 진행 창(미션 로딩 창)의 LeaveBattle 단추를 일반 Fort·메타 World에서는 원문처럼 입력 큐의 LeaveBattle(인자, 인자)로 보낸다. 보냈으면 true, 그 밖이면 false(웹 단독 미션 이탈 경로 유지)다.
    // 사용: 대화상자 명령 확장(editor.command)이 이름 LeaveBattle일 때 부른다. (2026-12-23 E2968 EL-9-36: 메타 검색 진행 창 Cancel이 World만 반납하고 네트워크 State는 계속 돌아 매 프레임 오류를 내던 결함 수정)
    queueGeneralLeave(argument) {
        const app = this._live(); if (!this.#generalFortWorld() && !this.#metaWorld()) return false;
        const value = Number.parseInt(String(argument ?? '').trim(), 10) | 0; app._clientInputQueue.pushCommand(0x020000c5, value, value); return true;
    }

    // 지금 게시한 World가 메타 소유자가 게시한 메타(challenge) World인지 읽는다. 편집 상태가 설치한 World·LAN World·편집기·Guide 미션·전투는 아니다.
    // 메타 접속 중 진행 창 Cancel의 일반 이탈 부모 선택에 쓴다. (2026-12-23 E2968 EL-9-36)
    #metaWorld() {
        const app = this._live(), world = app._campaignWorld, mode = app._surfaceStorage.ownerMode;
        return Boolean(world && !this._active && world !== this.#lanWorld && !app._clientGameplay.world.editor && !app._clientGuide?.current() && mode.challenge && !mode.battle);
    }

    // 지금 게시한 World가 편집/미션/LAN 전투가 아닌 일반 Fort인지 읽는다(State6 설치 결과). (2026-12-18 WB04-E2796)
    #generalFortWorld() {
        const app = this._live(), world = app._campaignWorld;
        return Boolean(world && world === this._active?.world && world !== this.#lanWorld && !app._clientGameplay.world.editor && !app._clientGuide?.current() && app._surfaceStorage.ownerMode.fort && !app._surfaceStorage.ownerMode.battle);
    }

    // 준비한 같은 일반 World의 대기 모달과 선택된 일반 명령만 같은 입력 순서로 소비한다.
    lanWaitingInput() { const app = this._live(), world = this.#lanWorld; return (this.#reconnectNotice || (world && app._campaignWorld === world && world.connecting)) ? this.#lanProgress.inputFrame(world?.inputMode() ?? 0, event => this.generalBattleCommand(event)) : false; }
    // 활성 게임 Kernel을 열지 않고 원래 Gump 정리/Idle 단계만 대기 창에 전달한다.
    lanWaitingIdle() { const app = this._live(), world = this.#lanWorld; if (!this.#reconnectNotice && (!world || app._campaignWorld !== world || !world.connecting)) return false; this.#lanProgress.idleFrame(); return true; }

    // 준비된 같은 일반 World의 명령 부모만 선택한다. 큐 제거/Guide·Gump 위임은 실행 위치까지 지연한다.
    generalBattleCommand(event) {
        const app = this._live(), world = this.#lanWorld, code = (event.code & 0x03ffffff) >>> 0;
        const reconnect = code === STATE_RECONNECT || code === FORCE_SERVER_DEATH, noticeLeave = this.#reconnectNotice && code === 0x020000c5; // 복구 실패 안내는 cold/Fort에서도 원문 일반 Leave를 선택할 수 있다.
        // 일반 Fort(State6)의 선택 창 Cancel이 예약한 LeaveBattle(2)은 전투/LAN World가 없어도 같은 일반 이탈 부모가 받아 next3만 예약한다. (2026-12-18 WB04-E2796)
        // 메타 접속 중(검색34/35·서버 실행37/38·로그인20~29) 진행 창의 Cancel(`$ButtonInstant=Cancel,LeaveBattle,3`)도 메타 World에서 같은 부모가 이유3으로 받아 cpppj처럼 State3→4로 돌아간다. (2026-12-23 E2968 EL-9-36)
        if (code === 0x020000c5 && ((event.y | 0) === 2 || (event.y | 0) === 3) && (this.#generalFortWorld() || this.#metaWorld())) return () => {
            if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y) || (event.code & InputCode.release)) return;
            leaveNetstormGeneralBattle(app, this._context, event.y | 0, () => this.deleteSavedState()); app._displayDirty = true;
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
            if (code === 0x020000f5) { if (!(event.code & InputCode.release)) this._context.local.begin().value = 1; return; } // 원문은 Begin만 쓰고 실제 Ready 송신은 다음 타이머에 남긴다.
            if (noticeLeave && !(event.code & InputCode.release)) { this.#lanProgress.dismissTell(); this.#reconnectNotice = false; } // 실제 안내 단추의 Kill/일반 이탈 뒤 입력을 다시 공개한다.
            if (dispatchBattleRetreatConfirmation(event, section => app._openTell(section))) return;
            leaveNetstormGeneralBattle(app, this._context, event.y | 0, () => this.deleteSavedState()); app._displayDirty = true;
        };
    }
    // 일반 입력과 프레임 감시는 같은 실제 파일·Client·현재 World/안내 장치를 빌린다.
    #reconnectOptions(network) {
        const app = this._live(), devices = makeNetstormReconnectDevices(app, network, () => { this.#lanProgress ??= new ClientLoginWindow(app); const serial = this.#lanProgress.tell('NotRestart'); this.#reconnectNotice = Boolean(serial); return serial; });
        devices.status = (kind, owner) => { app._campaignLoginServices().status(kind, owner, 0); app._displayDirty = true; }; // 감시1/2는 현재 실제 MessageBoard에 표시한다.
        return { app, network, world: app._campaignWorld, savedState: { fileNames: this._context.editor.fileNames, device: this._savedState }, devices };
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
        const app = this._live(), world = this.#lanWorld;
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
        const app = this._live(), world = app._campaignWorld;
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
        if (this._editor.transport) return { network: { tcp: null, editor: this._editor.transport }, meta: null, device: this._editor.transport };
        // 원문은 Source가 없으면 Meta Runtime을 동기로 만들지만 브라우저 소켓 준비는 비동기라 명시 오류를 유지한다.
        throw new Error('Native 전투의 실제 TCP/Meta Source 미연결(EL-9d)');
    }
    // CPP UberGump::Event의 JoinTestBattle 분기다. Guide/Gump 우선은 caller가 맡고 여기서는 실제 선행 저장·이름 관문·1bh·현재 Source 선택을 연결한다. Run의 실제 State 부모는 EL-9d다. (2026-12-09 WB04-E1856)
    joinTestBattleInput(event) {
        const app = this._live();
        const network = app.platform.extensions.invoke('network.client', () => { throw new Error('JoinTestBattle 입력의 실제 자연 Client 미연결'); }, app);
        return network.testBattleInput(event, () => this.currentNativeBattleSource());
    }
    // CPP UberGump::Event의 ViewMeta 분기다. 실제 서버 목록 검증·잘못된 서버 안내·지역 Descend를 연결한다. Descend의 실제 메타 부모는 EL-9d다. (2026-12-09 WB04-E1856)
    viewMetaInput(event) {
        const app = this._live(), chat = app._campaignChatClient();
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
    abortLanBattle() { const app = this._live(); if (!this.#lanWorld || app._campaignWorld !== this.#lanWorld || this.#lanStarting) throw new Error('일반 타이머 중단의 같은 실제 World/준비 수명'); abortNetstormGeneralBattle(app, this._context, () => this.deleteSavedState()); }
    // CPP ClientMain 00439b39의 전투 주기 재접속 저장이다. 전투 World에서만 실제 Session/Login 주기 저장을 예약한다. (2026-12-09 WB04-E1857)
    pollBattleReconnectSave() {
        const app = this._live(), world = app._campaignWorld;
        if (!world || !app._surfaceStorage.ownerMode.battle) return false;
        world.session().pollReconnectSave(); return true;
    }
    // CPP 자원/주기 저장 뒤의 일반 전투 종료 판정이다. 입력/Callback 안에서 반복 실행하지 않는다.
    pollBattleCompletion() {
        const app=this._live(),world=app._campaignWorld;if(!world||!app._surfaceStorage.ownerMode.battle)return false;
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
        const app = this._live(), world = this.#lanWorld, wire = world.session().sharedConnectionTransport(), network = app.platform.extensions.invoke('network.client', () => { throw new Error('일반 World 저장의 현재 Native Client 누락'); }, app);
        this.#lanProgress?.dispose(); this.#lanProgress = null; this.#reconnectNotice = false;
        try { return cleanupNetstormStateWorld(app, reason, { saveFort: slot => network.saveFortSnapshot(slot, false), saveBattle: slot => network.saveFortSnapshot(slot, true) }); }
        finally { if (app._campaignWorld !== world) { if (!this._context.connections.deviceShutdown) wire.closeRoom(); this.#lanWorld = null; } } // 최종 Client Source Shutdown은 앞서 수행된 실제 장치 종료를 그대로 사용한다.
    }

    // 자연 메타 상태 분배기의 current19가 선택한 실제 준비를 같은 편집 장기 문맥·보호 파일로 수행한다(3차 LAN, E2768).
    installMetaState(network, request) {
        const app = this._live();
        // 다른 State 부모처럼 보류 입력/LAN 창과 이전 Fort 편집 설치를 같은 World 교체 전에 반납한다.
        this.#multiplayer.close(); this._active?.install.dispose(); this._active = null; this._mainMenuPending = false; this._maps.store.close();
        // cpppj CleanupNativeStateWorld는 Native 전송 장치를 쓰는 Client의 Fort/전투를 전체 파일로 저장한 뒤 반납한다. 메타 진입도 같은 저장을 쓴다(EL-9-30, 2026-12-18 E2802).
        const devices = this._context.storage.usesNativeTransmissionDevices?.() && !(this.#lanWorld && app._campaignWorld === this.#lanWorld) ? { ...this._devices,
            cleanupWorld: reason => cleanupNetstormStateWorld(app, reason, { saveFort: slot => network.saveFortSnapshot(slot, false), saveBattle: slot => network.saveFortSnapshot(slot, true) }) } : this._devices;
        // 직접 서버 접속이면 State19의 검색(34) 요청 대신 입력 주소를 같은 36 블록에 쓰고 36을 요청한다(cpppj UberEditor.inc hooks.request, 2026-12-24 EL-MPIP-1).
        const direct = network.directMeta?.(), local = this._context.local;
        // 직접 서버 접속이면 검색 요청을 입력 주소 기록과 36번 요청으로 바꾸는 함수이다.
        const metaRequest = next => {
            if (next !== 34 || !direct?.active) return request(next);
            direct.writeFound(local.state().immediate, network.client().configuration().getInt('rootServerBasePort'));
            return request(36);
        };
        return installNetstormMetaState(app, this._context, this._files, devices, network, { request: metaRequest, diagnostic: (kind, message) => console.info('Netstorm Meta State:', kind, message) });
    }

    // 직접 서버 접속 실패(State20) 뒤 메인 메뉴가 공개되면 번역한 안내를 한 번만 띄운다. cpppj UberGump의 directMetaFailed 소비와 같다(2026-12-24 EL-MPIP-1).
    #showDirectMetaFailure() {
        const app = this._live(), direct = tryNetworkClient(app)?.directMeta?.(); // 네트워크 Client가 아직 없는 실행(지역 Edit만 여는 구성)에서는 안내할 실패도 없다(2026-12-25 E3021).
        if (!direct?.takeFailure()) return;
        const tr = value => app._resources.translate(value);
        this._controls.startup.tell('<p>' + lanHtmlText(tr('Multiplayer server connection failed. Check the address and port.')) + '\n$Button=' + tr('OK') + ',Tell,Blank\n', 440, 0);
        app._clientGuide.pending().phase = ClientPhase.Dialog; app._displayDirty = true;
    }

    // 선택한 next6만 같은 Native Poll로 소비하며 일반 메뉴 요청/State를 새로 합성하지 않는다.
    pollMultiplayerFort() { const app=this._live();if(app._clientLocal.state().next[0]!==6)throw new Error('일반 Fort 복귀의 실제 next6 계약');return this.poll(); }

    // 메타 실패가 예약한 실제 next3을 같은 Native 메뉴 부모에 맡긴다. 별도 State 요청이나 공통 확정을 만들지 않는다.
    pollMainMenu() {
        const app=this._live();if(this._polling)throw new Error('앱 메뉴 State Poll 재진입');
        if(this._context.local.state().next[0]!==3)throw new Error('메타 복귀의 실제 next3 계약');
        if(app._campaignWorld?.session().connectionCallbackActive())return false;
        this._mainMenuPending=true;return this.poll();
    }

    // 미완료 접속 준비와 재접속 작업이 있으면 최종 반납을 미룬다.
    _busy() { return Boolean(this.#lanStarting || this.pendingConnectionWork()); }
    // State를 바꾸기 전에 같은 World보다 먼저 보류 입력/자기 LAN 창 참조를 반납한다.
    _closeInputs() { this.#multiplayer.close(); }
    // 메타 그림이 같은 Session의 실제 owner를 찾게 등록한다.
    _worldBound(world, owner) { registerMetaImageSession(world.session(), owner); }
    // 일반 요새(State6)도 같은 분배기가 처리한다.
    _ownsState(next) { return next === 6; }
    // 메뉴 공개 뒤 직접 접속 실패를 안내한다(2026-12-24 EL-MPIP-1).
    _menuOpened() { this.#showDirectMetaFailure(); }

    // 일반 요새(State6)의 결과/출처와 설치 후반을 맡는다. 맡은 결과는 { result }로 준다.
    _installOther(selected) {
        const app = this._live();
        if (selected === 6 && this._polling) {
            this._active?.install.dispose(); this._mainMenuPending=false;
            try { return { result: installNetstormMultiplayerFortState(app,this._context,this._devices,this._savedState,(battleOver)=>this._installPreparedFort(true,battleOver),{...this._controls,multiplayerOptions:()=>this.#multiplayer.showOptions()}) }; }
            finally { if(this._active?.world!==app._campaignWorld)this._active=null; }
        }
        return null;
    }

    // LAN World의 접속 상태와 인계받은 전투를 편집보다 먼저 처리한다.
    _pollBefore(next) {
        const app = this._live();
        if (this.#lanWorld && this.#lanWorld === app._campaignWorld && [8, 9, 10, 13, 14].includes(next)) {
            if (app._campaignWorld.session().connectionCallbackActive()) return { result: false };
            this._polling = true;
            try { const pending = app._campaignWorld.session().pollLocalConnectionStateAsync(); return { result: pending?.then ? pending.finally(() => { this._polling = false; }) : (this._polling = false, pending) }; }
            catch (error) { this._polling = false; throw error; }
        }
        if (next === 7) { // 1ah가 예약한 같은 next7은 현재 World 종류와 관계없이 같은 State7 부모가 처리한다(cpppj PollEditorState의 metaBattle).
            const network = app.platform.extensions.invoke('network.client', () => null, app);
            if (network?.pendingNativeBattle?.()) return { result: app._campaignWorld?.session().connectionCallbackActive() ? false : network.startPendingNativeBattle() };
        }
        if (next === 3 && this.#lanWorld && this.#lanWorld === app._campaignWorld) this._mainMenuPending = true; // 실제 연결 만료가 예약한 메뉴 복귀도 같은 Native 정리 부모가 소비한다.
        return null;
    }

    // Test Battle이 아닌 일반 요새의 next7이면 대기 중인 LAN 전투를 시작한다.
    _pollAfter(next) {
        const app = this._live();
        if (next === 7 && this._active?.world === app._campaignWorld && this._context.storage.ownerMode.fort && !this._context.gameplay.world.editor && !app._clientGuide?.current()) {
            if (app._campaignWorld.session().connectionCallbackActive()) return { result: false };
            const network = app.platform.extensions.invoke('network.client', () => { throw new Error('일반 State7의 같은 네트워크 Client 누락'); }, app), request = network.pendingLanBattle();
            if (request && !request.consumed) return { result: this.startLanBattle(request) }; // next/current/Zone의 검증과 확정은 원래 State7 부모만 수행한다.
        }
        return null;
    }

    // 현재 모달/자기 LAN 창을 먼저 정리한다.
    _disposeInputs() {
        this.#multiplayer.close();
        this.#lanProgress?.dispose();this.#reconnectNotice=false; this.#lanProgress=null; // 실패한 부분 생성도 World/Root보다 먼저 실제 HTML 인스턴스와 자식을 반납한다.
    }
    // 같은 Native 저장/방 반납을 최종 종료에서도 사용한다.
    _disposeOtherWorld() { if(this.#lanWorld&&this.#lanWorld===this._app._campaignWorld)this.#cleanupLanWorld(0);this.#lanWorld=null; }
    // 일반 요새의 입력/옵션 장치를 마지막에 반납한다.
    _disposeOwners() { this.#multiplayer.dispose(); }
}
