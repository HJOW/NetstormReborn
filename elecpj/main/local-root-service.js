// 사용자 홈의 전용 임시 설정과 실제 앱 내부 Root worker를 소유한다. 설치/원본 파일은 쓰지 않는다.
'use strict';
const fs=require('node:fs'); // 자기 생성 파일과 실제 사용자 디렉터리만 처리한다.
const path=require('node:path'); // main이 확정한 절대 사용자 루트 안에서만 경로를 만든다.
const {RootWorkerController}=require('./root-worker-controller.js'); // 실제 worker/최종 OS 반납 제어다.
const {RootPresence}=require('./root-presence.js'); // 다른 실행본도 같은 실제 worker 존재를 로컬 IPC로 확인한다.
// 사용자 제어 포트는 실제 TCP/UDP가 사용하는 유효 WORD 정수다. 0/감김을 성공으로 처리하지 않는다.
function port(value) { if(!Number.isInteger(value)||value<1||value>65535)throw new RangeError('서버 포트는 1~65535 정수여야 합니다.');return value; }
// renderer에는 표시용 상태/포트만 보낸다. 파일명/Node thread/stack은 main에 남긴다.
function publicStatus(status) { return Object.freeze({phase:status.phase,generation:status.generation??0,port:status.port??0,modeFlags:status.modeFlags??0,challengeStateCount:status.challengeStateCount??0,error:status.error??null}); }
// 실제 실패만 전파하며 생성은 파일/worker/소켓을 열지 않는다.
class LocalRootService {
    // 확정 사용자 루트/실제 UI/자산과 현재 worker·자기 생성 디렉터리/마지막 상태다.
    #user;#setup;#options;#controller=null;#workspace=null;#last={phase:'idle'};#notify;
    #presence=null;#presenceError;#presenceRoot; // 자기 실제 worker의 존재 endpoint·OS 사용자 공통 위치·main 오류 기록 장치다.
    // userRoot는 main 내부의 절대 사용자 홈이어야 한다. renderer가 경로를 선택할 수 없다.
    constructor({userRoot,presenceRoot=userRoot,setupFile,notify,presenceError,...options}) { if(typeof userRoot!=='string'||!path.isAbsolute(userRoot))throw new TypeError('로컬 서버의 절대 사용자 루트가 필요합니다.');if(typeof presenceRoot!=='string'||!path.isAbsolute(presenceRoot))throw new TypeError('로컬 서버 존재 IPC의 절대 사용자 루트가 필요합니다.');if(typeof setupFile!=='string'||!path.isAbsolute(setupFile))throw new TypeError('로컬 서버의 불변 setup.cfg 절대 경로가 필요합니다.');this.#user=path.resolve(userRoot);this.#presenceRoot=path.resolve(presenceRoot);this.#setup=setupFile;this.#notify=notify;this.#options=options;this.#presenceError=presenceError; }
    // 현재 제한된 복사본만 조회하며 생성/상태 조회에 IO가 없다.
    status() { return publicStatus(this.#last); }
    // 같은 실제 상태만 화면에 알린다.
    #changed(status) { this.#last=status;if(this.#notify)this.#notify(this.status()); }
    // 원문 user.cfg가 options.cfg보다 먼저 읽히므로 서버 전용 포트/TCP를 전역 게임 설정 변경 없이 적용한다.
    // allowRemote가 논리값이면 원격 참가자 허용 키도 이 파일에 써서 options.cfg보다 앞세운다. 생략하면 사용자 Saves/options.cfg의 rootAllowRemoteConnections, 그것도 없으면 기본(받음)이다(2026-12-26 EL-RMT-03).
    #prepare(basePort,broadcastPort,allowRemote) { const setup=fs.readFileSync(this.#setup),base=path.join(this.#user,'Server');fs.mkdirSync(base,{recursive:true});const directory=fs.mkdtempSync(path.join(base,'session-')),data=path.join(directory,'d'),workspace={base,directory,data,files:[],realDirectory:fs.realpathSync(directory),realData:null};this.#workspace=workspace;fs.mkdirSync(data);workspace.realData=fs.realpathSync(data);
        // 새 파일만 wx로 열고 생성에 성공한 자기 파일/정확한 바이트를 먼저 기록해 부분 쓰기도 추적한다.
        const write=(name,text)=>{const file=path.join(data,name),bytes=typeof text==='string'?Buffer.from(text,'utf8'):Buffer.from(text),descriptor=fs.openSync(file,'wx');workspace.files.push({file,bytes});try{fs.writeFileSync(descriptor,bytes);}finally{fs.closeSync(descriptor);}};
        write('setup.cfg',setup);write('user.cfg','rootMode=1\r\ndiagModeRecv=0\r\ndiagModeXmit=0\r\nuseIPAsLanProtocol=1\r\nrootServerBasePort='+basePort+'\r\nrootServerBroadcastPort='+broadcastPort+'\r\nrootServerNumChalStatesWIN32=1\r\nrootServerShutdownTime=0\r\nchalServerMakeFakeBattles=0\r\nchalServerMakeFakePlayers=0\r\n'+(allowRemote===undefined?'':'rootAllowRemoteConnections='+(allowRemote?1:0)+'\r\n'));return directory; }
    // 재귀 삭제 없이 검증한 자기 설정 두 개만 지우고, 사용자가 바꾼 파일/디렉터리는 남긴다.
    #cleanup() { const workspace=this.#workspace;this.#workspace=null;if(!workspace)return;const relative=path.relative(path.resolve(workspace.base),path.resolve(workspace.directory));if(!relative||relative.startsWith('..')||path.isAbsolute(relative))throw new Error('서버 작업 폴더 반납 범위를 벗어났습니다.');try{if(fs.realpathSync(workspace.directory)!==workspace.realDirectory||fs.realpathSync(workspace.data)!==workspace.realData)return;}catch(error){if(error.code==='ENOENT')return;throw error;}
        // 현재 일반 파일의 전체 바이트가 처음 생성본과 같을 때만 unlink한다. 변경/링크는 보존한다.
        for(const {file,bytes} of workspace.files){try{const stat=fs.lstatSync(file);if(stat.isFile()&&!stat.isSymbolicLink()&&fs.readFileSync(file).equals(bytes))fs.unlinkSync(file);}catch(error){if(error.code!=='ENOENT')throw error;}}
        // 빈 자기 디렉터리만 없앤다. 다른 파일이 생겼으면 그대로 두며 재귀 삭제하지 않는다.
        for(const directory of [workspace.data,workspace.directory])try{fs.rmdirSync(directory);}catch(error){if(!['ENOENT','ENOTEMPTY','EEXIST'].includes(error.code))throw error;}
    }
    // allowRemote는 단독 서버 인자처럼 한 번의 실행만 바꿀 때 준다. 실제 worker 준비 결과만 반환한다. 실패 시 실제 exit/반납 뒤 자기 설정만 정리한다.
    async start({port:basePort,broadcastPort,allowRemote}) { port(basePort);port(broadcastPort);if(allowRemote!==undefined&&typeof allowRemote!=='boolean')throw new TypeError('원격 참가자 허용은 논리값이어야 합니다.');if(this.#controller){if(['stopped','failed'].includes(this.#controller.status().phase))await this.stop();else throw new Error('로컬 서버가 이미 시작 중이거나 실행 중입니다.');}try{const workingDirectory=this.#prepare(basePort,broadcastPort,allowRemote);let controller;controller=new RootWorkerController({...this.#options,workingDirectory,userRoot:this.#user,notify:(status)=>{if(this.#controller===controller)this.#changed(status);}});this.#controller=controller;this.#presence=new RootPresence(this.#presenceRoot,()=>controller.active(),this.#presenceError);await this.#presence.open();if(this.#controller!==controller)throw new Error('로컬 서버 존재 IPC 준비 중 시작이 취소됐습니다.');return publicStatus(await controller.start());}catch(error){try{await this.stop();}catch(cleanup){error.cause??=cleanup;}throw error;} }
    // 같은 실제 worker/owner의 다음 cycle만 기다린다.
    async reset() { if(!this.#controller)throw new Error('실행 중인 로컬 서버가 없습니다.');return publicStatus(await this.#controller.reset()); }
    // 실제 worker exit/OS 정리 뒤에만 자기 설정을 반납한다.
    async stop() { const controller=this.#controller;if(!controller){await this.#presence?.close();this.#presence=null;this.#cleanup();return this.status();}try{return publicStatus(await controller.stop());}finally{if(this.#controller===controller){this.#last=controller.status();this.#controller=null;try{await this.#presence?.close();}finally{this.#presence=null;this.#cleanup();}}} }
}
module.exports={LocalRootService,publicRootStatus:publicStatus}; // main 보호 IPC만 이 서비스를 제어한다.
