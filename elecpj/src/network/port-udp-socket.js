// 보호 MessagePort의 실제 UDP 완료를 브라우저의 폴링 장치로 맞춘다. Node/OS 객체는 받지 않는다.
const CAPACITY=4096; // Client recvfrom의 물리 상한이며 데이터그램끼리 합치지 않는다.
const WRITE_CAPACITY=65535; // CPP의 송신 선언WORD이며 수신 버퍼 크기로 송신을 제한하지 않는다.
// 실제 바이트 폭을 확인하고 호출자의 후속 변경과 소유권을 분리한다.
function copy(value,size=null) { if(!(value instanceof Uint8Array)||(size!==null&&value.length!==size))throw new TypeError('UDP 실제 BYTE 입력 필요');return value.slice(); }

// 같은 host 소켓 하나를 소유한다. 생성은 실제 udpOpen 완료 응답 뒤에만 한다.
export class PortUdpSocket {
    // 문서별 opaque ID·현재 관측·고정 요청/반납 closure이며 Node 핸들은 없다.
    #id;#state;#request;#release;#error;#failure=null;#closed=false;#closing=null;
    // 미완료 read 하나와 완료된 데이터그램 하나만 보관하며 후속 패킷을 앞당겨 소비하지 않는다.
    #reading=null;#received=null;
    // 같은 host의 완료된 실제 소켓 정보와 전용 고정 연산만 빌린다.
    constructor(state,request,release) { if(!Number.isSafeInteger(state?.socket)||state.socket<1||typeof request!=='function'||typeof release!=='function')throw new TypeError('UDP 실제 완료 장치 필요');this.#id=state.socket;this.#state={...state,local:copy(state.local,20)};this.#error=state.error;this.#request=request;this.#release=release; }
    // 실제 비동기 host 실패를 다음 선택된 호출에서 그대로 드러낸다.
    #check() { if(this.#failure)throw this.#failure; }
    // 논리 반납과 실제 open 관측을 함께 확인한다.
    isOpen() { return !this.#closed&&this.#state.open; }
    // 원문 UDP 준비 조회는 항상0이며 소켓 존재와 구별한다.
    status() { this.#check();return 0; }
    // 성공 호출이 이전 OS 실패 코드를 지우지 않는다.
    lastError() { this.#check();return this.#error; }
    // 실제 wildcard bind 주소/배정 포트를 사본으로 돌려준다.
    localAddress() { return this.#state.local.slice(); }
    // 미도착도 실제 응답 뒤에만 확정하며 문서 종료의 늦은 응답은 저장하지 않는다.
    #fetch(size) {
        if(this.#reading||this.#received||this.#closed)return;
        const pending=this.#request({op:'udpRead',socket:this.#id,size}).then((value)=>{
            if(this.#closed)return;
            if(!Number.isInteger(value?.count)||value.count< -1||value.count>size||!Number.isInteger(value.error)||!(value.bytes instanceof Uint8Array)||value.bytes.length>size||value.bytes.length!==(value.count>0?value.count:value.count<0&&value.error===10040?size:0)||(value.source!==null&&(!(value.source instanceof Uint8Array)||value.source.length!==20)))throw new RangeError('UDP host 실제 수신 응답 범위');
            this.#received={count:value.count,error:value.error,bytes:value.bytes.slice(),source:value.source?.slice()??null};
        }).catch((error)=>{if(!this.#closed)this.#failure=error;}).finally(()=>{if(this.#reading===pending)this.#reading=null;});this.#reading=pending;
    }
    // 실제 완료 패킷 하나만 복사한다. 미도착0은 입력/송신자 버퍼를 바꾸지 않는다.
    receiveDatagram(output,source) {
        this.#check();if(!(output instanceof Uint8Array)||!output.length||output.length>CAPACITY||!(source instanceof Uint8Array)||source.length!==20)throw new RangeError('UDP 실제 수신 버퍼/주소 범위');if(this.#closed){this.#error=10038;return-1;}
        const packet=this.#received;if(!packet){this.#fetch(output.length);return 0;}
        if(packet.bytes.length>output.length)throw new RangeError('UDP 완료 뒤 수신 버퍼가 작아졌습니다.');this.#received=null;this.#error=packet.error;output.set(packet.bytes);if(packet.source)source.set(packet.source);return packet.count;
    }
    // 실제 OS 송신 callback 결과만 반환하고 요청의 바이트/목적지를 소유 복사한다.
    async #send(input,destination) {
        this.#check();if(!(input instanceof Uint8Array)||input.length>WRITE_CAPACITY)throw new RangeError('UDP 실제 송신 물리 범위');if(this.#closed){this.#error=10038;return-1;}
        const length=input.length,value=await this.#request({op:destination===null?'udpWrite':'udpSendTo',socket:this.#id,bytes:input.slice(),...(destination===null?{}:{address:copy(destination,20)})});
        if(!Number.isInteger(value?.count)||value.count< -1||value.count>length||!Number.isInteger(value.error))throw new RangeError('UDP host 실제 송신 응답 범위');if(!this.#closed)this.#error=value.error;return value.count;
    }
    // 원문 연결 없는 send의 실제 실패도 같은 host 연산을 통해 관측한다.
    send(input) { return this.#send(input,null); }
    // LAN 목적지/브로드캐스트 허용 여부는 host가 별도로 다시 검증한다.
    sendTo(input,address) { return this.#send(input,address); }
    // 같은 소켓의 논리 close 완료만 기다리고 최종 OS 반납은 main 문서 owner가 책임진다.
    close() { if(this.#closing)return this.#closing;if(this.#closed)return Promise.resolve();this.#closed=true;this.#received=null;this.#closing=this.#request({op:'close',socket:this.#id}).then(()=>this.#release());return this.#closing; }
    // 문서 종료는 미완료 read를 성공으로 바꾸지 않고 같은 실패 원인을 보존한다.
    detach(error) { this.#failure??=error;this.#closed=true;this.#received=null; }
}
