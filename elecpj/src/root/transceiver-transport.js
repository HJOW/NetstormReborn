// R 전송의 실제 socket/고정 Node/번호표와 송수신·Pump 소유자다.
import {RawPacketDispatch} from '../../../webpj/www/core/raw-packet-dispatch.js';
import {findFreeRootTransceiver,initializeRootPending,receiveRootConnectionEnded} from './connection-lifecycle.js';
import {RootTransceiverNode,RootTransceiverCallGuard,needRootTransceiver as need} from './transceiver-internals.js';
import {receiveRootTransceiver,emitRootTransceiverControl} from './transceiver-receive.js';
import {continueRootOperation} from './async-lifetime.js';
import {sendRootTransceiver,flushRootTransceiver,flushRootTransceiverNode,setRootTransceiverBuffered} from './transceiver-send.js';
import {pumpRootTransceiver} from './transceiver-pump.js';

// 같은 장기 표/시계/등록표와 메인이 주입한 실제 socket factory를 빌린다. 생성 자체는 IO가 없다.
export class RootTransceiverTransport {
    // 외곽 대여 수는 같은 guard가 증가/감소하며 실제 노드는 최외곽에서만 수거한다.
    activeCalls=0;
    // 실제 select/수신/flush의 await 동안 같은 메인 순회가 재진입하지 않게 한다.
    _pumping=false;
    // 후속 Receive/Send 몸체가 같은 현재 장치를 사용한다. DOM/Node 전역을 직접 참조하지 않는다.
    _connections;_network;_hooks;
    // 현재 고정 노드와 재사용하지 않는 숫자 token·현재 생성/최종 반납 관문이다.
    #nodes=new Map();#serial=0;#creating=false;#disposed=false;#socketFactory;#select;#dispatch;
    // 사용: new RootTransceiverTransport(connections,network,hooks,{createSocket,select},registrations).
    constructor(connections,network,hooks,devices={},registrations) {
        this._connections=connections;this._network=network;this._hooks=hooks;this.#socketFactory=devices.createSocket;this.#select=devices.select;
        this.#dispatch=new RawPacketDispatch(this._dispatchHooks(),registrations);
        if(['now','captureNow','record','assertion','log'].some((key)=>typeof hooks[key]!=='function'))throw new TypeError('R 전송 시계/기록/진단 장치 누락');
    }
    // 현재 생존한 자기 token만 조회한다. 반납/다른 owner의 번호를 새 세대로 해석하지 않는다.
    _get(token) { const node=this.#nodes.get(token);if(!node||node.retired||node.destroyed)throw new RangeError('R 생존 transceiver 토큰 범위');return node; }
    // 소멸/retired 두 단계 사이도 같은 실제 connection 객체로 찾는다.
    _from(connection) { for(const node of this.#nodes.values())if(node.connection===connection)return node;throw new RangeError('R 다른 전송 owner의 연결'); }
    // 현재 최외곽 대여가 없을 때만 이미 retired인 고정 물리를 표에서 제거한다.
    collect() { if(!this.activeCalls)for(const [token,node] of this.#nodes)if(node.retired)this.#nodes.delete(token); }
    // 정상 동기 반환을 유지하고 선택된 비동기 종료가 끝날 때만 외곽 대여를 반납한다.
    #call(callback) { if(this.#disposed)throw new Error('R 반납된 전송 owner');return new RootTransceiverCallGuard(this).run(callback); }
    // Node 시작의 await 사이에 같은 빈 번호를 중복 공개하지 않는다. 실제 생성 API만 직렬화한다.
    async #create(callback) {
        if(this.#disposed)throw new Error('R 반납된 전송 owner');if(this.#creating)throw new Error('R 비동기 socket 생성 재진입');this.#creating=true;const guard=new RootTransceiverCallGuard(this);
        try{return await callback();}finally{this.#creating=false;guard.release();}
    }
    // 실제 socket 소유권을 가져와 두 별도 시각→peer→최초 ff 할당→숫자 token 순으로 게시한다.
    #adopt(socket,sender,capacity,listener=false,acceptedCapacity=4096) {
        try{
            if(!socket||!Number.isInteger(capacity)||capacity<4||capacity>0xffffffff)throw new TypeError('R 실제 socket/최소 헤더 버퍼 누락');const node=new RootTransceiverNode();node.socket=socket;
            node.connection.received=need(this._hooks.captureNow)()>>>0;node.connection.heartbeat=need(this._hooks.captureNow)()>>>0;
            if(socket.flags()&0x418)node.connection.address=socket.queryPeerAddress();node.connection.sender=sender>>>0;node.bufferSize=capacity;node.acceptedCapacity=acceptedCapacity;node.listener=listener;node.input=new Uint8Array(capacity).fill(255);
            if(socket.flags()&0x418)node.write=new Uint8Array(capacity).fill(255);node.connection.flags=0x24;
            if(this.#serial===0xffffffff)throw new RangeError('R 전송 숫자 토큰 소진');node.token=++this.#serial;this.#nodes.set(node.token,node);return node.token;
        }catch(error){socket?.close();throw error;}
    }
    // TCP listener에만 현재 원격 참가자 설정을 준다. UDP 공지·검색은 LAN 한정이다(2026-12-26 EL-RMT-02).
    // 서버 socket의 열기 실패도 실제 Node/시각/버퍼를 만든다. 표 공개/open 판정은 caller의 원문 위치다.
    async #server(port,sender,capacity,listener) {
        const socket=need(this.#socketFactory)();
        try{if(listener){socket.allowRemotePeers(this._connections.allowRemoteConnections);await socket.listen(port);}else await socket.openDatagram(port);}catch(error){socket.close();throw error;}
        const token=this.#adopt(socket,sender,listener?8:capacity,listener,capacity);if(listener)initializeRootPending(this._connections);return token;
    }
    // 일반 번호를 먼저 고르고 실제 서버 생성/표 공개 뒤 실패 장치만 닫는다.
    async #open(port,capacity,listener) {
        return this.#create(async()=>{const id=findFreeRootTransceiver(this._connections);if(!id)return 0;const token=await this.#server(port,listener?0:id,capacity,listener);this._connections.transceivers[id]=token;if(!this._get(token).socket.isOpen()){await this.close(token);this._connections.transceivers[id]=0;return 0;}return id;});
    }
    // R UDP의 일반 번호/실제512BYTE 물리다. 실제 포트0은 OS가 고른 ephemeral 포트다.
    openDatagram(port,capacity=512) { return this.#open(port,capacity,false); }
    // listener의8BYTE와 수락 자식의4096BYTE를 구별한다. 대기 최초 초기화는 실제 생성 뒤다.
    listen(port,capacity=4096) { return this.#open(port,capacity,true); }
    // 실제20BYTE wildcard/IPv4/server TCP·UDP만 받으며 반환은 번호표가 아닌 새 Node token이다.
    async createServer(sender,address,capacity) {
        return this.#create(async()=>{
            if(!(address instanceof Uint8Array)||address.length!==20)throw new RangeError('R 서버 생성의 실제20BYTE 주소');const family=address[0]|(address[1]<<8),mode=(address[16]|address[17]<<8|address[18]<<16|address[19]<<24)>>>0;
            if(family!==2||!(mode&0x30)||(mode&0x30)===0x30||!(mode&2))throw new Error('R 서버 생성은 IPv4 TCP/UDP이며 IPX/SPX는 미지원');if(address.subarray(4,16).some((byte)=>byte!==0))throw new TypeError('R 서버 생성은 wildcard 주소만 지원');
            const listener=Boolean(mode&0x10);return this.#server((address[2]<<8)|address[3],listener?0:sender,capacity,listener);
        });
    }
    // 실패 TCP도 같은 번호/Node를 공개한 뒤 실제 오류 로그·반납을 수행하고 선택했던 번호를 반환한다.
    async connectStream(text,addresses,capacity=512) {
        return this.#create(async()=>{
            const id=findFreeRootTransceiver(this._connections);if(!id){need(this._hooks.log)(9,'Out of transceivers.\n');return 0;}
            const socket=need(this.#socketFactory)();try{await socket.connectStream(addresses.parse(text));}catch(error){socket.close();throw error;}const token=this.#adopt(socket,id,capacity);this._connections.transceivers[id]=token;
            const node=this._get(token);if(!(node.socket.flags()&0x40)||(node.connection.flags&0x40)){need(this._hooks.log)(9,'Failed to connect:"'+text+'" error code = '+node.socket.lastError()+'\n');await this.close(token);this._connections.transceivers[id]=0;}return id;
        });
    }
    // 옛 Node/버퍼/별칭은 유지하고 실제 하위 socket의 닫기 권한만 이전한다.
    detachSocket(token) { return this.#call(()=>this._get(token).socket.detach()); }
    // 실제 이전 socket을 새 CCh의 flags444/두 시각/4096/별도 두번째 peer 조회로 구성한다.
    adoptTransferredStream(socket) { return this.#call(()=>{if(!socket)throw new TypeError('R CCh의 실제 이전 socket 소유권 누락');socket.prepareTransferredStream();const token=this.#adopt(socket,0,4096);this._get(token).socket.finishTransferredStream();return token;}); }
    // 같은 현재 Node의 가상 수신 종류/부분 입력을 처리한다. 실제 수락은 같은 private Adopt/번호표를 사용한다.
    async receiveOne(token,dispatch=true) { if(this.#disposed)throw new Error('R 반납된 전송 owner');return receiveRootTransceiver(this,token,dispatch,(socket,sender,capacity)=>this.#adopt(socket,sender,capacity)); }
    // 같은 현재 Node에 observer/현재 헤더를 적용해 직접 또는 집합으로 송신하고 기록 완료를 기다린다.
    async send(token,packet) { if(this.#disposed)throw new Error('R 반납된 전송 owner');return sendRootTransceiver(this,token,packet); }
    // 실제20BYTE 목적지를 고정한 뒤 UDP OS 완료/통지/현재 기록까지 같은 Node 대여를 유지한다.
    async sendTo(token,packet,destination) { if(this.#disposed)throw new Error('R 반납된 전송 owner');return sendRootTransceiver(this,token,packet,destination); }
    // 같은 Node의 확정 집합/부분 송신 접두를 실제 현재 socket으로 배출한다.
    flush(token) { if(this.#disposed)throw new Error('R 반납된 전송 owner');return flushRootTransceiver(this,token); }
    // 현재 buffered 플래그와 예약 offset을 켜거나 실제 flush/진단 뒤 끈다.
    setBuffered(token,enabled) { if(this.#disposed)throw new Error('R 반납된 전송 owner');return setRootTransceiverBuffered(this,token,enabled); }
    // 현재 표/Node·실제 select/수신/flush를 한 번 순회한다. upper의 Challenge/보조 장치는 현재 값을 빌린다.
    async pump(waitSeconds,upper) { if(this.#disposed)throw new Error('R 반납된 전송 owner');return pumpRootTransceiver(this,waitSeconds,upper,this.#select); }
    // 실제 callback이 받은 같은 연결의 현재 생존 token만 돌려준다.
    tokenFor(connection) { for(const node of this.#nodes.values())if(node.connection===connection&&!node.retired&&!node.destroyed)return node.token;return 0; }
    // 같은 현재 연결을 빌리며 sender/깊이/시각/주소를 복사하지 않는다.
    connection(token) { return this._get(token).connection; }
    // 같은 하위 socket의 현재 오류/연결 플래그를 읽는다.
    socketFlags(token) { return this._get(token).socket.flags(); }
    // 마지막 실제 peer 조회 결과만 복사하고 새 OS 조회는 하지 않는다.
    socketPeerAddress(token) { return this._get(token).socket.peerAddress(); }
    // 이 연결을 받은 서버 쪽 실제 주소다. 상대가 이 서버에 닿을 때 쓴 주소이며 다른 어댑터의 주소와 섞지 않는다. (2026-12-28 E3043)
    socketLocalAddress(token) { return this._get(token).socket.localAddress(); }
    // 현재 Node/번호표를 유지하고 하위 Native close만 실행한다.
    closeSocket(token) { return this._get(token).socket.closeNative(); }
    // 원문 참조 인자의 읽기/쓰기를 명시 API로 표현한다. 실제 DWORD0/비영을 유지한다.
    noMainTimeout(token) { return this._get(token).noMainTimeout; }
    // 같은 현재 timeout 예외 DWORD만 바꾼다.
    setNoMainTimeout(token,value) { this._get(token).noMainTimeout=value>>>0; }
    // 원문의 현재 signed 송신 한계를 읽는다.
    writeLimit(token) { return this._get(token).writeLimit; }
    // 같은 signed DWORD 송신 한계만 바꾼다.
    setWriteLimit(token,value) { this._get(token).writeLimit=value|0; }
    // 같은 현재 등록표를 초기화/수신 부모에게 빌린다.
    packetHandlers() { return this.#dispatch; }
    // 호스트 전체 반납이 callback 대여 중인지 검사한다.
    callbacksActive() { return this.activeCalls!==0; }
    // 대기/일반/Challenge 수명이 같은 실제 Node를 닫고 현재 sender를 쓰도록 연결한다.
    lifecycle() { return{assertion:this._hooks.assertion,close:(token)=>this.close(token),sender:(token,id)=>{this._get(token).connection.sender=id>>>0;},endParticipant:this._hooks.endParticipant,exit:this._hooks.exit}; }
    // 실제 Root 초기화 위치의2번 종료 수신기만 등록한다.
    installTerminationReceiver() { this.#dispatch.registerDirect(2,(sender)=>receiveRootConnectionEnded(this._connections,sender|0,this.lifecycle())); }
    // 분배기는 같은 시계/기록/고정 Node의 실제 소멸/반납을 사용한다.
    _dispatchHooks() { return{now:()=>need(this._hooks.now)(),record:(connection,packet,length)=>need(this._hooks.record)(false,connection,packet,length),terminate:(connection)=>this._emit(this._from(connection),2),close:(connection)=>this._destroy(this._from(connection)),release:(connection)=>{this._from(connection).retired=true;}}; }
    // 제어 통지는 같은 비동기 receiver/핀/깊이를 빌린다. 미등록/중복은 동기 조기 복귀한다.
    _emit(node,type) { if(!this.#dispatch.registration(type).receive||(type===2&&(node.connection.flags&0x10)))return;return emitRootTransceiverControl(this,node,type); }
    // 소멸/일반 배출은 같은 실제 집합/부분 송신 몸체를 사용한다. 비buffered는 원문처럼 바로 복귀한다.
    _flushNode(node) { return flushRootTransceiverNode(this,node); }
    // 같은 Node의 flush/실제 close/버퍼 반납을 중복 실행하지 않는다. 실패 앞의 효과도 보존한다.
    _destroy(node) {
        if(node.destroyed||node.destroying)return;node.destroying=true;
        // 정상 소멸은 실제 flush/종료 통지 완료 뒤 버퍼까지 반납한다.
        const finish=()=>{node.socket.close();node.input=new Uint8Array();node.write=new Uint8Array();node.destroyed=true;node.destroying=false;};
        // 실패는 원문처럼 소켓/소멸 표시만 정리하고 기존 버퍼와 오류 원인을 남긴다.
        const fail=(error)=>{node.socket.close();node.destroyed=true;node.destroying=false;throw error;};let result;
        try{result=this._flushNode(node);}catch(error){return fail(error);}
        if(result&&typeof result.then==='function')return Promise.resolve(result).then(finish,fail);finish();
    }
    // 현재 killed를 먼저 쓰고 depth0일 때 실제 소멸/최외곽 retired 수거를 수행한다.
    close(token) { return this.#call(()=>{const node=this._get(token);node.connection.flags=(node.connection.flags|0x40)>>>0;if(!node.connection.depth)return continueRootOperation(this._destroy(node),()=>{node.retired=true;});}); }
    // 최초 실제 종료 수신기가 있을 때만 같은 현재 Node에2번을 통지한다.
    terminate(token) { return this.#call(()=>this._emit(this._get(token),2)); }
    // 최종 호스트 반납은 사용자 callback 없이 자기 별칭/OS 자원만 정리한다. pendingCount는 보존한다.
    dispose() {
        if(this.#disposed)return;if(this.activeCalls)throw new Error('R 전송 callback 복귀 전 최종 반납 금지');this.#disposed=true;
        // 같은 owner의 현재 token 별칭만 지우고 다른 소유자의 연결표는 건드리지 않는다.
        for(const node of this.#nodes.values()){
            // 두 연결표에서 이 노드의 토큰이 남은 칸을 비운다.
            for(const slots of [this._connections.transceivers,this._connections.pending])for(let index=0;index<slots.length;index++)if(slots[index]===node.token)slots[index]=0;
            node.socket.close();node.destroyed=true;node.retired=true;
        }
        this.#nodes.clear();
    }
}
