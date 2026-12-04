// 자연 Netstorm Client의 실제 장기 객체와 보호 MessagePort/메타 전송을 한 세대에 묶는다.
import {ClientLanConnectionGlobals} from './client-lan-connection-globals.js';
import {ClientLanNsInfoGlobals} from './client-lan-ns-info-globals.js';
import {ClientPacketRecord} from './client-packet-record.js';
import {MetaConnectionRuntime} from './meta-connection-runtime.js';
import {openClientLanPort} from './open-client-lan-port.js';
import {loadClientRootServerList} from './root-server-list-disk.js';
import {RawFileName} from '../../../webpj/www/core/raw-file-name.js';
import {clearMetaZoneRecords,clearMetaZoneMarker} from '../../../webpj/www/core/raw-meta-zone-cleanup.js';
import {assertClientConnectionIdle} from './client-disposal-guard.js';
// 사용: 자산 준비 뒤 new NetstormNetworkClient(app,host). 소켓은 ensureMeta(ui)에서만 연다.
export class NetstormNetworkClient {
    #app;#host;#open;#context;#client;#record;#names=new RawFileName(); // 같은 앱 세대/실제 장기 물리와 원문 파일명 고리다.
    #runtime=null;#ui=null;#channel=null;#opening=null;#closing=null;#disposed=false; // 실제 비동기 생성과 최종 반납을 같은 수명에 보유한다.
    // 명시 openChannel은 실제 Node MessageChannel 검사용 장치이며 제품은 보호 window 포트만 사용한다.
    constructor(app,host,{openChannel=()=>openClientLanPort(host,app._view())}={}) {
        const connections=app._clientConnections,ns=app._clientNsInfo,clock=app._gameClock,random=app._clientRandom,players=app._clientPlayers,gameplay=app._clientGameplay,storage=app._surfaceStorage,data=app._gameData;
        if(!(connections instanceof ClientLanConnectionGlobals)||!(ns instanceof ClientLanNsInfoGlobals)||!clock||!random||!players?.initialized()||!storage||!data||typeof openChannel!=='function')throw new Error('자연 Client 네트워크의 실제 장기 물리/자산 미설치');this.#app=app;this.#host=host;this.#open=openChannel;
        this.#context={connections,ns,clock,random,players,gameplay,storage,data,local:app._clientLocal,core:app._clientCoreData,activity:app._clientConnectionActivity,chat:app._clientChatWindows,subscriber:app._clientSubscriber};this.#record=new ClientPacketRecord(clock.time(),host.packetRecord);const delay=connections.packetDelays();delay.wall=()=>clock.time().wall;delay.random=()=>random.crt.next();
        const context=this.#context,borrow=(value)=>{this.#live();return value;},surface={ownerMode:storage.ownerMode,types:storage.types,gameAux:()=>storage.gameAux,assertDisplay:(...args)=>storage.assertDisplay(...args)}; // 실제 자식/TYPE를 복사하지 않고 같은 장기 표면을 빌린다.
        this.#client={...app._campaignChatClient(),edition:'patch1078',playerRecords:()=>borrow(players),connectionGlobals:()=>borrow(connections),localStateGlobals:()=>borrow(context.local),connectionActivityGlobals:()=>borrow(context.activity),chatWindowGlobals:()=>borrow(context.chat),coreDataGlobals:()=>borrow(context.core),gameplayGlobals:()=>borrow(gameplay),nsInfoGlobals:()=>borrow(ns),randomGlobals:()=>borrow(random),changeFortPalette:()=>{this.#live();return app._changeClientFortPalette(data.pathSpec('chalPal'));},currentSubscriber:()=>borrow(context.subscriber).mySubscriber().value>>>0,packetDelays:()=>borrow(connections).packetDelays(),executionLedger:()=>borrow(connections).executionLedger(),packetRecordOwner:()=>borrow(this.#record),wallSeconds:()=>borrow(clock).wallSeconds(),surfaceStorage:()=>borrow(surface),configuration:()=>borrow(data),gameDirectory:()=>'',files:()=>({fileNameOwner:()=>this.#names}),menu:()=>({showNativePacketTell:(section)=>{this.#live();return app._runScriptCommand({name:'Tell',argument:section});},receiveNativePacketChat:(packet)=>{this.#live();return app._receiveCampaignChat(packet);},runNativePacketState:()=>{this.#live();if(typeof this.#ui?.processState!=='function')throw new Error('현재 메타 State Run UI 미연결');return this.#ui.processState();}}),clearMetaZoneRecords:()=>clearMetaZoneRecords(context.local.metaZones(),{clearMarker:(index)=>clearMetaZoneMarker(context.local.metaZones().records,index,{destroy:(sid,flags)=>{this.#live();if(typeof this.#ui?.destroyMarker!=='function')throw new Error('현재 메타 마커의 실제 삭제 장치 미연결');this.#ui.destroyMarker(sid,flags);}})})};this.interpretOptions();
    }
    // 같은 앱 객체가 재초기화돼도 이전 Client 물리로 새 요청을 실행하지 않는다.
    #live() { if(this.#disposed||this.#app._clientConnections!==this.#context.connections)throw new Error('반납/교체한 자연 Client 네트워크'); }
    // 실제 현재 장기 조회 묶음이다. UI/전투 부모는 여기서 같은 Player/Core/표만 빌린다.
    client() { this.#live();return this.#client; }
    // 같은 Client 기록 owner이며 자동 open이나 성공 비트를 만들지 않는다.
    packetRecord() { this.#live();return this.#record; }
    // 옵션 해석은 현재 lag와 검색 포트를 갱신하고 기록 요청 DWORD만0으로 쓴다. 없는 포트 설정은 기존 값을 보존한다.
    interpretOptions() { this.#live();const {connections,data,ns}=this.#context;connections.packetDelays().selectLag(data.getInt('lag'));ns.rootServerBroadcastPort=data.readInt('rootServerBroadcastPort',ns.rootServerBroadcastPort).value;this.#record.requested=0; }
    // 현재 UI/87BYTE 옵션과 실제 보호 포트가 준비된 뒤 같은 메타 Source를 한 번만 공개한다.
    ensureMeta(ui) {
        this.#live();if(this.#runtime)return Promise.resolve(this.#runtime);if(this.#opening)return this.#opening;const options=this.#context.gameplay.battleOptionsOwner();if(ui?.options&&ui.options!==options)throw new Error('자연 Client의 같은87BYTE 옵션 필요');this.#ui={...ui,options};
        this.#opening=(async()=>{const channel=await this.#open();if(this.#disposed){channel.dispose();throw new Error('자연 Client 포트 준비 중 최종 반납');}this.#channel=channel;try{loadClientRootServerList(this.#client,this.#host);const runtime=new MetaConnectionRuntime(this.#client,channel,this.#host,this.#ui);this.#runtime=runtime;this.#context.connections.packetSources().publishMeta(runtime);return runtime;}catch(error){channel.dispose();this.#channel=null;throw error;}})();const pending=this.#opening;pending.then(()=>{if(this.#opening===pending)this.#opening=null;},()=>{if(this.#opening===pending)this.#opening=null;});return pending;
    }
    // 편집 소비자도 정리하기 전 같은 Native 표와 메타 callback 대여를 효과 없이 검사한다.
    assertCanDispose() { if(this.#closing)return;this.#live();this.#runtime?.assertCanDispose();assertClientConnectionIdle(this.#context.connections); }
    // 최종 Client 전용이다. callback/등록 대여가 살아 있으면 어떤 종료 store도 앞당기지 않는다.
    dispose() {
        if(this.#closing)return this.#closing;this.assertCanDispose();const runtime=this.#runtime;this.#context.connections.shutdownDevices();this.#disposed=true;const opening=this.#opening;
        this.#closing=(async()=>{let failure;try{if(runtime)await runtime.dispose();if(opening)await Promise.allSettled([opening]);}catch(error){failure=error;}finally{try{this.#record.close();}catch(error){failure??=error;}this.#channel?.dispose();this.#channel=null;this.#runtime=this.#ui=this.#client=this.#context=this.#record=this.#host=this.#open=null;this.#app=null;}if(failure)throw failure;})();return this.#closing;
    }
}
