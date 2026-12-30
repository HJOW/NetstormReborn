// R의 실제 TCP/UDP 소켓 수명을 Node net/dgram에 연결한다. 렌더러에는 이 모듈/Node 객체를 노출하지 않는다.
// OS 시작/UDP 송신/Select/Native close 대기는 await하며 게임 패킷 분배는 상위 Pump가 맡는다.
'use strict';
// TCP 소켓을 만드는 Node 네트워크 모듈이다.
const net = require('node:net');
// UDP 소켓을 만드는 Node 데이터그램 모듈이다.
const dgram = require('node:dgram');
// 소켓 상태 변화를 알리는 이벤트 방출기 클래스이다.
const { EventEmitter } = require('node:events');

// Node의 실제 오류를 R 장치가 읽는 Winsock 번호로 표현한다. 성공/준비 없음으로 오류를 덮지 않는다.
const SOCKET_ERRORS = Object.freeze({ EACCES:10013,EPERM:10013,EADDRINUSE:10048,EADDRNOTAVAIL:10049,ECONNREFUSED:10061,ECONNRESET:10054,ECONNABORTED:10053,ENOTCONN:10057,EDESTADDRREQ:10039,EHOSTUNREACH:10065,ENETUNREACH:10051,ETIMEDOUT:10060,EPIPE:10058,ENOTSOCK:10038,EINVAL:10022,EMSGSIZE:10040,EWOULDBLOCK:10035,EAGAIN:10035,EAFNOSUPPORT:10047,EINPROGRESS:10036 });
// 읽기 선행 버퍼는 손실 없이 pause/resume하며 Node 이벤트가 게임 패킷을 직접 분배하지 않는다.
const READ_HIGH_WATER = 256 * 1024, READ_LOW_WATER = 128 * 1024;
// 아직 Node 사용자 버퍼에 남은 송신은 먼저 배출하되 상대가 읽지 않아도 OS 반납을 무한히 미루지 않는다.
const CLOSE_FLUSH_TIMEOUT = 5000;
// UDP는 흐름 제어가 없으므로 유한한 선행 큐 뒤의 데이터그램을 OS 수신 버퍼처럼 버린다.
const DATAGRAM_QUEUE_LIMIT = 1024, DATAGRAM_BYTE_LIMIT = 1024 * 1024;
// OS fd/포인터와 다른 안전 정수 토큰이다. 같은 실제 소켓의 후속 Select/이전도 이 표를 사용한다.
const records = new Map(); let nextToken = 1;

// 선택된 실제 오류의 논리 번호이며 알려지지 않은 실패도 정상0으로 만들지 않는다.
function socketError(error) { return SOCKET_ERRORS[error?.code] ?? 10022; }
// 실제20BYTE 주소만 받고 CString/호스트 이름을 소켓에 전달하지 않는다.
function addressInput(address) { if (!(address instanceof Uint8Array) || address.length !== 20) throw new RangeError('R socket의 실제20BYTE 주소 필요'); return address; }
// 지정 주소의 little endian DWORD를 읽는다.
function dword(bytes, offset) { return (bytes[offset] | (bytes[offset+1]<<8) | (bytes[offset+2]<<16) | (bytes[offset+3]<<24)) >>> 0; }
// 현재 IPv4와 선택된 broadcast만 허용한다. 숫자 주소만 사용하므로 DNS를 호출하지 않는다.
function lan(bytes, broadcast = false) { return bytes[0]===127 || bytes[0]===10 || (bytes[0]===172&&bytes[1]>=16&&bytes[1]<=31) || (bytes[0]===192&&bytes[1]===168) || (bytes[0]===169&&bytes[1]===254) || (broadcast&&bytes.every((value)=>value===255)); }
// TCP 접속·수락 상대의 실제20BYTE 주소를 판정한다. 기본은 LAN 범위이고 allowRemote면 공인 유니캐스트 IPv4(첫 바이트1~223)도 받는다. 0·멀티캐스트·브로드캐스트·IPv6는 항상 거부하며 UDP에는 쓰지 않는다.
// 사용: peerAddressAllowed(address, true). cpppj 1562 RootPeerAddressAllowed와 같은 판정이다(2026-12-26 EL-RMT-01·02).
function peerAddressAllowed(address, allowRemote) { const bytes=addressInput(address),peer=bytes.subarray(4,8);return (bytes[0]|(bytes[1]<<8))===2&&(lan(peer)||(allowRemote===true&&peer[0]>0&&peer[0]<224)); }
// 실제 OS가 돌려준 IPv4/포트를 network endian20BYTE로 복사한다. wildcard를 다른 IP로 바꾸지 않는다.
function addressOf(host, port) {
    if (!net.isIPv4(host) || !Number.isInteger(port) || port < 0 || port > 65535) return null;
    const bytes = new Uint8Array(20); bytes[0]=2; bytes[2]=port>>>8; bytes[3]=port; bytes.set(host.split('.').map(Number),4); return bytes;
}
// BYTE 입력을 확인하고 OS int 인자보다 큰 길이를 절삭하지 않는다.
function byteInput(bytes) { if (!(bytes instanceof Uint8Array) || bytes.length>0x7fffffff) throw new RangeError('R TCP의 실제 BYTE/int 길이 범위'); return bytes; }
// 하나의 실제 OS 객체와 비동기 닫힘/준비 감시를 소유한다. 생성 단계는 아직 bind/connect를 하지 않는다.
function makeRecord(owner, kind, native) {
    if (nextToken>Number.MAX_SAFE_INTEGER) throw new RangeError('R 소켓의 논리 핸들 토큰 범위');
    let resolveClosed;
    const record = { token:nextToken++,owner,kind,native,closed:false,nativeClosed:false,connected:false,listening:false,listenRequested:false,errorCode:0,eof:false,chunks:[],bytes:0,accepted:[],events:new EventEmitter(),local:null,remote:null,resolveClosed:null,closedPromise:new Promise((resolve)=>{resolveClosed=resolve;}) };
    record.resolveClosed=resolveClosed; record.events.setMaxListeners(0); records.set(record.token,record); return record;
}
// 실제 OS 닫힘을 한 번만 확정한다. 이미 반납한 논리 owner를 다시 활성화하지 않는다.
function nativeClosed(record) { if (!record.nativeClosed) { record.nativeClosed=true; record.eof=true; record.resolveClosed(); record.events.emit('change'); } }

// 실제 TCP listener/stream 또는 UDP 하나만 소유한다. 패킷 등록/Root 연결표/가짜 참가자는 만들지 않는다.
class RootSocketDevice {
    // 현재 실제 자원·비동기 시작·마지막 닫힘과 원문의 flags/error/peer 전역이다.
    #record=null; #opening=null; #lastClosing=null; #flags=0; #error=0; #peer=new Uint8Array(20);
    // 다른 네트워크의 TCP 상대를 받을지 여부다. 기본은 LAN 한정이며 수락한 자식과 detach한 장치가 같은 값을 물려받는다(2026-12-26 EL-RMT-02).
    #remotePeers=false;
    // 생성은 OS 조회/소켓/파일/GUI를 실행하지 않는다.
    constructor() {}
    // 현재 논리 OS 소켓 수명과 flags/error/peer 사본만 조회한다. 토큰은 OS fd가 아니다.
    isOpen() { return this.#record!==null&&!this.#record.closed; }
    // 소켓 객체/포인터를 DWORD로 절삭하지 않는 어댑터 전용 토큰이다.
    handle() { return this.isOpen()?this.#record.token:0; }
    // 상위 실제 R 노드가 같은 현재 하위 플래그를 읽는다.
    flags() { return this.#flags>>>0; }
    // 성공 호출에서 이전 오류를 지우지 않는다.
    lastError() { return this.#error; }
    // 외부 caller가 장치 내부 peer를 덮지 않게 현재 바이트를 복사한다.
    peerAddress() { return this.#peer.slice(); }
    // 열기/접속 전에 TCP 상대 정책을 정한다. 사용: device.allowRemotePeers(true). UDP 송수신과 bind 주소 범위는 바꾸지 않는다(2026-12-26 EL-RMT-01·02).
    allowRemotePeers(allow) { if(typeof allow!=='boolean')throw new TypeError('원격 참가자 허용은 논리값이어야 합니다.');this.#remotePeers=allow; }
    // 현재 TCP 상대 정책을 조회한다.
    remotePeersAllowed() { return this.#remotePeers; }
    // 현재 선택된 실패만 코드/오류 bit에 기록한다.
    #fail(code) { this.#error=code|0; this.#flags=(this.#flags|0x2000)>>>0; return -1; }
    // 같은 논리 자원/시작을 중복 생성하지 않는다.
    #unused() { if (this.isOpen()||this.#opening) throw new Error('R 생존 socket 중복 열기/연결'); }
    // OS event는 수신 BYTE와 준비만 기록하며 실제 패킷 처리는 상위 Pump에 남긴다.
    #tcp(record) {
        const socket=record.native;
        socket.on('data',(bytes)=>{ if(record.closed)return; record.chunks.push(bytes); record.bytes+=bytes.length; if(record.bytes>=READ_HIGH_WATER)socket.pause(); record.events.emit('change'); });
        socket.on('end',()=>{record.eof=true;record.events.emit('change');});
        socket.on('drain',()=>record.events.emit('change'));
        socket.on('error',(error)=>{record.errorCode=socketError(error);record.events.emit('change');});
        socket.on('close',()=>nativeClosed(record));
        socket.on('connect',()=>{ if(record.closed){socket.destroy();return;} record.connected=true;record.local=addressOf(socket.localAddress,socket.localPort);record.remote=addressOf(socket.remoteAddress,socket.remotePort);record.events.emit('change'); });
    }
    // 실제 시작 완료/실패만 기다리고 논리 close도 대기를 끝낸다. 이벤트 listener는 항상 반납한다.
    #wait(record, ready) {
        return new Promise((resolve)=>{
            // 같은 record의 상태만 읽어 늦은 event가 새 세대를 성공 처리하지 않게 한다.
            const changed=()=>{if(ready()){record.events.off('change',changed);resolve(true);}else if(record.closed||record.errorCode||record.nativeClosed){record.events.off('change',changed);resolve(false);}};
            record.events.on('change',changed);changed();
        });
    }
    // 실제 wildcard UDP/broadcast를 연다. Root 기본은 첫 실패 뒤 주소를 재사용하며 Client는 첫 bind부터 재사용한다.
    async openDatagram(port, reuseInitially=false) {
        this.#unused();if(!Number.isInteger(port)||port<0||port>65535)throw new RangeError('R socket 포트 WORD 범위');if(typeof reuseInitially!=='boolean')throw new TypeError('UDP 초기 주소 재사용은 논리값이어야 합니다.');this.#flags=0x22;
        // 각 시도의 실제 객체를 분리해 이전 bind/close 이벤트가 새 핸들을 변경하지 않게 한다.
        for(let attempt=0;attempt<2;attempt++){ // Node는 실패한 bind 객체를 다시 열 수 없어 같은 옵션의 새 실제 소켓으로 재시도한다.
            const reuseAddr=reuseInitially||attempt!==0; // 첫 옵션 값과 실제 시도 횟수를 구별해 Client도 두 번 bind한다.
            const socket=dgram.createSocket({type:'udp4',reuseAddr}),record=makeRecord(this,'udp',socket);this.#record=record;this.#opening=record;
            socket.on('message',(bytes,source)=>{
                if(record.closed||record.chunks.length>=DATAGRAM_QUEUE_LIMIT||record.bytes+bytes.length>DATAGRAM_BYTE_LIMIT)return;
                record.chunks.push({bytes,source:addressOf(source.address,source.port)});record.bytes+=bytes.length;record.events.emit('change');
            });
            socket.on('error',(error)=>{record.errorCode=socketError(error);record.events.emit('change');});
            socket.on('close',()=>nativeClosed(record));
            socket.on('listening',()=>{record.listening=true;const bound=socket.address();record.local=addressOf(bound.address,bound.port);record.events.emit('change');if(record.closed){try{socket.close();}catch{nativeClosed(record);}}});
            try{
                const waiting=this.#wait(record,()=>record.listening&&!record.closed);record.listenRequested=true;socket.bind({address:'0.0.0.0',port});
                const ready=await waiting;
                if(this.#record!==record||record.closed)return false;
                if(ready){socket.setBroadcast(true);this.#flags|=0x40;return true;}
                const code=record.errorCode||10022;this.close();
                if(attempt===1){this.#fail(code);return false;}
                await record.closedPromise;
                if(this.isOpen()||this.#opening)return false;
            }catch(error){if(this.#record===record){this.#fail(socketError(error));this.close();}return false;}
            finally{if(this.#opening===record)this.#opening=null;}
        }
        return false;
    }
    // 실제 IPv4 listener를 열며 기본 wildcard/backlog4와 Client의 명시 LAN/backlog31을 구별한다.
    async listen(port,bindAddress='0.0.0.0',backlog=4) {
        this.#unused(); if(!Number.isInteger(port)||port<0||port>65535)throw new RangeError('R socket 포트 WORD 범위');if(typeof bindAddress!=='string'||!net.isIPv4(bindAddress)||(bindAddress!=='0.0.0.0'&&!lan(bindAddress.split('.').map(Number))))throw new RangeError('R socket bind LAN IPv4 범위');if(!Number.isInteger(backlog)||backlog<1||backlog>31)throw new RangeError('R socket backlog 1~31 범위');this.#flags=0x92;
        const server=net.createServer({allowHalfOpen:true,noDelay:false},(socket)=>{
            if(record.closed){socket.destroy();return;}
            const remote=addressOf(socket.remoteAddress,socket.remotePort);
            if(!remote||!peerAddressAllowed(remote,record.owner.#remotePeers)){socket.destroy();record.accepted.push({error:10013});record.events.emit('change');return;}
            const child=new RootSocketDevice(),childRecord=makeRecord(child,'tcp',socket);child.#record=childRecord;child.#flags=record.owner.#flags;child.#error=record.owner.#error;child.#peer.set(remote);child.#remotePeers=record.owner.#remotePeers;childRecord.connected=true;childRecord.remote=remote;childRecord.local=addressOf(socket.localAddress,socket.localPort);child.#tcp(childRecord);
            record.accepted.push({device:child});record.events.emit('change');
        });
        const record=makeRecord(this,'listener',server);this.#record=record;this.#opening=record;
        server.on('error',(error)=>{record.errorCode=socketError(error);record.events.emit('change');if(record.closed&&!record.listening)nativeClosed(record);});
        server.on('close',()=>nativeClosed(record));
        server.on('listening',()=>{record.listening=true;const bound=server.address();record.local=typeof bound==='object'&&bound?addressOf(bound.address,bound.port):null;record.events.emit('change');if(record.closed)server.close();});
        try {
            const waiting=this.#wait(record,()=>record.listening&&!record.closed);record.listenRequested=true;server.listen({host:bindAddress,port,backlog});
            if(!await waiting||this.#record!==record){if(this.#record===record){this.#fail(record.errorCode||10022);this.close();}return false;}
            this.#flags|=0x40;return true;
        } catch(error){if(this.#record===record){this.#fail(socketError(error));this.close();}return false;}
        finally{if(this.#opening===record)this.#opening=null;}
    }
    // c/TCP/허용 주소를 먼저 검사한다. b는 실제 비동기 접속 시작만 반환하고 status/수신은 실제 OS 준비를 기다린다.
    async connectStream(input) {
        this.#unused();const address=addressInput(input);this.#flags=dword(address,16);this.#error=0;
        if((address[0]|(address[1]<<8))!==2||(this.#flags&0x30)!==0x10||!(this.#flags&4)||(this.#flags&2))throw new TypeError('R 송신 연결의 IPv4/client TCP 장치 범위');
        if(!peerAddressAllowed(address,this.#remotePeers)){this.#error=10013;this.close();return false;}
        // Windows connect의 목적지0포트는 즉시10049로 실패한다. Node의 비동기 개시 성공으로 남기지 않는다.
        if(address[2]===0&&address[3]===0){this.#error=10049;this.close();return false;}
        const socket=new net.Socket({allowHalfOpen:true}),record=makeRecord(this,'tcp',socket);this.#record=record;this.#opening=record;this.#tcp(record);socket.setNoDelay(Boolean(this.#flags&0x100));
        try {
            const waiting=this.#flags&1?null:this.#wait(record,()=>record.connected&&!record.closed);
            socket.connect({host:Array.from(address.subarray(4,8)).join('.'),port:(address[2]<<8)|address[3],family:4,autoSelectFamily:false});
            if(this.#flags&1){this.#flags|=0x40;return true;}
            if(!await waiting||this.#record!==record){if(this.#record===record){this.#error=record.errorCode||10057;this.close();}return false;}
            this.#flags|=0x40;return true;
        }catch(error){if(this.#record===record){this.#error=socketError(error);this.close();}return false;}
        finally{if(this.#opening===record)this.#opening=null;}
    }
    // 실제 준비/대기/오류를 구별한다. 미리 읽은 TCP BYTE는 EOF/후행 오류 앞에서 손실 없이 돌려준다.
    #ready(writing) {
        const record=this.#record;if(!this.isOpen())return this.#fail(10038);
        if(!writing&&record.kind==='tcp'&&record.bytes)return 1;
        if(record.errorCode)return this.#fail(record.errorCode);
        if(record.kind==='listener')return writing?0:record.accepted.length?1:0;
        if(record.kind==='udp')return writing?1:record.chunks.length?1:0;
        if(writing)return record.connected&&!record.nativeClosed&&!record.native.writableEnded&&!record.native.writableNeedDrain?1:0;
        return record.eof?1:0;
    }
    // UDP 상태0과 stream의 실제 쓰기 준비를 구별하는 원문 관문이다.
    status() { return this.#flags&0x220?0:this.#ready(true); }
    // 준비된 한 연결만 게시한다. Node 출력 형태는 result/device이며 실패/대기에는 가짜 자식을 만들지 않는다.
    accept() {
        if(!(this.#flags&0x80))return{result:this.#fail(10022)};const ready=this.#ready(false);if(ready<=0)return{result:ready};
        const record=this.#record;if(record.kind!=='listener')return{result:this.#fail(10022)};
        const accepted=record.accepted.shift();return accepted.error?{result:this.#fail(accepted.error)}:{result:1,device:accepted.device};
    }
    // 실제 TCP 수신 큐에 이미 도착한 BYTE 수다. 검사/진단이 미도착 입력을 수신 성공으로 만들지 않게 한다.
    availableBytes() { return this.#record?.kind==='tcp'?this.#record.bytes:0; }
    // 실제 준비된 BYTE만 복사하고 소비한다. 0은 대기, EOF/오류는-1이며 호출자 메모리를 임의 채우지 않는다.
    receive(output) {
        const bytes=byteInput(output),ready=this.#ready(false);if(ready<=0)return ready;const record=this.#record;
        if(record.kind!=='tcp')return this.#fail(10057);if(!bytes.length||!record.bytes)return this.#fail(record.errorCode||0);
        let count=0;
        // 현재 선행 큐를 target 폭만큼만 소비하고 나머지는 같은 버퍼에 남긴다.
        while(count<bytes.length&&record.chunks.length){const chunk=record.chunks[0],size=Math.min(bytes.length-count,chunk.length);bytes.set(chunk.subarray(0,size),count);count+=size;record.bytes-=size;if(size===chunk.length)record.chunks.shift();else record.chunks[0]=chunk.subarray(size);}
        if(record.bytes<READ_LOW_WATER&&record.native.isPaused()&&!record.closed)record.native.resume();return count;
    }
    // 한 데이터그램만 소비한다. Root는 짧은 출력의 주소를0으로 두고 Client는 recvfrom의 실제 송신자를 유지한다.
    receiveDatagram(output, source, preserveTruncatedSource=false) {
        if(!(this.#flags&0x220))return 0;
        if(typeof preserveTruncatedSource!=='boolean')throw new TypeError('UDP 수신 오류 주소 보존은 논리값이어야 합니다.');
        const bytes=byteInput(output),address=addressInput(source),ready=this.#ready(false);if(ready<=0)return ready;
        const record=this.#record;if(record.kind!=='udp')return this.#fail(10022);
        const packet=record.chunks.shift();record.bytes-=packet.bytes.length;address.fill(0);
        bytes.set(packet.bytes.subarray(0,bytes.length));if(preserveTruncatedSource)address.set(packet.source);if(packet.bytes.length>bytes.length)return this.#fail(10040);
        address.set(packet.source);return lan(address.subarray(4,8))?packet.bytes.length:0;
    }
    // 실제 UDP 송신 callback의 길이/오류를 기다린다. 입력/목적지는 OS 호출 전에 소유 복사한다.
    async sendTo(input, destination) {
        if(!(this.#flags&0x220))return 0;
        const bytes=byteInput(input),address=addressInput(destination).slice(),record=this.#record;
        if((address[0]|(address[1]<<8))!==2||!lan(address.subarray(4,8),true))return this.#fail(10013);
        if(!this.isOpen())return this.#fail(10038);if(record.kind!=='udp')return this.#fail(10022);
        const data=Buffer.from(bytes);
        return new Promise((resolve)=>{
            // 이전 중에도 같은 record의 현재 owner에만 오류를 기록하며 재사용한 장치는 건드리지 않는다.
            const complete=(error,count)=>{if(error){const code=socketError(error);if(record.owner)record.owner.#fail(code);resolve(code===10035?0:-1);}else resolve(count);};
            try{record.native.send(data,(address[2]<<8)|address[3],Array.from(address.subarray(4,8)).join('.'),complete);}catch(error){complete(error);}
        });
    }
    // Node write false도 이미 받아 둔 BYTE다. Node가 제공하지 않는 연결 없는 UDP send는 Root10039/Client10057 계약으로 대응한다.
    send(input, unconnectedDatagramError=10039) {
        const bytes=byteInput(input),record=this.#record;if(!this.isOpen())return this.#fail(10038);if(record.errorCode)return this.#fail(record.errorCode);if(record.kind==='udp'){if(unconnectedDatagramError!==10039&&unconnectedDatagramError!==10057)throw new RangeError('UDP 직접 송신의 판본별 오류 범위');return this.#fail(unconnectedDatagramError);}if(record.kind!=='tcp'||!record.connected||record.nativeClosed||record.native.writableEnded)return this.#fail(10057);
        if(!bytes.length)return 0;if(record.native.writableNeedDrain){this.#error=10035;return 0;}
        try{record.native.write(Buffer.from(bytes));return bytes.length;}catch(error){return this.#fail(socketError(error));}
    }
    // 실제 접속 peer의 앞16BYTE만 갱신한다. 아직 접속 전/무효 소켓은 원문처럼 오류와0 앞부분을 남긴다.
    queryPeerAddress() {
        const record=this.#record,peer=record?.connected?record.remote:null;
        if(!this.isOpen()||!peer){this.#error=this.isOpen()?10057:10038;this.#peer.fill(0,0,16);}else this.#peer.set(peer.subarray(0,16));return this.#peer.slice();
    }
    // 실제 getsockname 결과만 반환한다. listener의0.0.0.0을 자기 LAN IP로 치환하지 않는다.
    localAddress() { if(!this.isOpen()||!this.#record.local){this.#fail(this.isOpen()?10022:10038);return new Uint8Array(20);}return this.#record.local.slice(); }
    // 논리 핸들은 즉시 반납한다. 이미 수락한 자식은 유지하고 Node의 listener close 완료를 여기서 기다리지 않는다.
    close() {
        const record=this.#record;
        if(record&&!record.closed){record.closed=true;record.owner=null;records.delete(record.token);this.#record=null;this.#lastClosing=record.closedPromise;record.events.emit('change');
            if(record.kind==='listener'){
                // 아직 caller에 넘기지 않은 수락 큐만 반납한다. 반환한 자식은 독립 소유자다.
                for(const accepted of record.accepted)accepted.device?.close();record.accepted.length=0;
                try{record.native.close((error)=>{if(error)nativeClosed(record);});}catch{nativeClosed(record);}
            }else if(record.kind==='udp'){
                record.chunks.length=0;record.bytes=0;try{record.native.close();}catch{nativeClosed(record);}
            }else{
                record.chunks.length=0;record.bytes=0;
                if(record.connected&&!record.native.destroyed&&!record.native.writableEnded){
                    const deadline=setTimeout(()=>record.native.destroy(),CLOSE_FLUSH_TIMEOUT);deadline.unref();record.closedPromise.then(()=>clearTimeout(deadline));
                    try{record.native.end(()=>record.native.destroy());}catch{record.native.destroy();}
                }else record.native.destroy();
            }
        }
        if(this.#opening===record)this.#opening=null;this.#flags=(this.#flags&~0x40)>>>0;
    }
    // 상위 전체 반납 뒤 실제 OS 자원 종료를 기다릴 수 있다. listener 단독 종료에서 자식까지 기다리면 안 된다.
    waitClosed() { return this.#lastClosing??Promise.resolve(); }
    // 원문의 IPv4 open 관문/선택500ms 대기다. Node에는 WSA 전역 오류가 없어 현재 장치의 마지막 오류를 보존한다.
    async closeNative() {
        if(this.#flags&8)throw new Error('R 관리 명령의 원문 Zlocal 메모리 장치 미연결');
        const record=this.#record;if((this.#flags&0x40)&&record){
            if(this.#flags&0x400)await new Promise((resolve)=>setTimeout(resolve,500));
            if(this.#record===record){if(record.errorCode)this.#error=record.errorCode;this.close();if(record.kind==='tcp')record.native.destroy();}
        }
        if(this.#record===record||!this.#record)this.#flags=(this.#flags&~0x40)>>>0;
    }
    // 같은 native 객체/선행 BYTE/토큰의 닫기 권한만 이전한다. 원래 owner의 flags/error/peer는 보존한다.
    detach() {
        if(this.#opening)throw new Error('R 시작 중 socket 소유권 이전 불가');
        const next=new RootSocketDevice();next.#flags=this.#flags;next.#error=this.#error;next.#peer.set(this.#peer);next.#remotePeers=this.#remotePeers;next.#record=this.#record;
        if(next.#record)next.#record.owner=next;this.#record=null;return next;
    }
    // 새 CCh의 inline socket 초기값을 같은 이전 핸들에 적용한다. OS 연결은 새로 열지 않는다.
    prepareTransferredStream() { this.#flags=0x444;this.#error=0;this.#peer.fill(0); }
    // 실제 peer 조회 뒤 IPv4일 때만 listener 비트를 stream의54로 바꾼다.
    finishTransferredStream() { const address=this.queryPeerAddress();if((address[0]|(address[1]<<8))===2)this.#flags=0x54; }
    // 원문64칸 세 집합을 현재 Node 준비 이벤트로 갱신한다. 오류에서는 입력 집합을 보존하고-1을 반환한다.
    static async select(highestPlusOne, sets, waitSeconds) {
        const groups=['read','write','error'].map((name)=>{
            const set=sets[name];if(!Number.isInteger(set?.count)||set.count<0||set.count>64||!Array.isArray(set.sockets)||set.sockets.length<set.count)throw new RangeError('R select64 집합 범위');
            return{name,set,tokens:set.sockets.slice(0,set.count)};
        });
        if(!Number.isInteger(waitSeconds)||waitSeconds<0||!groups.some((group)=>group.tokens.length))return -1;
        const watched=new Set(groups.flatMap((group)=>group.tokens.map((token)=>records.get(token))));if(watched.has(undefined))return -1;
        // 실제 레코드만 조회한다. Select 자체는 장치의 flags/lastError를 갱신하지 않는다.
        const scan=()=>{
            if([...watched].some((record)=>record.closed))return null;
            return groups.map((group)=>group.tokens.filter((token)=>{
                const record=records.get(token);if(!record)return false;
                if(group.name==='error')return Boolean(record.errorCode);
                if(group.name==='read')return record.kind==='listener'?record.accepted.length>0:record.kind==='udp'?record.chunks.length>0:record.bytes>0||record.eof;
                return record.kind==='udp'?!record.nativeClosed:record.kind==='tcp'&&record.connected&&!record.nativeClosed&&!record.native.writableEnded&&!record.native.writableNeedDrain;
            }));
        };
        // 한 번의 완료에서 listener와 타이머를 전부 반납하며 이전/닫힘 이벤트도 현재 record로 처리한다.
        const selected=await new Promise((resolve)=>{
            let timer;
            // 같은 준비 집합이 생긴 순간만 확정하고 타임아웃에서는 현재 준비를 한 번 더 읽는다.
            const changed=(expired=false)=>{const value=scan();if(value===null||expired||value.some((tokens)=>tokens.length)){clearTimeout(timer);for(const record of watched)record.events.off('change',listener);resolve(value);}};
            // EventEmitter의 임의 인자를 만료 여부로 오해하지 않는다.
            const listener=()=>changed();
            // 감시 중인 모든 소켓 기록에 변화 알림을 등록한다.
            for(const record of watched)record.events.on('change',listener);
            timer=setTimeout(()=>changed(true),Math.min(waitSeconds*1000,0x7fffffff));changed(waitSeconds===0);
        });
        if(selected===null)return -1;
        // 반환 집합의 유효 접두만 덮고 원문의 사용하지 않는 tail은 유지한다.
        for(let index=0;index<groups.length;index++){const set=groups[index].set,tokens=selected[index];set.count=tokens.length;for(let at=0;at<tokens.length;at++)set.sockets[at]=tokens[at];}
        return selected.reduce((sum,tokens)=>sum+tokens.length,0);
    }
}

// main 전용 생성자만 공개하며 native Socket/Server와 레지스트리 표는 내보내지 않는다.
module.exports={RootSocketDevice,peerAddressAllowed};
