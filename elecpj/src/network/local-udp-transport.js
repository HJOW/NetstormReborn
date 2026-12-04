// CPP LocalUdpTransport의 실제 현재12·수신 물리·공유 표/observer·지연 반납을 브라우저 UDP 장치에 연결한다.
import {SocketPacketDispatch} from './socket-packet-dispatch.js';
import {preparePacketDelay} from './raw-packet-delay.js';
import {LanSocketPort} from './lan-socket-port.js';
import {retiredTcpFrame} from './tcp-wire-buffer.js';
import {PacketConnection} from '../../../webpj/www/core/raw-packet-dispatch.js';
import {RawConnectionRegistry,registerConnectPacketReceiver} from '../../../webpj/www/core/raw-connection-registry.js';
import {transportPollResult} from '../../../webpj/www/core/raw-transport-polling.js';
import {assertDeliveryOwner} from './delivery-owner.js'; // 실제 현재 Client를 기다림 전후 동기로 확인한다.
const SLOT=12,CAPACITY=4096,CLOSED=0x40,TERMINATED=0x10; // UDP 현재 칸·recvfrom 물리·원문 연결 비트다.
// 같은 상위 World의 필수 효과만 빌리고 빈 효과를 성공으로 대체하지 않는다.
function hooksInput(hooks) { for(const key of ['now','record','terminate','close','release'])if(typeof hooks?.[key]!=='function')throw new TypeError('UDP 실제 상위 장치 누락: '+key);return{...hooks}; } // 다섯 실제 경계를 각각 검사한다.
// 송신 선언WORD는 caller의 실제 물리 안에 있어야 한다.
function length(packet) { if(!(packet instanceof Uint8Array)||packet.length<4)throw new RangeError('UDP 송신 실제 헤더 부족');const size=packet[2]|packet[3]<<8;if(size>packet.length)throw new RangeError('UDP 송신 선언길이 물리 초과');return size; }

// 같은 Client의 표/등록표를 공유하며 생성은 소켓·시계·게임 성공 값을 실행하지 않는다.
export class LocalUdpTransport {
    // 현재 Player/서버 참조·상위 효과와 실제 문서 포트/두 표를 보유한다.
    #players;#server;#hooks;#channel;#registry;#dispatcher;
    // 자기 모든 세대 Node·동기 대여·진행 OS 완료·최종 반납을 구별한다.
    #nodes=[];#active=0;#polling=false;#opening=false;#disposed=false;#pending=new Set();#failures=[];#disposal=null;#lastError=0;
    // 독립 시험은 표를 생략할 수 있고 제품은 TCP와 동일 Registry/등록표를 전달한다.
    constructor(players,server,hooks,channel,registry=null,registrations=null) {
        if(!(players instanceof Uint8Array)||players.length!==1620||!(channel instanceof LanSocketPort))throw new TypeError('UDP 실제 Player9/문서 포트 필요');if(typeof server!=='boolean'&&typeof server!=='function'&&!(server&&typeof server==='object'&&'value'in server))throw new TypeError('UDP 현재 server 전역 필요');
        this.#players=players;this.#server=server;this.#hooks=hooksInput(hooks);this.#channel=channel;this.#registry=registry??new RawConnectionRegistry();this.#dispatcher=new SocketPacketDispatch(this.#wrappedHooks(),registrations);registerConnectPacketReceiver(this.dispatch,this.#registry);this.dispatch.observe(0x87,()=>{});this.dispatch.version(0x87,1,0);this.dispatch.requireLength(0x87,0x112);
    }
    // TCP/미션이 같은 현재 Player 물리를 빌리는지 확인한다.
    get players() { return this.#players; }
    // 현재 서버 참조를 사본으로 고정하지 않고 조회한다.
    get server() { return typeof this.#server==='function'?Boolean(this.#server()):typeof this.#server==='boolean'?this.#server:Boolean(this.#server.value); }
    // 같은 장기 현재12와 수명 표를 빌린다.
    get registry() { return this.#registry; }
    // Native 수신기/observer가 같은 등록표를 사용한다.
    get dispatch() { return this.#dispatcher; }
    // World 인계는 실제 Node/주소/depth/큐를 유지하고 현재 효과만 바꾼다.
    rebindHooks(hooks) { this.#hooks=hooksInput(hooks); }
    // 동기 callback 중 물리 수거와 Poll 재진입을 막는다.
    #call(body) { this.#active++;try{return body();}finally{this.#active--;} }
    // OS 완료와 실패를 끝까지 보유해 최종 반납에서 미완료 송신/닫힘을 기다린다.
    #track(promise) { this.#pending.add(promise);promise.then(()=>this.#pending.delete(promise),(error)=>{this.#pending.delete(promise);this.#failures.push(error);});return promise; }
    // 고정 실제 connection 주소로만 자기 Node를 식별한다.
    #find(connection) { return this.#nodes.find((node)=>node.connection===connection)??null; }
    // callback 뒤에도 현재 슬롯12를 매번 다시 읽고 옛 세대를 대신 선택하지 않는다.
    #current() { const token=this.#registry.cleanup().transceivers[SLOT];return this.#nodes.find((node)=>node.token===token&&!node.retired)??null; }
    // 실제 자기 소켓만 논리 close하고 main 문서 owner가 최종 OS close를 기다리게 한다.
    #closeSocket(node) { if(node.device.isOpen())this.#track(node.device.close()); }
    // 같은 등록표의 close/free만 실행하고 다른 owner의 노드는 거부한다.
    #release(connection,release) { const node=this.#find(connection);if(!node)throw new Error('UDP 다른 실제 노드 반납');if(node.retired)return;if(release)this.#registry.release(node.token);else this.#registry.destroy(node.token); }
    // 종료 재분배는 UDP 자신이 수행하며 실제 close/free만 Registry에 넘긴다.
    #wrappedHooks() { return{now:()=>this.#hooks.now(),record:(node,packet,size)=>this.#hooks.record(node,packet,size),terminate:(connection)=>{const node=this.#find(connection);if(!node)throw new Error('UDP 다른 종료 노드');this.#fail(node,0);},close:(node)=>this.#release(node,false),release:(node)=>this.#release(node,true)}; }
    // 같은 closed/depth0 이후에만 물리 장치/등록을 반납한다.
    #closeReady(node) { if(node.retired||!(node.connection.flags&CLOSED)||node.connection.depth)return;if(this.#registry.owns(node.token)){this.#registry.destroy(node.token);this.#registry.release(node.token);}else{this.#closeSocket(node);node.retired=true;} }
    // 같은4096 입력 앞4BYTE로2번을 한 번 통지한다. 원문처럼2번 수신기가 없으면 종료를 합성하지 않는다.
    #fail(node,error) { if(error)this.#lastError=error;if(node.retired)return;if(this.dispatch.registration(2).receive&&!(node.connection.flags&TERMINATED)){node.connection.flags|=TERMINATED;node.input[1]=2;node.input[2]=4;node.input[3]=0;this.dispatch.dispatchFrame(node.connection,node.input.subarray(0,4));}this.#closeReady(node); }
    // 실제 wildcard bind 뒤 같은 새 Node/현재12만 공개한다. 실패는 현재12를0으로 쓰되 옛 Node는 재사용하지 않는다.
    open(port) { if(!Number.isInteger(port)||port<0||port>65535)throw new RangeError('UDP bind 포트 WORD 범위');if(this.#disposed||this.#opening)throw new Error('UDP 반납/중첩 Open');return this.#track(this.#open(port)); }
    // 비동기 bind 도중 최종 owner 반납이 오면 공개 없이 같은 실제 소켓을 닫는다.
    async #open(port) {
        this.#opening=true;let device,node;
        try{device=await this.#channel.openDatagram(port);if(this.#disposed){await device.close();return false;}
            return this.#call(()=>{const connection=new PacketConnection({sender:SLOT,flags:0x24});connection.received=this.#hooks.now();connection.heartbeat=this.#hooks.now();node={connection,device,token:0,input:new Uint8Array(CAPACITY).fill(255),retired:false,sendCursor:0,sendFlushed:0};this.#nodes.push(node);
                node.token=this.#registry.track(connection,()=>this.#call(()=>{this.#closeSocket(node);this.#hooks.close(connection);}),()=>this.#call(()=>{this.#hooks.release(connection);connection.delayQueue?.dispose();connection.delayQueue=null;connection.delayed=false;node.retired=true;}),(packet)=>{void this.#sendNode(node,packet,packet,null);},()=>0,()=>{connection.flags|=2;node.sendCursor=4;node.sendFlushed=0;},null,()=>this.#call(()=>this.#receive(node)));this.#registry.publishConnect(SLOT,node.token);return true;});
        }catch(error){if(node){this.#registry.forget(node.token);this.#nodes.splice(this.#nodes.indexOf(node),1);}if(device?.isOpen())await device.close();if(Number.isInteger(error.code)){this.#lastError=error.code;this.#registry.cleanup().transceivers[SLOT]=0;return false;}throw error;}finally{this.#opening=false;} // 웹 성공 공개 API는0을 거부하므로 원문 UDP 실패의 직접0 store를 같은 실제 표에 적용한다.
    }
    // 현재 caller packet의 observer1 뒤 선언WORD를 다시 읽는다.
    #sendNode(node,packet,writable,broadcastPort) {
        const outgoing=this.#call(()=>{length(packet);if(retiredTcpFrame(packet)||node.retired||!node.device.isOpen()||(node.connection.flags&CLOSED))return null;const observer=this.dispatch.registration(packet[1]).clone(),pin=observer.pin();try{if(writable)observer.notifyObserver(writable,1);const size=length(packet);if(node.retired||!node.device.isOpen()||retiredTcpFrame(packet))return null;return{packet:packet.slice(),size};}finally{pin.release();}});if(!outgoing)return Promise.resolve(false);
        const pending=(async()=>{const target=new Uint8Array(20);target[0]=2;target[2]=broadcastPort>>>8;target[3]=broadcastPort;target.fill(255,4,8);const count=await(broadcastPort===null?node.device.send(outgoing.packet.subarray(0,outgoing.size)):node.device.sendTo(outgoing.packet.subarray(0,outgoing.size),target));return this.#call(()=>{const success=count>=outgoing.size;if(!success)this.#fail(node,node.device.lastError());this.#hooks.sent?.(node.connection,outgoing.packet,outgoing.size);return success;});})();return this.#track(pending);
    }
    // 명시 broadcast의 실제 OS 완료를 기다린다. 게임 Registry의 가상 송신은 같은 Promise를 owner가 보유한다.
    broadcast(packet,port) { if(!Number.isInteger(port)||port<1||port>65535)throw new RangeError('UDP broadcast 포트 WORD 범위');const node=this.#current();return node?this.#sendNode(node,packet,packet,port):Promise.resolve(false); }
    // 읽기 전용 writer는 observer1을 실행하지 않는다.
    send(packet) { const node=this.#current();return node?this.#sendNode(node,packet,null,null):Promise.resolve(false); }
    // 같은 mutable writer만 observer1로 갱신한다.
    sendMutable(packet) { const node=this.#current();return node?this.#sendNode(node,packet,packet,null):Promise.resolve(false); }
    // 지연된 source 주소를 복구한 뒤 같은 실제 데이터그램 한 개를 처리한다.
    #receive(node) {
        if(node.retired)return transportPollResult();preparePacketDelay(node.connection,this.#hooks.delay);node.connection.delayQueue?.pump(node.connection);return this.#receiveAfterDelay(node);
    }
    // 현재 데이터그램 물리는 FIFO가 완료된 같은 Node에서만 읽는다.
    #receiveAfterDelay(node) {
        this.#closeReady(node);if(node.retired||!node.device.isOpen()||(node.connection.flags&CLOSED))return transportPollResult();const count=node.device.receiveDatagram(node.input,node.connection.address);
        if(count<0){this.#fail(node,node.device.lastError());return transportPollResult();}if(count<4)return transportPollResult(count>0,false);const packet=node.input.subarray(0,count),size=packet[2]|packet[3]<<8;if(!size||size>=CAPACITY||size!==count){this.#fail(node,0);return transportPollResult(true,false);}if(packet[1]===0x7f||packet[1]===0x80)return transportPollResult(true,true);if(!this.dispatch.validate(packet))return transportPollResult(true,false);
        const observer=this.dispatch.registration(packet[1]).clone(),pin=observer.pin();try{if(packet[1]!==4)observer.notifyObserver(packet,0);if(node.retired||(node.connection.flags&CLOSED)){this.#closeReady(node);return transportPollResult(true,false);}return transportPollResult(true,this.dispatch.dispatchFrame(node.connection,packet)&&!node.retired);}finally{pin.release();}
    }
    // 이전 닫힘을 정리하고 같은 외곽 Poll 대여를 시작한다.
    beginPoll() { if(this.#disposed||this.#polling||this.#active)throw new Error('UDP 중첩 Poll/반납 owner');this.#polling=true;try{this.#call(()=>{for(const node of this.#nodes)this.#closeReady(node);});}catch(error){this.#polling=false;throw error;} } // 자기 모든 이전 세대만 확인한다.
    // 복합 전송도 현재12만 같은 본체에 넘긴다.
    receiveOne(id) { if(!this.#polling)throw new Error('UDP per-ID Poll 대여 필요');return this.#call(()=>{const node=id===SLOT?this.#current():null;return node?this.#receive(node):transportPollResult();}); }
    // callback 대여가 끝난 retired 물리만 수거한다.
    endPoll() { if(!this.#polling||this.#active)throw new Error('UDP 외곽 Poll 반납 순서');this.#polling=false;this.#nodes=this.#nodes.filter((node)=>!(node.retired&&!node.connection.depth&&!this.#registry.owns(node.token))); }
    // sentinel이면 중단하고 다음 반복은 다시 현재12를 읽는다.
    poll() { this.beginPoll();let count=0;try{for(;;){const result=this.receiveOne(SLOT);if(result.consumed)count++;if(!result.again)break;}}finally{this.endPoll();}return count; } // 한 현재 데이터그램씩만 분배한다.
    // 실제 상태 Run 대기 뒤에도 처음 선택한 같은 Node의 FIFO/주소 수명을 이어간다.
    async pollAsync(pendingState,assertCurrent) {
        if(typeof pendingState!=='function')throw new TypeError('비동기 UDP의 실제 상태 조회 필요');assertDeliveryOwner(assertCurrent);this.beginPoll();let count=0;
        try {
            // 각 데이터그램이 끝난 뒤에만 현재12를 다시 조회한다.
            for(;;) {
                assertDeliveryOwner(assertCurrent);const node=this.#current();if(!node)return count;
                preparePacketDelay(node.connection,this.#hooks.delay);
                if(!node.connection.delayQueue)throw new Error('비동기 메타 UDP의 실제 지연 FIFO 필요');
                await node.connection.delayQueue.pumpAsync(node.connection,pendingState,assertCurrent);assertDeliveryOwner(assertCurrent);
                const result=this.#call(()=>this.#receiveAfterDelay(node));if(result.consumed)count++;if(!result.again)return count;
            }
        } finally { this.endPoll(); }
    }
    // 같은 현재12의 borrowed depth가 남으면 실제 반납을 미룬다.
    close() { this.#registry.disconnect(SLOT); }
    // 다른 backend/옛 token을 실제 source 정체성으로 사용하지 않는다.
    ownsConnection(connection) { return this.#find(connection)!==null; }
    // 현재 자기12의 실제 connection만 잠깐 빌린다.
    connection(id=SLOT) { return id===SLOT?this.#current()?.connection??null:null; }
    // 상위 closed와 실제 소켓 존재를 함께 본다.
    isOpen(id=SLOT) { const node=id===SLOT?this.#current():null;return Boolean(node&&node.device.isOpen()&&!(node.connection.flags&CLOSED)); }
    // UDP 원문 준비 조회0은 같은 Registry 가상 장치를 통해 얻는다.
    status(id=SLOT) { const node=id===SLOT?this.#current():null;return node?this.#registry.socketReadiness(node.token):0; }
    // 진단/검사는 실제 wildcard bind 포트를 사용하며 자기 hostname 주소와 구별한다.
    boundAddress() { return this.#current()?.device.localAddress()??new Uint8Array(20); }
    // 원문의 자기 hostname 첫IPv4를 기존 보호 OS resolver로 조회한다. caller가 임의 이름을 대신 전달하지 않는다.
    async localAddress() { const result=await this.#channel.resolveLocalAddress();if(result.error)this.#lastError=result.error;const address=new Uint8Array(20);if(result.address){address.set(result.address,4);if(result.address.some((value)=>value!==0))address[0]=2;}return address; }
    // 성공으로 지우지 않은 마지막 실제/원문 adapter 오류다.
    lastError() { return this.#lastError; }
    // 자기 모든 세대만 반납하고 진행 OS 완료를 기다린다. 공유 Registry의 다른 노드는 유지한다.
    dispose() { if(this.#disposal)return this.#disposal;if(this.#active||this.#polling)throw new Error('UDP callback/Poll 중 최종 반납 금지');this.#disposed=true;for(const node of this.#nodes){this.#registry.forget(node.token);this.#closeSocket(node);node.connection.delayQueue?.dispose();node.connection.delayQueue=null;node.retired=true;}this.#nodes=[];this.#disposal=(async()=>{while(this.#pending.size)await Promise.allSettled([...this.#pending]);if(this.#failures.length)throw this.#failures[0];})();return this.#disposal; } // 다른 TCP/Editor의 실제 소켓/표는 정리하지 않는다.
}
