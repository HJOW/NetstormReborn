// R의 실제 TCP 소켓 수명을 Node net에 연결한다. 렌더러에는 이 모듈/Node 객체를 노출하지 않는다.
// listen/connect는 실제 OS 완료를 await하며 b 옵션의 접속 시작만 별도로 유지한다. UDP/Select/이전은 후속 단위다.
'use strict';
const net = require('node:net');
const { EventEmitter } = require('node:events');

// Node의 실제 오류를 R 장치가 읽는 Winsock 번호로 표현한다. 성공/준비 없음으로 오류를 덮지 않는다.
const SOCKET_ERRORS = Object.freeze({ EACCES:10013,EPERM:10013,EADDRINUSE:10048,EADDRNOTAVAIL:10049,ECONNREFUSED:10061,ECONNRESET:10054,ECONNABORTED:10053,ENOTCONN:10057,EHOSTUNREACH:10065,ENETUNREACH:10051,ETIMEDOUT:10060,EPIPE:10058,ENOTSOCK:10038,EINVAL:10022,EMSGSIZE:10040,EWOULDBLOCK:10035,EAGAIN:10035,EAFNOSUPPORT:10047,EINPROGRESS:10036 });
// 읽기 선행 버퍼는 손실 없이 pause/resume하며 Node 이벤트가 게임 패킷을 직접 분배하지 않는다.
const READ_HIGH_WATER = 256 * 1024, READ_LOW_WATER = 128 * 1024;
// 아직 Node 사용자 버퍼에 남은 송신은 먼저 배출하되 상대가 읽지 않아도 OS 반납을 무한히 미루지 않는다.
const CLOSE_FLUSH_TIMEOUT = 5000;
// OS fd/포인터와 다른 안전 정수 토큰이다. 같은 실제 소켓의 후속 Select/이전도 이 표를 사용한다.
const records = new Map(); let nextToken = 1;

// 선택된 실제 오류의 논리 번호이며 알려지지 않은 실패도 정상0으로 만들지 않는다.
function socketError(error) { return SOCKET_ERRORS[error?.code] ?? 10022; }
// 실제20BYTE 주소만 받고 CString/호스트 이름을 소켓에 전달하지 않는다.
function addressInput(address) { if (!(address instanceof Uint8Array) || address.length !== 20) throw new RangeError('R TCP의 실제20BYTE 주소 필요'); return address; }
// 지정 주소의 little endian DWORD를 읽는다.
function dword(bytes, offset) { return (bytes[offset] | (bytes[offset+1]<<8) | (bytes[offset+2]<<16) | (bytes[offset+3]<<24)) >>> 0; }
// 현재 IPv4와 선택된 broadcast만 허용한다. 숫자 주소만 사용하므로 DNS를 호출하지 않는다.
function lan(bytes, broadcast = false) { return bytes[0]===127 || bytes[0]===10 || (bytes[0]===172&&bytes[1]>=16&&bytes[1]<=31) || (bytes[0]===192&&bytes[1]===168) || (bytes[0]===169&&bytes[1]===254) || (broadcast&&bytes.every((value)=>value===255)); }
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

// 실제 TCP listener/stream만 소유한다. 패킷 등록/Root 연결표/가짜 참가자는 이 장치가 만들지 않는다.
class RootSocketDevice {
    // 현재 실제 자원·비동기 시작·마지막 닫힘과 원문의 flags/error/peer 전역이다.
    #record=null; #opening=null; #lastClosing=null; #flags=0; #error=0; #peer=new Uint8Array(20);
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
    // 실제 IPv4 wildcard/backlog4 listener를 열고 listening 전에는 open bit를 쓰지 않는다.
    async listen(port) {
        this.#unused(); if(!Number.isInteger(port)||port<0||port>65535)throw new RangeError('R socket 포트 WORD 범위'); this.#flags=0x92;
        const server=net.createServer({allowHalfOpen:true,noDelay:false},(socket)=>{
            if(record.closed){socket.destroy();return;}
            const remote=addressOf(socket.remoteAddress,socket.remotePort);
            if(!remote||!lan(remote.subarray(4,8))){socket.destroy();record.accepted.push({error:10013});record.events.emit('change');return;}
            const child=new RootSocketDevice(),childRecord=makeRecord(child,'tcp',socket);child.#record=childRecord;child.#flags=this.#flags;child.#error=this.#error;child.#peer.set(remote);childRecord.connected=true;childRecord.remote=remote;childRecord.local=addressOf(socket.localAddress,socket.localPort);child.#tcp(childRecord);
            record.accepted.push({device:child});record.events.emit('change');
        });
        const record=makeRecord(this,'listener',server);this.#record=record;this.#opening=record;
        server.on('error',(error)=>{record.errorCode=socketError(error);record.events.emit('change');if(record.closed&&!record.listening)nativeClosed(record);});
        server.on('close',()=>nativeClosed(record));
        server.on('listening',()=>{record.listening=true;const bound=server.address();record.local=typeof bound==='object'&&bound?addressOf(bound.address,bound.port):null;record.events.emit('change');if(record.closed)server.close();});
        try {
            const waiting=this.#wait(record,()=>record.listening&&!record.closed);record.listenRequested=true;server.listen({host:'0.0.0.0',port,backlog:4});
            if(!await waiting||this.#record!==record){if(this.#record===record){this.#fail(record.errorCode||10022);this.close();}return false;}
            this.#flags|=0x40;return true;
        } catch(error){if(this.#record===record){this.#fail(socketError(error));this.close();}return false;}
        finally{if(this.#opening===record)this.#opening=null;}
    }
    // c/TCP/LAN을 먼저 검사한다. b는 실제 비동기 접속 시작만 반환하고 status/수신은 실제 OS 준비를 기다린다.
    async connectStream(input) {
        this.#unused();const address=addressInput(input);this.#flags=dword(address,16);this.#error=0;
        if((address[0]|(address[1]<<8))!==2||(this.#flags&0x30)!==0x10||!(this.#flags&4)||(this.#flags&2))throw new TypeError('R 송신 연결의 IPv4/client TCP 장치 범위');
        if(!lan(address.subarray(4,8))){this.#error=10013;this.close();return false;}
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
    // 실제 준비된 BYTE만 복사하고 소비한다. 0은 대기, EOF/오류는-1이며 호출자 메모리를 임의 채우지 않는다.
    receive(output) {
        const bytes=byteInput(output),ready=this.#ready(false);if(ready<=0)return ready;const record=this.#record;
        if(record.kind!=='tcp')return this.#fail(10057);if(!bytes.length||!record.bytes)return this.#fail(record.errorCode||0);
        let count=0;
        // 현재 선행 큐를 target 폭만큼만 소비하고 나머지는 같은 버퍼에 남긴다.
        while(count<bytes.length&&record.chunks.length){const chunk=record.chunks[0],size=Math.min(bytes.length-count,chunk.length);bytes.set(chunk.subarray(0,size),count);count+=size;record.bytes-=size;if(size===chunk.length)record.chunks.shift();else record.chunks[0]=chunk.subarray(size);}
        if(record.bytes<READ_LOW_WATER&&record.native.isPaused()&&!record.closed)record.native.resume();return count;
    }
    // Node write false도 이미 받아 둔 BYTE다. 그 입력은 복사해 caller의 후속 버퍼 이동과 분리하며 다음 쓰기만 drain까지0으로 대기한다.
    send(input) {
        const bytes=byteInput(input),record=this.#record;if(!this.isOpen())return this.#fail(10038);if(record.errorCode)return this.#fail(record.errorCode);if(record.kind!=='tcp'||!record.connected||record.nativeClosed||record.native.writableEnded)return this.#fail(10057);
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
}

// main 전용 생성자만 공개하며 native Socket/Server와 레지스트리 표는 내보내지 않는다.
module.exports={RootSocketDevice};
