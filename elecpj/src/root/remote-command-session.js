// 원격 명령 세션의 현재 IAC/행·에코/부분 송신과 callback 수명이다. 근거: RemoteCommandSession.cpp.
import {createRootRemoteCommandState,ROOT_REMOTE_COMMAND_EVENT as EVENT,ROOT_REMOTE_INVALID_SOCKET} from './remote-command-state.js';

// 현대 CPP 문자열은 UTF-8, 소켓/파일 입력은 raw BYTE 그대로 사용한다.
function bytes(input) { const value=typeof input==='string'?new TextEncoder().encode(input):input;if(!(value instanceof Uint8Array))throw new TypeError('R 원격 명령의 실제 BYTE 입력 필요');return value; }
// 첫NUL 전을 선택하되 원래 소유 버퍼를 바꾸지 않는다.
function cstring(input) { const value=bytes(input),end=value.indexOf(0);return value.subarray(0,end<0?value.length:end); }
// 실제 동기 OS 송수신의 정수 반환만 허용한다. Promise를0 또는 성공으로 바꾸지 않는다.
function count(value) { if(!Number.isInteger(value)||value< -2147483648||value>2147483647)throw new TypeError('R 원격 명령 실제 signed 송수신 반환 필요');return value; }

// 같은 안정된 세션/현재 handler를 유지한다. 최종 owner는 dispose의 완료를 기다린다.
export class RootRemoteCommandSession {
    // 실제 현재 버퍼/길이와 OS 장치·교체 가능한 callback 및 선택 서식 장치다.
    #state=createRootRemoteCommandState();#socket=null;#handler=null;#format;
    // 논리 close 뒤 Node OS 종료 완료는 최종 dispose에서 모두 기다린다.
    #closing=[];
    // 생성은 IO를 하지 않는다. format은 선택된 실제 printf→raw BYTE 장치이며 미연결을 성공시키지 않는다.
    constructor({format=null}={}) { this.#format=format; }
    // OS open bit와 무관한 실제 소켓 포인터 존재다.
    active() { return this.#socket!==null; }
    // 소켓 포인터가 없으면 INVALID_SOCKET, 닫힌 하위 장치가 남으면 그 현재 handle을 반환한다.
    handle() { return this.#socket&&this.#socket.isOpen()?this.#socket.handle():ROOT_REMOTE_INVALID_SOCKET; }
    // handler는 같은 현재160BYTE/마스킹/사용자 값을 직접 빌린다.
    state() { return this.#state; }
    // 현재 callback만 교체한다. 진행 중 callback은 지역 lease로 끝까지 보관한다.
    handler(value) { if(value!==null&&typeof value!=='function')throw new TypeError('R 원격 명령 현재 callback 필요');this.#handler=value; }
    // 실제 소켓 선택에서만 NULL 접근을 거부한다.
    #currentSocket() { if(!this.#socket)throw new Error('R 원격 명령의 실제 NULL socket 접근');return this.#socket; }
    // 현재 callback을 한 번 빌리고 Line 때만 같은160BYTE 전체를 전달한다.
    async #notify(event) { const lease=this.#handler;return lease?await lease(event,this,event===EVENT.Line?this.#state.line:new Uint8Array()):true; }
    // 길이/masking만 재설정하고 협상/사용자 값/두 버퍼/마스크 문자는 유지한다.
    start(socket,handler=null) { if(this.#socket||!socket)throw new Error('R 원격 명령의 빈세션/실제 socket 채택 조건');this.handler(handler);this.#socket=socket;this.#state.lineLength=0;this.#state.outputLength=0;this.#state.masking=0;this.write(Uint8Array.of(255,251,3));this.write(Uint8Array.of(255,251,1));return true; }
    // 이미NULL이어도 현재 Ended를 통지하며 반환false는 무시하고 예외는 전달한다.
    async end() { const socket=this.#socket;this.#socket=null;if(socket){socket.close();if(typeof socket.waitClosed==='function'){const pending=Promise.resolve(socket.waitClosed());pending.catch(()=>{/* 최종 dispose에서 원래 OS 오류를 다시 전달한다. */});this.#closing.push(pending);}}await this.#notify(EVENT.Ended);return true; }
    // 원문 소멸자는 실제 소켓이 남았을 때만 End를 호출한다.
    async dispose() { let failure;try{if(this.active())await this.end();}catch(error){failure=error;}const closed=await Promise.allSettled(this.#closing);this.#closing.length=0;if(failure)throw failure;const failed=closed.find((entry)=>entry.status==='rejected');if(failed)throw failed.reason; }
    // signed(outLength+len)<4801 뒤 실제4800BYTE 범위를 따로 확인하고 겹침 복사를 보존한다.
    write(input) { input=bytes(input);if(input.length>0xffffffff)throw new RangeError('R 원격 명령 출력 DWORD 길이 범위');const length=this.#state.outputLength>>>0,total=(length+input.length)>>>0;if((total|0)>=4801)return 0;if(length>4800||input.length>4800-length)throw new RangeError('R 원격 명령의 실제4800BYTE 출력 범위');this.#state.output.set(input,length);this.#state.outputLength=total;return input.length; }
    // 첫NUL 전의 strlen만 현재 출력에 붙인다.
    print(input) { this.write(cstring(input)); }
    // 실제 서식 장치 결과의1024BYTE 지역 경계를 검사하고 Print의 첫NUL 의미를 유지한다.
    printf(pattern,...values) { if(pattern===null||pattern===undefined)throw new TypeError('R 원격 명령 printf의 NULL 서식');if(typeof this.#format!=='function')throw new Error('R 원격 명령의 실제 printf 서식 장치 미연결');const text=bytes(this.#format(cstring(pattern),...values));if(text.length>=1024)throw new RangeError('R 원격 명령 printf의 실제1024BYTE 지역 범위');this.print(text); }
    // 원문 BYTE 가상 쓰기는 output이 가득 차면 추가만 생략한다.
    #byte(value) { this.write(Uint8Array.of(value)); }
    // 실제 송신 접두를 지우고 겹치는 나머지는 memmove로 당기며 사용하지 않는 tail은 남긴다.
    #consume(sent) { sent=count(sent);const length=this.#state.outputLength>>>0;if(sent<0||length>4800||sent>length)throw new RangeError('R 원격 명령 송신 뒤 실제 출력 이동 범위');this.#state.output.copyWithin(0,sent,length);this.#state.outputLength=length-sent; }
    // 이 경로는 첫 부분 송신/0에서 즉시 End하며 일반 Poll과 재시도 정책이 다르다.
    async flushComplete() { while((this.#state.outputLength|0)>0){if(this.#state.outputLength>4800)throw new RangeError('R 원격 명령 flush의 실제 출력 범위');const sent=count(this.#currentSocket().send(this.#state.output.subarray(0,this.#state.outputLength)));if(sent<(this.#state.outputLength|0)){await this.end();return false;}this.#consume(sent);}return true; }
    // 원문의20BYTE 수신/159행 관문·현재 callback/부분 출력 보관을 순서대로 실행한다.
    async poll() {
        const input=new Uint8Array(20),received=count(this.#currentSocket().receive(input)),state=this.#state;if(received===-1){await this.end();return false;}if(received<0||received>20)throw new RangeError('R 원격 명령의 실제20BYTE 수신 범위');
        // 행이159가 되면 이미 수신한 뒤쪽 BYTE를 버리고 임의 행 초기화/자동 잘라내기를 하지 않는다.
        for(let index=0;index<received&&(state.lineLength|0)<159;index++){const value=input[index];if(state.negotiation===0){if(value===255)state.negotiation=1;else if(!state.subnegotiation){if(value===13){this.#byte(13);this.#byte(10);if(state.lineLength>=160)throw new RangeError('R 원격 명령의 실제160BYTE 행 범위');state.line[state.lineLength]=0;if(!await this.#notify(EVENT.Line)){await this.end();return false;}state.lineLength=0;}else if(value===8){if((state.lineLength|0)>0){state.lineLength=(state.lineLength-1)>>>0;this.#byte(8);this.#byte(32);this.#byte(8);}}else if(value!==10&&value!==0){if(state.lineLength>=160)throw new RangeError('R 원격 명령의 실제160BYTE 행 범위');state.line[state.lineLength]=value;state.lineLength=(state.lineLength+1)>>>0;this.#byte(state.masking?state.maskCharacter:value);}}}else if(state.negotiation===1){if(value===255){if(!state.subnegotiation){if(state.lineLength>=160)throw new RangeError('R 원격 명령 literal FF의 실제 행 범위');state.line[state.lineLength]=255;state.lineLength=(state.lineLength+1)>>>0;}state.negotiation=0;}else{state.command=value;state.negotiation=2;}}else if(state.negotiation===2){if(value===240)state.subnegotiation=0;else if(value===250)state.subnegotiation=1;state.negotiation=0;}}
        if((state.outputLength|0)>0){if(state.outputLength>4800)throw new RangeError('R 원격 명령 Poll의 실제 출력 범위');const sent=count(this.#currentSocket().send(state.output.subarray(0,state.outputLength)));if(sent===-1){await this.end();return false;}this.#consume(sent);}return true;
    }
}
