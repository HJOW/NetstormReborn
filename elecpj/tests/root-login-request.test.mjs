// Root1Ch의 주소/존 관문·요청 사본·이전 소켓 수명과 실제 TCP의 pending→CCh 소유권을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootLoginRequest} from '../src/root/login-request.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootAddressCodec} from '../src/root/address-codec.js';
import {readRootField as read,putRootField as put,rootChallengePacket} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';

// 실제 Node main socket은 마지막 두 시험의 루프백에서만 사용한다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 실제1Ch 가변47BYTE와 signed존·종단 이름 길이를 작성한다.
function request(zone=1) { const packet=rootChallengePacket(0x1c,47,47);put(packet,19,zone,1);put(packet,45,1,1);put(packet,46,0,1);return packet; }
// 주소는 같은 wire20BYTE를 소유한다.
const address=(text='127.0.0.1')=>new RootAddressCodec().parse('tcp,'+text+':6799,c');
// 실제 async 완료를 임의 시간 없이 제어한다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }
// 같은 장기 등록표와 실제 요청 입력을 사용하며 앞 시험은 명시 callback 계약만 분리한다.
function scene(t) {
    const state=createRootConnectionState(),events=[],bytes=new Uint8Array(8),transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>1,captureNow:()=>1,record:()=>{},log:()=>{},assertion:(...args)=>events.push(['assert',...args]),exit:(code)=>events.push(['exit',code])},{}),hooks={localAddress:()=>address('192.168.1.2'),log:(...args)=>events.push(['log',...args]),login:async(...args)=>events.push(['login',...args])},login=new RootLoginRequest(state,transport,{bytes:()=>bytes},hooks);state.modeFlags=6;state.challengeStateCount=2;state.challenges[1]=11;put(bytes,4,1);t.after(()=>{login.dispose();transport.dispose();});return{state,events,bytes,transport,hooks,login};
}
// 실제 socket 준비/수신 결과만 유한 시간 동안 조회한다.
async function until(readValue) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 로그인 TCP 준비 기한 초과'); }
// 실제 owner/외부 socket과 수락된 socket 모두를 먼저 닫고 OS 반납을 함께 기다린다.
async function actual(t,callback) {
    const devices=[],state=createRootConnectionState(),make=()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;},transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>1,captureNow:()=>1,record:()=>{},assertion:()=>{throw new Error('unexpected assert');},log:()=>{}},{createSocket:make}),bytes=new Uint8Array(8),login=new RootLoginRequest(state,transport,{bytes:()=>bytes},{localAddress:()=>address(),log:()=>{},login:callback});state.modeFlags=6;state.challengeStateCount=2;state.challenges[1]=11;put(bytes,4,1);login.install();
    // 종료 때 로그인과 전송을 반납하고 모든 소켓의 닫힘을 기다리도록 예약한다.
    t.after(async()=>{login.dispose();transport.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});const id=await transport.listen(0),listener=state.transceivers[id],local=transport._get(listener).socket.localAddress(),peer=make();assert.equal(await peer.connectStream(address('127.0.0.1').map((value,at)=>at===2?local[2]:at===3?local[3]:value)),true);await until(async()=>{await transport.receiveOne(listener);return state.pending[1];});const pending=state.pending[1],node=transport._get(pending);devices.push(node.socket);return{state,transport,login,bytes,peer,pending,node,devices};
}

test('1Ch 현재 등록은 버전1/가변길이/관찰기·NULL 거부이며 양수 sender는 요청 사본의 실제 login 완료를 기다린다',async(t)=>{
    const{login,transport,hooks,events}=scene(t),hold=deferred(),entered=deferred(),input=request();login.install();const entry=transport.packetHandlers().registration(0x1c);assert.equal(entry.version,1);assert.equal(entry.length,0xffff);assert.equal(typeof entry.packetObserver,'function');await assert.rejects(()=>invokeRootPacketDirect(transport.packetHandlers(),0x1c,1,null,input),/NULL/u);hooks.login=async(token,mode,packet)=>{assert.equal(token,11);assert.equal(mode,1);assert.notEqual(packet,input);packet[0]=7;entered.resolve();await hold.promise;events.push('done');};const pending=login.receive(1,{address:address()},input);await entered.promise;assert.equal(input[0],1);assert.throws(()=>login.dispose(),/복귀 전/u);assert.equal(events.length,0);hold.resolve();await pending;assert.deepEqual(events,['done',['log',29,'1252\n']]);
});

test('주소 관문은 정확한127.0.0.1 예외·하위WORD만 비교하고 signed존/현재 count를 분기한다',async(t)=>{
    const{login,events,state,hooks}=scene(t);await login.receive(1,{address:address('127.0.0.2')},request());assert.deepEqual(events,[]);await login.receive(1,{address:address('192.168.99.88')},request());assert.equal(events[0][0],'login');events.length=0;await login.receive(1,{address:address()},request(255));assert.deepEqual(events,[['log',29,'1245\n']]);events.length=0;await login.receive(-1,{address:address()},request(0));assert.deepEqual(events,[['log',29,'1257\n']]);events.length=0;state.modeFlags=4;await login.receive(-1,{address:address()},request());assert.deepEqual(events,[['log',9,'Login packet to non-root\n'],['log',29,'1263\n']]);
    state.modeFlags=0;state.exitRequested=1;await assert.rejects(()=>login.receive(-1,{},new Uint8Array()),/_exit/u);assert.deepEqual(events.at(-1),['exit',0]);state.exitRequested=0;state.modeFlags=6;state.challengeStateCount=100;await assert.rejects(()=>login.receive(1,{address:address()},request(51)),/표 물리/u);state.challengeStateCount=2;hooks.localAddress=()=>{state.challenges[1]=0;return address();};events.length=0;await login.receive(1,{address:address()},request());assert.deepEqual(events,[['log',29,'1245\n']]);
});

test('실제 pending TCP는 원문 close 전 소켓을 이전해 같은 CCh가 한 번 claim/adopt하고 계속 송신한다',async(t)=>{
    const entered=deferred(),hold=deferred();let runtime,transferred=0;
    runtime=await actual(t,async(token,mode,packet)=>{assert.equal(token,11);assert.equal(mode,1);assert.equal(runtime.state.pending[1],0);assert.equal(runtime.state.pendingCount,1);assert.equal(runtime.node.connection.depth,1);assert.equal(runtime.node.destroyed,false);const transfer=read(packet,41),socket=runtime.login.claimSocket(transfer);runtime.devices.push(socket);assert.throws(()=>runtime.login.claimSocket(transfer),/생존 socket/u);transferred=runtime.transport.adoptTransferredStream(socket);entered.resolve();await hold.promise;});
    assert.equal(runtime.peer.send(request()),47);const receiving=until(async()=>{await runtime.transport.receiveOne(runtime.pending);return runtime.node.destroyed;});await entered.promise;assert.equal(runtime.transport.callbacksActive(),true);hold.resolve();await receiving;assert.equal(runtime.node.destroyed,true);assert.equal(runtime.transport.tokenFor(runtime.node.connection),0);assert.equal(runtime.transport.socketFlags(transferred)&0x54,0x54);await runtime.transport.send(transferred,Uint8Array.of(1,0x21,5,0,9));const output=new Uint8Array(5);assert.equal(await until(()=>runtime.peer.receive(output)),5);assert.deepEqual([...output],[1,0x21,5,0,9]);
});

test('실제 이전 소켓의 미소비·로그인 예외는 OS를 닫고 pending을 복구하지 않는다',async(t)=>{
    let selected=0;const runtime=await actual(t,async(token,mode,packet)=>{selected=read(packet,41);throw new Error('CCh login IO');});assert.equal(runtime.peer.send(request()),47);await assert.rejects(()=>until(async()=>{await runtime.transport.receiveOne(runtime.pending);return false;}),/CCh login IO/u);assert.equal(runtime.state.pending[1],0);assert.equal(runtime.state.pendingCount,1);assert.throws(()=>runtime.login.claimSocket(selected),/생존 socket/u);await until(()=>runtime.peer.receive(new Uint8Array(1))===-1);assert.equal(runtime.transport.callbacksActive(),false);
});
