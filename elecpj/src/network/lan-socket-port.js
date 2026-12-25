// 브라우저 MessagePort에서 고정 LAN TCP/UDP 연산만 사용한다. Node/Electron/파일 객체를 import하거나 공개하지 않는다.
// 사용: 보호 preload로 전달받은 MessagePort 하나로 생성하고 실제 listen/connect 완료 뒤 반환한 장치를 전송 owner에 준다.
import {PortUdpSocket} from './port-udp-socket.js'; // 데이터그램 경계/주소는 TCP의 선행 바이트 큐와 분리한다.
const REQUEST_LIMIT=64, READ_LIMIT=65535, WRITE_LIMIT=100000, WOULD_BLOCK=10035; // host 세션의 유한 요청/바이너리 폭과 실제 would-block 표현이다.

// 실제 복제 바이트만 허용하고 소유 복사한다. host 검증은 별도로 다시 수행한다.
function bytes(value,size=null) { if(!(value instanceof Uint8Array)||(size!==null&&value.length!==size))throw new TypeError('LAN 실제 BYTE 입력 필요');return value.slice(); }
// 원격 허용을 고른 요청에만 remote:true를 붙인다. 기본 요청의 메시지 모양은 LAN 한정 그대로다(2026-12-26 EL-RMT-01).
function remoteKey(remote) { return remote===true?{remote:true}:{}; }
// 두 실제 BYTE 접두가 같은지 확인해 미확정 write를 다른 frame의 성공으로 소비하지 않는다.
function samePrefix(current,pending) { if(current.length<pending.length)return false;for(let i=0;i<pending.length;i++)if(current[i]!==pending[i])return false;return true; } // 같은 송신 잔량의 BYTE만 순서대로 대조한다.

// 응답의 현재 소유 장치만 만들며 실제 host 완료 전 접속/송신 성공을 쓰지 않는다.
export class LanSocketPort {
    // 실제 DOM MessagePort와 현재 요청 대여·소켓 집합이다.
    #port;#pending=new Map();#next=1;#closed=false;#devices=new Set();#message;#error;
    // Node MessagePort도 DOM EventTarget를 지원하므로 같은 실제 브라우저 API로 검사한다.
    constructor(port) {
        if(!port||['addEventListener','removeEventListener','postMessage','start','close'].some((key)=>typeof port[key]!=='function'))throw new TypeError('LAN 실제 브라우저 MessagePort 필요');
        this.#port=port;this.#message=(event)=>this.#reply(event.data);this.#error=()=>this.dispose(new Error('LAN MessagePort 복제/접속 실패'));port.addEventListener('message',this.#message);port.addEventListener('messageerror',this.#error);port.start();
    }
    // MOD 입장 제한은 게임 Clock과 독립적인 같은 채널의 OS 단조 밀리초를 사용한다.
    monotonicMilliseconds() { return Math.floor(performance.now()); }
    // host의 같은 현재 연산만 요청한다. 활성 요청64/WORD ID가 소진되면 임의 재사용하지 않는다.
    #request(message) {
        if(this.#closed)return Promise.reject(new Error('LAN MessagePort가 종료됐습니다.'));if(this.#pending.size>=REQUEST_LIMIT||this.#next>0xffffffff)return Promise.reject(new RangeError('LAN 진행 요청/식별자 상한'));
        const id=this.#next++;return new Promise((resolve,reject)=>{this.#pending.set(id,{resolve,reject});try{this.#port.postMessage({id,...message});}catch(error){this.#pending.delete(id);reject(error);}});
    }
    // 현재 대여 ID와 일치한 실제 응답만 한 번 전달한다. 다른/과거 응답은 현재 요청을 덮지 않는다.
    #reply(message) {
        if(this.#closed||!message)return;if(message.event==='closed'){this.dispose(new Error(message.error??'LAN host 세션이 종료됐습니다.'));return;}if(!Number.isInteger(message.id))return;const slot=this.#pending.get(message.id);if(!slot)return;this.#pending.delete(message.id);
        if(message.ok===true)slot.resolve(message.value);else{const error=new Error(typeof message.error==='string'?message.error:'LAN host 응답 형식 오류');if(Number.isInteger(message.code))error.code=message.code;slot.reject(error);}
    }
    // 소켓이 쓰는 고정 연산 closure만 주고 MessagePort/요청 식별자를 공개하지 않는다.
    #device(state,listener=false) { if(this.#closed)throw new Error('LAN 장치 준비 전 문서가 종료됐습니다.');const device=new PortTcpSocket(state,listener,(message)=>this.#request(message),(value)=>this.#device(value),()=>this.#devices.delete(device));this.#devices.add(device);return device; }
    // 실제 bind가 끝난 현재 listener만 반환한다.
    async listen(port) { const state=await this.#request({op:'listen',port});if(this.#closed)throw new Error('LAN listen 완료 전 문서가 종료됐습니다.');return this.#device(state,true); }
    // Client의 원문 backlog31/명시 IPv4 bind만 요청하며 실제 OS bind 완료 뒤 장치를 공개한다. remote는 직접 서버 접속에서 이어진 전투가 다른 네트워크 참가자를 받을 때만 참이다(2026-12-26 EL-RMT-04).
    async listenClient(port,address,remote=false) { const state=await this.#request({op:'listenClient',port,address:bytes(address,4),...remoteKey(remote)});if(this.#closed)throw new Error('LAN Client listen 완료 전 문서가 종료됐습니다.');return this.#device(state,true); }
    // 실제 OS connect가 끝난 현재 장치만 반환하며 20BYTE 주소를 소유 복사한다. remote는 직접 서버 접속에서만 참이다(2026-12-26 EL-RMT-01).
    async connect(address,remote=false) { const state=await this.#request({op:'connect',address:bytes(address,20),...remoteKey(remote)});if(this.#closed)throw new Error('LAN connect 완료 전 문서가 종료됐습니다.');return this.#device(state); }
    // 실제 OS 비동기 connect 개시만 기다린다. 연결 완료는 현재 status로 별도 관측해 입장 제한에 OS 대기도 포함한다.
    async beginConnect(address,remote=false) { const state=await this.#request({op:'beginConnect',address:bytes(address,20),...remoteKey(remote)});if(this.#closed)throw new Error('LAN connect 개시 전 문서가 종료됐습니다.');return this.#device(state); }
    // 실제 wildcard UDP bind가 끝난 뒤 같은 문서의 데이터그램 장치 하나만 공개한다.
    async openDatagram(port) { const state=await this.#request({op:'udpOpen',port});if(this.#closed)throw new Error('LAN UDP bind 완료 전 문서가 종료됐습니다.');const device=new PortUdpSocket(state,(message)=>this.#request(message),()=>this.#devices.delete(device));this.#devices.add(device);return device; }
    // 같은 링크의 IPv4 사본/대응 오류만 받고 네트워크 함수/Node 객체는 공개하지 않는다.
    async resolveName(name) { if(typeof name!=='string')throw new TypeError('LAN 실제 이름 문자열 필요');const result=await this.#request({op:'resolveName',name});if(!Number.isInteger(result?.error)||result.error<0||!((result.address===null&&result.error!==0)||(result.address instanceof Uint8Array&&result.address.length===4&&result.error===0)))throw new TypeError('LAN 실제 이름 조회 응답 형식');return{address:result.address?.slice()??null,error:result.error}; }
    // UDP 자기 주소는 main의 실제 hostname과 로컬 인터페이스를 조회하며 Node 객체를 renderer에서 선택하지 않는다.
    async resolveLocalAddress() { const result=await this.#request({op:'localAddress'});if(!Number.isInteger(result?.error)||result.error<0||!((result.address===null&&result.error!==0)||(result.address instanceof Uint8Array&&result.address.length===4&&result.error===0)))throw new TypeError('LAN 실제 자기 주소 응답 형식');return{address:result.address?.slice()??null,error:result.error}; }
    // 문서 종료에서 pending 결과를 성공으로 바꾸지 않고 host 포트 종료/실제 자원 반납을 유발한다.
    dispose(error=new Error('LAN 문서 MessagePort가 종료됐습니다.')) {
        if(this.#closed)return;this.#closed=true;this.#port.removeEventListener('message',this.#message);this.#port.removeEventListener('messageerror',this.#error);this.#port.close();
        for(const slot of this.#pending.values())slot.reject(error); // 실제 미완료 요청마다 같은 종료 오류를 전달한다.
        this.#pending.clear();for(const device of this.#devices)device.detach(error);this.#devices.clear(); // 같은 문서의 현재 장치만 무효화한다.
    }
}

// 하나의 실제 host 소켓에 동기 partial IO와 명시한 같은 Poll의 비동기 완료 대기를 제공한다.
class PortTcpSocket {
    // 실제 opaque ID/현재 OS 관측 사본과 고정 연산 closure다.
    #id;#listener;#state;#request;#make;#release;#error=0;#failure=null;#closed=false;
    // 한 번의 실제 read/write/status/accept만 진행하며 임의 성공/무제한 바이트를 만들지 않는다.
    #input=[];#inputBytes=0;#read=null;#write=null;#status=null;#accept=null;#accepted=[];#acceptError=null;#eof=false;#closing=null;
    #readWaiting=false;#writeWaiting=false;#acceptWaiting=false; // 같은 비동기 작업의 중복/동기 혼용으로 완료 바이트나 소켓을 두 번 소비하지 않는다.
    // state는 같은 host의 완료 응답이며 renderer가 socket ID를 직접 고르지 않는다.
    constructor(state,listener,request,make,release) { this.#id=state.socket;this.#listener=listener;this.#state={...state,address:bytes(state.address,20),local:bytes(state.local,20)};this.#error=state.error;this.#request=request;this.#make=make;this.#release=release; }
    // 비동기 경계의 실제 오류는 다음 선택한 IO에서 같은 오류로 드러낸다.
    #check() { if(this.#failure)throw this.#failure; }
    // 현재 폐기/OS 실패를 정상 준비로 바꾸지 않는다.
    isOpen() { return !this.#closed&&this.#state.open; }
    // 마지막 실제 OS 응답의 오류 번호이며 성공 호출이 임의0으로 지우지 않는다.
    lastError() { this.#check();return this.#error; }
    // 같은 실제 관측 사본만 반환한다. 새 조회는 pollStatus를 명시한다.
    status() { this.#check();return this.#closed?0:this.#state.status; }
    // 실제 peer/local의 network endian20BYTE 사본만 빌린다.
    peerAddress() { return this.#state.address.slice(); }
    // wildcard/실제 포트를 자기 LAN 주소로 치환하지 않는다.
    localAddress() { return this.#state.local.slice(); }
    // 실제 host 상태를 비동기로 다시 읽고 현재 세대에만 갱신한다.
    pollStatus() {
        this.#check();if(this.#closed)return Promise.resolve(0);if(this.#status)return this.#status;
        const pending=this.#request({op:'status',socket:this.#id}).then((state)=>{if(!this.#closed){this.#state={...state,address:bytes(state.address,20),local:bytes(state.local,20)};this.#error=state.error;}return this.status();}).catch((error)=>{if(!this.#closed)this.#failure=error;throw error;}).finally(()=>{if(this.#status===pending)this.#status=null;});this.#status=pending;return pending;
    }
    // 다음 실제 host read 하나만 요청한다. 선행 큐를 게임의 receive 폭에 맞춰 나누며 OS 수신 성공을 앞당기지 않는다.
    #fetch() {
        if(this.#read||this.#closed||this.#eof||this.#inputBytes)return;
        const pending=this.#request({op:'read',socket:this.#id,size:READ_LIMIT}).then((value)=>{if(this.#closed)return;if(!Number.isInteger(value.count)||value.count< -1||value.count>READ_LIMIT||!(value.bytes instanceof Uint8Array)||value.bytes.length!==Math.max(0,value.count))throw new RangeError('LAN host 실제 read 응답 범위');this.#error=value.error;if(value.count<0)this.#eof=true;else if(value.count){this.#input.push(value.bytes.slice());this.#inputBytes+=value.count;}}).catch((error)=>{if(!this.#closed)this.#failure=error;}).finally(()=>{if(this.#read===pending)this.#read=null;});this.#read=pending;
    }
    // 이미 도착한 실제 BYTE/EOF만 소비한다. 새 OS 요청은 시작하지 않는다.
    #receiveAvailable(output) {
        this.#check();if(!(output instanceof Uint8Array)||!output.length)throw new RangeError('LAN 실제 수신 버퍼 필요');if(this.#closed){this.#error=10038;return-1;}
        let count=0;while(count<output.length&&this.#input.length){ // 실제 도착한 선행 BYTE를 각 frame의 필요한 폭만큼만 복사한다.
            const chunk=this.#input[0],size=Math.min(output.length-count,chunk.length);output.set(chunk.subarray(0,size),count);count+=size;this.#inputBytes-=size;if(size===chunk.length)this.#input.shift();else this.#input[0]=chunk.subarray(size);
        }
        if(count)return count;if(this.#eof)return-1;return 0;
    }
    // 미도착/진행 중은0이며 실제 host EOF/오류만-1이다. 기존 동기 프레임 계약을 보존한다.
    receive(output) { if(this.#readWaiting)throw new Error('LAN 수신 완료 대기 중 동기 IO 혼용');const count=this.#receiveAvailable(output);if(!count)this.#fetch();return count; }
    // 실제 host read 한 번의 응답까지만 기다린다.0 응답을 다음 요청/가짜 바이트로 대체하지 않는다.
    async receiveAsync(output) {
        if(this.#readWaiting)throw new Error('LAN 수신 완료 대기 중복');this.#readWaiting=true;
        try{const count=this.#receiveAvailable(output);if(count)return count;this.#fetch();if(this.#read)await this.#read;return this.#receiveAvailable(output);}finally{this.#readWaiting=false;}
    }
    // 첫 요청은 would-block으로 남기고 실제 host write 완료 다음 호출에서만 같은 접두의 양수 BYTE를 소비한다.
    #sendOnce(input) {
        this.#check();if(!(input instanceof Uint8Array)||!input.length)throw new RangeError('LAN 실제 송신 BYTE 필요');if(this.#closed){this.#error=10038;return-1;}
        if(this.#write){
            const writing=this.#write;if(!samePrefix(input,writing.bytes))throw new Error('LAN 진행 중 송신 잔량의 BYTE가 바뀌었습니다.');
            if(!writing.done){this.#error=WOULD_BLOCK;return 0;}this.#write=null;this.#error=writing.result.error;return writing.result.count;
        }
        const writing={bytes:input.slice(0,WRITE_LIMIT),done:false,result:null,pending:null};this.#write=writing; // pending은 실제 한 write 요청이며 완료 길이는 result만 결정한다.
        writing.pending=this.#request({op:'write',socket:this.#id,bytes:writing.bytes}).then((value)=>{if(this.#closed)return;if(!Number.isInteger(value.count)||value.count< -1||value.count>writing.bytes.length)throw new RangeError('LAN host 실제 write 응답 범위');writing.result=value;writing.done=true;}).catch((error)=>{if(!this.#closed)this.#failure=error;});this.#error=WOULD_BLOCK;return 0;
    }
    // 동기 송신은 기존 would-block/같은 접두 소비 계약을 유지한다.
    send(input) { if(this.#writeWaiting)throw new Error('LAN 송신 완료 대기 중 동기 IO 혼용');return this.#sendOnce(input); }
    // 이미 진행 중인 같은 접두 또는 새 host write 한 번만 실제 완료 길이로 소비한다.
    async sendAsync(input) {
        if(this.#writeWaiting)throw new Error('LAN 송신 완료 대기 중복');this.#writeWaiting=true;
        try{const count=this.#sendOnce(input),writing=this.#write;if(count||!writing)return count;await writing.pending;return this.#sendOnce(input);}finally{this.#writeWaiting=false;}
    }
    // 이미 수락한 장치/실제 오류만 꺼내며 비동기 요청이나 새 성공을 만들지 않는다.
    #acceptedResult() {
        if(!this.#listener||this.#closed)return{result:-1};if(this.#acceptError!==null){this.#error=this.#acceptError;this.#acceptError=null;return{result:-1};}const accepted=this.#accepted.shift();return accepted?{result:1,device:accepted}:null;
    }
    // 실제 수락 완료를 다음 Poll에만 공개한다. 아직 없는 peer는 pending 성공으로 만들지 않는다.
    #acceptOnce() {
        this.#check();const result=this.#acceptedResult();if(result)return result;
        if(!this.#accept){const pending=this.#request({op:'accept',socket:this.#id}).then((value)=>{if(!Number.isInteger(value.count)||value.count< -1||value.count>1)throw new RangeError('LAN host 실제 accept 응답 범위');if(value.count===1){const device=this.#make(value);if(this.#closed)device.close().catch((error)=>{this.#failure??=error;});else this.#accepted.push(device);}else if(!this.#closed){this.#error=value.error;if(value.count<0)this.#acceptError=value.error;}}).catch((error)=>{if(!this.#closed)this.#failure=error;}).finally(()=>{if(this.#accept===pending)this.#accept=null;});this.#accept=pending;}return{result:0};
    }
    // 동기 수락은 원래 다음 Poll 공개 계약을 유지한다.
    accept() { if(this.#acceptWaiting)throw new Error('LAN 수락 완료 대기 중 동기 IO 혼용');return this.#acceptOnce(); }
    // 실제 host accept 응답 하나를 같은 호출에서 소비한다. 준비0이면 새 accept를 반복하지 않는다.
    async acceptAsync() {
        if(this.#acceptWaiting)throw new Error('LAN 수락 완료 대기 중복');this.#acceptWaiting=true;
        try{const result=this.#acceptOnce();if(result.result)return result;if(this.#accept)await this.#accept;this.#check();return this.#acceptedResult()??{result:0};}finally{this.#acceptWaiting=false;}
    }
    // 현재 wire가 아직 소비하지 않은 host write 요청/완료가 있는지 보며 수신 분배와 buffered 재초기화의 순서를 지킨다.
    hasPendingWrite() { this.#check();return this.#write!==null; }
    // 실제 close를 host에 요청한다. 정상 ack는 논리 소유권 반납이며 최종 OS close 대기는 main 세션 반납이 맡는다.
    close() {
        if(this.#closing)return this.#closing;if(this.#closed)return Promise.resolve();this.#closed=true;this.#input=[];this.#inputBytes=0;this.#write=null;const children=this.#accepted.map((device)=>device.close());this.#accepted=[];
        this.#closing=Promise.all([...children,this.#request({op:'close',socket:this.#id})]).then(()=>{this.#release();});return this.#closing;
    }
    // 전체 문서 반납은 새 IO를 거부하고 마지막 실제 실패 원인을 보존한다.
    detach(error) { this.#failure??=error;this.#closed=true;this.#input=[];this.#inputBytes=0;this.#write=null; }
}
