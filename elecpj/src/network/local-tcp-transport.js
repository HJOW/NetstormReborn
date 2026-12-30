// LocalTcpTransport.cpp의 현재 노드/Registry·observer·부분 frame·수명 순서를 브라우저 LAN 장치에 연결한다.
// 사용: 실제 Player9/현재 server/다섯 hook과 LanSocketPort를 빌린다. listen/connect와 메타 pollAsync는 await, 기존 poll/send는 동기 계약이다.
// pollAsync는 같은 FIFO 배송·현재 Node·원문 ID 순회를 실제 Raw Run 완료까지 보유한다.
// pollIoAsync/flushIoAsync는 보호 장치 IO 응답도 기다린다. pendingState는 현재 Raw Run의 Promise/null을 반환하고 assertCurrent는 동기 소유자 검사다.
import {ModLanAdmission,modAdmissionRules,MOD_ADMISSION_TIMEOUT} from './mod-lan-admission.js';
import {SocketPacketDispatch} from './socket-packet-dispatch.js';
import {preparePacketDelay} from './raw-packet-delay.js';
import {PacketExecutionMark} from './packet-execution-ledger.js';
import {PacketConnection,packetPlayerActive} from '../../../webpj/www/core/raw-packet-dispatch.js';
import {RawConnectionRegistry,registerConnectPacketReceiver} from '../../../webpj/www/core/raw-connection-registry.js';
import {currentTransportToken,transportPollResult} from '../../../webpj/www/core/raw-transport-polling.js';
import {TcpWireBuffer,retiredTcpFrame} from './tcp-wire-buffer.js';
import {LanSocketPort} from './lan-socket-port.js';
import {assertDeliveryOwner} from './delivery-owner.js'; // 비동기 Poll의 현재 수명은 동기 검사로만 확인한다.
// 원문 상위 connection flags이며 하위 OS 준비와 별도로 유지한다.
const CLOSED=0x40,BUFFERED=2,CONNECTING=0x20,TERMINATED=0x10;
// 선택된 실제 상위 장치만 요구하고 빈 효과로 성공시키지 않는다.
function hooksInput(hooks) { for(const key of ['now','record','terminate','close','release'])if(typeof hooks?.[key]!=='function')throw new TypeError('TCP 실제 상위 장치 누락: '+key);return{...hooks}; } // 현재 전송의 다섯 효과를 각각 검사한다.
// 원문 현재 bool 참조를 getter/상자로 빌리며 다음 World의 변경도 읽는다.
function serverQuery(source) { if(typeof source==='function')return source;if(source&&typeof source==='object'&&'value'in source)return()=>Boolean(source.value);if(typeof source==='boolean')return()=>source;throw new TypeError('TCP 현재 server 전역 필요'); }
// 이미 선택한 IPv4만 검사하며 뒤 후보를 찾아 LAN 범위 결과를 바꾸지 않는다.
function lanAddress(parts) { const[a,b]=parts;return a===127||a===10||(a===172&&b>=16&&b<=31)||(a===192&&b===168)||(a===169&&b===254); }
// 접속 대상 네 필드를 검사한다. 기본은 LAN 범위, remote면 공인 유니캐스트(첫 필드1~223)까지 허용하고 아니면 RangeError다(cpppj 1561 AllowRemotePeers, 2026-12-26 EL-RMT-01).
function requirePeer(parts,remote) { if(lanAddress(parts)||(remote&&parts[0]>0&&parts[0]<224))return;throw new RangeError(remote?'TCP는 유니캐스트 IPv4만 접속합니다.':'LAN TCP는 loopback/사설/link-local IPv4만 접속합니다.'); }
// 원문의 네 숫자 bind 필드를 먼저 검사하고 wildcard 또는 LAN 범위만 허용한다.
function bindInput(source) { if(typeof source!=='string'||/^\d+\.\d+\.\d+\.\d+$/u.exec(source)?.[0]!==source)throw new TypeError('TCP bind 엄격한 네 필드 IPv4 필요');const parts=source.split('.').map(Number);if(parts.some((value)=>!Number.isInteger(value)||value<0||value>255))throw new RangeError('TCP bind IPv4 숫자 필드 범위');if(!parts.every((value)=>value===0)&&!lanAddress(parts))throw new RangeError('LAN TCP bind 주소 범위');return Uint8Array.from(parts); }
// 원문의 AF_INET/TCP20BYTE와 엄격한 네 숫자 필드를 작성한다. 이름 조회는 owner의 실제 OS 장치가 맡는다.
function addressInput(source,port,remote=false) {
    if(source instanceof Uint8Array){if(source.length!==20||(source[0]|source[1]<<8)!==2||!(source[16]&0x10)||((source[16]|source[17]<<8|source[18]<<16|source[19]<<24)&0x628))throw new TypeError('TCP AF_INET/TCP20BYTE 주소 필요');const parts=source.subarray(4,8);requirePeer(parts,remote);if(port!==undefined&&port!==0&&(!Number.isInteger(port)||port<1||port>65535))throw new RangeError('TCP 포트 WORD 범위');const selected=port||((source[2]<<8)|source[3]);if(!selected)throw new RangeError('TCP 포트 WORD 범위');const result=new Uint8Array(20);result[0]=2;result[2]=selected>>>8;result[3]=selected;result.set(parts,4);result[16]=0x10;return result;}
    if(typeof source!=='string'||/^\d+\.\d+\.\d+\.\d+$/u.exec(source)?.[0]!==source)throw new TypeError('TCP 엄격한 네 필드 IPv4 필요');const parts=source.split('.').map(Number);if(parts.some((value)=>!Number.isInteger(value)||value<0||value>255))throw new RangeError('TCP IPv4 숫자 필드 범위');requirePeer(parts,remote);if(!Number.isInteger(port)||port<1||port>65535)throw new RangeError('TCP 포트 WORD 범위');const result=new Uint8Array(20);result[0]=2;result[2]=port>>>8;result[3]=port;result.set(parts,4);result[16]=0x10;return result;
}

// OS pointer 대신 같은 안정된 JS Node/PacketConnection과 장기 Registry token을 보유한다.
export class LocalTcpTransport {
    // 같은 실제 현재 자료·상위 효과·host 포트와 같은 분배/등록표다.
    #players;#server;#hooks;#channel;#registry;#dispatcher;
    // listener/자기 모든 세대 Node와 원문 Poll·callback 대여/실제 닫힘의 수명이다.
    #nodes=[];#listener=null;#port=0;#polling=false;#active=0;#disposed=false;#closing=new Set();#failures=[];#disposal=null;#lastError=0;#listenPending=false;#connectingIds=new Set();
    // 새 socket이 캡처할 정책과 닫힌 노드 뒤에도 남는 제한 원인이다.
    #policy=null;#lastAdmissionError='';
    // 직접 서버 접속에서만 참이며 같은 전송을 인계받은 전투의 접속·수락까지 유지한다(2026-12-26 EL-RMT-04).
    #remotePeers=false;
    // 생성은 소켓/파일/시계/게임 성공 값을 실행하지 않는다.
    constructor(players,server,hooks,channel,registry=null,registrations=null) {
        if(!(players instanceof Uint8Array)||players.length!==1620||!(channel instanceof LanSocketPort))throw new TypeError('TCP 실제 Player9/LAN 포트 필요');
        this.#players=players;this.#server=serverQuery(server);this.#hooks=hooksInput(hooks);this.#channel=channel;this.#registry=registry??new RawConnectionRegistry();
        this.#dispatcher=new SocketPacketDispatch(this.#wrappedHooks(),registrations);this.dispatch.observe(0x87,()=>{});this.dispatch.version(0x87,1,0);this.dispatch.requireLength(0x87,0x112);registerConnectPacketReceiver(this.dispatch,this.#registry);
    }
    // 같은 실제 등록표를 상위 World/Client에 빌린다.
    get registry() { return this.#registry; }
    // 공유 미션 전송이 동일 Player9 물리임을 확인하도록 같은 배열만 빌린다.
    get players() { return this.#players; }
    // 모든 Native 수신기/observer가 같은 표를 쓰며 다른 분배기를 만들지 않는다.
    get dispatch() { return this.#dispatcher; }
    // 같은 노드/소켓/버퍼는 유지하고 이후 호출의 상위 효과만 현재 World로 바꾼다.
    rebindHooks(hooks) { this.#hooks=hooksInput(hooks); }
    // 실제 소켓 생성 전 정책/규칙을 고정한다. offer closure의 장기 현재 자료는 호출 시 읽는다.
    setModAdmission(policy) { if(policy&&typeof policy.offer!=='function')throw new TypeError('MOD 입장 실제 offer 장치 필요');if(this.#listener||this.#listenPending||this.#connectingIds.size||this.#nodes.some((node)=>!node.retired))throw new Error('TCP 소켓 생성 전 MOD 정책을 고정해야 합니다.');if(policy){for(const key of ['rulesFor','accepted','rejected','milliseconds'])if(policy[key]!=null&&typeof policy[key]!=='function')throw new TypeError('MOD 입장 장치 형식: '+key);this.#policy=Object.freeze({...policy,rules:Object.freeze(modAdmissionRules(policy.rules))});}else this.#policy=null;this.#lastAdmissionError=''; } // 선택된 실제 정책 장치만 검사한다.
    // 다음 접속과 새 listener의 TCP 상대 정책을 정한다. 사용: transport.allowRemotePeers(true). 이름 조회·UDP·이미 연 소켓은 바꾸지 않는다(2026-12-26 EL-RMT-01).
    allowRemotePeers(allow) { if(typeof allow!=='boolean')throw new TypeError('원격 참가자 허용은 논리값이어야 합니다.');this.#remotePeers=allow; }
    // 현재 TCP 상대 정책을 조회한다.
    remotePeersAllowed() { return this.#remotePeers; }
    // 게임 정지/고정 시각과 독립적인 실제 단조 ms이며 호출자가 준 uint64도 보존한다.
    #admissionMilliseconds(node) { const value=node.admissionPolicy?.milliseconds?node.admissionPolicy.milliseconds():this.#channel.monotonicMilliseconds();if(typeof value!=='number'&&typeof value!=='bigint')throw new TypeError('MOD 실제 단조 정수 ms 필요');if(typeof value==='number'&&(!Number.isSafeInteger(value)||value<0))throw new TypeError('MOD 실제 단조 정수 ms 필요');const result=BigInt(value);if(result<0n||result>((1n<<64n)-1n))throw new RangeError('MOD 단조 ms UINT64 범위');return result; }
    // 원문의 unsigned64 뺄셈과 같은 실제 대기 판정이다.
    #admissionExpired(node,now) { return((now-node.admissionStarted)&((1n<<64n)-1n))>=BigInt(MOD_ADMISSION_TIMEOUT); }
    // 다른 세대의 같은 슬롯 복제는 지우지 않고 자기 최초 패킷만 한 번 반납한다.
    #discardAdmissionPacket(node) { if(!node.admissionPolicy||node.notified||!node.initialPacketToken)return;const token=node.initialPacketToken;node.initialPacketToken=0;this.#registry.discardConnectPacket(node.initialPacketId,token); }
    // 합의 전 거부는 Native2를 합성하지 않고 기록/초기 복제 반납 뒤 같은 실제 Node를 닫는다.
    #rejectAdmission(node,code,id='',error=0) { if(node.retired)return;const failure=node.admission?.failure();if(failure?.code){code=failure.code;id=failure.id;}node.error=this.#lastError=error||10013;this.#lastAdmissionError=code+(id?':'+id:'');node.connection.flags|=CLOSED;this.#discardAdmissionPacket(node);if(!node.admissionRejected){node.admissionRejected=true;node.connection.execution.reject(code,id);node.admissionPolicy.rejected?.(node.incoming,code,id);}this.#closeReady(node); }
    // 한 Poll은 최대8번 실제 제어 IO만 시도하고 원본 frame/wire 버퍼와 섞지 않는다.
    #completeAdmission(node) {
        if(node.admissionDone)return true;
        try{const now=this.#admissionMilliseconds(node);if(this.#admissionExpired(node,now)){this.#rejectAdmission(node,'modAdmissionTimeout','',10060);return false;}
            if(!node.admission){const offer=node.admissionPolicy.offer(node.incoming);if(node.retired||(node.connection.flags&CLOSED)||offer==null)return false;const rules=node.admissionPolicy.rulesFor?node.admissionPolicy.rulesFor(node.incoming):node.admissionPolicy.rules;if(node.retired||(node.connection.flags&CLOSED))return false;node.admission=new ModLanAdmission(node.incoming,offer,rules,node.admissionStarted);}
            for(let step=0;step<=8;step++){ // 마지막 IO의 Ready/Failed는 같은 호출에서 소비하고 아홉 번째 IO는 하지 않는다.
                node.admission.tick(this.#admissionMilliseconds(node));if(node.admission.failed()){const failure=node.admission.failure();this.#rejectAdmission(node,failure.code,failure.id);return false;}
                if(node.admission.ready()){const accepted=node.admission.accepted();node.wire.appendInput(node.admission.takeNativePrefix());node.admissionDone=true;node.connection.execution.ready();node.admissionPolicy.accepted?.(node.incoming,accepted);return !node.retired&&!(node.connection.flags&CLOSED);}if(step===8)return false;
                const outgoing=node.admission.outgoing();if(outgoing.length){const count=node.device.send(outgoing);if(count<=0){const error=node.device.lastError();if(error===10035)return false;this.#rejectAdmission(node,'modAdmissionIoError','',count===0?10054:error);return false;}node.admission.sent(count);}
                else{const wanted=node.admission.wanted();if(!wanted)return false;const bytes=new Uint8Array(Math.min(wanted,4096)),count=node.device.receive(bytes);if(count<0){const error=node.device.lastError();this.#rejectAdmission(node,error?'modAdmissionIoError':'modAdmissionClosed','',error);return false;}if(!count)return false;node.admission.received(bytes.subarray(0,count));}
            }
        }catch(error){console.error('MOD TCP admission',error);this.#rejectAdmission(node,'modAdmissionLocalError');}return false;
    }
    // 같은 최대8회 제어 IO를 실제 응답으로 진행하며 새 게임 프레임이나 Native 성공을 만들지 않는다.
    async #completeAdmissionIo(node,assertCurrent) {
        if(node.admissionDone)return true;
        try{assertDeliveryOwner(assertCurrent);const now=this.#admissionMilliseconds(node);if(this.#admissionExpired(node,now)){this.#rejectAdmission(node,'modAdmissionTimeout','',10060);return false;}
            if(!node.admission){const offer=node.admissionPolicy.offer(node.incoming);assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED)||offer==null)return false;const rules=node.admissionPolicy.rulesFor?node.admissionPolicy.rulesFor(node.incoming):node.admissionPolicy.rules;assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED))return false;node.admission=new ModLanAdmission(node.incoming,offer,rules,node.admissionStarted);}
            for(let step=0;step<=8;step++){ // 여덟 번째 실제 응답 뒤 Ready/Failed만 소비하며 아홉 번째 IO는 하지 않는다.
                assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED))return false;
                node.admission.tick(this.#admissionMilliseconds(node));if(node.admission.failed()){const failure=node.admission.failure();this.#rejectAdmission(node,failure.code,failure.id);return false;}
                if(node.admission.ready()){const accepted=node.admission.accepted();node.wire.appendInput(node.admission.takeNativePrefix());node.admissionDone=true;node.connection.execution.ready();node.admissionPolicy.accepted?.(node.incoming,accepted);assertDeliveryOwner(assertCurrent);return!node.retired&&!(node.connection.flags&CLOSED);}if(step===8)return false;
                const outgoing=node.admission.outgoing();
                if(outgoing.length){
                    if(typeof node.device.sendAsync!=='function')throw new TypeError('MOD 실제 비동기 송신 장치 누락');const count=await node.device.sendAsync(outgoing);assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED))return false;
                    if(count<=0){const error=node.device.lastError();if(error===10035)return false;this.#rejectAdmission(node,'modAdmissionIoError','',count===0?10054:error);return false;}node.admission.sent(count);
                }else{
                    const wanted=node.admission.wanted();if(!wanted)return false;if(typeof node.device.receiveAsync!=='function')throw new TypeError('MOD 실제 비동기 수신 장치 누락');const bytes=new Uint8Array(Math.min(wanted,4096)),count=await node.device.receiveAsync(bytes);assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED))return false;
                    if(count<0){const error=node.device.lastError();this.#rejectAdmission(node,error?'modAdmissionIoError':'modAdmissionClosed','',error);return false;}if(!count)return false;node.admission.received(bytes.subarray(0,count));
                }
            }
        }catch(error){assertDeliveryOwner(assertCurrent);console.error('MOD TCP admission',error);this.#rejectAdmission(node,'modAdmissionLocalError');}return false;
    }
    // 보호 채널의 실제 상태 응답을 기다리고 원문 준비 음수의 같은 소켓/오류만 반납한다.
    async #readinessIo(node,assertCurrent) {
        assertDeliveryOwner(assertCurrent);if(node.retired||!node.device.isOpen())return 0;const status=await node.device.pollStatus();assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED))return 0;
        if(status<0){node.error=this.#lastError=node.device.lastError();this.#closeSocket(node);}return status;
    }
    // 같은 노드의 입장 대여를 await 동안 유지하고 합의가 끝난 뒤 한 번만 Native1을 분배한다.
    async #completeIo(node,assertCurrent) {
        assertDeliveryOwner(assertCurrent);if(node.admissionPolicy&&node.connectionDepth)return false;node.connectionDepth++;
        try{if(node.retired||(node.connection.flags&CLOSED))return false;if(node.failure)throw node.failure;if(!node.device.isOpen()){this.#fail(node,node.device.lastError());return false;}
            if(node.admissionPolicy&&!node.admissionDone&&this.#admissionExpired(node,this.#admissionMilliseconds(node))){this.#rejectAdmission(node,'modAdmissionTimeout','',10060);return false;}
            if(node.connecting){const ready=await this.#readinessIo(node,assertCurrent);assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED))return false;if(ready<0){this.#fail(node,node.device.lastError());return false;}if(!ready)return false;node.connecting=false;node.connected=true;}
            if(!await this.#completeAdmissionIo(node,assertCurrent))return false;assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED))return false;
            if(!node.notified){node.notified=true;node.connection.flags&=~CONNECTING;this.#notify(node,1);}return!node.retired&&!(node.connection.flags&CLOSED);
        }finally{node.connectionDepth--;}
    }
    // 같은 callback의 동기 대여 동안 Poll/물리 수거 재진입을 막는다.
    #call(body) { this.#active++;try{return body();}finally{this.#active--;} }
    // 현재 자기 할당만 찾아 다른 전송 노드/이전 token을 Source 정체성으로 대신하지 않는다.
    #find(connection) { return this.#nodes.find((node)=>node.connection===connection)??null; }
    // 같은 장기 표의 현재 칸을 매번 읽는다.
    #current(id) { const token=currentTransportToken(this.#registry,id);return this.#nodes.find((node)=>node.token===token&&!node.retired)??null; }
    // 현재 고정 주소가 자기 물리 Node인지 조회하며 retired도 외곽 수거 전에는 같은 주소다.
    ownsConnection(connection) { return this.#find(connection)!==null; }
    // 실제 Node의 닫힘 완료만 기다린다. IPC ack와 최종 OS 종료는 상위 포트 세션의 수명으로 구별한다.
    #trackClose(promise) { const pending=Promise.resolve(promise);this.#closing.add(pending);pending.then(()=>this.#closing.delete(pending),(error)=>{this.#closing.delete(pending);this.#failures.push(error);}); }
    // 같은 장치의 논리 close를 한 번 요청하고 callback 복귀/Source token 반납은 별도로 유지한다.
    #closeSocket(node) { if(!node.device.isOpen())return;this.#trackClose(node.device.close());node.connected=false;node.connecting=false;node.connection.execution?.record('closed'); }
    // RawPacketDispatch가 고른 자기 실제 Node만 같은 Registry close/free로 전달한다.
    #releaseDevice(connection,release) { const node=this.#find(connection);if(!node)throw new Error('TCP close/free 다른 실제 노드');if(node.retired){if(this.#registry.owns(node.token))throw new Error('TCP 반납 노드 재등록');return;}if(!this.#registry.owns(node.token)||this.#registry.node(node.token)!==connection)throw new Error('TCP close/free 다른 세대');if(release)this.#registry.release(node.token);else this.#registry.destroy(node.token); }
    // source의 종료/close/free를 실제 같은 Node에 연결하고 현재 hooks는 각 효과에서 다시 읽는다.
    #wrappedHooks() { return{now:()=>this.#hooks.now(),record:(node,bytes,length)=>this.#hooks.record(node,bytes,length),terminate:(connection)=>{const node=this.#find(connection);if(!node)throw new Error('TCP 다른 종료 노드');this.#fail(node,0);},close:(node)=>this.#releaseDevice(node,false),release:(node)=>this.#releaseDevice(node,true),execution:this.#hooks.execution??null}; }
    // 현재 읽기/송신 준비 사본을 갱신하며 완료를 임의1로 만들지 않는다.
    #readiness(node) { if(node.retired||!node.device.isOpen())return 0;void node.device.pollStatus().catch((error)=>{node.failure??=error;});const status=node.device.status();if(status<0){node.error=this.#lastError=node.device.lastError();this.#closeSocket(node);}return status; }
    // 실제 OS가 소유한 개시/완료 장치를 같은 새 Node에 등록하고 Track 뒤에만 현재 칸을 공개한다.
    #adopt(device,id,connecting,buffered,address,publish=false) {
        try{return this.#call(()=>{
            const connection=new PacketConnection({sender:id>>>0,flags:4|CONNECTING|(buffered?BUFFERED:0),address:address.slice()});
            connection.received=this.#hooks.now();connection.heartbeat=this.#hooks.now();
            const node={connection,device,token:0,connecting,connected:!connecting,notified:false,retired:false,version:255,failure:null,wire:null,admissionPolicy:this.#policy,admission:null,admissionStarted:0n,incoming:id<0,admissionDone:!this.#policy,admissionRejected:false,initialPacketId:-1,initialPacketToken:0,connectionDepth:0};
            if(node.admissionPolicy)node.admissionStarted=this.#admissionMilliseconds(node);
            node.wire=new TcpWireBuffer({io:device,active:()=>!node.retired&&!(connection.flags&CLOSED)&&device.isOpen(),ready:()=>node.connected&&!node.connecting&&(!node.admissionPolicy||node.notified),failed:(code)=>this.#fail(node,code),record:(bytes,length)=>this.#hooks.sent?.(connection,bytes,length)});this.#nodes.push(node);
            try{
                node.token=this.#registry.track(connection,()=>this.#call(()=>{this.#closeSocket(node);this.#hooks.close(connection);}),()=>this.#call(()=>{this.#hooks.release(connection);connection.execution?.record('closed');connection.delayQueue?.dispose();connection.delayQueue=null;connection.delayed=false;node.retired=true;}),(packet)=>this.#sendPacket(connection.sender|0,packet,packet,node),()=>this.#readiness(node),()=>{
                    // CPP의 동기 send는 직전 응답을 이미 OS에 넘긴 뒤 전환한다. 여기서는 쓰기 완료가 늦게 오므로 보내는 중인 확정 바이트는 남기고 미확정 집합만 비운다. (2026-12-28 E3043)
                    connection.flags|=BUFFERED;if(device.hasPendingWrite())node.wire.clearAggregate();else node.wire.resetOutput();
                },()=>this.#call(()=>{node.wire.finalize();node.wire.drain();}),()=>this.#call(()=>this.#receiveNode(node)));
                connection.execution=new PacketExecutionMark(this.#hooks.execution??null,this.#hooks.execution?.open(node.token,this.#hooks.executionChannel??'game',id<0,Boolean(node.admissionPolicy))??0);
                if(id<0)connection.sender=this.#registry.accept(node.token)>>>0;else if(publish)this.#registry.publishConnect(id,node.token);else this.#registry.register(id,node.token);
            }catch(error){this.#registry.forget(node.token);this.#nodes.splice(this.#nodes.indexOf(node),1);this.#closeSocket(node);throw error;}return node;
        });}catch(error){if(device.isOpen())this.#trackClose(device.close());throw error;}
    }
    // source의 기존 실제 socket 준비 비영 관문을 새 주소/포트/패킷 읽기보다 먼저 수행한다.
    #reuse(id) { if(!Number.isInteger(id)||id<0||id>=22)throw new RangeError('TCP 접속 ID22 범위');const token=currentTransportToken(this.#registry,id);return Boolean(token)&&this.#registry.socketReadiness(token)!==0; }
    // 숫자 축약/잘못된 숫자는 OS 이름으로 재해석하지 않고 문자열 이름만 같은 첫 IPv4 장치로 조회한다.
    async #connectAddress(source,port) { if(typeof source==='string'&&/^[0-9.]*$/u.exec(source)?.[0]!==source){const resolved=await this.#channel.resolveName(source);this.#lastError=resolved.error;if(!resolved.address){if(resolved.error===10013)throw new RangeError('LAN TCP는 loopback/사설/link-local IPv4만 접속합니다.');return null;}return addressInput(Array.from(resolved.address).join('.'),port);}return addressInput(source,port,this.#remotePeers); }
    // 실제 host bind를 기다린다. 기존 listener는 주소/포트 재해석 전에 그대로 사용한다.
    async listen(port,bindAddress='0.0.0.0') { if(this.#listener)return;if(this.#disposed||this.#listenPending)throw new Error('TCP owner 반납/중첩 listen');const address=bindInput(bindAddress);this.#listenPending=true;try{const device=await this.#channel.listenClient(port,address,this.#remotePeers);if(this.#disposed){await device.close();throw new Error('TCP listen 준비 중 owner 반납');}this.#listener=device;this.#port=port;}catch(error){if(Number.isInteger(error.code))this.#lastError=error.code;throw error;}finally{this.#listenPending=false;} }
    // listener만 닫고 이미 accepted된 자기 Node는 보존한다.
    stopListening() { if(!this.#listener)return;this.#trackClose(this.#listener.close());this.#listener=null;this.#port=0; }
    // 정책 있는 접속은 실제 OS 개시 뒤, 나머지는 완료 뒤에 현재 공개/초기 패킷 복제를 수행한다.
    async connect(source,port,id=9,initialPacket=new Uint8Array(0)) {
        if(this.#disposed)throw new Error('TCP owner 반납 뒤 connect');if(this.#reuse(id))return true;if(this.#connectingIds.has(id))throw new Error('TCP owner 반납/중첩 connect');this.#connectingIds.add(id);try{const address=await this.#connectAddress(source,port);if(!address)return false;if(this.#disposed)throw new Error('TCP 이름 조회 중 owner 반납');const device=await(this.#policy?this.#channel.beginConnect(address,this.#remotePeers):this.#channel.connect(address,this.#remotePeers));if(this.#disposed){await device.close();throw new Error('TCP connect 준비 중 owner 반납');}const node=this.#adopt(device,id,true,true,address,true);this.#registry.storeConnectPacket(id,initialPacket===null||(initialPacket instanceof Uint8Array&&initialPacket.length===0)?null:initialPacket,this.dispatch);if(initialPacket?.length)node.connection.execution.record('connectPacketStored');if(node.admissionPolicy){node.initialPacketId=id;node.initialPacketToken=this.#registry.cleanup().buffers[id];if(node.retired||(node.connection.flags&CLOSED))this.#discardAdmissionPacket(node);}return !node.retired;}catch(error){if(Number.isInteger(error.code)){this.#lastError=error.code;return false;}throw error;}finally{this.#connectingIds.delete(id);}
    }
    // 원문의 문자열 접두/쉼표/콜론은 재사용 관문 뒤에만 제거하고 이름은 같은 OS 첫 IPv4 경계로 전달한다.
    async connectPeerText(text,port,id=9,initialPacket=new Uint8Array(0)) { if(this.#disposed)throw new Error('TCP owner 반납 뒤 peer connect');if(this.#reuse(id))return true;if(typeof text!=='string')throw new TypeError('TCP 실제 peer 문자열 필요');text=text.split('\0')[0];if(text.startsWith('tcp,'))text=text.slice(4);text=text.split(',')[0].split(':')[0];return this.connect(text,port,id,initialPacket); }
    // 현재 연결 재사용을 먼저 확인하며 실제 44BYTE 주소의 NUL은 새 연결일 때만 읽는다.
    async connectPeerBytes(bytes,port,id=9,initialPacket=new Uint8Array(0)) {
        if(this.#disposed)throw new Error('TCP owner 반납 뒤 peer connect');if(this.#reuse(id))return true;if(!(bytes instanceof Uint8Array))throw new TypeError('TCP 실제 peer 주소 물리 필요');const index=bytes.indexOf(0),end=index<0?bytes.length:index;let text=Array.from(bytes.subarray(0,end),value=>String.fromCharCode(value)).join('');if(text.startsWith('tcp,'))text=text.slice(4);text=text.split(',')[0].split(':')[0];return this.connect(text,port,id,initialPacket);
    }
    // 일반 Assign은 현재 accepted 물리/불변 token을 보존하고 payload만 초기화한다.
    assignConnection(pending,owner) { const node=this.#current(pending);if(!node||pending>=0)throw new Error('TCP 현재 accepted 노드 필요');this.#registry.assign(pending,owner,this.#server()?1:0,(token)=>{if(token!==node.token||node.retired)throw new Error('TCP buffered 재배치 token 불일치');node.connection.flags|=BUFFERED;node.wire.clearAggregate();}); }
    // Native 진단 뒤 바뀔 수 있는 현재 token은 Registry의 실제 공통 buffered 장치가 선택한다.
    assignConnectionNative(pending,owner,assertion) { this.#registry.assignNative(pending,owner,this.#server()?1:0,assertion); }
    // Native1/2는 같은 현재 version BYTE를 유지하고 단일 observer0을 추가하지 않는다.
    #notify(node,type) { if(type===1)node.connection.execution.record('nativeConnect');this.#dispatcher.dispatchFrame(node.connection,Uint8Array.of(node.version,type,4,0)); }
    // 실제 실패를 한 번 통지한 뒤 현재 depth가0일 때만 같은 Node를 반납한다.
    #fail(node,error) { if(node.admissionPolicy&&!node.notified){this.#rejectAdmission(node,'modAdmissionIoError','',error);return;}if(node.retired)return;node.error=error;if(error)this.#lastError=error;if(!(node.connection.flags&TERMINATED)&&(!node.connection.delayQueue||this.dispatch.registration(2).receive)){node.connection.flags|=TERMINATED;this.#notify(node,2);}if(node.retired||node.connection.delayQueue)return;this.#hooks.terminate(node.connection);node.connection.flags|=CLOSED;this.#closeReady(node); }
    // observer/receiver가 빌린 같은 connection depth가 끝나기 전에는 OS/Registry를 반납하지 않는다.
    #closeReady(node) { if(node.retired||!(node.connection.flags&CLOSED)||node.connection.depth)return;this.#discardAdmissionPacket(node);if(!this.#registry.owns(node.token)){this.#closeSocket(node);node.retired=true;return;}this.#registry.destroy(node.token);this.#registry.release(node.token); }
    // 실제 OS 준비와 고정 입장 합의 뒤 Poll에서만 Native1을 공개하며 정책 callback 재진입을 보류한다.
    #complete(node) { if(node.admissionPolicy&&node.connectionDepth)return false;node.connectionDepth++;try{if(node.retired||(node.connection.flags&CLOSED))return false;if(node.failure)throw node.failure;if(!node.device.isOpen()){this.#fail(node,node.device.lastError());return false;}if(node.admissionPolicy&&!node.admissionDone&&this.#admissionExpired(node,this.#admissionMilliseconds(node))){this.#rejectAdmission(node,'modAdmissionTimeout','',10060);return false;}if(node.connecting){const ready=this.#readiness(node);if(ready<0){this.#fail(node,node.device.lastError());return false;}if(!ready)return false;node.connecting=false;node.connected=true;}if(!this.#completeAdmission(node))return false;if(!node.notified){node.notified=true;node.connection.flags&=~CONNECTING;this.#notify(node,1);}return!node.retired&&!(node.connection.flags&CLOSED);}finally{node.connectionDepth--;} }
    // 이미 host에 진행 중인 write 완료를 소비한 뒤에만 수신 callback이 같은 송신 버퍼를 재초기화할 수 있다.
    #receiveNode(node) {
        if(node.retired)return transportPollResult();preparePacketDelay(node.connection,this.#hooks.delay);node.connection.delayQueue?.pump(node.connection);return this.#receiveAfterDelay(node);
    }
    // FIFO 이후의 실제 현재 Node/부분 wire 처리는 두 Poll 진입점이 공유한다.
    #receiveAfterDelay(node) {
        if(node.retired||(node.connection.flags&CLOSED)){this.#closeReady(node);return transportPollResult();}if(!this.#complete(node))return transportPollResult();node.wire.drain();if(node.retired||(node.connection.flags&CLOSED)||node.device.hasPendingWrite())return transportPollResult();return this.#dispatchReceived(node,node.wire.receive());
    }
    // 동기/실제 IO 대기 경로가 같은 검증·observer·pin·현재 노드와 분배 효과를 공유한다.
    // 완성 frame을 observer/분배 전에 원래 입력에 최대 5초 보관할지 고르는 장치다. null이면 비활성(기본)이다(cpppj LocalTcpTransport::SetReceiveBarrier, CP1563, 2026-12-24 WB E3009).
    #receiveBarrier=null;#receiveBarrierLimit=5000;
    // 사용: 메타에서 먼저 도착한 배정 상대27h를 State7 설치까지 기다릴 때 장기 Client가 한 번 설치한다. 다른 연결은 계속 진행하고 성공/응답을 합성하지 않는다.
    setReceiveBarrier(barrier,limit=5000) { if(typeof barrier!=='function'||!Number.isInteger(limit)||limit<=0||limit>5000)throw new RangeError('TCP 수신 장벽은 1..5000ms 범위여야 합니다');this.#receiveBarrier=barrier;this.#receiveBarrierLimit=limit; }
    // 수신 장벽을 통과한 선두 frame을 검증해 분배한다.
    #dispatchReceived(node,frame) {
        if(!frame)return transportPollResult();
        // 장벽이 고른 선두 frame은 바이트·observer·기록·consumed 없이 같은 입력으로 되돌리고 최초 대기 때 정한 기한까지 기다린다.
        if(this.#receiveBarrier&&this.#receiveBarrier(node.connection,frame)){const now=performance.now();if(!node.receiveBarrierEnd)node.receiveBarrierEnd=now+this.#receiveBarrierLimit;if(now<node.receiveBarrierEnd){node.wire.restore(frame);return transportPollResult();}}
        node.receiveBarrierEnd=0;node.version=frame[0];if(frame[1]===0x7f||frame[1]===0x80)return transportPollResult(true,true);if(!this.dispatch.validate(frame))return transportPollResult(true,false);
        const registration=this.dispatch.registration(frame[1]).clone(),pin=registration.pin();try{if(frame[1]!==4)registration.notifyObserver(frame,0);if(node.retired||(node.connection.flags&CLOSED)){this.#closeReady(node);return transportPollResult(true,false);}return transportPollResult(true,this.#dispatcher.dispatchFrame(node.connection,frame)&&!node.retired);}finally{pin.release();}
    }
    // 현재 실제 ID에서 고른 한 노드를 await 동안 보유하며 FIFO→입장→wire→분배 순서를 지킨다.
    async #receiveIoOne(id,pendingState,assertCurrent) {
        assertDeliveryOwner(assertCurrent);const node=this.#current(id);if(!node)return transportPollResult();preparePacketDelay(node.connection,this.#hooks.delay);
        if(node.connection.delayQueue){await node.connection.delayQueue.pumpAsync(node.connection,pendingState,assertCurrent);assertDeliveryOwner(assertCurrent);}
        if(node.retired||(node.connection.flags&CLOSED)){this.#closeReady(node);return transportPollResult();}if(!await this.#completeIo(node,assertCurrent))return transportPollResult();assertDeliveryOwner(assertCurrent);
        await node.wire.drainAsync(assertCurrent);assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED)||node.device.hasPendingWrite())return transportPollResult();
        const frame=await node.wire.receiveAsync(assertCurrent);assertDeliveryOwner(assertCurrent);if(node.retired||(node.connection.flags&CLOSED))return transportPollResult();const result=this.#dispatchReceived(node,frame);
        assertDeliveryOwner(assertCurrent);await node.wire.drainAsync(assertCurrent);assertDeliveryOwner(assertCurrent);return result;
    }
    // source Player/현재 칸→observer→다시 현재 칸→선언 길이→실제 복사 순서를 지킨다.
    #sendPacket(destination,packet,writable,direct=null) {
        return this.#call(()=>{
            if(packet instanceof Uint8Array&&packet.length>=4&&(packet[1]===0x7f||packet[1]===0x80))return false;
            if(!direct&&destination>=1&&destination<9&&!packetPlayerActive(this.#players,this.#hooks.players,destination))return false;const node=direct??this.#current(destination);if(!node||node.retired||(node.connection.flags&CLOSED)||!node.device.isOpen())return false;
            if(node.admissionPolicy&&!node.notified)return false;
            if(!(packet instanceof Uint8Array)||packet.length<4)throw new RangeError('TCP 송신 실제 헤더 부족');if(retiredTcpFrame(packet))return false;const observer=this.dispatch.registration(packet[1]).clone(),pin=observer.pin();
            try{if(writable?.length)observer.notifyObserver(writable,1);if((!direct&&this.#current(destination)!==node)||node.retired||(node.connection.flags&CLOSED))return false;return node.wire.send(packet,Boolean(node.connection.flags&BUFFERED));}finally{pin.release();}
        });
    }
    // 읽기 전용 패킷은 mutable observer를 실행하지 않는 원문 Send 경계다.
    send(destination,packet) { return this.#sendPacket(destination,packet,null); }
    // 같은 caller packet을 현재 observer에 전달한 뒤 실제 선언 BYTE만 복사한다.
    sendMutable(destination,packet) { return this.#sendPacket(destination,packet,packet); }
    // 현재 정상22칸을 번호순으로 다시 선택한다. pending은 buffered flush 대상이 아니다.
    flush() { return this.#call(()=>{for(let id=0;id<22;id++)this.flushOne(id);}); } // 원문 현재 칸별 FlushOne을 호출한다.
    // 선택한 실제 정상 Node만 집합 확정/부분 송신한다.
    flushOne(id) { if(!Number.isInteger(id)||id<0||id>=22)throw new RangeError('TCP flush 정상22 범위');this.#call(()=>{const node=this.#current(id);if(node){node.wire.finalize();node.wire.drain();}}); }
    // 실제 정상22칸의 확정/송신을 같은 순서로 기다리고 이전 Node의 응답을 다음 칸에 적용하지 않는다.
    async flushIoAsync(assertCurrent) {
        assertDeliveryOwner(assertCurrent);if(this.#disposed||this.#polling||this.#active)throw new Error('TCP 실제 IO flush 중첩/반납 owner');this.#active++;
        try{for(let id=0;id<22;id++){ // 각 현재 슬롯은 그 차례에 한 번만 선택한다.
            assertDeliveryOwner(assertCurrent);const node=this.#current(id);if(!node)continue;node.wire.finalize();await node.wire.drainAsync(assertCurrent);assertDeliveryOwner(assertCurrent);
        }}finally{this.#active--;}
    }
    // 이전 callback의 closed/depth0만 정리하고 Poll 중첩/대여 중 수거를 막는다.
    beginPoll() { if(this.#disposed||this.#polling||this.#active)throw new Error('TCP Poll 중첩/반납 owner');this.#polling=true;try{for(const node of this.#nodes)this.#closeReady(node);}catch(error){this.#polling=false;throw error;} } // 이전 실제 Node를 같은 순서로 확인한다.
    // 실제 host 수락 결과가 있는 경우에만 현재 첫 pending에 공개한다.
    acceptPending() { if(!this.#polling)throw new Error('TCP accept Poll 대여 필요');if(!this.#listener)return;while(this.#registry.canAccept()){const result=this.#listener.accept();if(result.result!==1)return;const address=result.device.peerAddress();address.fill(0,16);address[16]=0x10;this.#adopt(result.device,-1,false,false,address);} } // 원문31 pending 관문에서만 다음 실제 accepted를 조회한다.
    // 현재 ID 한 번의 실제 수신/부분 IO 뒤 같은 Node의 송신을 계속한다.
    receiveOne(id) { if(!this.#polling)throw new Error('TCP receive Poll 대여 필요');return this.#call(()=>{const node=this.#current(id);if(!node)return transportPollResult();const result=this.#receiveNode(node);node.wire.drain();return result;}); }
    // 외곽 callback이 모두 끝난 뒤에만 retired 물리 Node를 수거한다.
    endPoll() { if(this.#active)throw new Error('TCP callback 반납 전 Poll 종료');this.#polling=false;this.#nodes=this.#nodes.filter((node)=>!(node.retired&&!node.connection.depth&&!this.#registry.owns(node.token))); }
    // listener→pending한번→정상0..21 반복이라는 같은 전체 순회를 유지한다.
    poll() { this.beginPoll();let count=0;try{this.acceptPending();for(let id=-1;id>-32;id--){const result=this.receiveOne(id);if(result.consumed)count++;}for(let id=0;id<22;id++){for(;;){const result=this.receiveOne(id);if(result.consumed)count++;if(!result.again)break;}}}catch(error){this.#polling=false;throw error;}this.endPoll();return count; } // 현재 pending과 정상 칸을 callback 뒤마다 다시 읽는다.
    // 실제 비동기 F는 같은 Node의 FIFO가 끝난 뒤 wire로 진행한다. 기다림 동안 ID를 다시 선택하지 않는다.
    async #receiveOneAsync(id,pendingState,assertCurrent) {
        assertDeliveryOwner(assertCurrent);const node=this.#current(id);if(!node)return transportPollResult();
        preparePacketDelay(node.connection,this.#hooks.delay);
        if(!node.connection.delayQueue)throw new Error('비동기 메타 TCP의 실제 지연 FIFO 필요');
        await node.connection.delayQueue.pumpAsync(node.connection,pendingState,assertCurrent);assertDeliveryOwner(assertCurrent);
        return this.#call(()=>{const result=this.#receiveAfterDelay(node);node.wire.drain();return result;});
    }
    // pending한 번/정상22칸의 원래 순회 위치를 await 사이에도 보존한다.
    async pollAsync(pendingState,assertCurrent) {
        if(typeof pendingState!=='function')throw new TypeError('비동기 TCP의 실제 상태 조회 필요');assertDeliveryOwner(assertCurrent);this.beginPoll();let count=0;
        try {
            assertDeliveryOwner(assertCurrent);this.acceptPending();
            // 원문 pending은 각 현재 ID를 한 번만 조회한다.
            for(let id=-1;id>-32;id--) { const result=await this.#receiveOneAsync(id,pendingState,assertCurrent);if(result.consumed)count++; }
            // 정상 칸은 같은 ID의 again이 끝나야 다음 ID로 진행한다.
            for(let id=0;id<22;id++) { for(;;) { const result=await this.#receiveOneAsync(id,pendingState,assertCurrent);if(result.consumed)count++;if(!result.again)break; } }
            return count;
        } finally { this.endPoll(); }
    }
    // 원문 listener 수락의 실제 응답을 같은 Poll에서 기다리며 늦은 수락은 새 세대에 게시하지 않는다.
    async #acceptPendingIo(assertCurrent) {
        if(!this.#polling)throw new Error('TCP 실제 accept Poll 대여 필요');const listener=this.#listener;if(!listener)return;
        while(this.#registry.canAccept()){ // 현재31 pending 관문과 실제 준비0을 매 응답 뒤 다시 읽는다.
            assertDeliveryOwner(assertCurrent);if(typeof listener.acceptAsync!=='function')throw new TypeError('TCP 실제 비동기 수락 장치 누락');const result=await listener.acceptAsync();
            try{assertDeliveryOwner(assertCurrent);}catch(error){if(result.result===1)this.#trackClose(result.device.close());throw error;}
            if(listener!==this.#listener||this.#disposed||!this.#registry.canAccept()){if(result.result===1)this.#trackClose(result.device.close());return;}if(result.result!==1)return;
            const address=result.device.peerAddress();address.fill(0,16);address[16]=0x10;this.#adopt(result.device,-1,false,false,address);
        }
    }
    // 실제 OS 응답과 Raw Run을 같은 pending한번/정상again 순회에서 기다린다. 기존 두 Poll 계약은 보존한다.
    async pollIoAsync(pendingState,assertCurrent) {
        if(typeof pendingState!=='function')throw new TypeError('TCP 실제 IO Poll의 현재 상태 조회 필요');assertDeliveryOwner(assertCurrent);this.beginPoll();this.#active++;let count=0;
        try{await this.#acceptPendingIo(assertCurrent);assertDeliveryOwner(assertCurrent);
            for(let id=-1;id>-32;id--){const result=await this.#receiveIoOne(id,pendingState,assertCurrent);if(result.consumed)count++;} // pending은 같은 현재 ID를 한 번만 처리한다.
            for(let id=0;id<22;id++){for(;;){const result=await this.#receiveIoOne(id,pendingState,assertCurrent);if(result.consumed)count++;if(!result.again)break;}} // 정상 칸은 실제 again이 끝나야 다음 칸으로 간다.
            return count;
        }finally{this.#active--;this.endPoll();}
    }
    // 자기 현재 ID만 closed로 표시하며 borrowed depth의 실제 반납은 미룬다.
    close(id) { const node=this.#current(id);if(node){node.connection.flags|=CLOSED;this.#closeReady(node);} }
    // 다른 backend의 같은 장기 Registry를 지우지 않고 자기 모든 세대와 listener만 닫는다.
    closeAll() { for(const node of this.#nodes)if(!node.retired){node.connection.flags|=CLOSED;this.#closeReady(node);}this.stopListening(); } // 현재 ID에서 밀려난 자기 옛 Node도 최종 소유권으로 반납한다.
    // 현재 자기 노드의 같은 물리 connection만 잠깐 빌린다.
    connection(id) { return this.#current(id)?.connection??null; }
    // 현재 연결 존재는 buffered/접속 성공 flag와 별개다.
    hasConnection(id) { return this.#current(id)!==null; }
    // 현재 논리 소켓 존재와 상위 closed만 조회한다.
    isOpen(id) { const node=this.#current(id);return Boolean(node&&!node.retired&&node.device.isOpen()&&!(node.connection.flags&CLOSED)); }
    // Source OS 준비의 마지막 실제 관측이며 새 조회는 비동기 host가 진행한다.
    status(id) { const node=this.#current(id);return node?this.#readiness(node):0; }
    // 현재 슬롯의 실제 상태 응답을 한 번 기다린다. 조회 때문에 다른 Node/성공을 만들지 않는다.
    async statusIoAsync(id,assertCurrent) {
        assertDeliveryOwner(assertCurrent);if(this.#disposed||this.#polling||this.#active)throw new Error('TCP 실제 상태 IO 중첩/반납 owner');this.#active++;
        try{const node=this.#current(id);return node?await this.#readinessIo(node,assertCurrent):0;}finally{this.#active--;}
    }
    // 호출마다 같은 현재 Player/슬롯 gate를 읽는 원문 BattlePacketSend closure다.
    peer(owner) { return(packet)=>{this.send(owner|0,packet);}; }
    // 현재 소켓의 입장 합의/Native1 완료는 실제 OS 준비와 구별한다.
    modAdmissionReady(id) { const node=this.#current(id);return Boolean(node&&!node.retired&&!(node.connection.flags&CLOSED)&&node.admissionDone&&node.notified); }
    // OS 준비 조회는 보존하고 정책 있는 Native 로그인만 합의/최초 통지까지 기다린다.
    admissionStatus(id) { const status=this.status(id),node=this.#current(id);return status!==1||!node?.admissionPolicy?status:this.modAdmissionReady(id)?1:0; }
    // 같은 노드가 닫힌 뒤에도 마지막 제한 원인 코드/ID는 남는다.
    lastModAdmissionError() { return this.#lastAdmissionError; }
    // 현재 실제 peer20BYTE 또는 AF_INET/TCP 영주소다.
    address(id) { const node=this.#current(id);if(node)return node.connection.address.slice();const result=new Uint8Array(20);result[0]=2;result[16]=0x10;return result; }
    // 실제 host bind 완료 이후의 현재 listener 존재다.
    isListening() { return this.#listener!==null; }
    // 성공한 현재 listener의 유효 포트만 돌려준다.
    listeningPort() { return this.#port; }
    // 실제 OS 호출에서 마지막으로 받은 오류 번호를 보존한다. 성공/EOF0은 임의로 지우지 않는다.
    lastError() { return this.#lastError; }
    // 현재 자기 모든 세대의 미전달 wire/payload만 합한다.
    queuedBytes() { return this.#nodes.reduce((total,node)=>total+(node.retired?0:node.wire.queuedBytes()),0); }
    // 같은 owner의 최종 종료는 사용자 callback을 다시 실행하지 않고 자기 alias/실제 장치만 반납한다.
    dispose() {
        if(this.#disposal)return this.#disposal;if(this.#polling||this.#active)throw new Error('TCP callback/Poll 동안 최종 owner 반납 금지');this.#disposed=true;
        for(const node of this.#nodes){this.#discardAdmissionPacket(node);this.#registry.forget(node.token);this.#closeSocket(node);node.connection.execution?.record('closed');node.connection.delayQueue?.dispose();node.connection.delayQueue=null;node.connection.delayed=false;node.retired=true;}this.#nodes=[];this.stopListening(); // 실제 자기 할당만 반납한다.
        // 진행 중인 닫기 작업이 모두 끝날 때까지 기다린 뒤 실패가 있으면 첫 실패를 던진다.
        this.#disposal=(async()=>{while(this.#closing.size)await Promise.allSettled([...this.#closing]);if(this.#failures.length)throw this.#failures[0];})();return this.#disposal;
    }
}
