// R의 현재 전역/설정·실제 수신 부모/소켓·CCh 시작과 정리를 연결한다. 근거: Lifecycle.cpp.
import {closeAllRootPending,findFreeRootTransceiver} from './connection-lifecycle.js';
import {initializeRootPackets} from './packet-registration.js';
import {rootTextBytes,needRootChallenge as need} from './challenge-detail.js';

// 단일 프로세스로 강제되는 현재50개 핸들과 별도 미사용DWORD의 최초 BSS0이다.
export function createRootLifecycleState() { return{processHandles:Array(50).fill(0),unusedProcessValue:0}; }
// std::string 전체 raw BYTE를 행 로그에 이어 붙이며 UTF-8을 중복 인코딩하지 않는다.
function serverRow(index,name,description,value) { const first=new TextEncoder().encode(index+' '),last=new TextEncoder().encode(' '+(value|0)+'\n'),a=rootTextBytes(name,0),b=rootTextBytes(description,0),output=new Uint8Array(first.length+a.length+b.length+last.length+1);output.set(first);output.set(a,first.length);output[first.length+a.length]=32;output.set(b,first.length+a.length+1);output.set(last,first.length+a.length+1+b.length);return output; }

// 최종 owner의 실제 모듈을 한 번 빌린다. 생성은 파일/소켓/시계를 실행하지 않는다.
export class RootLifecycle {
    // 현재 모듈 참조/UTF-8 가상CWD·로그와 실제 PID 장치다.
    #modules;#root;#log;#devices;
    // Node 비동기 Start/Shutdown의 중복 진입만 거부한다. 정상 reset은 같은 owner를 재사용한다.
    #changing=false;
    // processId는 실제 상위 OS PID를 반환한다. 임의0 기본값을 만들지 않는다.
    constructor(modules,root,log,devices={}) { this.#modules=modules;this.#root=root;this.#log=log;this.#devices=devices; }
    // 원문 r.cpp 표현식/줄 진단 뒤 복귀하면 후속 현재 쓰기를 계속한다.
    #assert(expression,line) { need(this.#modules.transport.lifecycle().assertion)(expression,'c:\\ns\\r\\r.cpp',line); }
    // 선택된 실제 완성 로그만 요구하며 raw BYTE 행도 같은 장치에 전달한다.
    #write(level,text) { need(this.#log)(level,text); }
    // 하위 socket open40/상위 connection kill40의 원문 두 관문이다.
    #open(token) { return Boolean((this.#modules.transport.socketFlags(token)&0x40)&&!(this.#modules.transport.connection(token).flags&0x40)); }
    // 현재 배열의 실제 물리 범위만 적용한다. index0도 원문처럼 유효하다.
    #at(array,index) { if(!Number.isInteger(index)||index<0||index>=array.length)throw new RangeError('R 시작의 실제 일반 번호표 범위');return array[index]; }
    // 실제 전송 callback/이전 비동기 시작·정리 중에는 같은 전역을 재초기화하지 않는다.
    #begin() { if(this.#modules.transport.callbacksActive())throw new Error('R 전송 callback 중 시작/전역 반납 금지');if(this.#changing)throw new Error('R 시작/정리 비동기 재진입');this.#changing=true; }
    // 전역0/대기정리·목록/설정·시계/전체패킷·LAN공지/listener/CCh·뉴스 순서다.
    async start() {
        this.#begin();try{const m=this.#modules,options=m.configuration.values();m.connections.modeFlags=0;m.network.emptyExitTimeout=0;options.basePort=0;options.broadcastPort=0;m.connections.udpBroadcastId=0;m.connections.ipxBroadcastId=0;m.connections.challengeStateCount=0;options.challengeStatesPerProcess=0;m.network.mainTimeout=0;m.network.pendingTimeout=0;m.network.challengeTimeout=0;options.killLowVersions=0;await closeAllRootPending(m.connections,m.transport.lifecycle());m.process.processHandles.fill(0);m.process.unusedProcessValue=0;m.store.processOwners().fill(0);m.connections.transceivers.fill(0);this.#write(29,'options\n');options.flushAfterTrace=1;await m.servers.reload();const count=m.servers.count()|0,name=new Uint8Array(80),description=new Uint8Array(80);let haveText=false;
            // 개수만 처음 캡처하고 각 현재 행/80BYTE 출력·새 value0을 로그 직전에 사용한다.
            for(let index=0;index<count;index++){const current=m.servers.entry(index);if(current!==null&&!(current instanceof Uint8Array))throw new TypeError('R 시작 목록의 실제 문자열/NULL 입력 필요');const present=current!==null;if(!present&&!haveText)throw new RangeError('R 시작 목록의 최초 미작성 문자열 읽기 거부');const value={value:0};m.servers.decode(index,name,description,value);haveText=haveText||present;this.#write(0,serverRow(index,name,description,value.value));}
            await m.configuration.startup(this.#root);m.storage.dataDirectory(m.configuration.dataPrefix());if(!(m.connections.modeFlags&0x17))this.#assert('smModeFlags & (smDIAG|smROOT|smCHAL)',1900);if(!options.basePort)this.#assert('rootServerBasePort',1901);m.connections.transceivers.fill(0);this.#write(29,'init full time\n');await m.clock.initialize();this.#write(29,'init packet\n');await initializeRootPackets(m.transport,m.control,m.directory,m.login,m.routing,m.challenges);this.#write(29,'baseport = '+options.basePort+'\n');if(m.connections.modeFlags&8)await this.broadcast();if(m.connections.modeFlags&2)await this.listen();if(m.connections.modeFlags&2)await m.store.initializeRoot(options,this.#log);if(m.connections.modeFlags&4){await m.files.checkNews();await m.files.checkBlacklist();}const mode=m.connections.modeFlags,process=need(this.#devices.processId)();if(!Number.isInteger(process)||process<=0||process>0xffffffff)throw new TypeError('R 시작의 실제 DWORD PID 필요');this.#write(0,'pid='+(process|0)+' mode flags = '+(mode>>>0).toString(16).toUpperCase()+', 0x01=diagrecv 0x02=root 0x04=chal 0x08=lan 0x10=diagxmit\n');
        }finally{this.#changing=false;}
    }
    // 현재 IP/레거시 선택의 일반 번호/노드 생성·공개·실패 정리/timeout 제외 뒤 공지한다.
    async broadcast() { const m=this.#modules,options=m.configuration.values(),ip=options.useIPAsLanProtocol!==0,key=ip?'udpBroadcastId':'ipxBroadcastId';m.connections[key]=findFreeRootTransceiver(m.connections);if(!m.connections[key])this.#assert(ip?'udpBroadcastId':'ipxBroadcastId',ip?1926:1944);const address=m.addresses.parse((ip?'udp,*:':'ipx,*:')+options.broadcastPort+',s'),token=await m.transport.createServer(m.connections[key],address,512);this.#at(m.connections.transceivers,m.connections[key]);m.connections.transceivers[m.connections[key]]=token;const current=()=>this.#at(m.connections.transceivers,m.connections[key]);if(!this.#open(current())){await m.transport.close(current());this.#at(m.connections.transceivers,m.connections[key]);m.connections.transceivers[m.connections[key]]=0;m.connections[key]=0;}else{this.#write(ip?29:0,(ip?'bound udp ':'bound ipx ')+options.broadcastPort+'\n');m.transport.setNoMainTimeout(this.#at(m.connections.transceivers,m.connections[key]),1);}await m.control.announce(); }
    // Root 모드의 TCP/SPX 선택·8BYTE listener/4096BYTE 수락 물리와 실패 정리다.
    async listen() { const m=this.#modules,options=m.configuration.values(),id=findFreeRootTransceiver(m.connections);if(!id)this.#assert('id',1969);const ip=!(m.connections.modeFlags&8)||options.useIPAsLanProtocol!==0,address=m.addresses.parse((ip?'tcp,*:':'spx,*:')+options.basePort+',s'),token=await m.transport.createServer(0,address,4096);this.#at(m.connections.transceivers,id);m.connections.transceivers[id]=token;if(!this.#open(m.connections.transceivers[id])){await m.transport.close(m.connections.transceivers[id]);m.connections.transceivers[id]=0;} }
    // 현재 일반0..255 close/0→CCh1..50→보조Shutdown만 수행하고 pending은 다음Start에 남긴다.
    async shutdown() { this.#begin();try{const m=this.#modules;
        // 각 close 완료 뒤 같은 슬롯을0으로 쓰고 다음 현재 슬롯을 다시 읽는다.
        for(let index=0;index<m.connections.transceivers.length;index++){const current=m.connections.transceivers[index];if(current){await m.transport.close(current);m.connections.transceivers[index]=0;}}await m.store.shutdown();await m.remote.shutdown();
    }finally{this.#changing=false;} }
    // 같은 메인 시작/정리·목록 감시·보조Active/Sets/Poll만 연결한다. 원격 포트를 자동으로 열지 않는다.
    bind(hooks) { hooks.initialize=()=>this.start();hooks.shutdown=()=>this.shutdown();this.#modules.servers.bind(hooks);this.#modules.remote.bind(hooks.network); }
}
