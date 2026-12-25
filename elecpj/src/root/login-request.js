// Root1Ch 요청의 관문·pending 소켓 이전과 실제 CCh 로그인 호출을 분리한다. 근거: cpppj/src/root/LoginRequest.cpp.
import {pendingRootTransceiver,closeRootPending} from './connection-lifecycle.js';
import {readRootField as read,putRootField as put,needRootChallenge as need} from './challenge-detail.js';
import {observeRootPacketFields} from './packet-observers.js';
import {isRootPeerAllowed} from './inet-address.js'; // TCP 수락과 같은 원격 참가자 판정이다.

// callback보다 오래 사는 실제 전송/CCh 장치를 빌린다. 생성은 파일/소켓/서버를 열지 않는다.
export class RootLoginRequest {
    // 같은 현재 R 표·실제 전송·CCh 물리와 선택된 프로세스/로그인 장치다.
    _state;_transport;_challenges;_hooks;
    // 소유권 이전 token은 wire DWORD이며 실제 OS 핸들을 절삭하지 않는다. active 동안 최종 반납을 막는다.
    #sockets=new Map();#serial=0;#active=0;#disposed=false;
    // localAddress는 실제20BYTE를 반환하고 login은 같은 CCh의 실제 본체 완료까지 기다리는 장치다.
    constructor(state,transport,challenges,hooks={}) { this._state=state;this._transport=transport;this._challenges=challenges;this._hooks=hooks; }
    // 현재 생존 이전 소켓을 한 번만 소비한다. caller가 실제 OS 닫힘 권한을 넘겨받는다.
    claimSocket(token) { if(this.#disposed||!this.#sockets.has(token))throw new RangeError('R CCh가 소비할 생존 socket 이전 토큰 없음');const socket=this.#sockets.get(token);this.#sockets.delete(token);return socket; }
    // 원문 level29의 줄 번호 한 줄을 선택된 현재 로그로 보낸다.
    _trace(line) { need(this._hooks.log)(29,line+'\n'); }
    // 실제1Ch observer/버전1/가변길이·NULL 거부 receiver를 같은 장기 표에 등록한다.
    install() {
        if(this.#disposed)throw new Error('R 반납된 로그인 owner');const dispatch=this._transport.packetHandlers();dispatch.observePacket(0x1c,(packet,sending)=>observeRootPacketFields(0x1c,packet,sending,this._transport.lifecycle().assertion));dispatch.version(0x1c,1,0);dispatch.requireLength(0x1c,0xffff);
        dispatch.registerDirect(0x1c,(sender,connection,packet)=>{if(!connection)throw new RangeError('R1Ch 실제 연결 주소의 원문 NULL 읽기 거부');return this.receive(sender|0,connection,packet);});
    }
    // signed BYTE 존과 현재 물리 표의 C++ array.at 경계를 함께 검사한다.
    _valid(zone) { if(zone<=0||zone>=this._state.challengeStateCount)return false;if(zone>=this._state.challenges.length)throw new RangeError('R1Ch 현재 Challenge 표 물리 범위');return this._state.challenges[zone]!==0; }
    // IPv4 상대의 로그인 관문이다. 원격 허용이면 유니캐스트를 모두 받고, 아니면 원문처럼 127.0.0.1 또는 서버와 앞 두 바이트가 같은 주소만 받는다(cpppj 1562 RootLoginPeerAllowed, 2026-12-26 EL-RMT-02).
    async _peerAllowed(address) {
        if(read(address,0,2)!==2)return true;if(this._state.allowRemoteConnections)return isRootPeerAllowed(address,true);
        const local=await need(this._hooks.localAddress)();if(!(local instanceof Uint8Array)||local.length!==20)throw new RangeError('R1Ch 실제 로컬 주소20BYTE 필요');const localIP=read(local,4),peerIP=read(address,4);return peerIP===0x0100007f||(localIP&65535)===(peerIP&65535);
    }
    // 현재 callback 전체를 대여하며 실제 localAddress/login await 뒤에도 자기 소켓 token 소유권을 유지한다.
    async receive(sender,connection,request) {
        if(this.#disposed)throw new Error('R 반납된 로그인 owner');this.#active++;
        try{return await this.#receive(sender|0,connection,request);}finally{this.#active--;}
    }
    // 종료/모드/주소/존/현재 소켓 이전을 원문 순서로 수행하며 성공 응답을 합성하지 않는다.
    async #receive(sender,connection,request) {
        if(this._state.exitRequested){need(this._transport.lifecycle().exit)(0);throw new Error('R1Ch _exit 장치가 복귀했습니다');}
        if(!(this._state.modeFlags&4))need(this._transport.lifecycle().assertion)('smModeFlags & smCHAL','c:\\ns\\r\\r.cpp',1206);
        if(!await this._peerAllowed(connection.address))return;
        const zone=(read(request,19,1)<<24)>>24;
        if(sender>0){if(!this._valid(zone)){this._trace(1245);return;}const current=this._state.challenges[zone];if(current)await need(this._hooks.login)(current,1,request.slice());this._trace(1252);return;}
        if(!this._valid(zone)){this._trace(1257);return;}if(!(this._state.modeFlags&2)){need(this._hooks.log)(9,'Login packet to non-root\n');this._trace(1263);return;}if(!this._state.challenges[zone])return;
        if(this.#serial===0xffffffff)throw new RangeError('R socket 이전 숫자 토큰 소진');const packet=request.slice(),token=++this.#serial;this.#sockets.set(token,null);
        try{
            this.#sockets.set(token,this._transport.detachSocket(pendingRootTransceiver(this._state,sender)));closeRootPending(this._state,sender,this._transport.lifecycle());
            const current=this._state.challenges[zone];if(read(this._challenges.bytes(current),4)&1){put(packet,41,token);await need(this._hooks.login)(this._state.challenges[zone],1,packet);}
        }finally{const socket=this.#sockets.get(token);this.#sockets.delete(token);socket?.close();}
    }
    // 최종 host 반납은 미소비 자기 소켓만 닫는다. 진행 중 CCh await의 소유권을 빼앗지 않는다.
    dispose() {
        if(this.#disposed)return;if(this.#active)throw new Error('R 로그인 callback 복귀 전 최종 반납 금지');this.#disposed=true;
        // 이 owner가 아직 소유하는 미소비 이전 socket만 하나씩 닫는다.
        for(const socket of this.#sockets.values())socket?.close();
        this.#sockets.clear();
    }
}
