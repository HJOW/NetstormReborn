// LocalTcpTransport.cpp의 부분 프레임/집합/송신 잔량만 보유한다. 실제 연결표/observer/수명은 호출자가 소유한다.
// 사용: 같은 노드의 IO와 현재 활성 여부·실제 실패/기록 장치를 주고 receive/send/finalize/drain을 원문 순서로 호출한다.
import {assertDeliveryOwner} from './delivery-owner.js'; // await 전후 실제 같은 노드/Client의 동기 소유자 검사를 사용한다.
const HEADER=4, WIRE_LIMIT=65535, WRITE_BACKLOG=100000, WOULD_BLOCK=10035, MESSAGE_SIZE=10040, CONNECTION_RESET=10054; // 원문 WORD 프레임/송신 상한과 실제 Winsock 오류 폭이다.

// 실제 선언 WORD만 읽으며 물리 헤더보다 짧은 입력은 거부한다.
function length(bytes) { if(!(bytes instanceof Uint8Array)||bytes.length<HEADER)throw new RangeError('LAN TCP 실제 헤더 부족');return bytes[2]|(bytes[3]<<8); }
// 두 소유 바이트를 순서대로 복사하며 외부 패킷 버퍼를 보관하지 않는다.
function append(first,second) { const result=new Uint8Array(first.length+second.length);result.set(first);result.set(second,first.length);return result; }

// 단일/직접 집합 안의 폐기된 검증 패킷은 observer/기록/실제 wire 전에 제외한다. 중첩 집합은 명시 오류다.
export function retiredTcpFrame(packet) {
    length(packet);if(packet[1]===0x7f||packet[1]===0x80)return true;if(packet[1]!==4)return false;
    const total=length(packet);if(total<HEADER||total>packet.length)throw new RangeError('LAN TCP 집합 선언 길이 범위');
    for(let at=HEADER;at<total;){ // 원문의 한 단계 집합에서만 실제 내부 경계를 순서대로 읽는다.
        if(total-at<HEADER)throw new RangeError('LAN TCP 내부 헤더 부족');const size=length(packet.subarray(at));
        if(size<HEADER||size>total-at)throw new RangeError('LAN TCP 내부 길이 오류');
        if(packet[at+1]===0x7f||packet[at+1]===0x80)return true;if(packet[at+1]===4)throw new Error('LAN TCP 중첩 집합 송신 미복원');at+=size;
    }
    return false;
}

// 한 물리 TCP 노드의 입력/확정 wire/미확정 payload를 보존한다. 생성은 IO/시계/콜백을 실행하지 않는다.
export class TcpWireBuffer {
    // 부분 수신과 송신 접두/집합은 서로 독립이며 callback 중에도 같은 객체가 유지된다.
    #input=new Uint8Array(0);#wire=new Uint8Array(0);#aggregate=new Uint8Array(0);#sent=0;
    #receiving=null;#draining=null; // 같은 방향의 작업 토큰으로 중복 소비/버퍼 교체를 막고 실패 콜백 재진입의 새 작업을 보존한다.
    // 실제 IO·현재 수명/접속·입장 준비 관문과 선택한 원문 실패/송신 기록 효과를 빌린다.
    #io;#active;#ready;#failed;#record;
    // IO의 0은 would-block/미도착, receive -1은 실제 EOF/오류, send -1은 실제 오류다.
    constructor({io,active,ready,failed,record}) {
        for(const key of ['receive','send','lastError'])if(typeof io?.[key]!=='function')throw new TypeError('TCP wire 실제 IO 누락: '+key); // 선택할 OS 입구만 요구한다.
        if(typeof active!=='function'||typeof ready!=='function'||typeof failed!=='function'||(record!==undefined&&typeof record!=='function'))throw new TypeError('TCP wire 실제 현재 수명/실패 장치 누락');
        this.#io=io;this.#active=active;this.#ready=ready;this.#failed=failed;this.#record=record;
    }
    // 한 완성 frame만 돌려주고 실제 partial/미도착은 null이다. 등록/observer/지연은 상위 전송이 실행한다.
    receive() {
        if(this.#receiving)throw new Error('TCP 수신 완료 대기 중 동기 IO 혼용');
        if(!this.#active()||!this.#ready())return null;
        for(;;){ // 원문처럼 헤더와 선언 body를 나누어 읽고 다음 frame의 BYTE를 앞당겨 소비하지 않는다.
            const required=this.#input.length<HEADER?HEADER:length(this.#input);
            if(required<HEADER||required>WIRE_LIMIT){this.#failed(MESSAGE_SIZE);return null;}
            if(this.#input.length<required){
                const missing=new Uint8Array(required-this.#input.length),count=this.#io.receive(missing);
                if(!Number.isInteger(count)||count>missing.length||count< -1)throw new RangeError('TCP 실제 수신 반환 범위');
                if(count<0){this.#failed(this.#io.lastError());return null;}if(!count)return null;
                this.#input=append(this.#input,missing.subarray(0,count));if(this.#input.length<required)return null;if(required===HEADER)continue;
            }
            const frame=this.#input;this.#input=new Uint8Array(0);return frame;
        }
    }
    // 수신 장벽이 보관한 완성 frame을 같은 입력으로 되돌린다. 다음 receive가 IO 없이 같은 frame을 다시 돌려준다(cpppj CP1563, 2026-12-24 WB E3009).
    restore(frame) { if(!(frame instanceof Uint8Array)||this.#input.length)throw new Error('TCP 수신 장벽 복원은 빈 입력에 완성 frame만 허용');this.#input=frame; }
    // 헤더/선언 body의 실제 응답을 같은 호출에서 기다리되 부분/준비0은 원래 입력 접두로 남긴다.
    async receiveAsync(assertCurrent) {
        assertDeliveryOwner(assertCurrent);if(this.#receiving)throw new Error('TCP 수신 완료 대기 중복');if(!this.#active()||!this.#ready())return null;
        const operation={};this.#receiving=operation; // 자기 finally는 같은 작업의 관문만 반납한다.
        try{for(;;){ // 원래 헤더/본문 순서를 보존하며 실제 양수 길이만 같은 입력에 복사한다.
            assertDeliveryOwner(assertCurrent);if(!this.#active()||!this.#ready())return null;
            const required=this.#input.length<HEADER?HEADER:length(this.#input);
            if(required<HEADER||required>WIRE_LIMIT){this.#receiving=null;this.#failed(MESSAGE_SIZE);return null;}
            if(this.#input.length<required){
                if(typeof this.#io.receiveAsync!=='function')throw new TypeError('TCP 실제 비동기 수신 장치 누락'); // 이미 완성된 접두에는 새 OS 장치를 요구하지 않는다.
                const missing=new Uint8Array(required-this.#input.length),count=await this.#io.receiveAsync(missing);assertDeliveryOwner(assertCurrent);if(!this.#active())return null;
                if(!Number.isInteger(count)||count>missing.length||count< -1)throw new RangeError('TCP 실제 비동기 수신 반환 범위');
                if(count<0){const error=this.#io.lastError();this.#receiving=null;this.#failed(error);return null;}if(!count)return null;
                this.#input=append(this.#input,missing.subarray(0,count));if(!this.#ready()||this.#input.length<required)return null;if(required===HEADER)continue;
            }
            const frame=this.#input;this.#input=new Uint8Array(0);return frame;
        }}finally{if(this.#receiving===operation)this.#receiving=null;}
    }
    // observer와 현재 연결 관문을 마친 선언 패킷만 복사한다. 기록은 실제 복사/직접 쓰기 뒤 한 번이다.
    send(packet,buffered=false) {
        if(this.#draining)throw new Error('TCP 송신 완료 대기 중 송신 버퍼 변경');
        if(!this.#active())return false;const size=length(packet);if(retiredTcpFrame(packet))return false;
        if(size<HEADER||size>packet.length)throw new RangeError('LAN TCP 송신 선언 길이 범위');const bytes=packet.subarray(0,size);
        if(buffered){
            if(packet[1]===4)throw new Error('LAN TCP buffered 안의 직접 집합 송신 미복원');
            if(this.#aggregate.length+size+HEADER>WIRE_LIMIT){this.finalize();this.drain();if(!this.#active())return false;}
            if(size+HEADER>WIRE_LIMIT){this.#failed(MESSAGE_SIZE);return false;}this.#aggregate=append(this.#aggregate,bytes);
        }else{
            this.#compact();if(this.#wire.length+size>WRITE_BACKLOG){this.#failed(MESSAGE_SIZE);return false;}
            this.#wire=append(this.#wire,bytes);this.drain();if(!this.#active())return false;
        }
        if(this.#record)this.#record(bytes,size);return this.#active();
    }
    // 현재 미확정 payload 앞에 ff/4/WORD를 한 번 붙인다. 실패하면 이미 존재하는 버퍼를 임의 지우지 않는다.
    finalize() {
        if(this.#draining)throw new Error('TCP 송신 완료 대기 중 집합 확정');
        if(!this.#aggregate.length)return;this.#compact();const size=this.#aggregate.length+HEADER;
        if(size>WIRE_LIMIT||this.#wire.length+size>WRITE_BACKLOG){this.#failed(MESSAGE_SIZE);return;}
        const frame=new Uint8Array(size);frame.set([0xff,4,size&255,size>>>8]);frame.set(this.#aggregate,HEADER);
        this.#wire=append(this.#wire,frame);this.#aggregate=new Uint8Array(0);
    }
    // OS가 실제 받아 둔 양수 BYTE만 소비한다. would-block은 같은 잔량을 다음 호출까지 보존한다.
    drain() {
        if(this.#draining)throw new Error('TCP 송신 완료 대기 중 동기 IO 혼용');
        if(!this.#active()||!this.#ready())return;
        while(this.#sent<this.#wire.length){ // 같은 노드의 현재 확정 바이트를 실제 장치가 받는 만큼만 전진한다.
            const count=this.#io.send(this.#wire.subarray(this.#sent));
            if(!Number.isInteger(count)||count>this.#wire.length-this.#sent||count< -1)throw new RangeError('TCP 실제 송신 반환 범위');
            if(count<=0){const error=this.#io.lastError();if(error===WOULD_BLOCK)return;this.#failed(count===0?CONNECTION_RESET:error);return;}this.#sent+=count;
        }
        this.#wire=new Uint8Array(0);this.#sent=0;
    }
    // 실제 host가 받은 양수 BYTE만 같은 커서에 반영하고 준비0/오류에서 잔량을 보존한다.
    async drainAsync(assertCurrent) {
        assertDeliveryOwner(assertCurrent);if(this.#draining)throw new Error('TCP 송신 완료 대기 중복');if(!this.#active()||!this.#ready())return;
        const operation={};this.#draining=operation; // 재진입한 새 송신을 이전 finally가 해제하지 않는다.
        try{while(this.#sent<this.#wire.length){ // 같은 노드의 확정 바이트가 끝나거나 실제 would-block일 때만 순회를 끝낸다.
            assertDeliveryOwner(assertCurrent);if(!this.#active()||!this.#ready())return;
            if(typeof this.#io.sendAsync!=='function')throw new TypeError('TCP 실제 비동기 송신 장치 누락'); // 실제 잔량이 있을 때만 선택한 IO를 요구한다.
            const count=await this.#io.sendAsync(this.#wire.subarray(this.#sent));assertDeliveryOwner(assertCurrent);if(!this.#active())return;
            if(!Number.isInteger(count)||count>this.#wire.length-this.#sent||count< -1)throw new RangeError('TCP 실제 비동기 송신 반환 범위');
            if(count<=0){const error=this.#io.lastError();if(error===WOULD_BLOCK)return;this.#draining=null;this.#failed(count===0?CONNECTION_RESET:error);return;}this.#sent+=count;
        }this.#wire=new Uint8Array(0);this.#sent=0;}finally{if(this.#draining===operation)this.#draining=null;}
    }
    // 이미 OS에 넘긴 접두만 제거하며 이후 추가되는 frame 순서를 보존한다.
    #compact() { if(this.#sent){this.#wire=this.#wire.slice(this.#sent);this.#sent=0;} }
    // 일반 Assign의 buffered 전환은 미확정 payload만 지우며 기존 partial wire/수신 접두를 보존한다.
    clearAggregate() { if(this.#draining)throw new Error('TCP 송신 완료 대기 중 집합 초기화');this.#aggregate=new Uint8Array(0); }
    // Native 공통 buffered 전환은 송신 커서/확정 wire/payload만 초기화하며 진행 중 수신 BYTE는 유지한다.
    resetOutput() { if(this.#draining)throw new Error('TCP 송신 완료 대기 중 출력 초기화');this.#wire=new Uint8Array(0);this.#sent=0;this.#aggregate=new Uint8Array(0); }
    // 빈 MOD 프로필이 실제로 읽어 둔 원본 접두를 같은 partial 입력 뒤에 돌려놓는다.
    appendInput(bytes) { if(this.#receiving)throw new Error('TCP 수신 완료 대기 중 입력 변경');if(!(bytes instanceof Uint8Array)||this.#input.length+bytes.length>WIRE_LIMIT)throw new RangeError('TCP 실제 선행 수신 BYTE 범위');this.#input=append(this.#input,bytes); }
    // 원문의 아직 전달되지 않은 wire+집합 payload 합계이며 집합 헤더는 확정 전에는 세지 않는다.
    queuedBytes() { return this.#wire.length-this.#sent+this.#aggregate.length; }
    // 다음 receive에 이어질 현재 partial 폭이다. 외부에 내부 바이트 변경 권한을 주지 않는다.
    inputBytes() { return this.#input.length; }
}
