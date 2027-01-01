// CPP CompositeMissionTransport의 현재 ID별 조정과 동일한 OS owner/등록표 인계를 Electron에 연결한다.
import {registerPacketSourceType} from '../../../webpj/www/editor/client-packet-sources.js'; // 전송 출처 장부가 이 형식을 알아보게 등록한다. (2027-01-01 E3088 WB-CMAP-1)
import {LocalMissionTransport} from '../../../webpj/www/core/local-mission-transport.js';
import {CompositeTransportRole} from '../../../webpj/www/core/composite-mission-transport.js';
import {PacketRegistrationTable} from '../../../webpj/www/core/packet-registration-table.js';
import {RawConnectionRegistry,registerConnectPacketReceiver} from '../../../webpj/www/core/raw-connection-registry.js';
import {currentTransportToken,transportPollResult} from '../../../webpj/www/core/raw-transport-polling.js';
import {EditorLocalTransport} from '../../../webpj/www/editor/editor-local-transport.js';
import {LocalTcpTransport} from './local-tcp-transport.js';
import {MissionNetwork,bindInheritedMissionNetwork,sharesMissionNetwork} from './mission-network.js';
import {MetaConnectionRuntime} from './meta-connection-runtime.js'; // 메타 구현이 있는 경로에서는 실제 typed owner만 weak로 식별한다.
const ROLE=CompositeTransportRole,SLOTS=22,PENDING=32; // 원문 역할과 정상/pending 표의 물리 폭이다.
// 같은 현재 서버 참조를 조회하며 인계에서 값을 성공 상태로 바꾸지 않는다.
function liveServer(source) { if(typeof source==='function')return()=>Boolean(source());if(source&&typeof source==='object'&&'value'in source)return()=>Boolean(source.value);if(typeof source==='boolean')return()=>source;throw new TypeError('복합 전송의 현재 server 참조 필요'); }
// 새 World가 제공하는 다섯 실제 효과를 사용 전에 검사한다.
function hooksInput(hooks) { for(const key of ['now','record','terminate','close','release'])if(typeof hooks?.[key]!=='function')throw new TypeError('복합 전송의 실제 장치 누락:'+key);return hooks; } // 원문 필수 효과마다 검사한다.

// 내부·Editor·TCP·UDP를 같은 Registry/등록표/전역 ID 순회로 조정한다. 생성은 OS 연결을 열지 않는다.
export class ElectronCompositeMissionTransport {
    // 현재 역할·Player/server 물리와 World hooks/lifetime·실제 문서 포트다.
    #role;#players;#serverSource;#server;#hooks;#globalsLifetime;#channel;
    // 같은 두 표와 기존 메타 callback 전체 owner/선택적 typed source를 보유한다.
    #registry;#registrations;#inheritedNetwork;#metaSource=null;
    // 실제 하위 owner이며 UDP는 메타에서 전달된 경우에만 존재한다.
    #internal=null;#editor=null;#tcp=null;#udp=null;
    // 동기 Poll 대여와 비동기 OS 완료/명시 최종 반납을 구별한다.
    #polling=false;#pending=new Set();#disposed=false;#disposal=null;
    // 사용: create와 같은 인자다. channel은 새 TCP가 필요한 경우 실제 LanSocketPort여야 한다.
    constructor(role,players,server,hooks,registry,globalsLifetime,channel=null,network={}) {
        if(!globalsLifetime||!(registry instanceof RawConnectionRegistry)||!(players instanceof Uint8Array)||players.length!==1620)throw new TypeError('복합 전송의 실제 Client 물리/Registry/Player9 누락');if(!Object.values(ROLE).includes(role))throw new TypeError('지원하지 않는 복합 전송 역할');
        this.#role=role;this.#players=players;this.#serverSource=server;this.#server=liveServer(server);this.#hooks=hooksInput(hooks);this.#globalsLifetime=globalsLifetime;this.#channel=channel;this.#registry=registry;
        const inherited=new MissionNetwork(network);this.#registrations=inherited.tcp?.dispatch.registrations??inherited.editor?.dispatch.registrations??new PacketRegistrationTable();bindInheritedMissionNetwork(inherited,role,registry,this.#registrations,hooks);this.#inheritedNetwork=inherited.lifetime;this.#editor=inherited.editor;this.#tcp=inherited.tcp;this.#udp=inherited.udp;
        if(role===ROLE.Editor){if(!this.#editor)this.#editor=new EditorLocalTransport(players,server,hooks,registry,this.#registrations);}else if(role!==ROLE.LanClient)this.#internal=new LocalMissionTransport(players,server,hooks,registry,this.#registrations);
        if(this.#internal)registerConnectPacketReceiver(this.#internal.dispatch,registry); // CPP 내부 backend와 같은 실제 type1 통지를 연결하며 웹 전용 내부 역할의 제외 경계는 유지한다.
        if(!this.#tcp&&(role===ROLE.LanHost||role===ROLE.LanClient))this.#tcp=new LocalTcpTransport(players,server,hooks,channel,registry,this.#registrations);
    }
    // 같은 생성 계약을 명시하는 정적 입구이며 원문처럼 생성 단계에 성공/Ready를 쓰지 않는다.
    static create(...args) { return new ElectronCompositeMissionTransport(...args); }
    // 최종 반납 뒤 죽은 owner를 다시 사용하지 않게 한다.
    #live() { if(this.#disposed)throw new Error('복합 전송 최종 반납 뒤 호출'); }
    // 실제 OS 완료를 보유하되 호출자의 정상 실패 처리를 최종 반납에서 다시 실패시키지 않는다.
    #track(value) { if(!value||typeof value.then!=='function')return value;const promise=Promise.resolve(value);this.#pending.add(promise);promise.then(()=>this.#pending.delete(promise),()=>this.#pending.delete(promise));return promise; }
    // SharedNetwork는 기존 다섯 owner를 보관하며 연결/주소/현재 슬롯을 다시 만들지 않는다.
    sharedNetwork() { this.#live();return new MissionNetwork({tcp:this.#tcp,udp:this.#udp,lifetime:this.#inheritedNetwork,composite:this,editor:this.#editor}); }
    // 현재 자기 coordinator/두 표/네 실제 owner 정체성을 확인한다.
    sharesNetwork(network) { return sharesMissionNetwork({tcp:this.#tcp,udp:this.#udp,lifetime:this.#inheritedNetwork,editor:this.#editor},network,this.#registry,this.#registrations,this); }
    // 같은 네트워크의 선택적 메타 owner만 weak로 식별하며 없는 메타를 만들지 않는다.
    bindMetaSource(source) { this.#live();if(source&&(!(source instanceof MetaConnectionRuntime)||!this.sharesNetwork(source.sharedNetwork())))throw new Error('실제 Composite/Meta network 정체성 불일치');this.#metaSource=source?new WeakRef(source):null; }
    // 현재 존재하는 같은 메타 owner만 반환한다.
    metaSource() { return this.#metaSource?.deref()??null; }
    // 새 TCP 소켓이 생기기 전에만 기존 장치의 MOD 정책을 고정한다.
    setModAdmission(policy) { this.#live();if(!this.#tcp)throw new Error('MOD 입장에는 실제 TCP 전송이 필요합니다.');this.#tcp.setModAdmission(policy); }
    // 등록 대여가 끝난 같은 coordinator를 새 World에 인계한다. 기존 내부 끝/소켓/큐는 유지한다.
    rebindWorld(role,players,server,hooks,globalsLifetime) {
        this.#live();if((role!==ROLE.LanHost&&role!==ROLE.LanClient)||server!==this.#serverSource||!(players instanceof Uint8Array)||players.length!==1620||!globalsLifetime)throw new TypeError('재진입의 같은 실제 LAN 장치/Client/World 계약 오류');hooksInput(hooks);if(this.connectionCallbackActive())throw new Error('다른 Session 콜백 복귀 전 전송 재인계 금지');
        for(const owner of [this.#tcp,this.#udp,this.#internal,this.#editor])owner?.rebindHooks(hooks); // 기존 각 하위 owner의 실제 물리를 유지한다.
        this.#players=players;this.#hooks=hooks;this.#globalsLifetime=globalsLifetime;if(!this.#tcp)this.#tcp=new LocalTcpTransport(players,server,hooks,this.#channel,this.#registry,this.#registrations);if(role===ROLE.LanHost&&!this.#internal)this.#internal=new LocalMissionTransport(players,server,hooks,this.#registry,this.#registrations);this.#role=role;
    }
    // 서버 권한이 있는 현재 역할의 listener를 연다. 실제 TCP 준비 뒤에만 내부 끝을 생성/개방한다.
    serve(port) {
        this.#live();if(this.#role===ROLE.LanClient){if(!this.#server())throw new Error('서버 권한 없는 LAN client의 listener 요청');if(this.connectionCallbackActive())throw new Error('수신 callback 중 LAN 서버 역할 전환 거부');
            const finish=()=>{this.#live();const previous=this.#internal,next=new LocalMissionTransport(this.#players,this.#serverSource,this.#hooks,this.#registry,this.#registrations);this.#internal=next;previous?.dispose();this.#role=ROLE.LanHost;return this.#serveOwn(port);},opening=this.listenLan(port);return this.#track(opening?.then?opening.then(finish):finish());}
        return this.#track(this.#serveOwn(port));
    }
    // 이미 TCP가 열렸으면 동기 순서를 유지하고 새 OS bind일 때만 완료를 기다린다.
    #serveOwn(port) { if(this.#role===ROLE.Editor){this.#editor.open(port);return;}if(!this.#server())throw new Error('서버 권한 없는 내부/LAN host listener 요청');const finish=()=>{this.#live();if(!this.#internal.isOpen)this.#internal.open(port,false);},opening=this.#tcp?this.listenLan(port):null;return opening?.then?opening.then(finish):finish(); }
    // 비서버 simulconnect도 실제 TCP listener만 열 수 있으며 기존 listener는 인자 재해석 전에 유지한다.
    listenLan(port,bindAddress='0.0.0.0') { this.#live();if(!this.#tcp)throw new Error('LAN 역할 아닌 전송의 TCP listener 요청');if(this.#tcp.isListening())return;return this.#track(this.#tcp.listen(port,bindAddress)); }
    // LAN client만 실제 TCP9를 열고 host 자기 로그인은 같은 내부 끝을 사용한다.
    connect(address,port) { this.#live();if(!(address instanceof Uint8Array)||address.length!==20)throw new RangeError('현재 State8 주소20BYTE 누락');if(this.#role===ROLE.LanClient)return this.#track(this.#tcp.connect(address,port,9));if(!this.#internal)throw new Error('Editor 내부 끝은 Open에서 생성되며 Login Connect가 없습니다');this.#internal.connect(); }
    // 원문 저장 주소 문자열도 선택한 같은 실제 backend에 전달한다.
    connectPeerText(address,port) { this.#live();if(this.#role===ROLE.LanClient)return this.#track(this.#tcp.connectPeerText(address,port,9));if(!this.#internal)throw new Error('Editor 전송에 재접속 Login 경로 없음');this.#internal.connect(); }
    // 현재 token의 실제 owner를 TCP→UDP→내부→Editor 순서로 선택한다.
    #select(id) { if(!currentTransportToken(this.#registry,id))return null;if(this.#tcp?.hasConnection(id))return this.#tcp;if(this.#udp?.connection(id))return this.#udp;if(this.#internal?.connection(id))return this.#internal;if(this.#editor?.connection(id))return this.#editor;return false; }
    // 같은 accepted 물리의 원래 하위 전송에서만 owner 재배치를 실행한다.
    assign(pending,owner) { this.#live();const selected=this.#select(pending);if(!selected||selected===this.#udp)throw new Error('현재 accepted 노드 없는 복합 전송 재배치');selected.assignConnection(pending,owner); }
    // 전체 실제 송신 동안 같은 Session 등록 대여를 pin한다. UDP의 OS 완료까지도 대여를 유지한다.
    #send(target,packet,mutable) {
        this.#live();const selected=this.#select(target);if(selected===null)return false;if(!(packet instanceof Uint8Array)||packet.length<4)throw new RangeError('복합 송신의 원문 헤더 부족');const pin=this.dispatch.registration(packet[1]).clone().pin();let pending=false;
        try{if(!selected)throw new Error('복합 전송이 소유하지 않은 현재 송신 노드');const method=mutable?'sendMutable':'send',result=selected===this.#udp?selected[method](packet):selected[method](target,packet);if(result?.then){pending=true;return this.#track(Promise.resolve(result).finally(()=>pin.release()));}return result;}finally{if(!pending)pin.release();}
    }
    // 확정 writer는 선택한 backend만 사용한다.
    send(target,packet) { return this.#send(target,packet,false); }
    // mutable observer1은 선택한 하위 전송에서 한 번만 호출한다.
    sendMutable(target,packet) { return this.#send(target,packet,true); }
    // 정상 ID를 매번 다시 읽고 같은 owner의 가상 flush만 호출한다. UDP는 집합 확정이 없다.
    flush() { this.#live();for(let id=0;id<SLOTS;id++){const selected=this.#select(id);if(selected===false)this.#registry.flushDirect(currentTransportToken(this.#registry,id));else if(selected&&selected!==this.#udp)selected.flushOne(id);} } // callback 뒤 다음 현재 칸을 재조회한다.
    // 선택된 같은 owner의 한 실제 수신만 수행하며 이전 Source의 살아 있는 노드도 Registry로 전달한다.
    #receiveOne(id) {
        const selected=this.#select(id);if(selected===null)return transportPollResult();if(selected)return selected.receiveOne(id);const token=currentTransportToken(this.#registry,id);if(this.#registry.owns(token))return this.#registry.receiveDirect(token);
        const table=this.#registry.cleanup(),describe=(values,prefix)=>Array.from(values,(value,index)=>value?prefix+index+'='+value:'').filter(Boolean).join(' ');throw new Error('복합 전송이 소유하지 않은 현재 수신 노드: id='+id+' token='+token+' 역할='+this.#role+' 등록표='+describe(table.pending,'p')+' '+describe(table.transceivers,''));
    }
    // Begin은 TCP/UDP/내부/Editor, 수락은 내부/Editor/TCP, 반납은 Editor/내부/TCP/UDP 순서다.
    poll() {
        this.#live();if(this.#polling)throw new Error('복합 전송 Poll 중첩 호출');this.#polling=true;const begun={tcp:false,udp:false,internal:false,editor:false};let count=0,failure;
        // 수신 중 host 전환으로 늦게 생긴 내부 끝도 첫 수신 전에 외곽 대여를 시작한다. 수락은 반복하지 않는다.
        const beginLateLocal=()=>{if(this.#internal&&!begun.internal){this.#internal.beginPoll();begun.internal=true;}};
        try{
            try{
                for(const [name,owner] of [['tcp',this.#tcp],['udp',this.#udp],['internal',this.#internal],['editor',this.#editor]])if(owner){owner.beginPoll();begun[name]=true;} // 이미 시작한 실제 대여만 반납 대상으로 표시한다.
                this.#internal?.acceptPending();this.#editor?.acceptPending();this.#tcp?.acceptPending();
                for(let id=-1;id>-PENDING;id--){beginLateLocal();if(this.#receiveOne(id).consumed)count++;} // 각 pending은 원문처럼 한 번만 읽는다.
                for(let id=0;id<SLOTS;id++){for(;;){beginLateLocal();const result=this.#receiveOne(id);if(result.consumed)count++;if(!result.again)break;}} // 정상 ID는 callback 뒤 현재 칸을 다시 읽어 sentinel까지 반복한다.
            }catch(error){failure=error;}
            for(const [name,owner] of [['editor',this.#editor],['internal',this.#internal],['tcp',this.#tcp],['udp',this.#udp]])if(begun[name]){try{owner.endPoll();}catch(error){failure??=error;}} // 모든 대여를 반납하고 원래 수신 오류 또는 첫 정리 오류를 보존한다.
            if(failure)throw failure;return count;
        }finally{this.#polling=false;}
    }
    // 현재 Native Registry의 개별 종료 부모를 그대로 사용한다.
    close(id) { this.#live();this.#registry.disconnect(id); }
    // 자기 실제 정상/pending만 번호순으로 닫고 다른 Source의 공유 표는 남긴다.
    closeRoom() {
        this.#live();for(let id=0;id<SLOTS;id++){const selected=this.#select(id);if(selected)this.#registry.disconnect(id);} // 정상 슬롯의 현재 자기 owner만 선택한다.
        for(let id=-1;id>-PENDING;id--){const selected=this.#select(id);if(selected)this.#registry.disconnect(id);} // pending 개수/깊이는 같은 Native 부모가 처리한다.
        this.#tcp?.closeAll();this.#internal?.closeAll();this.#editor?.closeListener();this.#udp?.close();
    }
    // 현재 자기 노드만 빌리고 다른 owner의 주소는 거부한다.
    connection(id) { const selected=this.#select(id);if(selected===null)return null;if(!selected)throw new Error('다른 owner의 복합 연결 주소 조회');return selected.connection(id); }
    // 객체 존재만 확인하며 접속/Ready flag를 만들지 않는다.
    exists(id) { return this.connection(id)!==null; }
    // 같은 현재 실제 backend의 하위 수명/closed를 읽는다.
    isOpen(id) { const selected=this.#select(id);if(selected===null)return false;if(!selected)throw new Error('다른 owner의 복합 연결 open 조회');if(selected===this.#internal)return selected.connectionOpen(id);if(selected===this.#editor)return!(selected.connection(id).flags&0x40);return selected.isOpen(id); }
    // TCP의 실제 MOD 입장 상태와 내부/Editor/UDP의 원래 준비값을 구별한다.
    status(id) { const selected=this.#select(id);if(selected===null)return 0;if(!selected)throw new Error('다른 owner의 복합 연결 status 조회');if(selected===this.#tcp)return selected.admissionStatus(id);if(selected===this.#internal)return selected.connectionStatus(id);if(selected===this.#editor)return this.isOpen(id)?1:0;return selected.status(id); }
    // 현재 자기 노드임을 먼저 확인한 뒤 같은20BYTE를 반환한다.
    address(id) { this.connection(id);return this.#registry.address(id); }
    // 매 송신에서 현재 ID를 다시 고르며 이전 backend/노드 사본을 보관하지 않는다.
    peer(owner) { return(packet)=>{this.send(owner|0,packet);}; }
    // 전역 등록 API는 내부→Editor→TCP의 같은 표 facade를 사용한다.
    get dispatch() { return(this.#internal??this.#editor??this.#tcp).dispatch; }
    // State/Chat/cleanup이 같은 고정 표를 빌린다.
    get registry() { return this.#registry; }
    // 현재 선택한 역할만 조회하며 server/boss를 쓰지 않는다.
    get role() { return this.#role; }
    // 현재 World를 보유하는 같은 소유 참조를 인계 진단에서 확인한다.
    get globalsLifetime() { return this.#globalsLifetime; }
    // 실제 Session/World 전체를 pin하는 등록 대여를 만든다.
    bindSession(owner) { this.#live();return this.#registrations.bindSession(owner); }
    // 반납 중인 callback까지 포함해 전체 물리 정리/재진입 관문을 제공한다.
    connectionCallbackActive() { return this.#registrations.connectionCallbackActive(); }
    // 기존 특별 편집 설치가 같은 실제 unbuffered owner를 빌린다.
    editorTransport() { if(!this.#editor)throw new Error('Editor 역할 아닌 복합 전송의 Editor owner 요청');return this.#editor; }
    // 현재 번호와 별개로 실제 하위 Node 주소만 식별한다.
    ownsConnection(connection) { return[this.#tcp,this.#udp,this.#internal,this.#editor].some((owner)=>owner?.ownsConnection(connection)); }
    // 명시 최종 Client 반납이다. World 인계에서는 이 메서드 대신 등록 대여만 detach하고 같은 coordinator를 재사용한다.
    dispose() {
        if(this.#disposal)return this.#disposal;if(this.#polling||this.connectionCallbackActive())throw new Error('복합 callback/Poll 중 최종 owner 반납 금지');this.#disposed=true;const owners=[this.#internal,this.#editor,this.#tcp,this.#udp].filter(Boolean),closing=owners.map((owner)=>Promise.resolve().then(()=>owner.dispose()));
        // 내부 owner들의 반납과 대기 중인 작업이 끝난 뒤 참조를 비우고 첫 실패를 던진다.
        this.#disposal=(async()=>{const results=await Promise.allSettled(closing);while(this.#pending.size)await Promise.allSettled([...this.#pending]);this.#internal=this.#editor=this.#tcp=this.#udp=null;this.#globalsLifetime=this.#inheritedNetwork=this.#metaSource=this.#hooks=this.#players=null;const failed=results.find((result)=>result.status==='rejected');if(failed)throw failed.reason;})();return this.#disposal;
    }
}

// 기존 composite가 있으면 같은 객체를 재인계하고, 없으면 CPP Create처럼 새 조정자만 만든다.
export function inheritCompositeMissionTransport(role,players,server,hooks,registry,globalsLifetime,channel,source={}) {
    const network=new MissionNetwork(source),transport=network.composite;if(transport){if(!(transport instanceof ElectronCompositeMissionTransport)||transport.registry!==registry||!transport.sharesNetwork(network))throw new Error('일반 State7 재진입의 같은 실제 전송 owner 불일치');transport.rebindWorld(role,players,server,hooks,globalsLifetime);return transport;}return new ElectronCompositeMissionTransport(role,players,server,hooks,registry,globalsLifetime,channel,network);
}

registerPacketSourceType('composite',ElectronCompositeMissionTransport); // 이 형식의 객체가 있으려면 이 모듈이 먼저 적재되므로 공개 전에 항상 등록된다.
