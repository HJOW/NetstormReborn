// CPP ClientPacketRecord의 요청 DWORD·enabled/FILE 상태와 현재 프레임 기록을 보호 host에 연결한다.
// 사용: new ClientPacketRecord(같은FrameTime,host.packetRecord). 생성은 IPC/파일/난수를 실행하지 않는다.
export class ClientPacketRecord {
    #frame;#host;#id=null;#enabled=0;#file=false; // 같은 프레임과 자기 사용자 파일 세대만 보유한다.
    #requested=0; // 기록 요청은 실제 열림/활성 비트와 독립이며 close가 지우지 않는다.
    // 실제 파일 API/프레임 물리를 검사하되 UUID/파일 생성은 첫 open까지 지연한다.
    constructor(frame,host) { if(!frame||typeof frame!=='object'||['open','write','close'].some((name)=>typeof host?.[name]!=='function'))throw new TypeError('Client 기록의 실제 프레임/파일 장치 누락');this.#frame=frame;this.#host=host; }
    // 요청의 같은 DWORD를 읽고 쓰며 FILE 열림과 동기화하지 않는다.
    get requested() { return this.#requested; }
    // 기록 요청 값을 부호 없는 32비트로 저장한다.
    set requested(value) { this.#requested=value>>>0; }
    // 원문은 먼저 이전 FILE을 닫고 enabled1을 쓴 뒤 파일명/열기 실패를 관측한다.
    open(name) { this.close();this.#enabled=1;if(typeof name!=='string')throw new TypeError('Client 기록 파일명 문자열 필요');this.#id??=globalThis.crypto.randomUUID();this.#file=Boolean(this.#host.open(this.#id,name)); }
    // 실제 연결 주소/송신자는 disabled에서도 먼저 읽고 본문/프레임/IPC는 활성 분기에서만 요구한다.
    write(outgoing,connection,packet,_length) {
        const bytes=connection.address;if(!(bytes instanceof Uint8Array)||bytes.length<8)throw new RangeError('Client 기록의 실제 주소 물리 부족');const address=(bytes[4]|bytes[5]<<8|bytes[6]<<16|bytes[7]<<24)>>>0,sender=connection.sender|0;if(!this.#enabled)return;if(!this.#file)throw new Error('Client 기록 enabled1의 원문 NULL FILE 쓰기 거부');
        this.#host.write(this.#id,{outgoing:Boolean(outgoing),wall:this.#frame.wall,number:this.#frame.number>>>0,address,sender,packet}); // 동기 IPC가 앱 프레임을 멈추므로 같은 호출의 wall/number와 현재 본문을 한 번 전송한다.
    }
    // enabled0→실제 자기 FILE 닫기→FILE0 순서이며 실패 반환값은 원문처럼 요청/상태를 롤백하지 않는다.
    close() { this.#enabled=0;if(this.#id!==null){try{this.#host.close(this.#id);}finally{this.#file=false;}} }
    // 파일 자체를 노출하지 않고 실제 두 비트를 진단한다.
    state() { return{enabled:this.#enabled,file:this.#file}; }
}
