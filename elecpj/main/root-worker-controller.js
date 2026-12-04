// 앱 내부 worker 기동/실제 준비/정상 종료/reset·동기 경고만 제어한다. renderer에 Worker/Node API를 넘기지 않는다.
'use strict';
const path=require('node:path'); // 고정 worker script와 내부 설정 경로만 선택한다.
const {Worker}=require('node:worker_threads'); // Electron 내장 Node이며 별도 게임/서버 실행 파일이 아니다.
// 현재 요청만 보관하고 준비 신호 전 성공을 합성하지 않는다.
function deferred() { let resolve,reject;const promise=new Promise((yes,no)=>{resolve=yes;reject=no;});return{promise,resolve,reject}; }
// 같은 사용자 루트/가상CWD와 실제 경고 UI를 빌린다. 생성은 worker/파일/소켓을 열지 않는다.
class RootWorkerController {
    // 현재 worker/cycle과 준비/종료 요청·마지막 실제 오류다.
    #options;#worker=null;#phase='idle';#ready=null;#ended=null;#status=null;#error=null;#warning;#notify;
    // options는 main 내부 경로만 받는다. IPC의 임의 파일명/worker script를 직접 받지 않는다.
    constructor({warning,notify,...options}) { this.#options=options;this.#warning=warning;this.#notify=notify; }
    // 표시용 값만 복사하며 Node owner/파일 descriptor는 포함하지 않는다.
    status() { return Object.freeze({phase:this.#phase,...this.#status,error:this.#error?.message??null}); }
    // 실제 Node worker가 최종 exit 전까지 존재하는지만 조회한다. 준비 성공이나 포트 점유를 대신하지 않는다.
    active() { return this.#worker !== null; }
    // 같은 실제 상태를 main UI에 알린다.
    #emit() { if(this.#notify)this.#notify(this.status()); }
    // 전체 Lifecycle.Start 뒤 실제 listener 신호를 기다린다.
    start({lan=true}={}) { if(this.#worker)throw new Error('로컬 서버 worker가 이미 실행 중입니다');this.#phase='starting';this.#status=null;this.#error=null;this.#ready=deferred();this.#ended=deferred();const worker=new Worker(path.join(__dirname,'root-server-worker.js'),{workerData:{...this.#options,arguments:lan?['Netstorm','lan']:['Netstorm']}});this.#worker=worker;worker.on('message',(message)=>this.#message(worker,message));worker.on('error',(error)=>this.#fail(error));worker.once('exit',(code)=>{if(this.#worker!==worker)return;this.#worker=null;const error=this.#error??(code?new Error('로컬 서버 worker 종료 코드 '+code):null);if(error){this.#error??=error;this.#phase='failed';this.#ready?.reject(error);}else{this.#phase='stopped';this.#ready?.reject(new Error('로컬 서버 준비 전에 종료했습니다'));}this.#ready=null;this.#ended.resolve(this.status());this.#emit();});const promise=this.#ready.promise;this.#emit();return promise; }
    // 같은 worker/Root owner의 다음 실제 cycle 준비를 기다린다.
    reset() { if(!this.#worker||this.#phase!=='running')throw new Error('실행 중인 로컬 서버만 reset할 수 있습니다');this.#phase='resetting';this.#ready=deferred();this.#worker.postMessage({command:'reset'});const promise=this.#ready.promise;this.#emit();return promise; }
    // 실제 stop 뒤 최종 OS close/exit를 기다린다.
    stop() { if(!this.#worker)return Promise.resolve(this.status());if(this.#phase==='failed')return this.#ended.promise;this.#phase='stopping';this.#ready?.reject(new Error('로컬 서버 시작/reset이 종료 요청으로 취소됐습니다'));this.#ready=null;this.#worker.postMessage({command:'stop'});this.#emit();return this.#ended.promise; }
    // 자기 worker 메시지만 소비하며 경고는 실제 UI가 끝난 뒤 복귀시킨다.
    #message(worker,message) { if(this.#worker!==worker)return;if(message?.event==='warning'){this.#showWarning(message);return;}if(message?.event==='failure'){const error=new Error(message.message);error.stack=message.stack;this.#fail(error);return;}if(message?.event==='ready'){this.#status={generation:message.generation,port:message.port,modeFlags:message.modeFlags,challengeStateCount:message.challengeStateCount,logFile:message.logFile,threadId:worker.threadId};if(this.#phase==='stopping')return;this.#phase='running';this.#ready?.resolve(this.status());this.#ready=null;this.#emit();} }
    // UI 누락/실패도 worker를 영원히 막지 않고 실제 경고 실패로 처리한다.
    async #showWarning(message) { const signal=new Int32Array(message.signal);try{if(typeof this.#warning!=='function')throw new Error('Root worker의 실제 동기 경고 UI 미연결');await this.#warning(message.message);Atomics.store(signal,0,1);}catch(error){this.#fail(error);Atomics.store(signal,0,-1);}finally{Atomics.notify(signal,0,1);} }
    // 현재 준비 요청을 거부하고 실제 worker 최종 exit/반납을 기다린다.
    #fail(error) { this.#error??=error;this.#ready?.reject(this.#error);this.#ready=null;this.#phase='failed';this.#emit(); }
}
module.exports={RootWorkerController}; // main에서 보호된 제어 IPC를 연결할 때만 사용한다.
