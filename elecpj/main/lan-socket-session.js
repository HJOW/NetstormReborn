// 렌더러 전용 MessagePort의 고정 TCP/UDP 연산만 실제 Node 소켓에 연결한다. Node 객체/경로/임의 실행은 넘기지 않는다.
// 사용: 검증된 최상위 문서에만 넘긴 MessagePortMain으로 생성하고 문서/앱 반납에서 dispose 완료를 기다린다.
'use strict';
const {RootSocketDevice,peerAddressAllowed}=require('./root-socket-device.js'); // 같은 실제 LAN TCP/UDP·부분 IO/최종 OS 닫힘 구현이다.
const {resolveLanIpv4Name}=require('./lan-name-resolver.js'); // 링크 로컬 이름 조회는 현재 문서의 고정 연산에서만 실행한다.
const {hostname}=require('node:os'); // UDP LocalAddress는 renderer가 준 이름이 아니라 실제 자기 hostname을 사용한다.
// 원문의 정상22+pending31과 listener를 수용하되 악성 요청의 무한 자원 생성을 막는다.
const SOCKET_LIMIT=64, REQUEST_LIMIT=64, BYTE_LIMIT=100000, READ_LIMIT=65535;
const DATAGRAM_LIMIT=4096,DATAGRAM_WRITE_LIMIT=65535; // UDP 수신 물리4096과 송신 선언WORD를 구별한다. 큰 실제 UDP 송신 실패는 OS가 결정한다.
// 실제 고정 메시지 키만 받는다. prototype/클래스/여분 필드는 Node 인자로 전달하지 않는다.
function shape(value,keys) { return value&&typeof value==='object'&&!Array.isArray(value)&&Object.getPrototypeOf(value)===Object.prototype&&Object.keys(value).length===keys.length&&keys.every((key)=>Object.hasOwn(value,key)); }
// TCP 게임 포트/UDP 목적지 포트는 유효 WORD 비영 범위다. UDP bind만 별도로0을 허용한다.
function portNumber(value) { if(!Number.isInteger(value)||value<1||value>65535)throw new RangeError('LAN 포트는 1~65535 정수여야 합니다.');return value; }
// Client bind의 실제 네 BYTE만 허용하고 wildcard 또는 LAN IPv4를 정규 문자열로 만든다.
function bindAddress(bytes) { if(!(bytes instanceof Uint8Array)||bytes.length!==4)throw new RangeError('LAN bind IPv4 네 BYTE 필요');const[a,b]=bytes;if(!bytes.every((value)=>value===0)&&!(a===127||a===10||(a===172&&b>=16&&b<=31)||(a===192&&b===168)||(a===169&&b===254)))throw new RangeError('LAN bind는 wildcard/사설/link-local IPv4여야 합니다.');return Array.from(bytes).join('.'); }
// 연산의 정확한 키를 검사하되 직접 서버 접속이 고른 remote:true 하나만 선택적으로 받는다. 사용: tcpShape(value,[...base,'address']). 생략하면 기존 LAN 한정이다(2026-12-26 EL-RMT-01).
function tcpShape(value,keys) { return shape(value,keys)||(shape(value,[...keys,'remote'])&&value.remote===true); }
// 20BYTE network 주소의 현재 LAN 범위, remote면 공인 유니캐스트까지만 허용한다. DNS/legacy protocol은 선택하지 않는다.
function tcpAddress(bytes,remote=false) {
    if(!(bytes instanceof Uint8Array)||bytes.length!==20||(bytes[0]|(bytes[1]<<8))!==2)throw new RangeError('LAN TCP 실제20BYTE AF_INET 주소 필요');
    const view=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength),protocol=view.getUint32(16,true);
    if(!(protocol&0x10)||(protocol&0x628)||!peerAddressAllowed(bytes,remote))throw new RangeError(remote?'TCP 주소는 유니캐스트 IPv4여야 합니다.':'LAN TCP 주소는 loopback/사설/link-local IPv4여야 합니다.');
    portNumber((bytes[2]<<8)|bytes[3]);return bytes.slice();
}
// UDP 목적지는 LAN IPv4 또는 명시 전역 브로드캐스트만 받으며 recvfrom의 protocol0도 보존한다.
function udpAddress(bytes) {
    if(!(bytes instanceof Uint8Array)||bytes.length!==20||(bytes[0]|(bytes[1]<<8))!==2)throw new RangeError('LAN UDP 실제20BYTE AF_INET 주소 필요');
    const protocol=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(16,true),broadcast=bytes.subarray(4,8).every((value)=>value===255);
    if(protocol!==0&&protocol!==0x20)throw new RangeError('LAN UDP 프로토콜 범위');if(!broadcast)bindAddress(bytes.subarray(4,8));if(bytes.subarray(4,8).every((value)=>value===0))throw new RangeError('LAN UDP wildcard 목적지 금지');portNumber((bytes[2]<<8)|bytes[3]);return bytes.slice();
}
// 선택한 op의 정확한 메시지와 실제 바이너리 폭을 OS 생성 전에 검증한다.
function request(value) {
    if(!value||!Number.isInteger(value.id)||value.id<1||value.id>0xffffffff)throw new RangeError('LAN 요청 식별자 범위');
    const base=['id','op'];if(value.op==='udpOpen'){if(!shape(value,[...base,'port'])||!Number.isInteger(value.port)||value.port<0||value.port>65535)throw new RangeError('LAN UDP bind 포트 WORD 범위');}
    else if(value.op==='udpRead'){if(!shape(value,[...base,'socket','size'])||!Number.isInteger(value.size)||value.size<1||value.size>DATAGRAM_LIMIT)throw new RangeError('LAN UDP 수신 물리 범위');}
    else if(value.op==='udpWrite'||value.op==='udpSendTo'){if(!shape(value,[...base,'socket','bytes',...(value.op==='udpSendTo'?['address']:[])])||!(value.bytes instanceof Uint8Array)||value.bytes.length>DATAGRAM_WRITE_LIMIT)throw new RangeError('LAN UDP 송신 물리 범위');if(value.op==='udpSendTo')udpAddress(value.address);}
    else if(value.op==='listen'){if(!shape(value,[...base,'port']))throw new TypeError('LAN listen 메시지 형식');portNumber(value.port);}
    else if(value.op==='listenClient'){if(!tcpShape(value,[...base,'port','address']))throw new TypeError('LAN Client listen 메시지 형식');portNumber(value.port);bindAddress(value.address);}
    else if(value.op==='resolveName'){if(!shape(value,[...base,'name'])||typeof value.name!=='string')throw new TypeError('LAN 이름 조회 메시지 형식');}
    else if(value.op==='localAddress'){if(!shape(value,base))throw new TypeError('LAN 자기 주소 메시지 형식');}
    else if(value.op==='connect'||value.op==='beginConnect'){if(!tcpShape(value,[...base,'address']))throw new TypeError('LAN connect 메시지 형식');tcpAddress(value.address,value.remote===true);}
    else if(['accept','status','close'].includes(value.op)){if(!shape(value,[...base,'socket']))throw new TypeError('LAN 현재 소켓 메시지 형식');}
    else if(value.op==='read'){if(!shape(value,[...base,'socket','size'])||!Number.isInteger(value.size)||value.size<1||value.size>READ_LIMIT)throw new RangeError('LAN 수신 크기/메시지 범위');}
    else if(value.op==='write'){if(!shape(value,[...base,'socket','bytes'])||!(value.bytes instanceof Uint8Array)||!value.bytes.length||value.bytes.length>BYTE_LIMIT)throw new RangeError('LAN 송신 BYTE/메시지 범위');}
    else throw new RangeError('LAN 고정 TCP/UDP 연산만 허용합니다.');
    if(Object.hasOwn(value,'socket')&&(!Number.isSafeInteger(value.socket)||value.socket<1))throw new RangeError('LAN 현재 소켓 식별자 범위');return value;
}

// 하나의 최상위 renderer 문서만 실제 소켓을 소유한다. 다른 문서/세션의 숫자 ID를 공유하지 않는다.
class LanSocketSession {
    // 실제 포트/소켓과 조회 취소·완료 및 준비/닫힘 중 자원·중복 요청을 별도로 소유한다.
    #port;#resolver;#nameAbort=new AbortController();#nameRequests=new Set();#sockets=new Map();#datagrams=new Set();#opening=new Set();#closing=new Set();#requests=new Set();#next=1;#disposed=false;#completion=null;#onMessage;#onClose;
    // 생성은 MessagePort 수신만 등록하고 OS 소켓은 만들지 않는다.
    constructor(port,{resolveName=resolveLanIpv4Name}={}) {
        if(typeof resolveName!=='function')throw new TypeError('LAN 링크 이름 장치 필요');this.#resolver=resolveName;
        if(!port||['on','off','start','postMessage','close'].some((key)=>typeof port[key]!=='function'))throw new TypeError('LAN 실제 MessagePort 장치 필요');
        this.#port=port;this.#onMessage=(event)=>{void this.#message(event?.data);};this.#onClose=()=>{void this.dispose();};port.on('message',this.#onMessage);port.on('close',this.#onClose);port.start();
    }
    // 자기 문서 안의 현재 실제 Node만 고르고 공개되지 않은/반납된 ID는 거부한다.
    #socket(id) { const socket=this.#sockets.get(id);if(!socket)throw new RangeError('LAN 현재 세션의 소켓이 아닙니다.');return socket; }
    // 내부 fd/객체 없이 실제 현재 조회 결과와 소유 바이트 사본만 공개한다.
    #state(socket) { return{open:socket.isOpen(),status:socket.status(),error:socket.lastError(),address:socket.peerAddress(),local:socket.localAddress()}; }
    // 최대64개 실제 자원/준비 요청 안에서만 새 opaque ID를 발급한다.
    #publish(socket) { if(this.#disposed){this.#close(socket);throw new Error('LAN 문서가 이미 종료됐습니다.');}if(this.#sockets.size>=SOCKET_LIMIT||this.#next>Number.MAX_SAFE_INTEGER){this.#close(socket);throw new RangeError('LAN 소켓 수/식별자 상한');}const id=this.#next++;this.#sockets.set(id,socket);return{socket:id,...this.#state(socket)}; }
    // 실제 Node close를 즉시 요청하고 최종 OS 반납 Promise만 대여한다. listener 자식의 수명을 기다리며 IPC를 막지 않는다.
    #close(socket) { socket.close();const pending=socket.waitClosed();this.#closing.add(pending);pending.finally(()=>this.#closing.delete(pending)); }
    // bind/connect 동안의 취소도 이미 만든 같은 실제 장치를 닫는다.
    async #open(message) {
        if(this.#sockets.size+this.#opening.size>=SOCKET_LIMIT)throw new RangeError('LAN 소켓 수 상한');const socket=new RootSocketDevice();socket.allowRemotePeers(message.remote===true);this.#opening.add(socket); // 직접 서버 접속의 TCP만 원격 상대를 허용한다. UDP·일반 listen에는 remote 키가 없다.
        try{let endpoint;if(message.op==='connect'||message.op==='beginConnect'){endpoint=tcpAddress(message.address,message.remote===true);endpoint.fill(0,16);endpoint[16]=message.op==='beginConnect'?0x15:0x14;} // 명시 beginConnect만 실제 비동기 OS 개시를 선택한다. caller의 임의 플래그는 실행하지 않는다.
            const success=await(message.op==='udpOpen'?socket.openDatagram(message.port,true):message.op==='listen'?socket.listen(message.port):message.op==='listenClient'?socket.listen(message.port,bindAddress(message.address),31):socket.connectStream(endpoint));if(this.#disposed)throw new Error('LAN 문서가 준비 중 종료됐습니다.');if(!success){const error=new Error('LAN '+message.op+' 실패 (Winsock '+socket.lastError()+')');error.code=socket.lastError();throw error;}const state=this.#publish(socket);if(message.op==='udpOpen')this.#datagrams.add(state.socket);return state;}
        catch(error){this.#close(socket);throw error;}finally{this.#opening.delete(socket);}
    }
    // 현재 문서의 취소 신호와 실제 이름 소켓 완료를 같은 반납 수명에 묶는다.
    #resolve(name) { const pending=Promise.resolve().then(()=>this.#resolver(name,{signal:this.#nameAbort.signal}));this.#nameRequests.add(pending);const done=()=>this.#nameRequests.delete(pending);pending.then(done,done);return pending; }
    // 실제 완료/실패만 응답하며 같은 request ID의 중첩과 무한 진행 요청은 포트 수명을 닫는다.
    async #message(value) {
        if(this.#disposed)return;let message;
        try{message=request(value);}catch(error){this.#reply(value?.id,{ok:false,error:error.message});return;}
        if(this.#requests.has(message.id)||this.#requests.size>=REQUEST_LIMIT){void this.dispose();return;}this.#requests.add(message.id);
        try{
            let result;if(message.op==='resolveName')result=await this.#resolve(message.name);
            else if(message.op==='localAddress')result=await this.#resolve(hostname());
            else if(message.op==='udpOpen'||message.op==='listen'||message.op==='listenClient'||message.op==='connect'||message.op==='beginConnect')result=await this.#open(message);
            else{const socket=this.#socket(message.socket);
                if(message.op!=='status'&&message.op!=='close'&&message.op.startsWith('udp')!==this.#datagrams.has(message.socket))throw new TypeError('LAN TCP/UDP 소켓 종류가 연산과 다릅니다.');
                if(message.op==='status')result=this.#state(socket);
                else if(message.op==='close'){this.#sockets.delete(message.socket);this.#datagrams.delete(message.socket);this.#close(socket);result={closed:true};}
                else if(message.op==='udpRead'){const bytes=new Uint8Array(message.size),source=new Uint8Array(20),count=socket.receiveDatagram(bytes,source,true),error=socket.lastError();result={count,error,bytes:count>0?bytes.slice(0,count):count<0&&error===10040?bytes:new Uint8Array(0),source:source[0]===2?source:null};} // WSAEMSGSIZE에서도 CPP Client처럼 덮인 접두와 실제 송신자를 종료 통지에 사용한다.
                else if(message.op==='udpSendTo'||message.op==='udpWrite'){const count=message.op==='udpSendTo'?await socket.sendTo(message.bytes,udpAddress(message.address)):socket.send(message.bytes,10057);result={count,error:socket.lastError()};}
                else if(message.op==='accept'){if(this.#sockets.size+this.#opening.size>=SOCKET_LIMIT)throw new RangeError('LAN 소켓 수 상한');const accepted=socket.accept();result=accepted.result===1?{count:1,...this.#publish(accepted.device)}:{count:accepted.result,error:socket.lastError()};}
                else if(message.op==='read'){const bytes=new Uint8Array(message.size),count=socket.receive(bytes);result={count,error:socket.lastError(),bytes:count>0?bytes.slice(0,count):new Uint8Array(0)};}
                else if(message.op==='write'){const count=socket.send(message.bytes);result={count,error:socket.lastError()};}
            }
            this.#reply(message.id,{ok:true,value:result});
        }catch(error){this.#reply(message.id,{ok:false,error:error.message,...(Number.isInteger(error.code)?{code:error.code}:{})});}finally{this.#requests.delete(message.id);}
    }
    // 이미 닫힌 상대에 비밀/오류를 보내려 재진입하지 않는다. 응답 전용 request ID만 복사한다.
    #reply(id,result) { if(this.#disposed)return;try{this.#port.postMessage({id:Number.isInteger(id)?id:0,...result});}catch{void this.dispose();} }
    // 문서/앱 반납은 준비 중 소켓까지 닫고 실제 OS 종료 전체를 기다린다. 다른 세션 소켓은 건드리지 않는다.
    dispose() {
        if(this.#completion)return this.#completion;this.#disposed=true;this.#nameAbort.abort();
        // 브라우저 MessagePort의 원격 close 사건에 기대지 않고 살아 있는 같은 문서 상대에게 종료를 먼저 알린다.
        try{this.#port.postMessage({event:'closed',error:'LAN 문서 소켓 세션이 종료됐습니다.'});}catch{ /* 이미 끊긴 상대에는 전달할 수 없으며 아래 실제 OS 반납은 계속한다. */ }this.#port.off('message',this.#onMessage);this.#port.off('close',this.#onClose);this.#port.close();
        for(const socket of this.#opening)this.#close(socket); // 현재 준비 중 OS 장치도 같은 수명에서 취소한다.
        for(const socket of this.#sockets.values())this.#close(socket); // 자기 문서가 발급한 실제 자원만 반납한다.
        this.#sockets.clear();this.#datagrams.clear();this.#completion=(async()=>{/* 실제 소켓과 이름 조회가 모두 반납될 때까지 기다린다. */while(this.#closing.size||this.#nameRequests.size){await Promise.all([...this.#closing]);await Promise.allSettled([...this.#nameRequests]);}})();return this.#completion;
    }
}
module.exports={LanSocketSession}; // 검증된 main IPC가 연결하기 전에는 renderer에서 import하지 않는다.
