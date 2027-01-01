// 자연 Netstorm Client의 실제 장기 객체와 보호 MessagePort/메타 전송을 한 세대에 묶는다.
import {DirectMetaServer} from './direct-meta-server.js'; // 직접 서버 접속 상태(2026-12-24 EL-MPIP-1).
import { difficultyGeyserCapacity } from '../../../webpj/www/core/ai-difficulty.js';
import { availableDifficulty, readDifficultyUnlocks } from '../../../webpj/www/core/difficulty-option.js';
import {ClientLanConnectionGlobals} from './client-lan-connection-globals.js';
import {ClientLanNsInfoGlobals} from './client-lan-ns-info-globals.js';
import {refreshClientNsInfo} from '../editor/client-ns-info-refresh.js';
import {calibrateClientMetaProjection,projectClientMetaObject} from './client-meta-projection.js';
import {animateClientMetaCamera,startClientMetaIntroCamera} from './client-meta-camera-rig.js';
import {refreshClientMetaParticipantCore} from './client-meta-participant-core.js';
import {acquireClientMetaIslandRig} from './client-meta-island-rig.js';
import {buildClientMetaParticipantImage} from './session-meta-participant-image.js';
import {bindClientMetaSpriteRefresh} from './client-meta-sprite-refresh.js';
import {inputClientMetaPointer} from './client-meta-pointer.js'; // 현재 World의 메타 포인터다.
import {drawClientMetaSprite} from './client-meta-sprite-draw.js'; // 현재 World의 원문 Sprite 출력이다.
import {pollClientMetaDisplay} from './client-meta-poll.js'; // 현재 Client의 주기 표시를 같은 화면에 연결한다.
import {buildClientMetaScene} from './client-meta-scene.js'; // 현재 Client의 존 장면을 같은 수명으로 실행한다.
import {ClientMetaSceneGumps} from '../editor/client-meta-scene-gumps.js'; // 실제 존 텍스트 소유자다.
import {leaveClientMetaDisplay} from './client-meta-leave.js'; // 현재 Session의 실제 메타 객체를 반납한다.
import {receiveClientMetaParticipantMove} from './client-meta-participant-move.js'; // 현재 Client의 22h 이동 수신이다.
import {receiveClientMetaSailError} from './client-meta-sail-error.js'; // 현재 Client의 25h 항해 실패다.
import {receiveClientMetaBattleDescription} from './client-meta-battle-description.js'; // 현재 전투 설명과 실제 표시를 연결한다.
import {receiveClientMetaParticipantName} from './client-meta-participant-name.js'; // 현재 Client의 88h 이름 수신이다.
import {receiveClientMetaBattleRemove} from './client-meta-battle-remove.js'; // 같은 Client의 전투섬 제거 수신이다.
import {receiveClientMetaBattleAdd} from './client-meta-battle-add.js'; // 같은 Client의 전투섬 생성 수신이다.
import {requestMenuPacket,htmlZsendPacket,refreshClientMetaPlayers} from './client-meta-requests.js'; // 메타 대화창의 서버 요청/이름표 갱신이다.
import {descendClientMetaZone} from './client-meta-descend.js'; // 영역 확인창의 하강 부모다.
import {joinClientMetaBattle,sailClientMetaParticipant,dispatchClientMetaSailInput} from './client-meta-sail.js'; // 현재 Client의 실제 항해·좌석·입력이다.
import {constructClientMetaParticipant} from './client-meta-participant-create.js';
import {receiveClientMetaParticipantRemove} from './client-meta-participant-remove.js'; // 현재 Client의 21h 이탈을 연결한다.
import {receiveClientMetaParticipantAdd} from './client-meta-participant-add.js'; // 현재 Client의 20h 수신 본문을 연결한다.
import {ClientMetaParticipantGumps} from '../editor/client-meta-participant-gumps.js'; // 참가자 이름표는 같은 실제 Gump 장치가 소유한다.
import {monitorClientMetaParticipant} from './client-meta-participant-monitor.js';
import {updateClientMetaBattle} from './client-meta-battle-display.js';
import {updateClientMetaParticipant} from './client-meta-participant-display.js';
import {clientMetaSeatPosition} from './client-meta-seat.js';
import {ProductLanRecoveryOwner} from './product-lan-recovery.js'; // CPP Client의 LanRecovery owner 지연 생성·반납·진단을 제품 Client에 둔다. (2026-12-09 WB04-E1868)
import {deleteClientSavedState} from '../../../webpj/www/editor/client-saved-state-delete.js'; // 결과별·Reset All 삭제의 Native/기록 파일 거래를 제품 Client에 둔다. (2026-12-09 WB04-E1870)
import {ClientPacketRecord} from './client-packet-record.js';
import {MetaConnectionRuntime} from './meta-connection-runtime.js';
import {openClientLanPort} from './open-client-lan-port.js';
import {loadClientRootServerList} from './root-server-list-disk.js';
import {RawFileName} from '../../../webpj/www/core/raw-file-name.js';
import {clearMetaZoneRecords,clearMetaZoneMarker} from '../../../webpj/www/core/raw-meta-zone-cleanup.js';
import {assertClientConnectionIdle} from '../../../webpj/www/editor/client-disposal-guard.js';
import {createCameraHomeState} from '../../../webpj/www/core/camera-home.js'; // 메타 홈 카메라의 원문 초기 상태다.
import {NetstormNetworkState} from './netstorm-network-state.js'; // 같은 자연 Client의 Raw 상태와 프레임/수신 대여다.
import {originalLanguageNumber} from '../../../webpj/www/platform/language-choice.js'; // 현재 로드한 언어를 기존 엔진 번호로 읽는다.
import {ClientChallengeGlobals} from './client-challenge-globals.js'; // 같은 자연 Client가 소유한 실제 CS만 빌린다.
import {prepareNativeFortDescend,prepareNativeFortDescendSnapshot} from './native-fort-preparation.js'; // World/loaded와 독립인 현재 Fort 준비 본문이다.
import {makeNetstormMultiplayerWindow} from './netstorm-multiplayer-window.js'; // 현재 Client HUD를 빌리는 옵션 창의 지연 공장이다.
import {NativeFortTail,makeNativeFortMissionSaveHooks} from './native-fort-tail.js'; // 같은 현재 Mission/Badges와 단일 난수의 저장 후단이다.
import {NativeFortCurrentNameDevices,selectConfiguredNewFort,selectRemoteFortPath} from './native-fort-current-name.js'; // 현재 이름/기본/원격 경로의 같은 Native 장치다.
import {NativeFortSnapshotCall,snapshotNativeCurrent} from './native-fort-snapshot.js'; // 전체 부모와 현재맵 두 독립 모드의 동기 저장 수명이다.
import {NativeFortNotify} from './native-fort-notify.js'; // 현재 State 통지와 같은 사용자 작업 파일의 이미지 저장이다.
import {RawFortBadgesGlobals} from '../../../webpj/www/core/raw-fort-badges-globals.js'; // NoWorld Client도 같은 장기 CRT 장부를 최초 한 번만 보유한다.
import {NativeFortObjects} from './native-fort-objects.js'; // 같은 현재 Pool/Hash·청크/섬의 객체/지형 저장이다.
import {writeNativeFortCoreData} from './native-fort-core-data.js'; // 현재 모드/고정 Player와 같은 시각·seed·SP의 저장 부모다.
import {NativeFortCoreRefresh} from './native-fort-core-refresh.js'; // 현재 Core 포인터/기술 bit와 자기 다이스 하한의 순수 갱신이다.
import {NativeFortContents} from './native-fort-contents.js'; // 같은 Player/Pool의 현재 기술과 재귀 내용물 저장이다.
import {snapshotNativeFortDeck} from './native-fort-deck.js'; // 같은 장기 Deck을 원문 저장 부모와 고정 stream에 연결한다.
import {NativeFortProductionDeck} from './native-fort-production-deck.js'; // 같은 Player Deck/공장 자료를 갱신하는 순수 동기 저장 어댑터다.
import {snapshotNativeFortTypeNames} from './native-fort-type-names.js'; // 같은 현재 Template/TYPE와 Native 진단의 TypeNames 저장이다.
import {NativeFortContentCursor,makeNativeFortChunkCursor} from './native-fort-save-cursors.js'; // 현재 내용물/공간을 한 동기 저장 동안 독립 탐색한다.
import {NativeFortSnapshotStreams,makeNativeFortTemplateState} from './native-fort-snapshot-streams.js'; // 현재 Template의 동기 stream 수명과 순수 State Get이다.
import {NativeFortSaveVirtual} from './native-fort-save-virtual.js'; // 동기 저장 호출이 같은 장기 물리만 빌리는 순수 가상 조회다.
import {LanBattleLobby} from './lan-battle-lobby.js'; // 같은 Client의 별도 실제 제어 TCP다.
import {NetstormLanLobbyUi} from './netstorm-lan-lobby-ui.js'; // 일반 Fort HTML/Poll·시작 예약의 실제 부모다.
import {reconnectBattleRoutes,createReconnectBattleWorldRequest} from './raw-reconnect-request.js'; // 재접속의 경로 캡처와 요청 생성을 CPP 효과 순서에 배치한다.
import {joinNativeTestBattle,dispatchNativeTestBattleInput,dispatchProductNativeBattleStart} from './native-join-test-battle.js'; // 같은 현재 Client의 직접1bh와 선행 저장 입력이다.
import {makeClientCampaignTransport} from './client-campaign-transport.js'; // 같은 실제 World/시계/전송을 제품 일반 부모에 제공한다.
import {generalBattleRecoveryContext} from './general-battle-recovery-context.js'; // 현재 World의 고정 전투 사본만 재접속 소비자에게 빌린다.
// 사용: 자산 준비 뒤 new NetstormNetworkClient(app,host). 소켓은 ensureMeta(ui)에서만 연다.
export class NetstormNetworkClient {
    #app;#host;#open;#context;#client;#record;#names=new RawFileName(); // 같은 앱 세대/실제 장기 물리와 원문 파일명 고리다.
    #pendingNativeBattle=null;#nativeBattle=null; // 1ah의 다음 Poll 예약과 진행 중인 Native State7 부모다.
    #direct=new DirectMetaServer(); // 사용자 입력 멀티플레이어 서버 직접 접속 상태다. 메타 런타임 교체와 무관하게 같은 Client 수명이다(2026-12-24 EL-MPIP-1).
    #runtime=null;#ui=null;#channel=null;#opening=null;#closing=null;#disposed=false; // 실제 비동기 생성과 최종 반납을 같은 수명에 보유한다.
    #devicesShutdown=false; // 실제 Native 장치는 menu/World 반납 앞에서 한 번만 최종 종료한다.
    #state=null;#activating=null; // 명시 메타 UI가 준비한 실제 상태 어댑터이며 자동 LAN 진입은 하지 않는다.
    #metaScene=null;#metaBuilding=false; // 현재 World·메뉴 세대와 존 장면 실행 수명을 함께 보관한다.
    #multiplayer=null; // 같은 Client 수명에 여러 옵션 창/부분 생성 자식을 보유하는 지연 UI owner다.
    #readOnlyForts=0; // 옵션 해석 때만 갱신하고 누락된 설정은 이전 DWORD를 유지하는 같은 Client의 저장 정책이다.
    #channelOpening=null;#lobbies=new Set();#lanUi=null; // 메타/LAN 공유 채널과 자기 제어 소켓의 반납 장부다.
    #battleTransports=new Set(); // 실제 Client가 만든 coordinator의 최종 OS 반납을 World 정리 뒤까지 보유한다.
    #reconnectRequest=null;#reconnectState=null; // 공통 ClientState에 게시한 현재 LAN 복구 요청과 그 큐다. 별도 전환 큐를 만들지 않는다.
    #lanRecoveryOwner; // CPP Client의 lanRecovery_ unique_ptr와 lanRecoveryClosed_ 표시에 대응한다. 생성 자체는 I/O가 없다. (2026-12-09 WB04-E1868)
    #checkpointDeleter; // Native 삭제와 별도 기록 삭제를 같은 거래 잠금으로 묶는 주입 장치다. 없으면 원래 직접 삭제를 유지한다. (2026-12-09 WB04-E1870)
    // 명시 openChannel은 실제 Node MessageChannel 검사용 장치이며 제품은 보호 window 포트만 사용한다.
    // createLanRecovery는 실제 복구 Client를 만드는 공장이며 없으면 Legacy 경로(원래 파일 factory)로 둔다. 렌더러 번들 안전을 위해 fs 의존 모듈을 직접 import하지 않고 공장으로 주입한다.
    // 같은 Client의 직접 서버 접속 상태를 LAN 선택·State19 요청·메인 메뉴 안내가 빌린다(2026-12-24 EL-MPIP-1).
    directMeta() { return this.#direct; }
    // Client의 장기 객체 자격을 확인하고 메타 전송에 필요한 상태를 준비한다.
    constructor(app,host,{openChannel=()=>openClientLanPort(host,app._view()),createLanRecovery=null,deleteLanRecoveryCheckpoint=null}={}) {
        const connections=app._clientConnections,ns=app._clientNsInfo,clock=app._gameClock,random=app._clientRandom,players=app._clientPlayers,gameplay=app._clientGameplay,storage=app._surfaceStorage,data=app._gameData;
        if(!(app._clientChallenge instanceof ClientChallengeGlobals)||!(connections instanceof ClientLanConnectionGlobals)||!(ns instanceof ClientLanNsInfoGlobals)||!clock||!random||!players?.initialized()||!storage||!data||typeof openChannel!=='function')throw new Error('자연 Client 네트워크의 실제 장기 물리/자산 미설치');
        // 실제 Client 자격 확인 뒤에만 같은 장기 CRT 장부를 최초 한 번 연결한다.
        const badges=(app._clientFortBadges??=new RawFortBadgesGlobals());this.#app=app;this.#host=host;this.#open=openChannel;
        this.#lanRecoveryOwner=new ProductLanRecoveryOwner(createLanRecovery); // 복구 owner 생성은 파일/검증기/JS를 실행하지 않는다.
        if (deleteLanRecoveryCheckpoint !== null && typeof deleteLanRecoveryCheckpoint !== 'function') throw new TypeError('복구 삭제 거래 장치 계약 위반');
        this.#checkpointDeleter=deleteLanRecoveryCheckpoint;
        this.#context={connections,ns,clock,random,players,gameplay,storage,data,badges,local:app._clientLocal,core:app._clientCoreData,activity:app._clientConnectionActivity,chat:app._clientChatWindows,subscriber:app._clientSubscriber,challenge:app._clientChallenge};this.#record=new ClientPacketRecord(clock.time(),host.packetRecord);const delay=connections.packetDelays();delay.wall=()=>clock.time().wall;delay.random=()=>random.crt.next();
        const context=this.#context,borrow=(value)=>{this.#live();return value;},surface={get ownerMode(){return storage.ownerMode;},get types(){return storage.types;},get chunks(){return storage.chunks;},get links(){return storage.links;},islands:{get records(){return storage.islands;}},gameAux:()=>storage.gameAux,checking:()=>storage.checking(),assertDisplay:(...args)=>storage.assertDisplay(...args),usesNativeTransmissionDevices:()=>storage.usesNativeTransmissionDevices()}; // 실제 자식/TYPE·현재 지도와 CPP islands.records 형태의 같은 섬 BYTE 표를 복사 없이 빌린다. Native guard는 같은 저장소 판정을 그대로 읽는다. (2026-12-09 WB04-E1840)
        // frameNumber는 실제 같은 Client 시계의 현재 DWORD이고 Native 활동 안내도 같은 실제 메뉴/경고 owner에서 제거한다.
        this.#client={...app._campaignChatClient(),edition:'patch1078',playerRecords:()=>borrow(players),connectionGlobals:()=>borrow(connections),localStateGlobals:()=>borrow(context.local),challengeGlobals:()=>borrow(context.challenge),connectionActivityGlobals:()=>borrow(context.activity),chatWindowGlobals:()=>borrow(context.chat),coreDataGlobals:()=>borrow(context.core),fortBadges:()=>borrow(context.badges),readOnlyForts:()=>{this.#live();return this.#readOnlyForts;},notifyFortTemplate:(slot)=>this.notifyFortTemplate(slot),saveFortSnapshot:(slot,battle)=>this.saveFortSnapshot(slot,battle),saveCurrentFort:(onlyIfPresent)=>this.saveCurrentFort(onlyIfPresent),setCurrentFortName:(name)=>this.setCurrentFortName(name),selectConfiguredNewFort:()=>this.selectConfiguredNewFort(),selectReconnectFort:()=>this.selectReconnectFort(),remoteFortPath:(owner)=>this.remoteFortPath(owner),gameplayGlobals:()=>borrow(gameplay),nsInfoGlobals:()=>borrow(ns),randomGlobals:()=>borrow(random),changeFortPalette:()=>{this.#live();return app._changeClientFortPalette(data.pathSpec('chalPal'));},currentSubscriber:()=>borrow(context.subscriber).mySubscriber().value>>>0,currentLanguage:()=>originalLanguageNumber(borrow(data).language??app.options.language),packetDelays:()=>borrow(connections).packetDelays(),executionLedger:()=>borrow(connections).executionLedger(),packetRecordOwner:()=>borrow(this.#record),wallSeconds:()=>borrow(clock).wallSeconds(),frameNumber:()=>borrow(clock).time().number>>>0,surfaceStorage:()=>borrow(surface),createFortSaveVirtual:()=>this.createFortSaveVirtual(),createFortSnapshotStreams:()=>this.createFortSnapshotStreams(),getFortTemplateState:(slot)=>this.getFortTemplateState(slot),createFortContentCursor:(parent)=>this.createFortContentCursor(parent),createFortChunkCursor:(area)=>this.createFortChunkCursor(area),saveFortTypeNames:(slot)=>this.saveFortTypeNames(slot),saveFortDeck:(slot,restrictions)=>this.saveFortDeck(slot,restrictions),saveFortTechnology:(slot)=>this.saveFortTechnology(slot),refreshFortCore:()=>this.refreshFortCore(),saveFortCoreData:(slot)=>this.saveFortCoreData(slot),saveFortObjects:(slot)=>this.saveFortObjects(slot),saveFortTerritory:(slot)=>this.saveFortTerritory(slot),saveFortMoney:(slot)=>this.saveFortMoney(slot),saveFortMission:(slot)=>this.saveFortMission(slot),saveFortBadges:(slot)=>this.saveFortBadges(slot),createFortMissionSaveHooks:()=>this.createFortMissionSaveHooks(),createFortProductionDeck:(restrictions)=>this.createFortProductionDeck(restrictions),prepareFortDescend:(territory,snapshot)=>this.prepareFortDescend(territory,snapshot),prepareFortDescendSnapshot:(territory)=>this.prepareFortDescendSnapshot(territory),configuration:()=>borrow(data),missionGeyserCapacity:original=>this.missionGeyserCapacity(original),gameDirectory:()=>'',files:()=>({fileNameOwner:()=>this.#names}),menu:()=>({showMultiplayerOptions:(context)=>this.multiplayerWindow().show(context),refreshMultiplayerOptions:(token)=>this.multiplayerWindow().refresh(token),removeNativePacketMessage:(kind,player,value)=>this.removeNativePacketMessage(kind,player,value),refreshNativePacketInfo:()=>this.refreshNativePacketInfo(),recreateNativePacketHud:()=>this.recreateNativePacketHud(),showNativePacketTell:(section)=>{this.#live();return app._openTell(section);},receiveNativePacketChat:(packet)=>{this.#live();return app._receiveCampaignChat(packet);},dispatchNativeBattleStart:(source,direct)=>this.dispatchNativeBattleStart(source,direct),currentNativeBattleSource:()=>this.#currentNativeBattleSource(),runNativePacketState:()=>{this.#live();if(typeof this.#ui?.processState!=='function')throw new Error('현재 메타 State Run UI 미연결');return this.#ui.processState();}}),clearMetaZoneRecords:()=>clearMetaZoneRecords(context.local.metaZones(),{clearMarker:(index)=>clearMetaZoneMarker(context.local.metaZones().records,index,{destroy:(sid,flags)=>{this.#live();if(typeof this.#ui?.destroyMarker!=='function')throw new Error('현재 메타 마커의 실제 삭제 장치 미연결');this.#ui.destroyMarker(sid,flags);}})})};
        // 현재 논리 화면 크기를 매 수신 시 같은 Client 수명에서 읽는다.
        this.#client.screenWidth=()=>{this.#live();return app._layout.logicalWidth;};this.#client.screenHeight=()=>{this.#live();return app._layout.logicalHeight;};
        // 같은 장기 Client의 실제 카메라 보정과 객체 투영만 노출한다.
        this.#client.calibrateMetaProjection=()=>{this.#live();return calibrateClientMetaProjection(app);};this.#client.projectMetaObject=(...args)=>{this.#live();return projectClientMetaObject(app,...args);};
        // 실제 Client 수명이 끝나면 카메라 공장도 장기 전역을 다시 빌릴 수 없다.
        this.#client.animateMetaCamera=(...args)=>{this.#live();return animateClientMetaCamera(app,...args);};this.#client.startMetaIntroCamera=()=>{this.#live();return startClientMetaIntroCamera(app);};
        // 참가자 생성에 필요한 장기 Core 장부 갱신을 같은 Client 수명에서 제공한다.
        this.#client.refreshMetaParticipantCore=()=>{this.#live();return refreshClientMetaParticipantCore(this.#client);};
        // 섬 Rig 공장도 같은 실제 Client 수명에서 현재 화면과 World를 빌린다.
        this.#client.acquireMetaIslandRig=(...args)=>{this.#live();return acquireClientMetaIslandRig(app,...args);};
        // 같은 Client 현재 Session의 실제 지형에서 참가자 bitmap을 생성한다.
        this.#client.buildMetaParticipantImage=(record)=>{this.#live();return buildClientMetaParticipantImage(this.#client,record);};
        // 참가자 표시 소유자는 메타 장면에서 빌리고 감시는 같은 현재 Client가 제공한다.
        this.#client.constructMetaParticipant=(gumps,record,packet,monitor)=>{this.#live();return constructClientMetaParticipant(app,this.#client,gumps,record,packet,monitor??(name=>monitorClientMetaParticipant(app,this.#client,name)));};
        // 추가 수신은 현재 Client와 Gump 공장을 빌린다.
        this.#client.receiveMetaParticipantAdd=packet=>{this.#live();return receiveClientMetaParticipantAdd(app,this.#client,packet,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction?.ui));};
        this.#client.joinMetaBattle=parameter=>{this.#live();return joinClientMetaBattle(this.#client,parameter);}; // 현재 좌석 진입이다.
        this.#client.sailMetaParticipant=position=>{this.#live();return sailClientMetaParticipant(this.#client,position);}; // 현재 자유 항해다.
        this.#client.dispatchMetaSailInput=(event,ui)=>{this.#live();return dispatchClientMetaSailInput(this.#client,event,ui);}; // 실제 입력의 항해 분기다.
        this.#client.receiveMetaBattleAdd=packet=>{this.#live();return receiveClientMetaBattleAdd(app,this.#client,packet);};
        this.#client.receiveMetaBattleRemove=packet=>{this.#live();return receiveClientMetaBattleRemove(this.#client,packet);}; // 현재 Client의 메타 전투섬 제거다. // 현재 Client의 메타 전투섬 생성이다.
        this.#client.receiveMetaParticipantName=packet=>{this.#live();return receiveClientMetaParticipantName(this.#client,packet);};
        this.#client.receiveMetaBattleDescription=packet=>{this.#live();return receiveClientMetaBattleDescription(app,this.#client,packet);}; // 현재 전투와 같은 가상 표시를 갱신한다.
        this.#client.receiveMetaSailError=packet=>{this.#live();return receiveClientMetaSailError(app,this.#client,packet);}; // 현재 객체와 UI에 안내를 연결한다.
        this.#client.receiveMetaParticipantMove=packet=>{this.#live();return receiveClientMetaParticipantMove(app,this.#client,packet);}; // 같은 현재 Client와 mutable 패킷을 사용한다. // 각 호출에 현재 CS·번역·표시를 빌린다.
        // 제거 수신은 같은 현재 Client의 Chat·Rig를 빌린다.
        this.#client.receiveMetaParticipantRemove=packet=>{this.#live();return receiveClientMetaParticipantRemove(app,this.#client,packet);};
        // 메타 입장 감시도 Client 반납 뒤 이전 전역을 다시 빌리지 않는다.
        this.#client.monitorMetaParticipant=name=>{this.#live();return monitorClientMetaParticipant(app,this.#client,name);};
        // 전투섬 표시도 같은 Client와 현재 CS·Pool 수명에서 갱신한다.
        this.#client.updateMetaBattle=battle=>{this.#live();return updateClientMetaBattle(app,this.#client,battle);};
        // 참가자 이름표와 객체 표시도 같은 Client 수명에서 갱신한다.
        this.#client.updateMetaParticipant=(participant,mask)=>{this.#live();return updateClientMetaParticipant(app,this.#client,participant,mask);};
        // 같은 Client의 실제 Renderer와 SHP 포구에서 전투 좌석을 계산한다.
        this.#client.metaSeatPosition=(participant,battle,seat)=>{this.#live();return clientMetaSeatPosition(app,this.#client,participant,battle,seat);};
        // 같은 Client의 현재 메타 표시 장치를 World 수명과 별도로 설치한다.
        bindClientMetaSpriteRefresh(app,()=>this.#live());this.interpretOptions();
    }
    // Native 활동 수신은 현재 실제 경고 owner에서만 해당 안내를 지운다. World/새 창을 만들지 않는다.
    removeNativePacketMessage(kind,player,value) { this.#live();const messages=this.#app._campaignProduction?.ui?.warnings();if(!messages)throw new Error('활동 안내 제거의 실제 현재 UI 미연결');return messages.remove(kind|0,player|0,value|0); }
    // 같은 앱 객체가 재초기화돼도 이전 Client 물리로 새 요청을 실행하지 않는다.
    #live() { if(this.#disposed||this.#app._clientConnections!==this.#context.connections||this.#app._clientLocal!==this.#context.local||this.#app._clientChallenge!==this.#context.challenge)throw new Error('반납/교체한 자연 Client 네트워크'); }
    // 현재 Client의 메타 표시와 Session 객체를 원문 순서로 반납한다.
    leaveMetaDisplay() { this.#live();if(this.#metaBuilding)throw new Error('메타 장면 실행 중 이탈 금지');const result=leaveClientMetaDisplay(this.#app,this.#client);this.#retireMetaScene();return result; }
    // 현재 World의 존 이름표를 반납하고 다음 세대와 섞지 않는다.
    #retireMetaScene() { if(this.#metaBuilding)throw new Error('메타 장면 실행 중 반납 금지');if(!this.#metaScene)return;this.#metaScene.gumps.dispose();this.#metaScene.releasePointer();this.#metaScene.release();this.#metaScene=null; }
    // 실제 Client·World·메뉴가 준비된 경우에만 같은 존 장면을 재구축한다.
    // 현재 메타 World의 원문 주기 표시를 실행한다.
    pollMetaDisplay() { this.#live();if(this.#devicesShutdown)throw new Error('메타 Poll의 World 반납 준비 완료');if(this.#metaBuilding)throw new Error('메타 장면 실행 중 Poll 금지');this.#metaBuilding=true;try{return pollClientMetaDisplay(this.#app,this.#client);}finally{this.#metaBuilding=false;} }
    // 현재 World와 UI에 맞는 메타 장면 Gump를 준비해 장면을 만든다.
    buildMetaScene() {
        this.#live();if(this.#devicesShutdown)throw new Error('메타 장면의 World 반납 준비 완료');if(this.#metaBuilding)throw new Error('메타 장면 중첩 실행 금지');const app=this.#app,world=app._campaignWorld,ui=app._campaignProduction?.ui,input=app._campaignUserInput;if(!world||!ui||!input||typeof input.bindMetaPointer!=='function'||!app._clientGump||!app._resources?.fonts)throw new Error('메타 장면의 현재 World/UI 미준비');
        if(this.#metaScene&&(this.#metaScene.world!==world||this.#metaScene.ui!==ui||this.#metaScene.input!==input))throw new Error('이전 메타 장면을 반납하지 않은 World/UI 교체');
        if(!this.#metaScene){const gumps=new ClientMetaSceneGumps(app._clientGump,ui,app._resources.fonts),draw=(...args)=>{this.#live();if(this.#devicesShutdown||app._campaignWorld!==world||app._campaignProduction?.ui!==ui)throw new Error('메타 Sprite의 이전 World/UI 수명');return drawClientMetaSprite(app,this.#client,...args);},release=world.factoryDisplay().bindMetaPixels(draw);let releasePointer;try{releasePointer=input.bindMetaPointer(event=>{this.#live();if(this.#devicesShutdown||app._campaignWorld!==world||app._campaignProduction?.ui!==ui||app._campaignUserInput!==input)throw new Error('메타 포인터의 이전 World/UI 수명');return inputClientMetaPointer(app,this.#client,event);});}catch(error){release();throw error;}this.#metaScene={world,ui,input,gumps,release,releasePointer};}
        this.#metaBuilding=true;try{return buildClientMetaScene(app,this.#client,this.#metaScene.gumps);}finally{this.#metaBuilding=false;}
    }
    // 실제 현재 장기 조회 묶음이다. UI/전투 부모는 여기서 같은 Player/Core/표만 빌린다.
    client() { this.#live();return this.#client; }
    // 같은 Client 시계의 현재 { wall, number }를 빌린다. 연결 감시의 프레임 벽시각/번호 조회에 사용한다. (2026-12-09 WB04-E1874)
    time() { this.#live();return this.#context.clock.time(); }
    // 필요할 때만 복구 owner를 생성하며 생성 자체는 I/O가 없다(CPP Client::LanRecovery 대응). 반납 뒤에도 같은 사본을 돌려준다.
    lanRecovery() { return this.#lanRecoveryOwner.lanRecovery(); }
    // MCP 진단은 새 저장소/파일을 만들지 않는다(CPP ExistingLanRecovery 대응). 생성된 사본만 돌려주며 없으면 null이다.
    existingLanRecovery() { return this.#lanRecoveryOwner.existingLanRecovery(); }
    // 실제 복구 Client 공장의 존재를 조회한다. 시작 질문의 읽기 경로 선택에 사용하며 파일을 만들지 않는다. (2026-12-09 WB04-E1872)
    hasRealLanRecovery() { return this.#lanRecoveryOwner.hasFactory(); }
    // 종료·Reset All·MOD 종료 사건 뒤에 writer/검증 사본을 반납한다(CPP DisposeLanRecovery 대응). 이후 생성·게시·쓰기를 함께 차단한다.
    disposeLanRecovery() { this.#lanRecoveryOwner.disposeLanRecovery(); }
    // 마지막 복구 검증/저장 실패의 순수 진단 사본이다. 새 파일을 만들지 않는다.
    lanRecoveryDiagnostics() { return this.#lanRecoveryOwner.diagnostics(); }
    // 결과별·Reset All 삭제의 Native/기록 파일 삭제·보존을 같은 거래로 묶는다(CPP SavedStateFiles.cpp:26 대응).
    // 기록 거래 유무와 무관하게 현재 Session 반납→검증 사본 해제→파일 삭제 순서를 지킨다.
    deleteSavedStateCheckpoint(fileNames, device) {
        this.#live();
        return deleteClientSavedState(fileNames, device, {
            retireRecovery: () => this.#app._campaignWorld?.session().retireRecovery(),
            clearPrepared: () => this.existingLanRecovery()?.clearPrepared(),
            deleteCheckpoint: this.#checkpointDeleter,
        });
    }
    // 같은 Client의 현재 Template/지도와 실제 Gump Route를 사용하며 마지막 동기 snapshot은 메뉴 부모가 제공한다.
    prepareFortDescend(territory,snapshot) { this.#live();return prepareNativeFortDescend(this.#client,this.#app._clientTemplates,{refreshProduction:()=>{this.#live();this.#app._clientGump.input().route(0x02000003,0,0,true);}},territory,snapshot); }
    // 같은 Native 입력의 준비와 실제 전체 Fort/파일 저장을 묶는다. 기존 callback형 API와 별도로 현재 저장 장치를 늦게 선택한다.
    prepareFortDescendSnapshot(territory) { this.#live();return prepareNativeFortDescendSnapshot(this.#client,this.#app._clientTemplates,{refreshProduction:()=>{this.#live();this.#app._clientGump.input().route(0x02000003,0,0,true);}},territory); }
    // 명시 Source 선택 장치는 원문의 현재7 Run 위치에서만 실행한다. 실제 State7 부모가 없으면 그 지점의 오류를 유지한다.
    joinNativeTestBattle(selectSource) { this.#live();return joinNativeTestBattle(this.#client,selectSource); }
    // Guide/Gump를 이미 통과한 일반 입력의 release/선행 저장/이름 관문을 같은 실제 파일 owner에 연결한다.
    testBattleInput(event,selectSource) { this.#live();return dispatchNativeTestBattleInput(this.#client,event,selectSource); }
    // 메뉴가 처음 선택할 때만 같은 HUD 공장을 빌리며 생성 자체로 창/State/소켓을 열지 않는다.
    multiplayerWindow() { this.#live();return this.#multiplayer??=makeNetstormMultiplayerWindow(this.#app); }
    // 한 동기 저장 호출의 순수 조회기를 같은 현재 저장소/보조 전역에서 만들며 World와 loaded를 요구하지 않는다.
    // 이미 준비한 같은 Meta Runtime만 돌려주며 조회로 만들지 않는다(E2774).
    metaRuntime() { this.#live();return this.#runtime??null; }
    // 현재 메타 UI의 실제 NSInfo 갱신만 실행한다. 다른 모드에 임시 성공 장치를 만들지 않는다.
    // 월드 설치 전 Native67h도 현재 Guide의 데모·Test Battle과 해금된 주 난이도로 기본 간헐천을 결정한다.
    missionGeyserCapacity(original) {
        this.#live();
        const app = this.#app, current = app._clientGuide?.current(), game = app._clientGameplay; // 실제 앱의 현재 미션/장기 전역이다.
        const mission = Boolean(current?.script && current.runtime && game.world.missionPost && !game.world.editor && !current.runtime.gate.demo && !current.runtime.mode64); // LAN·편집·데모는 제외한다.
        const get = key => app._gameData.getInt(key); // 동일 설정 원천을 소비 위치에서 다시 읽는다.
        return difficultyGeyserCapacity(original, availableDifficulty(get('difficulty'), readDifficultyUnlocks(get)), mission);
    }
    // 패킷 정보 표시를 현재 UI 또는 기본 장치로 새로 고친다.
    refreshNativePacketInfo() { this.#live();if(typeof this.#ui?.refreshInfo==='function')return this.#ui.refreshInfo();return refreshClientNsInfo(this.#app); }
    // 메타가 소유한 재생성 또는 현재 전투의 실제 Uber HUD를 같은 Client Gump 위에서 다시 만든다.
    recreateNativePacketHud() { this.#live();if(typeof this.#ui?.recreateHud==='function')return this.#ui.recreateHud();const hud=this.#app._campaignProduction?.hud;if(!hud)throw new Error('67h 현재 HUD 재생성 UI 없음');return hud.recreateForState(); }
    // 현재 저장 상태를 쓰는 Fort 저장 객체를 만든다.
    createFortSaveVirtual() { this.#live();const storage=this.#context.storage;return new NativeFortSaveVirtual(storage,storage.gameAux); }
    // 현재 Template의 한 동기 저장 호출이 보관할 고정 stream 표만 만들며 manager/current는 변경하지 않는다.
    createFortSnapshotStreams() { this.#live();return new NativeFortSnapshotStreams(this.#app._clientTemplates); }
    // 같은 Client의 현재 Template State를 순수 view로 읽거나 원문 최소28BYTE만 확장한다.
    getFortTemplateState(slot) { this.#live();return makeNativeFortTemplateState(this.#client,this.#app._clientTemplates).get(slot); }
    // Native ContentType은 같은 Client finder DWORD를 빌리며 독립 storage의 초기6으로 대체하지 않는다.
    createFortContentCursor(parent) { this.#live();const {storage,gameplay}=this.#context;return new NativeFortContentCursor(storage,gameplay,parent,()=>gameplay.finder.containedType); }
    // 현재 Pool/Hash/TYPE와 원문 청크 경계 변환만 한 저장 호출에 빌린다.
    createFortChunkCursor(area) { this.#live();return makeNativeFortChunkCursor(this.#context.storage,area); }
    // 현재 TypeNames만 원문 State/고정 stream에 저장하며 다른 Native snapshot child를 앞당기지 않는다.
    saveFortTypeNames(slot) { this.#live();return snapshotNativeFortTypeNames(this.#client,this.#app._clientTemplates,slot); }
    // 각 조회에서 현재 Guide runtime과 실제 저장 수명을 확인하는 원문 읽기 장치다.
    createFortMissionSaveHooks() { this.#live();return makeNativeFortMissionSaveHooks(()=>{this.#live();return this.#app._clientGuide?.current()?.runtime??null;}); }
    // 실제 저장 관문을 지난 요청만 같은 보호 호스트로 보내고 파일/루트를 미리 열지 않는다.
    #fortFiles() { const call=(method,...args)=>{this.#live();const api=this.#host.editorFiles;if(typeof api?.[method]!=='function')throw new Error('Native 통지의 실제 보호 파일 장치 미연결: '+method);return api[method](...args);};return{permissions:(name,mode)=>call('permissions',name,mode),write:(name,bytes)=>call('writeTemplate',name,bytes)}; }
    // 같은 현재 Guide의 장기 금지표를 빌리며 기본값 표를 새로 합성하지 않는다.
    #fortRestrictions() { this.#live();if(typeof this.#app._clientGuide?.restrictions!=='function')throw new Error('Native 전체 저장의 실제 Guide 금지표 미연결');return this.#app._clientGuide.restrictions(); }
    // 원래 Notify만 선택하며 전체 snapshot child를 앞당기지 않는다.
    notifyFortTemplate(slot) { this.#live();return new NativeFortNotify(this.#client,this.#app._clientTemplates,this.#context.gameplay.battleOptionsOwner(),this.#fortFiles()).changed(slot); }
    // 같은 실제 장기 물리의 Fort 또는 Battle 전체 부모를 호출별 독립 stream/State로 실행한다.
    saveFortSnapshot(slot,battle=false) { this.#live();const {storage,gameplay,clock}=this.#context;return new NativeFortSnapshotCall(this.#client,this.#app._clientTemplates,storage,gameplay.battleOptionsOwner(),this.#fortRestrictions(),this.createFortMissionSaveHooks(),this.#fortFiles(),()=>clock.unixSeconds()).run(slot,battle); }
    // 현재맵 wrapper의 선행 manager 관문과 Battle 뒤 owner/독립 Fort 재조회를 그대로 사용한다.
    saveCurrentFort(onlyIfPresent=false) { this.#live();const {storage,gameplay,clock}=this.#context;return snapshotNativeCurrent(this.#client,this.#app._clientTemplates,storage,gameplay.battleOptionsOwner(),this.#fortRestrictions(),this.createFortMissionSaveHooks(),this.#fortFiles(),()=>clock.unixSeconds(),onlyIfPresent); }
    // 실제 Native 현재 이름의 장기 자료와 선택된 편집 파일 장치만 연결한다.
    #fortNameDevices() { this.#live();const {gameplay,storage,data}=this.#context,names=this.#app._clientFort,call=(method,...args)=>{this.#live();const api=this.#host.editorFiles;if(typeof api?.[method]!=='function')throw new Error('Native 이름의 실제 보호 파일 장치 미연결: '+method);return api[method](...args);},work=gameplay.world.editor?{resolvePath:(path)=>call('resolve',path),remove:(path)=>call('remove',path)}:null,globals={owner:()=>gameplay.player.templateOwner,fort:()=>Number(storage.ownerMode.fort),editor:()=>gameplay.world.editor,mission:()=>Number(Boolean(this.#app._clientGuide?.current())),dirty:names.catalogDirty()},hooks={snapshot:()=>this.saveCurrentFort(false),notify:(slot)=>this.notifyFortTemplate(slot),state:(slot)=>this.getFortTemplateState(slot),refreshTitle:()=>{this.#live();return this.#app._refreshFortWindowTitle();},assertion:(line)=>this.#client.writeDiagnosticLog(0,'Fort 현재 이름 진단 '+line)};return new NativeFortCurrentNameDevices(names,this.#app._clientTemplates,data,globals,hooks,work,work?(path)=>call('resolve',path):null); }
    // 같은 실제 현재 버퍼/manager에 이름을 선택하며 World나 loaded 자격을 추가하지 않는다.
    setCurrentFortName(name) { this.#live();this.#fortNameDevices().set(name); }
    // 현재 설정의 newFort를 한 번 조회한 뒤 같은 전체 이름 장치에 전달한다.
    selectConfiguredNewFort() { this.#live();selectConfiguredNewFort(this.#context.data,(name)=>this.setCurrentFortName(name)); }
    // 복구 State7의 현재 이름을 저장 복구가 넣은 pending 이름으로 고른다. cpppj UberGump::SelectReconnectFortForState(00460980)와 같다.
    // 사용법: 일반 LAN 로그인 시작에서 재접속 표식(current[33])이 있을 때 한 번 부른다. 현재 State가 7이 아니거나 표식이 없으면 거부한다.
    // 2026-12-23 EL-9-85에서 추가: 전에는 설정 newFort 기본 이름을 골라 재기동한 쪽이 자기 Fort 대신 없는 기본 파일을 읽고 로그인에 실패했다.
    selectReconnectFort() {
        this.#live();const current=this.#context.local.state().current;if(current[0]!==7||!current[33])throw new Error('복구 Fort 이름 선택의 실제 State7/재접속 표식 누락');
        const pending=this.#app._clientFort.pendingBytes(),end=pending.indexOf(0),name=new Uint8Array((end<0?pending.length:end)+1);name.set(end<0?pending:pending.subarray(0,end)); // CPP string_view처럼 첫 NUL까지만 넘긴다.
        this.#fortNameDevices().setBytes(name);
    }
    // 현재 이름과 전체 signed owner를 읽는 원래 원격 Fort 경로 조회다. 파일 접근은 하지 않는다.
    remoteFortPath(owner) { this.#live();return selectRemoteFortPath(this.#app._clientFort,this.#context.data,owner,this.#context.gameplay.player.battleOwner,(expression)=>this.#client.writeDiagnosticLog(0,'Fort 원격 경로 진단 '+expression)); }
    // 현재 단일 게임 난수의 Money를 실제 새 섹션에 저장한다.
    saveFortMoney(slot) { this.#live();return new NativeFortTail(this.#client,this.#app._clientTemplates).saveMoney(slot); }
    // 같은 현재 Guide/Mission만 고정 stream에 저장하며 Guide를 진행하지 않는다.
    saveFortMission(slot) { this.#live();return new NativeFortTail(this.#client,this.#app._clientTemplates,this.createFortMissionSaveHooks()).saveMission(slot); }
    // 같은 장기 Client 장부의 현재 수량만 실제 Badges 섹션에 저장한다.
    saveFortBadges(slot) { this.#live();return new NativeFortTail(this.#client,this.#app._clientTemplates).badges(slot); }
    // 현재 객체만 같은 Hash/청크·직렬화 전역과 고정 stream에 저장한다.
    saveFortObjects(slot) { this.#live();const {storage,gameplay}=this.#context;return new NativeFortObjects(this.#client,this.#app._clientTemplates,storage,gameplay).objects(slot); }
    // 기존120BYTE와 현재 섬/지도·실제 난수로 Territory만 저장한다.
    saveFortTerritory(slot) { this.#live();const {storage,gameplay}=this.#context;return new NativeFortObjects(this.#client,this.#app._clientTemplates,storage,gameplay).territory(slot); }
    // CoreData의 자연 반환 뒤에만 같은 현재 Core·단일 난수와 실제 Client 시각을 사용한다.
    saveFortCoreData(slot) { this.#live();const {storage,gameplay,players,core,clock}=this.#context,refresh=new NativeFortCoreRefresh(storage,gameplay,players,core,this.#app._clientTemplates);return writeNativeFortCoreData(this.#client,this.#app._clientTemplates,slot,refresh,()=>clock.unixSeconds()); }
    // 현재 Core/Player와 같은 Pool의 기술·다이스만 갱신하며 저장/난수는 실행하지 않는다.
    refreshFortCore() { this.#live();const {storage,gameplay,players,core}=this.#context;return new NativeFortCoreRefresh(storage,gameplay,players,core,this.#app._clientTemplates).refresh(); }
    // 같은 현재 Player의 기술 부모를 먼저 캡처하고 Native 내용물을 고정 stream에 저장한다.
    saveFortTechnology(slot) { this.#live();const {storage,gameplay,players}=this.#context;return new NativeFortContents(storage,gameplay,players,this.#app._clientTemplates).technology(slot); }
    // 현재 Deck만 갱신/저장하며 World와 loaded 관문을 추가하거나 다른 child를 실행하지 않는다.
    saveFortDeck(slot,restrictions) { this.#live();return snapshotNativeFortDeck(this.#client,this.#app._clientTemplates,slot,this.createFortProductionDeck(restrictions)); }
    // CPP의 실제256DWORD 금지표를 같은 한 동기 호출에 빌리며 새 기본 표를 합성하지 않는다.
    createFortProductionDeck(restrictions) { this.#live();if(!(restrictions instanceof Uint32Array)||restrictions.length!==256)throw new TypeError('Native Deck의 같은256DWORD 금지표 필요');const {storage,gameplay,players}=this.#context;return new NativeFortProductionDeck(this.#client,storage,gameplay,players,restrictions,()=>gameplay.finder.containedType); }
    // 같은 Client 기록 owner이며 자동 open이나 성공 비트를 만들지 않는다.
    packetRecord() { this.#live();return this.#record; }
    // 옵션 해석은 같은 게임 포트/동시 접속 bool·lag/검색/저장 정책을 갱신한다. 누락 값은 보존하고 기록 요청만0으로 쓴다.
    interpretOptions() { this.#live();const {connections,data,ns,gameplay,local}=this.#context;ns.passedDiags=data.readInt('passedDiags',ns.passedDiags|0).value>>>0; /* cpppj InterpretFortFileOptions의 서버 진단 통과 값(E2772). */ gameplay.gameServerPort().value=data.readInt('gameServerPort',gameplay.gameServerPort().value|0).value>>>0;local.simulconnect().value=data.readInt('simulconnect',local.simulconnect().value?1:0).value!==0;data.readStringBytes('testBattleAddress',local.testBattleAddress());connections.packetDelays().selectLag(data.getInt('lag'));this.#readOnlyForts=data.readInt('readOnlyForts',this.#readOnlyForts|0).value>>>0;ns.rootServerBroadcastPort=data.readInt('rootServerBroadcastPort',ns.rootServerBroadcastPort).value;this.#record.requested=0; }
    // 메타와 대기실은 같은 보호 채널을 최초 한 번만 열며 서로의 자식 소켓은 소유하지 않는다.
    ensureChannel(){
        this.#live();if(this.#channel)return Promise.resolve(this.#channel);if(this.#channelOpening)return this.#channelOpening;
        const pending=(async()=>{const channel=await this.#open();if(this.#disposed){channel.dispose();throw new Error('자연 Client 포트 준비 중 최종 반납');}this.#channel=channel;return channel;})();this.#channelOpening=pending;
        pending.then(()=>{if(this.#channelOpening===pending)this.#channelOpening=null;},()=>{if(this.#channelOpening===pending)this.#channelOpening=null;});return pending;
    }
    // 현재 Player/시계/장부만 빌리며 Host/Join 전까지 실제 TCP를 열지 않는다.
    async createLobby(mods){const channel=await this.ensureChannel();this.#live();const context=this.#context,lobby=new LanBattleLobby(context.players.records(),context.players,()=>context.clock.wallSeconds(),channel,mods,context.connections.executionLedger());this.#lobbies.add(lobby);return lobby;}
    // 현재 게시된 같은 World만 실제 공장에 연결한다. 포트 대기 중 Client/World가 바뀌면 새 Source를 게시하지 않는다.
    async createBattleTransport(role,world,{network={},meta=null,modAdmission=null}={}){const channel=await this.ensureChannel();this.#live();if(this.#app._campaignWorld!==world)throw new Error('제품 전송 준비 중 현재 일반 World 교체');const wire=makeClientCampaignTransport(this.#client,role,world,this.#context.clock,channel,{network,meta,modAdmission});this.#battleTransports.add(wire);return wire;}
    // UI가 닫은 소켓도 실제 OS 반납 완료 전에는 Client 장부에서 빼지 않는다.
    releaseLobby(lobby){const pending=lobby.dispose();pending.then(()=>this.#lobbies.delete(lobby),()=>{});return pending;}
    // 첫 LAN 선택에만 실제 표시 owner를 만들며 현재 일반 Fort의 시작/취소를 연결한다.
    lanLobby(){this.#live();return this.#lanUi??=new NetstormLanLobbyUi(this.#app,this);}
    // 일반 State7 Poll은 이미 예약된 같은 요청만 빌린다. 조회 때문에 LAN UI/소켓을 새로 만들지 않는다.
    pendingLanBattle(){this.#live();return this.#lanUi?.battleRequest()??null;}
    // 일반 Fort/다른 World에서는 null이며 대기실의 다음 설정을 현재 전투로 오인하지 않는다.
    lanBattleContext(){this.#live();return generalBattleRecoveryContext(this.#app._campaignWorld);}
    // 미선택 Client에서는 LAN owner를 생성하지 않는다.
    closeLobby(retire=false){
        this.#live();
        // CPP CloseLanLobby처럼 실행 전 자기 복구 게시만 취소하며 현재7이나 다른 전환은 보존한다.
        const request=this.#reconnectRequest,local=this.#context.local,state=local.state();
        if(request&&!request.consumed&&state.current[0]!==7){
            this.#reconnectState?.cancel('LoadLanBattleWorld');
            if(state.next[0]===7){state.next[0]=0;local.zonePending().value=0;}
            this.#reconnectRequest=null;
        }
        if(retire)this.#lanUi?.retire();else this.#lanUi?.close(); // World/HUD 반납 때만 표시 부품까지 해제한다.
    }
    // 원문이 쓴 next 전체/Zone을 대기실 반납에서 보존하고 공통 큐에 다음 Tick의 설치를 게시한다.
    // 반환 요청은 실제 소비자가 같은 객체로 준비하며 조회/게시 중 World나 소켓을 만들지 않는다.
    postReconnectBattleWorld({prepared=null,routes=null,remoteSubscriber,modBattle=null}={}){
        this.#live();
        if(!Number.isInteger(remoteSubscriber)||remoteSubscriber<0||remoteSubscriber>0xffffffff)throw new RangeError('재접속 원격 후보 DWORD 범위');
        // Prepared/routes와 원문 Native 블록은 반납 효과 전에 캡처한다.
        const app=this.#app,local=this.#context.local,state=local.state(),hostState=app._clientGuide.pending(),effectiveRoutes=reconnectBattleRoutes(prepared,routes),next=state.next.slice(),zone=local.zonePending().value;
        this.closeLobby();
        if(effectiveRoutes)next[31]=effectiveRoutes.resolve(remoteSubscriber,next[31]);
        state.next.set(next);local.zonePending().value=zone;
        if(hostState.pending())throw new Error('다른 호스트 전환 대기 중 복구State7 인계');
        this.lanRecovery().clearPrepared();
        // C++ GeneralBattleStartRequest의 빈 벡터/미소비 초기값이며 새 명단/Zone 이미지를 합성하지 않는다.
        const request={...createReconnectBattleWorldRequest({prepared,routes:effectiveRoutes,handle:app._clientSubscriber.handle(),modBattle}),zone:new Uint8Array(0),storedZone:false,zoneToken:0,consumed:false};
        this.#reconnectRequest=request;this.#reconnectState=hostState;
        hostState.post({command:'LoadLanBattleWorld',argument:''});
        return{next:state.next,request};
    }
    // 읽기 거절의 Native 상태 복원 뒤 안내를 게시하고 같은 실패를 한 번 소비한다. 기존 다른 전환은 Post가 보존한다.
    postRecoveryReadFailure(){
        this.#live();this.#app._clientGuide.pending().post({command:'ModRecoveryFailed',argument:''});
        return this.lanRecovery().takeFailure();
    }
    // 같은 공통 큐의 LAN/복구 거절 항목만 Native Poll 뒤 소비한다. Poll 중 새 게시/교체는 다음 Tick에 남긴다.
    pollReconnectBattleWorld(poll,load,reject){
        this.#live();
        // 자기 항목이 아닌 Guide/메뉴 전환은 기존 소비자에게 그대로 남긴다.
        const queue=this.#app._clientGuide.pending(),command=queue.pendingCommand();
        if(this.#app._campaignWorld?.session().connectionCallbackActive())return true;
        // 부팅/설치에서 거절한 실제 실패도 Native Poll 뒤 빈 큐일 때만 게시한다. 이번 Tick에는 실행하지 않는다.
        // 복구 읽기 실패가 없으면 현재 LAN World의 MOD 입장 거절(송신 쪽)도 한 번 꺼내 cpppj UberGump처럼 ModLanAdmissionFailed로 게시한다. (2026-12-23 E2976 EL-9-14: 거절 이유 없이 재접속 질문으로 되돌아가던 차이 수정)
        const postFailure=()=>{
            this.#live();if(queue.pending())return false;
            const failure=this.existingLanRecovery()?.takeFailure();
            if(failure!==undefined){queue.post({command:'ModRecoveryFailed',argument:failure});return true;}
            const admission=generalBattleRecoveryContext(this.#app._campaignWorld)?.modBattle?.takeFailure()??null;
            if(admission===null)return false;
            queue.post({command:'ModLanAdmissionFailed',argument:admission});return true;
        };
        if(command!=='ModRecoveryFailed'&&command!=='ModLanAdmissionFailed'&&(queue!==this.#reconnectState||command!=='LoadLanBattleWorld')){
            // 다른 소비자의 이미 선택된 명령이 있으면 실패를 먼저 소비하지 않는다.
            const finish=handled=>(command===null&&postFailure())||handled||queue.pendingCommand()==='ModRecoveryFailed';
            const pending=poll();return pending?.then?pending.then(finish):finish(pending);
        }
        // 소비 전의 실제 요청만 빌리며 다른 게시로 바뀐 항목은 ClientState의 일련번호가 구별한다.
        const request=this.#reconnectRequest;
        const action=queue.takeAfterPoll(()=>{
            // CPP Tick과 같이 현재 World의 로컬 Poll이 맡지 않은 상태만 외부 분배기에 보낸다.
            const world=this.#app._campaignWorld,selected=world?.session().pollLocalConnectionState()??false;
            const completion=selected?.then?selected.then(handled=>handled||poll()):selected||poll();
            if(completion?.then)return completion.then(value=>{this.#live();return value;});
            this.#live();return completion;
        });
        // 실제 설치의 Promise는 앱 프레임이 끝까지 기다리며 같은 명령을 두 번 실행하지 않는다.
        const execute=value=>{
            if(!value){postFailure();return true;}
            if(value.command==='ModRecoveryFailed'||value.command==='ModLanAdmissionFailed'){
                if(typeof reject!=='function')throw new Error('복구 거절의 실제 메뉴/Tell 부모 미연결');
                return reject(value.command==='ModLanAdmissionFailed'?String(value.argument):undefined)??true; // MOD 입장 거절은 원인 문장을 같은 MOD LAN 창에 넘긴다.
            }
            if(value.command!=='LoadLanBattleWorld'||!request||request.consumed)throw new Error('LAN 복구의 실제 미소비 게시 요청 누락');
            if(typeof load!=='function')throw new Error('LAN 복구의 실제 State7 설치 부모 미연결');
            const loaded=load(request);return loaded?.then?loaded.then(()=>true):(loaded??true); // 실제 비동기 설치가 끝난 뒤에만 프레임에 소비 완료를 알린다.
        };
        return action?.then?action.then(execute):execute(action);
    }
    // 현재 UI/87BYTE 옵션과 실제 보호 포트가 준비된 뒤 같은 메타 Source를 한 번만 공개한다.
    ensureMeta(ui) {
        this.#live();if(this.#runtime)return Promise.resolve(this.#runtime);if(this.#opening)return this.#opening;const options=this.#context.gameplay.battleOptionsOwner();if(ui?.options&&ui.options!==options)throw new Error('자연 Client의 같은87BYTE 옵션 필요');this.#ui={...ui,options,direct:this.#direct,refreshInfo:ui?.refreshInfo??(()=>refreshClientNsInfo(this.#app)),metaFirst:ui?.metaFirst??(()=>this.pollMetaDisplay()),metaSecond:ui?.metaSecond??(()=>this.buildMetaScene()),metaThird:ui?.metaThird??(()=>refreshClientNsInfo(this.#app))}; // 별도 제공자가 없으면 같은 Client의 실제 HUD를 사용한다.
        this.#opening=(async()=>{const channel=await this.ensureChannel();this.#live();loadClientRootServerList(this.#client,this.#host);const runtime=new MetaConnectionRuntime(this.#client,channel,this.#host,this.#ui);this.#runtime=runtime;this.#context.connections.packetSources().publishMeta(runtime);return runtime;})();const pending=this.#opening;pending.then(()=>{if(this.#opening===pending)this.#opening=null;},()=>{if(this.#opening===pending)this.#opening=null;});return pending;
    }
    // 실제 현재 메타 소유자가 없으면 생성하거나 송신 성공을 합성하지 않는다.
    #currentMeta() { this.#live();if(!this.#runtime)throw new Error('현재 메타 송신 Runtime 미준비');return this.#runtime; }
    // 같은 현재 Runtime의 1fh 상태 송신에 원래 payload writer를 전달한다.
    sendMetaStatus(writePayload) { return this.#currentMeta().sendMetaStatus(writePayload); }
    // 대화창의 RequestMenu는 현재 연결 11로 서버 섹션을 요청한다(2026-12-18 E2780).
    requestMetaMenu(section) { this.#live();const client=this.#client;client.connectionGlobals().sendMutable(11,requestMenuPacket(section),client.playerRecords().records()); }
    // HTML $Zsend는 표시 부호화한 세 바이트열을 같은 현재 연결 11로 보낸다. 연결이 없으면 원문처럼 아무것도 보내지 않는다. (2026-12-18 WB04-E2800)
    sendHtmlZsend(first,second,third) { this.#live();const client=this.#client;client.connectionGlobals().sendMutable(11,htmlZsendPacket(first,second,third),client.playerRecords().records()); }
    // RefreshPlayers는 현재 CS 이름표와 정보창만 다시 만든다.
    refreshMetaPlayers() { this.#live();refreshClientMetaPlayers(this.#client); }
    // 원문 MetaRefresh(c6)는 현재 11로 루트 로그인 요청을 다시 보낸다.
    refreshMetaZones() { return this.#currentMeta().refreshZones(); }
    // 영역 확인창 Yes(a4)의 하강은 같은 Client 존 표·항해·메타 표시 반납·19 직접 실행을 순서대로 묶는다(2026-12-18 E2775).
    descendMetaZone(zone) {
        this.#live();const app=this.#app,client=this.#client;
        return descendClientMetaZone(client,zone,{
            challenge:()=>Boolean(app._surfaceStorage?.ownerMode.challenge),records:()=>client.localStateGlobals().metaZones().records,tell:name=>app._openTell(name),
            sendStatus:writer=>this.sendMetaStatus(writer),sail:position=>sailClientMetaParticipant(client,position),leaveDisplay:()=>this.leaveMetaDisplay(),
            state:()=>client.localStateGlobals().state(),processState:()=>this.#ui.processState(),
        });
    }
    // 같은 현재 Client의 연결표를 선택하는 67h 자료 송신을 전달한다.
    sendMetaData(key,data,count) { return this.#currentMeta().sendMetaData(key,data,count); }
    // 현재 연결된 메타 owner에 실제 전투 설명 바이트를 전달한다.
    sendMetaBattleDescription(bytes) { return this.#currentMeta().sendBattleDescription(bytes); }
    // 메뉴 부모가 실제 UI를 준비한 뒤 활성화한다. 이미 존재하는 Runtime/소켓/등록표는 재생성하지 않는다.
    activateState(ui) {
        this.#live();if(this.#state)return Promise.resolve(this.#state);if(this.#activating)return this.#activating;
        const pending=(async()=>{const runtime=await this.ensureMeta(ui);this.#live();const parent=this.#ui.parentState;
            // State19는 편집 장기 문맥의 실제 준비 부모를 선택하고 그 밖의 값은 제공된 부모에 넘긴다(E2768).
            this.#ui.parentState=selected=>{if(selected===19)return this.#installMetaState();if(typeof parent!=='function')throw new Error('자연 메타 상태의 실제 부모 미연결:parentState');return parent(selected);};
            const state=new NetstormNetworkState(this.#client,runtime,()=>this.#live(),this.#ui);this.#state=state;this.#ui.request=(value)=>state.request(value);this.#ui.processState=()=>state.run();this.#ui.pendingState=()=>this.#nativeBattle??state.pending();return state;})();this.#activating=pending;
        pending.then(()=>{if(this.#activating===pending)this.#activating=null;},()=>{if(this.#activating===pending)this.#activating=null;});return pending;
    }
    // cpppj UberMeta의 ResetCamera(004340d0): 현재 참가자 TYPE과 카메라 목표 한계로 메타 홈 위치를 옮긴다.
    #resetMetaCamera() {
        this.#live();const app=this.#app,world=app._campaignWorld;if(!world)throw new Error('메타 ResetCamera의 실제 Session 없음');
        const session=world.session(),camera=this.#client.gameplayGlobals().camera(),limits=camera.target().limits,state=createCameraHomeState();
        state.width=app._layout.logicalWidth;state.height=app._layout.logicalHeight;state.challengeType=this.#client.challengeGlobals().participantType;state.worldWidth=limits[0];state.worldHeight=limits[1];
        session.resetCamera(state,()=>{session.commitRequestedCamera(state.width,state.height);world.cameraApplied();});
    }
    // 같은 Client의 State19 준비를 호스트 편집 owner에 맡기고 메타 World 설치 뒤 Commit을 돌려준다.
    #installMetaState() {
        this.#live();const app=this.#app;
        return app.platform.extensions.invoke('multiplayer.installMetaState',()=>{throw new Error('State19의 실제 편집 장기 문맥 미연결');},app,this,value=>this.#state.request(value));
    }
    // 현재 메뉴의 Source 선택은 편집 State 부모의 같은 규칙을 빌린다. (2026-12-18 WB04-E2801)
    #currentNativeBattleSource() {
        this.#live();return this.#app.platform.extensions.invoke('battle.currentSource',()=>{throw new Error('현재 Native 전투 Source 선택 장치 미연결');},this.#app);
    }
    // 1ah(next7 예약)는 다음 Poll까지 Source와 Zone token을 보관하고, 1bh(current7)는 즉시 State 부모를 실행한다.
    dispatchNativeBattleStart(source,direct) {
        this.#live();
        return dispatchProductNativeBattleStart(source,direct,(selected,immediate)=>{
            if(immediate)return this.#runNativeBattle(selected);
            this.#pendingNativeBattle={source:selected,zone:this.#context.local.state().next[32]>>>0};
        });
    }
    // 예약 뒤 같은 next7/Zone token이 남아 있을 때만 다음 Poll이 소비한다. token은 재사용하지 않으므로 옛 예약은 적용되지 않는다.
    pendingNativeBattle() {
        this.#live();const pending=this.#pendingNativeBattle,next=this.#context.local.state().next;
        return pending&&next[0]===7&&(next[32]>>>0)===pending.zone?pending:null;
    }
    // 소비한 Source를 먼저 비워 동기 재진입의 새 예약을 덮지 않는다.
    startPendingNativeBattle() {
        const pending=this.pendingNativeBattle();if(!pending)throw new Error('예약한 Native 전투 next7 없음');
        this.#pendingNativeBattle=null;return this.#runNativeBattle(pending.source);
    }
    // 같은 Source의 State7 부모를 시작하고 수신 FIFO가 그 완료를 기다릴 수 있게 보관한다. 실패는 caller와 pumpAsync가 받는다.
    #runNativeBattle(source) {
        if(this.#nativeBattle)throw new Error('Native 전투 State 부모 재진입');
        const pending=this.#app.platform.extensions.invoke('battle.startNative',()=>{throw new Error('Native 전투의 실제 State 부모 미연결(EL-9d)');},this.#app,source);
        if(!pending?.then)return pending;
        this.#nativeBattle=pending;const clear=()=>{if(this.#nativeBattle===pending)this.#nativeBattle=null;};pending.then(clear,clear);return pending;
    }
    // 플랫폼 slot2/slot4가 같은 실제 Client의 활성 상태만 조회한다.
    // 제품에서는 State 전투의 Descend/View Meta가 next19~38을 예약한 첫 프레임에 실제 UI 장치로 상태 분배기를 만든다(E2769).
    pollState() {
        this.#live();if(this.#state)return this.#state.poll();
        const next=this.#context.local.state().next[0];if(next<19||next>38)return this.#activating?this.#activating.then(state=>state.poll()):false;
        return this.activateState(this.#naturalUi()).then(state=>{this.#live();return state.poll();});
    }
    // 자연 진입의 진행/Tell/HUD/서버 존재 조회는 현재 앱과 보호 호스트만 빌린다. 원문 cpppj UberGump의 같은 이름 장치에 해당한다.
    #naturalUi() {
        const app=this.#app; // 서버 존재 조회는 런타임이 보호 host의 비동기 localRoot.exists를 직접 선택한다.
        // 상태 실행 세 장치는 activateState가 실제 분배기로 바꾼다. 그 전 호출은 결선 오류다.
        const early=()=>{throw new Error('자연 메타 상태 분배기 준비 전 호출');};
        const serials=new WeakMap();let nextSerial=1;
        const serialOf=dialog=>{if(!dialog)return 0;if(!serials.has(dialog))serials.set(dialog,nextSerial++);return serials.get(dialog);};
        return {
            request:early,processState:early,pendingState:()=>this.#nativeBattle,
            progress:text=>app._showMissionLoading(text,app._clientGump.mapView()),
            // 1ah/1bh 전투 인계와 서버 41h Chat은 메뉴와 같은 현재 Client 장치를 쓴다(cpppj EnsureMetaConnectionSource).
            battleState:(source,direct)=>this.dispatchNativeBattleStart(source,direct),chatReceive:packet=>app._receiveCampaignChat(packet),refreshInfo:()=>refreshClientNsInfo(app),
            // 32 대기는 31이 연 창이 그대로인지 비교하므로 창마다 고유 번호를 돌려준다(cpppj GumpSerial).
            tell:section=>{app._openTell(section);return serialOf(app._mainMenu?.dialog);},
            metaModalSerial:()=>{const dialog=app._mainMenu?.dialog;return dialog?serialOf(dialog):undefined;},
            metaCloseProgress:()=>app._closeMissionLoading(),
            metaResetCamera:()=>this.#resetMetaCamera(),
            metaDisplay:()=>this.buildMetaScene(), // RefreshNativeMetaDisplay(true)의 전체 장면 생성이다.
            recreateHud:()=>{const hud=app._campaignProduction?.hud;if(!hud)throw new Error('67h 현재 HUD 재생성 UI 없음');return hud.recreateForState();},
        };
    }
    // 일반 Fort/Guide의 실제 부모가 같은 next를 소비하도록 번호만 빌린다. 상태/소켓을 먼저 변경하지 않는다.
    stateDestination() { this.#live();return this.#state?.destination()??0; }
    pumpState() { this.#live();const polling=this.#lanUi?.poll(),after=()=>{this.#live();return this.#state?.active()?this.#runtime.pumpAsync().then(()=>true):false;};return polling?.then?polling.then(after):after(); } // 같은 slot4의 실제 IO/Raw Run이 끝난 뒤 다음 Tick만 예약한다.
    // 같은 실제 메타 Run의 대여만 조회한다. 대기실 때문에 새 상태 owner를 생성하지 않는다.
    pendingRawRun() { this.#live();return this.#state?.pending()??null; }
    // 현재 입력이 시작한 LAN 준비만 같은 프레임의 입력 뒤쪽에서 기다린다. 새 UI/채널을 만들지 않는다.
    pendingInput() { this.#live();return this.#lanUi?.pendingInput()??null; }
    // UI 종료는 실제 Raw 복귀·같은 캡처의 IO·입력 준비를 기다리며 새 프레임을 시작하지 않는다.
    waitForCallbacks() { if(this.#closing)return this.#closing;this.#live();const pending=[this.#runtime?.waitForCallbacks(),this.#lanUi?.pendingPoll(),this.#lanUi?.pendingInput()].filter(value=>value?.then);return pending.length?Promise.all(pending).then(()=>{}):null; }
    // 편집 소비자도 정리하기 전 같은 Native 표와 메타 callback 대여를 효과 없이 검사한다.
    assertCanDispose() { if(this.#closing)return;this.#live();if(this.#lanUi?.pendingPoll())throw new Error('LAN 실제 프레임 순회 반납 전 Client 종료');this.#runtime?.assertCanDispose();assertClientConnectionIdle(this.#context.connections); }
    // Native Client는 현재 상태로 유지하고 Source/Node/listener만 먼저 닫는다. World snapshot은 그 뒤 같은 Client를 빌린다.
    shutdownForWorldRetirement() { this.assertCanDispose(); this.#retireMetaScene(); if(!this.#devicesShutdown){this.#context.connections.shutdownDevices();this.#devicesShutdown=true;} }
    // 최종 Client 전용이다. callback/등록 대여가 살아 있으면 어떤 종료 store도 앞당기지 않는다.
    dispose() {
        if(this.#closing)return this.#closing;this.assertCanDispose();const runtime=this.#runtime;this.shutdownForWorldRetirement();
        // CPP 전체 Client 반납은 실행 전 자기 LAN 설치도 취소한다. 새 Client/다른 Guide 명령은 건드리지 않는다.
        this.#reconnectState?.cancel('LoadLanBattleWorld');this.#reconnectRequest=null;this.#reconnectState=null;
        this.disposeLanRecovery(); // MOD 종료 사건 뒤에 저장 게시/늦은 callback을 닫는다(CPP ClientMain 307/753/1499 대응). 이후 lease도 Native open 전 거절된다.
        const state=this.#state?.dispose(),lan=this.#lanUi?.dispose();this.#multiplayer?.dispose();this.#multiplayer=null; // 동기 앱 destroy가 Root를 반납하기 전에 자기 Gump를 먼저 닫는다.
        this.#disposed=true;const opening=this.#opening,channelOpening=this.#channelOpening;
        this.#closing=(async()=>{
            let failure;
            try{if(lan)await lan;}catch(error){failure=error;}
            const results=await Promise.allSettled([...this.#lobbies].map((lobby)=>lobby.dispose()).concat(runtime?[runtime.dispose()]:[]));
            for(const result of results)if(result.status==='rejected')failure??=result.reason; // 한 자식 실패도 나머지 실제 소켓의 반납을 건너뛰지 않는다.
            const battles=await Promise.allSettled([...this.#battleTransports].map((wire)=>wire.dispose()));for(const result of battles)if(result.status==='rejected')failure??=result.reason;this.#battleTransports.clear(); // 동기 앱/Session 정리 뒤 실제 전투 소켓의 종료 완료까지 기다린다.
            await Promise.allSettled([opening,channelOpening,state,this.#activating].filter(Boolean));
            try{this.#record.close();}catch(error){failure??=error;}
            try{this.#context.challenge.dispose();}catch(error){failure??=error;}
            this.#channel?.dispose();this.#channel=null;this.#runtime=this.#ui=this.#client=this.#context=this.#record=this.#host=this.#open=this.#state=this.#lanUi=null;this.#app=null;
            if(failure)throw failure;
        })();return this.#closing;
    }
}
