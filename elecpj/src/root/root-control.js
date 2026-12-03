// 실제 R 인사·LAN 공지와 같은 현재 연결/전송·선택 진단 본문이다. 근거: RootControl.cpp.
import {readRootTransceiver,pendingRootTransceiver,closeRootPending} from './connection-lifecycle.js';
import {observeRootPacketFields} from './packet-observers.js';
import {readRootField as read,putRootField as put,rootChallengePacket,needRootChallenge as need} from './challenge-detail.js';

// 원문66h의 고정12BYTE·명령/현재 검색값 또는 서버 basePort 두DWORD다.
export function rootLocalServerDiscoveryPacket(command,value) { const packet=rootChallengePacket(0x66,12,12);put(packet,4,command);put(packet,8,value);return packet; }

// 등록 callback보다 오래 살며 같은 실제 장기 장치/옵션을 참조로 빌린다.
export class RootControl {
    // 현재 R 표/전송/포트·주소·게임 시계/프로세스 로그와 선택 allocator다.
    _state;_transport;_options;_addresses;_clock;_log;_devices;
    // RootDiagnostic 실제 본문은 최종 생성에서 한 번 고정한다. 미연결을 성공시키지 않는다.
    #operations;
    // 생성은 소켓/파일/시계/OS를 실행하지 않고 실제 현재 참조만 보관한다.
    constructor(state,transport,options,addresses,clock,log,devices={},operations={}) { this._state=state;this._transport=transport;this._options=options;this._addresses=addresses;this._clock=clock;this._log=log;this._devices=devices;this.#operations=Object.freeze({...operations}); }
    // 선택된 실제 진단 본문에 같은 부모를 넘기고 async IO 반환을 유지한다.
    invoke(name,...args) { const operation=this.#operations[name];if(typeof operation!=='function')throw new Error('R 제어 실제 진단 본문 미연결:'+name);return operation(this,...args); }
    // 종료 요청이면 실제 비복귀 장치를 호출하고 그 장치가 복귀한 경우 명시 거부한다.
    checkExit() { if(this._state.exitRequested){need(this._transport.lifecycle().exit)(0);throw new Error('R 인사/LAN _exit 장치가 복귀했습니다');} }
    // 원문 표현식/파일·줄의 현재 진단 callback을 호출한다.
    assertion(expression,file,line) { need(this._transport.lifecycle().assertion)(expression,file,line); }
    //0b/0c 가변 observer와11/12/66 고정12·version1/정책0/nullable 직접 수신을 등록한다.
    install() {
        const dispatch=this._transport.packetHandlers();
        // 두 원문 observer는 같은 현재 전송의 진단 장치를 매 호출 시 빌린다.
        for(const type of [0x0b,0x0c]){dispatch.observePacket(type,(packet,sending)=>observeRootPacketFields(type,packet,sending,this._transport.lifecycle().assertion));dispatch.version(type,1,0);dispatch.requireLength(type,0xffff);}dispatch.registerDirect(0x0b,(sender,connection)=>this.receiveGreeting(sender|0,connection));dispatch.registerDirect(0x0c,()=>this.checkExit());dispatch.observePacket(0x66,()=>{});dispatch.version(0x66,1,0);dispatch.requireLength(0x66,12);dispatch.registerDirect(0x66,(sender,connection,packet)=>this.receiveDiscovery(sender|0,packet));
        // 진단의 두 observer는 빈 원문 본문이며 실제 수신이 선택될 때만 진단 함수를 요구한다.
        for(const type of [0x11,0x12]){dispatch.observePacket(type,()=>{});dispatch.version(type,1,0);dispatch.requireLength(type,12);}dispatch.registerDirect(0x11,(sender,connection,packet)=>this.invoke('receiveDiagnostic',sender|0,packet));dispatch.registerDirect(0x12,(sender,connection)=>this.invoke('receiveDiagnosticRequest',sender|0,connection));
    }
    // 현재 상위 조회/연결 동일성 진단 뒤 같은 노드에10.71/extra0 인사를 보내고 flush한다.
    async receiveGreeting(sender,connection) { this.checkExit();const current=readRootTransceiver(this._state,sender,this._transport.lifecycle());if(current?this._transport.connection(current)!==connection:connection!==null)this.assertion('t == _t','c:\\ns\\r\\r.cpp',462);if(!current)return;const reply=rootChallengePacket(0x0c,12);put(reply,4,10,2);put(reply,6,71,2);put(reply,8,0);await this._transport.send(current,reply);await this._transport.flush(current); }
    // 비Root는 현재 일반 종료/실제 pending sender를 사용하고 Root는 명령0만 재공지한다.
    async receiveDiscovery(sender,packet) {
        this.checkExit();if(!(this._state.modeFlags&2)){if(sender>=256)this.assertion('id < 256','c:\\ns\\r\\r.cpp',1132);if(sender<0){const current=pendingRootTransceiver(this._state,sender);if(current)await closeRootPending(this._state,this._transport.connection(current).sender|0,this._transport.lifecycle());}else if(sender>0&&sender<256){const current=this._state.transceivers[sender];if(current)await this._transport.terminate(current);}return;}if(!read(packet,4))await this.announce();
    }
    // 같은66h 물리/현재UDP→IPX 노드 snapshot을 목적지별 세 번씩 실제 SendTo에 넘긴다.
    async announce() {
        const packet=rootLocalServerDiscoveryPacket(1,this._options.basePort);
        // observer/전송이 바꾼 같은 packet을 다음 실제 호출에 그대로 보존한다.
        const send=async(current,destination)=>{for(let attempt=0;attempt<3;attempt++)await this._transport.sendTo(current,packet,destination);};const udp=readRootTransceiver(this._state,this._state.udpBroadcastId|0,this._transport.lifecycle());if(udp){const destination=new Uint8Array(20),port=this._options.broadcastPort&65535;put(destination,0,2,2);put(destination,2,port>>>8,1);put(destination,3,port&255,1);put(destination,4,0xffffffff);await send(udp,destination);}const ipx=readRootTransceiver(this._state,this._state.ipxBroadcastId|0,this._transport.lifecycle());if(ipx){const destination=this._addresses.parse('0.ffffffffffff',this._options.broadcastPort);await send(ipx,destination);}
    }
    // 실제 두 게임 시각/접속·로그 본문은 RootDiagnostic 최종 고정 표가 제공한다.
    connect(text,capacity=512) { return this.invoke('connect',text,capacity); }
}
