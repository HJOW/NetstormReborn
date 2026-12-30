// 원격 관리 listener/고정4세션과 현재 메인 select/Poll을 연결한다. 근거: RemoteCommandServer.cpp.
import {createRootRemoteCommandSession} from './remote-command-format.js';
import {ROOT_REMOTE_COMMAND_EVENT as EVENT} from './remote-command-state.js';

// 선택된 실제 OS/로그/진단만 요구한다. 비활성 생성은 장치를 실행하지 않는다.
function need(device) { if(typeof device!=='function')throw new Error('R 원격 명령의 선택된 실제 장치 미연결');return device; }
// uintptr의 실제64비트 signed 비교다. Number 정밀도 범위를 넘는 핸들은 BigInt로 받는다.
function signedHandle(value) { if((typeof value!=='bigint'&&!Number.isSafeInteger(value))||value<0||BigInt(value)>0xffffffffffffffffn)throw new RangeError('R 원격 명령의 실제 unsigned64 핸들 범위');return BigInt.asIntN(64,BigInt(value)); }
// nullable 집합 각각에 중복/64상한을 보존해 넣고 원문 위치에서 최대 핸들을 갱신한다.
function append(socket,read,write,error,maximum) { for(const set of [read,write,error])if(set){set.add(socket);if(signedHandle(socket)>=signedHandle(maximum))maximum=socket;}return maximum; }

// 실제 상위 owner가 OS socket 생성자를 공급한다. 이 생성자는 관리 포트를 열지 않는다.
export class RootRemoteCommandServer {
    // 같은 실제 listener/고정 세션·현재 handler와 프로세스 장치다.
    #listener=null;#sessions;#handler=null;#hooks;#socketFactory;
    // 중복 Open의 이전 listener는 원문처럼 최종 owner 정리까지 보관한다.
    #displaced=[];#closing=[];
    // 네 세션은 생성 뒤 교체하지 않으며 Start/Ended callback도 같은 세션을 빌린다.
    constructor(socketFactory,hooks={}) { this.#socketFactory=socketFactory;this.#hooks=hooks;this.#sessions=Array.from({length:4},()=>createRootRemoteCommandSession()); }
    // 포인터 존재와 현재 OS open bit만 확인한다.
    active() { return Boolean(this.#listener&&(this.#listener.flags()&0x40)); }
    // 선택된 Poll/Sets에서 원문 NULL listener 읽기를 명시 거부한다.
    #currentListener() { if(!this.#listener)throw new Error('R 원격 명령의 실제 NULL listener 접근');return this.#listener; }
    // 실제 고정4칸만 빌린다. 음수/끝 범위는 JS at의 역방향 인덱스로 해석하지 않는다.
    session(index) { if(!Number.isInteger(index)||index<0||index>=4)throw new RangeError('R 원격 명령의 실제4세션 범위');return this.#sessions[index]; }
    // 실제 논리 close와 최종 Node OS 종료 완료를 분리해 보관한다.
    #close(socket) { socket.close();if(typeof socket.waitClosed==='function'){const pending=Promise.resolve(socket.waitClosed());pending.catch(()=>{/* 최종 dispose에서 원래 OS 종료 오류를 전달한다. */});this.#closing.push(pending);} }
    // 낮은WORD 포트로 실제 listen을 완료하며 실패한 listener 객체도 Shutdown까지 유지한다.
    async open(port) { if(this.#listener){need(this.#hooks.assertion)('listening == NULL','c:\\ns\\zacket\\remotecommand.cpp',333);this.#displaced.push(this.#listener);}this.#listener=need(this.#socketFactory)();await this.#listener.listen((port>>>0)&65535);return Boolean(this.#listener.flags()&0x40); }
    // 현재 서버 handler를 먼저 교체하고 현재 활성 세션에만 전달한다.
    handler(value) { if(value!==null&&typeof value!=='function')throw new TypeError('R 원격 명령 현재 callback 필요');this.#handler=value;for(const session of this.#sessions)if(session.active())session.handler(value); }
    // listener open일 때만 현재 활성 세션을 End하고 현재 listener를 반납한다.
    async shutdown() { if(this.#listener){if(this.#listener.flags()&0x40)for(const session of this.#sessions)if(session.active())await session.end();this.#close(this.#listener);this.#listener=null;}return true; }
    // 한 번 accept/첫 빈칸/현재 Started handler 뒤 현재4세션의 Poll을 원문 순서로 실행한다.
    async poll() {
        // 새 접속을 빈 세션에 맡기고 활성 세션을 차례로 처리한다.
        if(this.#currentListener().flags()&0x40){const accepted=this.#currentListener().accept();if(accepted.result>0){let socket=accepted.device;try{need(this.#hooks.log)(0,'Incoming remote command connection\n');for(const session of this.#sessions)if(!session.active()){need(this.#hooks.log)(0,'Starting remote command session...\n');const started=session.start(socket,this.#handler);socket=null;const current=this.#handler;if(started&&current&&!await current(EVENT.Started,session,new Uint8Array()))await session.end();break;}}finally{if(socket)this.#close(socket);}}
            // Started/앞선 Poll callback이 바꾼 다음 현재 세션의 활성 상태를 다시 확인한다.
            for(const session of this.#sessions)if(session.active())await session.poll();
        }return true;
    }
    // listener와 현재 활성 세션의 핸들을 nullable 세 집합에 같은 순서로 추가한다.
    sets(read=null,write=null,error=null) { let maximum=0;if(this.#currentListener().flags()&0x40){maximum=append(this.#currentListener().handle(),read,write,error,maximum);for(const session of this.#sessions)if(session.active())maximum=append(session.handle(),read,write,error,maximum);}return maximum; }
    // 메인 통신의 조건부 중복 Sets(read,NULL,error)·마지막 Poll과 같은 owner를 연결한다.
    bind(hooks) { hooks.auxiliaryActive=()=>this.active();hooks.auxiliarySets=(sets)=>this.sets(sets.read,null,sets.error);hooks.auxiliaryPoll=()=>this.poll(); }
    // 원문 Shutdown→서버 handler 반납→이전 listener→역순 세션 정리 후 Node OS 종료도 기다린다.
    async dispose() { let failure;try{await this.shutdown();}catch(error){failure=error;}this.#handler=null;for(const listener of this.#displaced){try{this.#close(listener);}catch(error){failure??=error;}}this.#displaced.length=0;
        // 실패가 있어도 아직 소유한 다음 세션/OS 장치를 반납하고 첫 오류를 보존한다.
        for(let index=3;index>=0;index--){try{await this.#sessions[index].dispose();}catch(error){failure??=error;}}if(this.#listener){try{this.#close(this.#listener);}catch(error){failure??=error;}this.#listener=null;}const closed=await Promise.allSettled(this.#closing);this.#closing.length=0;failure??=closed.find((entry)=>entry.status==='rejected')?.reason;if(failure)throw failure;
    }
}

