// CPP MetaConnectionRuntime의 World 없는 TCP10/11·UDP12 owner와 Root 접속/로그인을 연결한다.
import {registerPacketSourceType} from '../../../webpj/www/editor/client-packet-sources.js'; // 전송 출처 장부가 이 형식을 알아보게 등록한다. (2027-01-01 E3088 WB-CMAP-1)
import {pauseNativeMetaLoginFrame} from './native-login-packet-receivers.js'; // 메타→전투 초기 27h 보관 판정(2026-12-24 WB E3009).
import {installClientPacketDefaults} from '../../../webpj/www/core/client-campaign-transport.js';
import {installClientStateBattleStartReceivers} from './client-state-battle-start.js';
import {currentAllocationBytes} from '../../../webpj/www/core/current-allocation-bytes.js';
import {coreTechnologyWeight} from '../../../webpj/www/core/raw-player-notification.js';
import {LocalTcpTransport} from './local-tcp-transport.js';
import {LocalUdpTransport} from './local-udp-transport.js';
import {MissionNetwork} from './mission-network.js';
import {resolveRootServerEndpoint} from './root-server-endpoint.js';
import {installClientRootReplyReceiver} from './client-root-reply-receiver.js';
import {installClientMetaGeometryReceiver} from './client-meta-geometry.js';
import {installClientMetaParticipantObserver} from './client-meta-participant-observer.js';
import {sendClientMetaGameLogin} from './client-meta-game-login.js'; // 같은 현재 Client의 7ch 로그인이다.
import {notifyClientMetaMaster} from './client-meta-master-notify.js'; // 현재 Client의 원문 master 통지다.
import {installClientMetaParticipantAddReceiver} from './client-meta-participant-add.js';
import {installClientMetaBattleAddReceiver} from './client-meta-battle-add.js';
import {installClientMetaBattleRemoveReceiver} from './client-meta-battle-remove.js';
import {installClientMetaParticipantNameReceiver} from './client-meta-participant-name.js';
import {installClientMetaBattleDescriptionReceiver} from './client-meta-battle-description.js';
import {installClientMetaSailErrorReceiver} from './client-meta-sail-error.js';
import {installClientMetaParticipantMoveReceiver} from './client-meta-participant-move.js';
import {installClientMetaParticipantRemoveReceiver} from './client-meta-participant-remove.js';
import {installClientMetaPeerAddressReceiver} from './client-meta-peer-address.js';
import {installClientMetaGameLoginReceiver} from './client-meta-game-login-receive.js'; // 방장이 참가자의 7c 접속을 받는다.
import {installClientMetaBattleOptionsReceiver} from './client-meta-battle-options.js'; // 참가 때 서버가 보내는 보관 전투 옵션(67h)이다.
import {installClientLocalServerDiscovery} from './client-local-server-discovery.js';
import {startElectronLocalRoot} from './local-server-launch.js'; // 외부 R.exe 대신 실제 main 서버 준비를 기다린다.
import {runLocalServerConnectionStateAsync} from './local-server-connection-state.js'; // 실제36/38의 주소 선택과 현재 State 쓰기를 공유한다.
import {localServerDiscoveryGlobals,startLocalServerSearchAsync,continueLocalServerSearchAsync} from './local-server-discovery.js'; // 같은 Client 검색 토큰과 비동기 장치를 빌린다.
import {LocalMissionParentResult} from '../../../webpj/www/core/raw-local-mission-state.js'; // 공통 State 확정은 바깥 Run의 책임이다.
import {initializeClientChatManager} from '../../../webpj/www/core/client-chat-runtime.js'; // 현재 Chat manager를 원문 위치에서 다시 생성한다.
import {runNativeMetaConnectedStateAsync} from './native-meta-connected-state.js'; // 실제 연결 준비 상태를 같은 현재 Client에 연결한다.
import {runMetaLoginStateAsync} from './meta-login-state.js'; // 같은20~27 현재 블록과 실제 OS 완료를 공유한다.
import {installClientChallengeReplyReceiver} from './client-challenge-login-reply.js'; // 실제1Dh는 현재28/12의 Raw Run에 전달한다.
import {sendNativeMetaBattleDescription} from './native-meta-description-send.js'; // 현재 방장 권한과 실제71h 송신이다.
import {sendClientMetaData} from './client-meta-send.js'; // 전투 옵션은 현재 연결표의 실제 67h 송신을 사용한다.
// 지정한 x86 폭의 바이트만 쓴다. 현재 packet의 미작성 뒤 scratch를 지우지 않는다.
function put(bytes,at,value,width=4) { if(at<0||at>bytes.length||width>bytes.length-at)throw new RangeError('메타 요청 실제 쓰기 물리 부족');for(let byte=0;byte<width;byte++)bytes[at+byte]=value>>>(8*byte); } // 낮은 BYTE부터 지정 폭만 덮는다.
// 실제 존재 조회의 불리언만 허용한다. 미완료 Promise나 형식 오류를 서버 존재/부재로 간주하지 않는다.
function presence(value) { if(value&&typeof value.then==='function')return value.then(presence);if(typeof value!=='boolean')throw new TypeError('실제 서버 존재 조회의 불리언 응답 필요');return value; }
// 같은 실제 Client/Player/Registry와 장기 callback owner를 유지하며 생성 자체는 소켓을 열지 않는다.
// 방장 주소 문자열이 127.0.0.1인데 서버는 다른 PC에 있으면, 방장이 서버와 같은 PC에 있다는 뜻이므로 서버 주소로 바꾼다. 사용: reachableMasterAddress(NUL로 끝나는 주소, 연결 11의 20바이트 주소).
// cpppj의 R.exe는 자기 PC의 방장 주소를 127.0.0.1로 알린다(CP1547). 같은 PC의 서버면 받은 배열을 그대로 돌려준다. (2026-12-28 E3043)
export function reachableMasterAddress(address,server) {
    if(new TextDecoder().decode(address.subarray(0,10))!=='127.0.0.1\0')return address;
    return server[0]===2&&server[4]&&server[4]!==127?new TextEncoder().encode(Array.from(server.subarray(4,8)).join('.')+'\0'):address;
}
// World 없이 메타 서버 접속과 로그인을 관리하는 런타임 클래스이다.
export class MetaConnectionRuntime {
    #client;#ui;#tcp;#udp;#host;#launching=false;#connectingState=false;#searching=false; // 현재 Client·UI/보호 서버 장치와 중복 상태 실행 guard다.
    #pumping=false;#active=0;#disposed=false;#pending=new Set();#disposal=null; // 수신 대여·동기 송신·비동기 OS 완료/최종 Client 반납을 구별한다.
    #asyncPump=null;#awaitingDelivery=false; // 실제 slot4 순회와 그 수신기가 기다리는 Raw 상태 완료다.
    #connectedState=false; // 같은28~33 비동기 상태의 중첩 실행을 막는다.
    #loggingIn=false; // 같은20~27 접속 준비의 중첩 실행을 막는다.
    // 사용: new MetaConnectionRuntime(client,실제LanSocketPort,host,{progress,request,processState,tell,refreshInfo,options87,recreateHud,battleState,chatReceive}).
    constructor(client,channel,host,ui) {
        this.#host=host; // main 소유 서버는 Client 교체 때 종료하지 않는다.
        for(const name of ['progress','request','processState','tell','refreshInfo','recreateHud','battleState','chatReceive'])if(typeof ui?.[name]!=='function')throw new TypeError('메타 연결의 실제 UI/Run 장치 누락:'+name); // 원문 전체 callback owner를 같은 수명으로 보유한다.
        if(!(ui.options instanceof Uint8Array)||ui.options.length!==87||!client.playerRecords().initialized())throw new TypeError('메타 연결의 실제 Player/전역87BYTE 옵션 누락');this.#client=client;this.#ui=ui;
        const record=client.packetRecordOwner(),hooks={now:()=>client.wallSeconds()>>>0,players:()=>client.playerRecords().records(),delay:client.packetDelays(),execution:client.executionLedger(),executionChannel:'meta',record:(node,packet,length)=>record.write(false,node,packet,length),sent:(node,packet,length)=>record.write(true,node,packet,length),terminate:(node)=>{node.flags|=0x40;},close:()=>{},release:()=>{}}; // 현재 Client만 캡처하고 Meta/이전 World를 시계·기록 장치에 저장하지 않는다.
        this.#tcp=new LocalTcpTransport(client.playerRecords().records(),client.gameplayGlobals().server(),hooks,channel,client.connectionGlobals());this.#udp=new LocalUdpTransport(client.playerRecords().records(),client.gameplayGlobals().server(),hooks,channel,client.connectionGlobals(),this.#tcp.dispatch.registrations);installClientPacketDefaults(client,this.#tcp.dispatch);installClientRootReplyReceiver(client,host,this.#tcp.dispatch);installClientMetaGeometryReceiver(client,this.#tcp.dispatch);installClientMetaParticipantObserver(client,this.#tcp.dispatch);installClientMetaParticipantAddReceiver(client,this.#tcp.dispatch);installClientMetaBattleAddReceiver(client,this.#tcp.dispatch);installClientMetaBattleRemoveReceiver(client,this.#tcp.dispatch);installClientMetaParticipantNameReceiver(client,this.#tcp.dispatch);installClientMetaPeerAddressReceiver(client,this.#tcp.dispatch);installClientMetaBattleOptionsReceiver(client,this.#tcp.dispatch);installClientMetaGameLoginReceiver(client,this.#tcp.dispatch);installClientMetaBattleDescriptionReceiver(client,this.#tcp.dispatch);installClientMetaSailErrorReceiver(client,this.#tcp.dispatch);installClientMetaParticipantMoveReceiver(client,this.#tcp.dispatch);installClientMetaParticipantRemoveReceiver(client,this.#tcp.dispatch);installClientLocalServerDiscovery(client,this.#tcp.dispatch);
        for(const [type,length] of [[0x16,0xffff],[0x1c,0xffff],[0x1f,12],[0x1e,14]]){this.#tcp.dispatch.version(type,1,0);this.#tcp.dispatch.requireLength(type,length);} // 공통 실제 observer/NULL receiver를 보존하고 메타의 길이/버전만 확정한다.
        installClientChallengeReplyReceiver(client,this.#tcp.dispatch);
        // 메타에서 먼저 도착한 배정 상대27h를 State7 설치까지 같은 TCP 입력에 최대5초 보관한다. 장기 Client 값만 읽으므로 전투로 인계한 뒤에도 유효하다(cpppj CP1563, 2026-12-24 WB E3009).
        this.#tcp.setReceiveBarrier((connection,frame)=>{const game=client.gameplayGlobals(),storage=client.surfaceStorage();if(game.server().value||!game.player.playerKnown||!storage?.ownerMode.challenge||storage.ownerMode.battle)return false; /* cpppj처럼 모드 관문을 CS 조회보다 먼저 본다. */return pauseNativeMetaLoginFrame({server:Boolean(game.server().value),playerKnown:game.player.playerKnown,challengeMode:Boolean(storage?.ownerMode.challenge),battleMode:Boolean(storage?.ownerMode.battle),challenge:client.challengeGlobals(),owner:game.player.battleOwner>>>0,sender:connection.sender>>>0,frame});});
        installClientStateBattleStartReceivers(client,this.#tcp.dispatch); // 1ah/1bh 전투 시작은 메타 연결에서도 받는다(2026-12-18 E2801).
    }
    // 최종 반납 이후 새 OS 요청/송수신을 실행하지 않는다.
    #live() { if(this.#disposed)throw new Error('메타 최종 owner 반납 뒤 호출'); }
    // 실제 비동기 OS 요청을 끝까지 보유하고 caller의 실패를 최종 반납에서 중복 전파하지 않는다.
    #track(promise) { this.#pending.add(promise);promise.then(()=>this.#pending.delete(promise),()=>this.#pending.delete(promise));return promise; }
    // 실제 Node 주소만 식별하며 sender/현재 phase로 소유권을 추정하지 않는다.
    ownsConnection(connection) { return this.#tcp.ownsConnection(connection)||this.#udp.ownsConnection(connection); }
    // 같은 TCP/UDP/전체 callback owner만 배송한다. Node/주소/현재 슬롯을 다시 만들지 않는다.
    sharedNetwork() { this.#live();return new MissionNetwork({tcp:this.#tcp,udp:this.#udp,lifetime:this}); }
    // 현재 slot4의 flush→TCP Poll→UDP Poll이며 예외 뒤 guard를 반드시 반납한다.
    pump() { this.#live();this.#directDeadline();if(this.#pumping)throw new Error('메타 TCP/UDP 중첩 Poll 금지');if(typeof this.#ui.pendingState==='function')throw new Error('비동기 상태가 연결된 메타는 pumpAsync 필요');this.#pumping=true;try{this.#tcp.flush();this.#tcp.poll();this.#udp.poll();}finally{this.#pumping=false;} }
    // 실제 Raw Run이 끝날 때까지 FIFO 선두/Node depth를 유지하고 TCP 뒤 UDP의 같은 순회 위치로 복귀한다.
    pumpAsync() {
        this.#live();this.#directDeadline();if(this.#pumping)throw new Error('메타 TCP/UDP 중첩 Poll 금지');if(typeof this.#ui.pendingState!=='function')throw new Error('비동기 메타의 실제 상태 대여 없음');this.#pumping=true;
        const pendingState=()=>{const pending=this.#ui.pendingState();if(pending===null||pending===undefined)return null;if(typeof pending?.then!=='function')throw new TypeError('메타 수신의 실제 Raw 상태 Promise 필요');this.#awaitingDelivery=true;return Promise.resolve(pending).finally(()=>{this.#awaitingDelivery=false;});}; // 실제 F 뒤에만 현재 대여를 읽는다.
        const pending=(async()=>{this.#tcp.flush();await this.#tcp.pollAsync(pendingState,()=>this.#live());this.#live();await this.#udp.pollAsync(pendingState,()=>this.#live());})().finally(()=>{this.#pumping=false;if(this.#asyncPump===pending)this.#asyncPump=null;});this.#asyncPump=pending;return pending;
    }
    // 직접 서버 접속의 로그인 대기(26/27)가 15초를 넘으면 연결11을 끊고 다음 State를 20(실패)으로 쓴다. cpppj MetaConnectionRuntime::Pump의 기한 검사와 같다(2026-12-24 EL-MPIP-1).
    #directDeadline() { const direct=this.#ui?.direct;if(!direct)return;const state=this.#client.localStateGlobals().state();if(!direct.takeExpired(state.phase[0]>>>0,this.#client.wallSeconds()))return;this.#client.writeDiagnosticLog(9,'직접 메타 접속 로그인 시간 초과: '+direct.endpoint+'\n');this.#client.connectionGlobals().disconnect(11);state.next[0]=20; }
    // UI 종료 요청만 실제 비동기 수신 복귀를 기다릴 수 있다. 동기 callback 안의 정리는 기존처럼 거부한다.
    waitForCallbacks() { this.#live();if(this.#pumping&&!this.#awaitingDelivery)throw new Error('메타 동기 callback 안에서 종료 대기 금지');return this.#asyncPump?Promise.allSettled([this.#asyncPump]).then(()=>{}):null; }
    // Native cleanup은 현재 실제 수신 외곽이 복귀하기 전 전체 owner를 반납하지 않는다.
    callbackActive() { return this.#pumping; }
    // endpoint 지역80BYTE/기본 포트를 먼저 해석한 뒤 실제 TCP10/11 선택과 LAN OS 정책을 사용한다.
    connect(endpoint,port,challenge) {
        this.#live();this.#ui.direct?.arm(this.#client.wallSeconds()); // 직접 서버 접속이면 요청마다 새 15초 로그인 기한(2026-12-24 EL-MPIP-1).
        this.#tcp.allowRemotePeers(Boolean(this.#ui.direct?.active)); // 주소를 직접 입력한 접속만 공인 주소를 쓰고, 이 전송을 인계받는 전투도 같은 정책이다. 검색 접속은 LAN 한정으로 되돌린다(cpppj UseDirectServer, 2026-12-26 EL-RMT-01·04).
        const selected=resolveRootServerEndpoint(endpoint,port,()=>this.#client.configuration().getInt('rootServerBasePort'));return this.#track((async()=>{try{return await this.#tcp.connectPeerText(selected.host,selected.port,challenge?11:10);}catch(error){if(!(error instanceof TypeError)&&!(error instanceof RangeError))throw error;this.#client.writeDiagnosticLog(9,'메타 로컬 endpoint 접속 거부: '+error.message+'\n');return false;}})());
    }
    // 같은 현재 Core/TYPE 합계를 원문18BYTE 요청에 쓰고 실제 observer/선택10/11로 보낸다.
    sendRootLogin(connection) {
        this.#live();this.#active++;
        try{const client=this.#client,packet=new Uint8Array(78);currentAllocationBytes(packet);put(packet,0,1,1);put(packet,1,0x16,1);put(packet,2,0,2);put(packet,4,0,1);const serverSubscriber={value:0};client.nsInfoGlobals().readServerFields(client.localStateGlobals().state().phase[0x44/4]|0,undefined,undefined,serverSubscriber);put(packet,6,serverSubscriber.value,4);put(packet,5,1,1);put(packet,14,client.currentSubscriber(),4);const storage=client.surfaceStorage(),core=client.coreDataGlobals().read(client.gameplayGlobals().player,storage.ownerMode.challenge>>>0,{assertion:(line)=>client.writeDiagnosticLog(9,'Player.cpp Core 진단:'+line+'\n')});if(!(core instanceof Uint8Array))throw new RangeError('메타 요청의 실제 현재 Core 물리 누락');const weight=coreTechnologyWeight(core,{count:()=>storage.types.length,type:(index)=>({bit:storage.types[index].techBitIndex,level:storage.types[index].level})});put(packet,10,weight,4);return this.#tcp.sendMutable(connection,packet);}finally{this.#active--;}
    }
    // 원문 MetaRefresh(c6)는 별도 상태 요청/성공 ACK 없이 현재11로 같은 요청을 전송한다.
    refreshZones() { return this.sendRootLogin(11); }
    // 같은 12BYTE 헤더를 쓴 뒤 호출자의 부분 효과를 실행하고 현재 메타 TCP11로 송신한다.
    sendMetaStatus(writePayload) {
        this.#live();this.#active++;
        try{const packet=new Uint8Array(12);currentAllocationBytes(packet);put(packet,0,1,1);put(packet,1,0x1f,1);put(packet,2,12,2);if(typeof writePayload!=='function')throw new TypeError('메타 상태의 실제 payload writer 필요');writePayload(packet);this.#tcp.sendMutable(11,packet);}finally{this.#active--;}
    }
    // 같은 Client의 현재 연결표를 선택하며 이 Meta의 옛 TCP를 고정하지 않는다.
    sendMetaData(key,data,count) { this.#live();this.#active++;try{sendClientMetaData(this.#client,key,data,count);}finally{this.#active--;} }
    // 현재 방장 권한과 TCP11의 송신 관찰기를 사용한다.
    sendBattleDescription(bytes) { this.#live();this.#active++;try{const client=this.#client,game=client.gameplayGlobals();return sendNativeMetaBattleDescription(client.challengeGlobals(),{get localOwner(){return game.player.battleOwner;}},-1,bytes,0,{assertion:(...args)=>client.surfaceStorage().assertDisplay(...args),denied:()=>this.#ui.tell('MayNotBattleUpdate'),send:packet=>this.#tcp.sendMutable(11,packet)});}finally{this.#active--;} }
    // 현재 TCP9에 master와 자기 참가자의 7ch를 보낸다.
    sendMetaGameLogin() { this.#live();this.#active++;try{return sendClientMetaGameLogin(this.#client,(id,packet)=>this.#tcp.sendMutable(id,packet));}finally{this.#active--;} }
    // 현재 Client의 참가자 flags와 TCP11을 사용해 master를 통지한다.
    notifyMetaMaster() { this.#live();this.#active++;try{return notifyClientMetaMaster(this.#client);}finally{this.#active--;} }
    // 현재 Chat 재생성 뒤300BYTE의 작성 필드만 쓰고 같은11의 실제 observer가 길이를 확정한다.
    sendChallengeLogin() {
        this.#live();this.#active++;
        try {
            const client=this.#client;initializeClientChatManager(client);
            const packet=new Uint8Array(300);currentAllocationBytes(packet);put(packet,0,1,1);put(packet,1,0x1c,1);put(packet,2,0,2);put(packet,4,10,2);put(packet,6,78,2);
            const subscriber=client.currentSubscriber();put(packet,11,subscriber||0xffffffff,4);
            const state=client.localStateGlobals().state().current;put(packet,19,state[0x34/4],1);put(packet,20,state[0x48/4],4);put(packet,24,state[0x4c/4],2);
            const core=this.#currentCore();if(core.length<10)throw new RangeError('1Ch 현재 Core10BYTE 부족');packet.set(core.subarray(0,10),26);
            const storage=client.surfaceStorage(),weight=coreTechnologyWeight(this.#currentCore(),{count:()=>storage.types.length,type:(index)=>({bit:storage.types[index].techBitIndex,level:storage.types[index].level})});
            put(packet,36,weight,1);put(packet,37,0,4);put(packet,15,0,4);put(packet,8,78,2);put(packet,10,client.currentLanguage(),1);
            put(packet,37,0x200,4); // 느슨한 배포/CD 검사 제외 정책: 실제 비CD 플래그를 쓰며 CD 존재를 합성하지 않는다. (E1510)
            if(!client.nsInfoGlobals().passedDiags)put(packet,37,(packet[37]|packet[38]<<8)|0x800,4);
            const handle=client.gameplayGlobals().subscribers().handle(),end=handle.indexOf(0);if(end<0)throw new RangeError('1Ch 현재 handle의 실제 NUL 없음');const length=end+1;
            put(packet,45,length,1);packet.set(handle.subarray(0,length),46);return this.#tcp.sendMutable(11,packet); // +29h의 미작성DWORD는 현재 할당 입력 그대로다.
        } finally { this.#active--; }
    }
    // 현재 Player/메타 모드의 같은 Core를 각 원문 사용 위치에서 다시 읽는다.
    #currentCore() { const client=this.#client,storage=client.surfaceStorage(),core=client.coreDataGlobals().read(client.gameplayGlobals().player,storage.ownerMode.challenge>>>0,{assertion:(line)=>client.writeDiagnosticLog(9,'Player.cpp Core 진단:'+line+'\n')});if(!(core instanceof Uint8Array))throw new RangeError('메타 요청의 실제 현재 Core 물리 누락');return core; }
    // 실제20~27 부모다. 현재 NSInfo/소켓/UI를 빌리고 접속 준비 중 교체·최종 반납 뒤 쓰기를 거부한다.
    runLoginState(selected) {
        this.#live();if(this.#loggingIn)throw new Error('메타 로그인 상태 중첩 실행');const client=this.#client,state=client.localStateGlobals().state();this.#loggingIn=true;if(selected===20)this.#ui.direct?.markFailed(); // 직접 접속 실패면 메인 메뉴 안내를 예약한다(2026-12-24 EL-MPIP-1).
        const same=()=>{this.#live();if(client.localStateGlobals().state()!==state||state.current[0]!==selected)throw new Error('메타 로그인 준비 중 현재 State 교체');}; // 원문 void 접속의 완료값으로 현재 명령을 덮어쓰지 않는다.
        const call=(body)=>{this.#active++;try{const result=body();same();return result;}finally{this.#active--;}}; // 동기 callback이 원문 필드를 쓰기 전에 Client를 반납하지 못하게 한다.
        const invalid=()=>client.writeDiagnosticLog(9,'nextState.serverNum is invalid.\n'); // 원문의 같은 진단 문자열이다.
        const hooks={direct:()=>Boolean(this.#ui.direct?.active),progress:(text)=>call(()=>this.progress(text)),connect:(...args)=>this.connect(...args),status:(id)=>call(()=>this.#tcp.status(id)),open:(id)=>call(()=>this.#tcp.isOpen(id)),disconnect:(id)=>call(()=>client.connectionGlobals().disconnect(id)),request:(value)=>call(()=>this.#ui.request(value)),rootLogin:(id)=>call(()=>this.sendRootLogin(id)),challengeLogin:()=>call(()=>this.sendChallengeLogin()),
            rootEndpoint:(index)=>call(()=>{const bytes=new Uint8Array(80);client.nsInfoGlobals().readServerFields(index,bytes.subarray(0,79));if(!bytes[0])invalid();const end=bytes.indexOf(0);return Array.from(bytes.subarray(0,end),(byte)=>String.fromCharCode(byte)).join('');}),
            challengeEndpoint:(index)=>call(()=>{const servers=client.nsInfoGlobals().servers;if(index<0||index>=servers.length){invalid();throw new RangeError('원문 NULL challenge endpoint의 물리 읽기 거부');}return servers[index];}),
        };
        const pending=runMetaLoginStateAsync(state,selected,hooks,same).finally(()=>{this.#loggingIn=false;});return this.#track(pending);
    }
    // 같은 main 소유 서버를 실제 준비한다. State/Player/known/접속 성공은 쓰지 않는다.
    startLocalRoot(basePort,broadcastPort) { this.#live();return this.#track(startElectronLocalRoot(this.#host,basePort,broadcastPort)); }
    // 발견36/실제 로컬38 부모다. 같은 TCP11을 사용하고 다음/즉시26은 실제 접속 준비 뒤에만 쓴다.
    runLocalConnectionState(selected) {
        this.#live();if(this.#connectingState)throw new Error('로컬 접속 상태 중첩 실행');const state=this.#client.localStateGlobals().state();this.#connectingState=true;
        const same=()=>{this.#live();if(this.#client.localStateGlobals().state()!==state||state.current[0]!==selected)throw new Error('로컬 접속 준비 중 현재 State 교체');}; // 대기 중 다른 실제 명령을 이전 결과로 덮어쓰지 않는다.
        const call=(body)=>{this.#active++;try{return body();}finally{this.#active--;}}; // 동기 UI/정리 callback에서 전체 Client 반납을 막는다.
        const pending=runLocalServerConnectionStateAsync(state,selected,{direct:()=>Boolean(this.#ui.direct?.active),progress:(source,protocol)=>call(()=>this.progress(source,protocol)),closeDiscovery:()=>call(()=>{this.#udp.close();this.#client.connectionGlobals().disconnect(13);}),connect:(endpoint,port,challenge)=>this.connect(endpoint,port,challenge),localAddress:()=>this.#udp.localAddress(),request:(value)=>call(()=>this.#ui.request(value))},same).finally(()=>{this.#connectingState=false;});return this.#track(pending);
    }
    // 현재34/35의 같은 Client CRT와 실제 UDP12를 사용한다. 서버 존재 및 팔레트는 선택 시 실제 장치만 요구한다.
    runLocalServerSearchState(selected) {
        this.#live();const client=this.#client,state=client.localStateGlobals().state();if((selected!==34&&selected!==35)||state.current[0]!==selected||this.#searching)throw new Error('현재34/35 비중첩 검색 계약');const globals=localServerDiscoveryGlobals(client.localStateGlobals()),random=client.randomGlobals().crt;this.#searching=true;
        const same=()=>{this.#live();if(client.localStateGlobals().state()!==state||state.current[0]!==selected)throw new Error('로컬 검색 준비 중 현재 State 교체');}; // 비동기 완료가 이전 State에 쓰지 못하게 한다.
        const call=(body)=>{this.#active++;try{const result=body();same();return result;}finally{this.#active--;}}; // 동기 UI callback 뒤 현재 명령도 다시 확인한다.
        const port=()=>client.nsInfoGlobals().rootServerBroadcastPort>>>0,hooks={progress:()=>call(()=>this.progress('Searching for local %s server.',true)),open:()=>this.#udp.open(port()),broadcast:(packet)=>this.#udp.broadcast(packet,port()),wall:()=>client.wallSeconds(),palette:()=>call(()=>{if(typeof client.changeFortPalette!=='function')throw new Error('검색의 실제 팔레트 장치 미연결');return client.changeFortPalette();}),serverWindowExists:()=>call(()=>{if(typeof this.#ui.localServerExists==='function')return presence(this.#ui.localServerExists());if(typeof this.#host?.localRoot?.exists!=='function')throw new Error('검색의 실제 서버 존재 조회 미연결');return presence(this.#host.localRoot.exists());})};
        const pending=(selected===34?startLocalServerSearchAsync(state,globals,random,hooks,same):continueLocalServerSearchAsync(state,globals,random,hooks,same)).then(()=>LocalMissionParentResult.Commit).finally(()=>{this.#searching=false;});return this.#track(pending);
    }
    // State37 어댑터다. 안내→현재12/13 닫기→현재 포트→내부 서버 실제 준비→다음38이며 공통 확정은 caller다.
    launchLocalServer() {
        this.#live();const state=this.#client.localStateGlobals().state();if(state.current[0]!==37||this.#launching)throw new Error('현재37/비중첩 로컬 서버 시작 계약');this.#launching=true;
        const pending=(async()=>{let port,broadcastPort;this.#active++;try{this.progress('Becoming local %s server.',true);this.#udp.close();this.#client.connectionGlobals().disconnect(13);port=this.#client.configuration().getInt('rootServerBasePort');broadcastPort=this.#client.configuration().getInt('rootServerBroadcastPort');}finally{this.#active--;}await this.startLocalRoot(port,broadcastPort);this.#live();if(this.#client.localStateGlobals().state()!==state||state.current[0]!==37)throw new Error('내부 서버 준비 중 현재 State37 교체');state.next[0]=38;return LocalMissionParentResult.Commit;})();
        const tracked=pending.finally(()=>{this.#launching=false;});return this.#track(tracked);
    }
    // 현재 Client·NSInfo·연결표와 선택된 실제 UI를 State28~33에 결합한다.
    runConnectedState(selected) {
        this.#live();if(this.#connectedState)throw new Error('메타 연결 상태 중첩 실행');const client=this.#client,local=client.localStateGlobals(),game=client.gameplayGlobals(),state=local.state(),ns=client.nsInfoGlobals(),ui=this.#ui;this.#connectedState=true;if(selected===28)ui.direct?.answered(); // 로그인 응답을 받으면 직접 접속 기한을 지운다(2026-12-24 EL-MPIP-1).
        const same=()=>{this.#live();if(client.localStateGlobals().state()!==state||state.current[0]!==selected)throw new Error('메타 연결 준비 중 현재 State 교체');};
        const call=body=>{this.#active++;try{const value=body();same();return value;}finally{this.#active--;}};
        const required=(name,...args)=>{if(typeof ui[name]!=='function')throw new Error('메타 연결의 실제 UI 미연결:'+name);return ui[name](...args);};
        const cache={get index(){return local.cachedPeerIndex().value>>>0;},set index(v){local.cachedPeerIndex().value=v;},get value(){return local.cachedPeerValue().value>>>0;},set value(v){local.cachedPeerValue().value=v;},get battle(){return local.cachedPeerFieldA4().value>>>0;},set battle(v){local.cachedPeerFieldA4().value=v;},get slot(){return local.cachedPeerFieldA8().value>>>0;},set slot(v){local.cachedPeerFieldA8().value=v;}};
        const g={state,challenge:client.challengeGlobals(),player:game.player,cache,get zone(){return ns.zone>>>0;},set zone(v){ns.zone=v>>>0;},get metadataMode(){return local.metadataMode().value>>>0;},set metadataMode(v){local.metadataMode().value=v;},get connected(){return local.metaConnected().value>>>0;},set connected(v){local.metaConnected().value=v;},get notified(){return local.connectionNotified().value>>>0;},set notified(v){local.connectionNotified().value=v;},get gamePort(){return game.gameServerPort().value>>>0;}};
        const hooks={request:value=>call(()=>ui.request(value)),translate:text=>call(()=>client.translate(text)),progress:text=>call(()=>ui.progress(text)),tell:section=>call(()=>ui.tell(section)),modalSerial:()=>call(()=>required('metaModalSerial')),closeProgress:()=>call(()=>required('metaCloseProgress')),resetCamera:()=>call(()=>required('metaResetCamera')),display:()=>call(()=>required('metaDisplay')),rootLogin:id=>call(()=>this.sendRootLogin(id)),listen:port=>this.#tcp.listen(port),closePending:()=>call(()=>client.connectionGlobals().closePending()),closeConnection:id=>call(()=>client.connectionGlobals().disconnect(id)),open:id=>call(()=>this.#tcp.isOpen(id)),status:id=>call(()=>this.#tcp.status(id)),connect:(id,address,port)=>this.#tcp.connectPeerBytes(reachableMasterAddress(address,client.connectionGlobals().address(11)),port,id),notifyMaster:()=>call(()=>this.notifyMetaMaster()),sendLogin:()=>call(()=>this.sendMetaGameLogin())};
        const pending=runNativeMetaConnectedStateAsync(selected,g,hooks,same).finally(()=>{this.#connectedState=false;});return this.#track(pending);
    }
    // 같은 번역 결과에서 첫 고정 %s만 TCP/IP로 치환하고 실제 현재 HTML에 전달한다.
    progress(source,protocol=false) { this.#live();const text=this.#client.translate(source);this.#ui.progress(protocol?text.replace('%s','TCP/IP'):text); }
    // 같은 전역87BYTE를 실제 메타/전투 caller가 빌린다.
    get options() { return this.#ui.options; }
    // 현재 공통 등록표의 진단/장기 Client 설치 facade다.
    get dispatch() { return this.#tcp.dispatch; }
    // UI/World를 정리하기 전 현재 수신·송신·등록 callback 대여만 검사한다.
    assertCanDispose() { if(!this.#disposal&&(this.#pumping||this.#active||this.#tcp.dispatch.registrations.connectionCallbackActive()))throw new Error('메타 callback 복귀 전 최종 반납 금지'); }
    // 최종 Client 반납 전용이다. SharedNetwork를 인계한 World 전환에서는 등록 대여만 반납한다.
    dispose() { if(this.#disposal)return this.#disposal;this.assertCanDispose();this.#disposed=true;this.#disposal=(async()=>{const result=await Promise.allSettled([this.#tcp.dispose(),this.#udp.dispose()]);while(this.#pending.size)await Promise.allSettled([...this.#pending]);this.#client=this.#ui=null;const failed=result.find((entry)=>entry.status==='rejected');if(failed)throw failed.reason;})();return this.#disposal; } // 다른 Client/Source의 Registry 전체를 초기화하지 않는다.
}

registerPacketSourceType('meta',MetaConnectionRuntime); // 이 형식의 객체가 있으려면 이 모듈이 먼저 적재되므로 공개 전에 항상 등록된다.
