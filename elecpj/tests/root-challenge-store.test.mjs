// CCh 실제 물리/token·배치/부분 실패·현재40연결 순회와 실제 UDP/Transport Pump 접합을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {RootTransceiverCallGuard} from '../src/root/transceiver-internals.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {putRootField as put,readRootField as read} from '../src/root/challenge-detail.js';
import {RootAddressCodec} from '../src/root/address-codec.js';

// 실제 Node main socket은 마지막 시험에서만 사용한다.
const {RootSocketDevice}=createRequire(import.meta.url)('../main/root-socket-device.js');
// 같은 실제 transport/등록표와 명시 allocator 입력이다. 미작성 tail은0으로 대체하지 않는다.
function scene(t,allocate=(length)=>new Uint8Array(length).fill(0xa5)) {
    const state=createRootConnectionState(),events=[],transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>1,captureNow:()=>1,record:()=>{},assertion:(...args)=>events.push(['assert',...args]),log:()=>{}},{}),store=new RootChallengeStore(state,transport,allocate);t.after(()=>{store.dispose();transport.dispose();});return{state,transport,store,events};
}
// 실제 callback 완료를 시험에서 직접 제어한다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }
// 실제 OS 수신/준비 결과만 유한하게 조회한다.
async function until(readValue) { const deadline=performance.now()+10000;while(performance.now()<deadline){const value=await readValue();if(value)return value;await new Promise((resolve)=>setTimeout(resolve,5));}throw new Error('실제 CCh Pump 준비 기한 초과'); }

test('Root 최초 배치는 현재 count로 단일 프로세스/실제 index·flags를 쓰고 같은 geometry/token을 재사용하지 않는다',(t)=>{
    const{state,store,events}=scene(t),options={challengeStatesPerProcess:9};store.initializeRoot(options,()=>{throw new Error('비Root 로그 금지');});assert.equal(options.challengeStatesPerProcess,9);state.modeFlags=2;state.challengeStateCount=3;store.processOwners().fill(7);const geometry=store.geometry();store.initializeRoot(options,(...args)=>events.push(['log',...args]));assert.equal(options.challengeStatesPerProcess,3);assert.equal(state.modeFlags,6);assert.deepEqual(events,[['log',0,'rootServerNumChalStates = 3\n'],['log',0,'rootServerNumChalStatesPP = 9\n']]);assert.deepEqual([...store.processOwners().subarray(0,5)],[0,0,0,7,7]);const first=state.challenges[1],second=state.challenges[2],bytes=store.bytes(first);assert.equal(read(bytes,0),1);assert.equal(read(bytes,4),3);assert.deepEqual([...bytes.subarray(0x2b7c)],[165,165,165,165]);assert.equal(store.bytes(first),bytes);assert.equal(read(store.bytes(second),0),2);store.shutdown();assert.equal(state.challenges[1],0);assert.throws(()=>store.bytes(first),/생존 CCh/u);const next=store.create();assert.ok(next>second);assert.equal(store.geometry(),geometry);assert.equal(geometry.initialized,1);
});

test('0/초과 count·allocator 실패/별칭은 앞선 실제 배치/옵션/물리만 남긴다',(t)=>{
    let calls=0,shared;const{state,store,events}=scene(t,(length)=>{calls++;if(calls===2)throw new Error('allocate IO');if(calls===4)return shared;const bytes=new Uint8Array(length).fill(255);if(calls===1)shared=bytes;return bytes;}),options={challengeStatesPerProcess:9};state.modeFlags=2;assert.throws(()=>store.initializeRoot(options,()=>{}),/0 나누기/u);assert.equal(options.challengeStatesPerProcess,0);state.challengeStateCount=3;assert.throws(()=>store.initializeRoot(options,()=>{}),/allocate IO/u);const token=state.challenges[1];assert.ok(token);assert.equal(state.challenges[2],0);assert.equal(read(store.bytes(token),4),3);assert.equal(store.create(),token+1);const before=shared.slice();assert.throws(()=>store.create(),/물리 별칭/u);assert.deepEqual(shared,before);state.challengeStateCount=52;store.processOwners().fill(8);assert.throws(()=>store.initializeRoot(options,()=>{}),/51칸/u);assert.equal(options.challengeStatesPerProcess,52);assert.ok(store.processOwners().every((value)=>value===0));assert.equal(events.at(-1)[3],2015);state.challengeStateCount=3;
});

test('Network hook은 값 복사/current40칸·await 뒤 다음 token을 쓰고 close 실패는 앞선0만 남긴다',async(t)=>{
    const{state,transport,store}=scene(t),token=store.create(),bytes=store.bytes(token),events=[],hold=deferred(),entered=deferred(),upper=Object.freeze({marker:7});put(bytes,0x2ad8,11);put(bytes,0x2adc,22);transport.receiveOne=async(current,dispatch)=>{events.push(['receive',current,dispatch]);if(current===11){entered.resolve();await hold.promise;}};transport.flush=(current)=>events.push(['flush',current]);const hooks=store.bindNetwork(upper);assert.equal(hooks.marker,7);assert.equal(upper.receiveChallenge,undefined);assert.equal(hooks.challengeConnection(token,0),11);const pending=hooks.receiveChallenge(token);await entered.promise;put(bytes,0x2adc,33);hold.resolve();await pending;hooks.sendChallenge(token);assert.deepEqual(events,[['receive',11,true],['receive',33,true],['flush',11],['flush',33]]);state.challenges[1]=token;transport.close=(current)=>{events.push(['close',current]);if(current===33)throw new Error('close IO');};assert.throws(()=>store.shutdown(),/close IO/u);assert.equal(read(bytes,0x2ad8),0);assert.equal(read(bytes,0x2adc),33);assert.equal(state.challenges[1],token);assert.equal(store.bytes(token),bytes);transport.close=(current)=>events.push(['close-ok',current]);store.shutdown();assert.equal(state.challenges[1],0);assert.throws(()=>store.bytes(token),/생존 CCh/u);
});

test('활동 중 정상/최종 정리를 거부하며 최종 정리는 자기 별칭만 지우고0번/orphan도 소유권 반납한다',(t)=>{
    const{state,transport,store}=scene(t),own=store.create(),orphan=store.create();state.challenges[0]=own;state.challenges[1]=777;const guard=new RootTransceiverCallGuard(transport);try{assert.throws(()=>store.shutdown(),/callback/u);assert.throws(()=>store.dispose(),/callback/u);assert.equal(store.bytes(orphan).length,0x2b80);}finally{guard.release();}state.challenges[1]=0;store.shutdown();assert.equal(store.bytes(own).length,0x2b80);state.challenges[1]=777;store.dispose();assert.equal(state.challenges[0],0);assert.equal(state.challenges[1],777);assert.throws(()=>store.bytes(orphan),/반납된/u);assert.throws(()=>store.create(),/반납된/u);
});

test('실제 CCh의40token Network hook은 같은 UDP Select/ReceiveOne/flush와 정상 close에 연결된다',async(t)=>{
    // 실제 소켓과 전송 owner를 만들어 CCh의 40개 token 갱신이 UDP Select와 수신에 이어지는지 확인한다.
    const devices=[],make=()=>{const socket=new RootSocketDevice();devices.push(socket);return socket;},state=createRootConnectionState(),network=createRootNetworkState(),events=[],transport=new RootTransceiverTransport(state,network,{now:()=>1,captureNow:()=>1,record:()=>{},assertion:()=>{throw new Error('unexpected assert');},log:()=>{}},{createSocket:make,select:RootSocketDevice.select}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255));t.after(async()=>{store.dispose();transport.dispose();for(const socket of devices)socket.close();await Promise.all(devices.map((socket)=>socket.waitClosed()));});const challenge=store.create();state.challenges[1]=challenge;const id=await transport.openDatagram(0),token=state.transceivers[id],node=transport._get(token),local=node.socket.localAddress();state.transceivers[id]=0;put(store.bytes(challenge),0x2ad8,token);transport.packetHandlers().requireLength(0x21,0xffff);transport.packetHandlers().version(0x21,1,0);transport.packetHandlers().register(0x21,()=>events.push('received'));const peer=make();assert.equal(await peer.openDatagram(0),true);assert.equal(await peer.sendTo(Uint8Array.of(1,0x21,5,0,9),new RootAddressCodec().parse('udp,127.0.0.1:'+((local[2]<<8)|local[3]))),5);await until(async()=>{const result=await transport.pump(0,store.bindNetwork({auxiliaryActive:()=>false}));assert.equal(result.challengeParticipants,1);assert.equal(result.sockets,1);return events.includes('received');});store.shutdown();assert.equal(node.destroyed,true);assert.equal(state.challenges[1],0);assert.equal(transport.tokenFor(node.connection),0);
});
