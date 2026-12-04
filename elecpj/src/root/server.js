// 실제 R 모듈을 한 장기 owner에 같은 순서로 조립한다. 근거: cpppj/src/root/Server.cpp.
import {RawFileName} from '../../../webpj/www/core/raw-file-name.js';
import {RootConfigStore} from './config-store.js';
import {RootConfiguration} from './configuration.js';
import {RootProcessTrace} from './process-trace.js';
import {createRootConnectionState,createRootNetworkState} from './connection-state.js';
import {RootClock,createRootClockState} from './clock.js';
import {RootRandom} from './random.js';
import {RootTransceiverTransport} from './transceiver-transport.js';
import {RootChallengeStore} from './challenge-store.js';
import {createRootSharedFileTables} from './shared-files.js';
import {createRootSharedFiles,createRootChallengeRuntime} from './server-components.js';
import {RootAddressCodec} from './address-codec.js';
import {RootRouting} from './routing.js';
import {RootCommandPages} from './command-pages.js';
import {RootServerList} from './server-list.js';
import {RootLoginRequest} from './login-request.js';
import {createRootControl} from './root-diagnostic.js';
import {RootDirectory} from './root-directory.js';
import {RootRemoteCommandServer} from './remote-command-server.js';
import {RootLifecycle,createRootLifecycleState} from './lifecycle.js';
import {RootMainLoop,createRootMainLoopState} from './main-loop.js';
import {bindRootSchedule} from './main-schedule.js';

// 아직 생성 전인 실제 forward 소비자를 빈 handler/가짜 상태로 대체하지 않는다.
function requireModule(module,name) { if(!module)throw new Error('R 실제 장치 구성 완료 전 callback:'+name);return module; }
// 최종 main/worker가 소유한 같은 실제 장치 함수만 선택한다.
function need(callback,name) { if(typeof callback!=='function')throw new Error('R 최종 서버의 실제 장치 미연결:'+name);return callback; }

// 한 Run/reset/수신/기록 전체보다 오래 사는 owner다. Node/DOM 전역에 직접 접근하지 않는다.
export class RootServer {
    // 모든 같은 현재 상태/모듈과 최종 OS 반납 장치를 소유한다.
    #modules;#devices;#running=false;#disposed=false;#closing=null;
    // root는 실제 UTF-8 가상CWD다. storage/record/socket/시계·진단 장치 생성은 main 전용 어댑터가 제공한다.
    constructor(root,devices) {
        this.#devices=devices;const m={root:String(root),connections:createRootConnectionState(),network:createRootNetworkState(),process:createRootLifecycleState(),clockState:createRootClockState(),random:new RootRandom(),messages:{news:null,newsChecksum:0},tables:createRootSharedFileTables(),mirror:{identity:new Uint8Array(6),core:new Uint8Array(10),position:new Uint8Array(8)},mainState:createRootMainLoopState(),names:new RawFileName()};this.#modules=m;m.config=new RootConfigStore(m.names,{...devices.configuration,registryValue:(name)=>need(devices.configuration.registryValue,'registryValue')(name,()=>requireModule(m.trace,'trace').assertion('keyValue','c:\\ns\\o\\winutil.cpp',0x2db))});m.storage=requireModule(devices.storage,'storage');m.record=need(devices.createRecord,'createRecord')(m.clockState);
        // 실제 Trace 구성 전에는 호출하지 않는 동일 owner forward 함수다.
        const forwardLog=(level,text)=>requireModule(m.trace,'trace').log(level,text),forwardAssertion=(...args)=>requireModule(m.trace,'trace').assertion(...args),configHooks={environment:devices.configuration.environment,probe:devices.configuration.probe,log:forwardLog,assertion:forwardAssertion},transportHooks={},challengeHooks={};m.files=createRootSharedFiles(m.tables,m.messages,m.storage,forwardLog,devices.sharedFiles);m.files.bind(configHooks,challengeHooks);m.record.bind(configHooks,transportHooks);m.configuration=new RootConfiguration(m.config,m.names,m.connections,m.network,configHooks);m.trace=new RootProcessTrace(m.connections,m.configuration.values(),devices.trace);const log=m.trace.logDevice(),assertion=m.trace.assertionDevice();m.clock=new RootClock(m.clockState,devices.clock,assertion);m.clock.bind(transportHooks);transportHooks.log=log;transportHooks.assertion=assertion;transportHooks.exit=devices.process.exit;transportHooks.endParticipant=(...args)=>requireModule(m.challenges,'challenges').endParticipant(...args);transportHooks.formatAddress=(address)=>String(requireModule(m.addresses,'addresses').format(address,true));m.transport=new RootTransceiverTransport(m.connections,m.network,transportHooks,{createSocket:devices.createSocket,select:devices.select});m.store=new RootChallengeStore(m.connections,m.transport,devices.allocate);m.addresses=new RootAddressCodec(devices.addresses);m.routing=new RootRouting(m.connections,m.transport,m.store,m.mirror,{log,participantClock:devices.process.participantClock});m.pages=new RootCommandPages(m.connections,m.storage);m.pages.bind(challengeHooks);m.servers=new RootServerList(m.configuration.values(),m.names,m.storage,devices.serverListFiles);m.routing.bind(challengeHooks);bindRootSchedule(challengeHooks,m.clockState,m.mainState,m.routing,log);const loginHooks={log,login:(...args)=>requireModule(m.challenges,'challenges').login(...args)};m.addresses.bind(loginHooks,challengeHooks);m.login=new RootLoginRequest(m.connections,m.transport,m.store,loginHooks);challengeHooks.createSocket=devices.createSocket;challengeHooks.claimSocket=(token)=>requireModule(m.login,'login').claimSocket(token);challengeHooks.log=log;challengeHooks.allocate=devices.allocate;challengeHooks.participantClock=devices.process.participantClock;m.challenges=createRootChallengeRuntime(m.connections,m.transport,m.store,m.configuration.values(),m.messages,m.clockState,m.random,challengeHooks);m.control=createRootControl(m.connections,m.transport,m.configuration.values(),m.addresses,m.clock,log,{allocate:devices.allocate});m.directory=new RootDirectory(m.connections,m.transport,m.configuration.directory(),(token)=>requireModule(m.store,'store').bytes(token));m.remote=new RootRemoteCommandServer(devices.createSocket,{log,assertion});m.lifecycle=new RootLifecycle(m,m.root,log,{processId:devices.process.processId});const mainHooks={...devices.process,network:{},log};m.lifecycle.bind(mainHooks);m.main=new RootMainLoop(m,m.mainState,mainHooks);
    }
    // 같은 장기 모듈은 main/worker 내부 진단만 빌린다. 이 참조를 renderer/모드 IPC에 전달해서는 안 된다.
    modules() { if(this.#disposed)throw new Error('R 반납된 최종 서버');return this.#modules; }
    // 실제 입력 argc2/소문자lan만 해석하고 같은 MainLoop/모듈을 reset 뒤에도 유지한다.
    async run(argumentsList) { if(this.#disposed)throw new Error('R 반납된 최종 서버');if(this.#running)throw new Error('R 최종 서버 Run 재진입');if(!Array.isArray(argumentsList)||argumentsList.some((argument)=>typeof argument!=='string'))throw new TypeError('R 실제 문자열 argv 배열 필요');this.#running=true;try{return await this.#modules.main.run(argumentsList.length===2&&argumentsList[1].split('\0',1)[0]==='lan');}finally{this.#running=false;} }
    // 앱의 명시 정상 종료 요청을 원문 현재 stop DWORD에 더한다. 진행 중 step/실제 close는 기다린다.
    stop() { const m=this.modules();m.mainState.stopRequests=(m.mainState.stopRequests+1)>>>0; }
    // 앱의 명시 reset 요청은 같은 owner의 다음 정상 cleanup/start로만 전달한다.
    reset() { const m=this.modules();m.mainState.resetRequests=(m.mainState.resetRequests+1)>>>0; }
    // 정상 Run 밖에서만 실제 등록 callback을 먼저 반납하고 예외 경로에 가짜 Lifecycle.Shutdown을 합성하지 않는다.
    dispose() { if(this.#closing)return this.#closing;if(this.#disposed)return Promise.resolve();if(this.#running||this.#modules.transport.callbacksActive())throw new Error('R 실행/수신 복귀 전 최종 owner 반납 금지');this.#disposed=true;this.#closing=this.#dispose();return this.#closing; }
    // 첫 오류가 있어도 남은 실제 소유권을 역순으로 반납하고 모든 Node OS close 완료를 기다린다.
    async #dispose() { const m=this.#modules;let failure;const release=async(operation)=>{try{await operation();}catch(error){failure??=error;}};await release(()=>m.transport.packetHandlers().registrations.resetCallbacks());await release(()=>m.remote.dispose());await release(()=>m.login.dispose());await release(()=>m.store.dispose());await release(()=>m.transport.dispose());await release(()=>m.configuration.dispose());await release(()=>m.config.dispose());await release(()=>m.record.close());await release(()=>need(this.#devices.waitClosed,'waitClosed')());if(failure)throw failure; }
}
