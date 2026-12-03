// 실제 Root 등록표/188BYTE mirror의 직접·네트워크 공통 경로와 현재 모드/표 변경·await를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RootRouting} from '../src/root/routing.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';
import {readRootField as read,putRootField as put,rootChallengePacket} from '../src/root/challenge-detail.js';

// 같은 실제 transport 등록표와 명시 입력 CCh 물리를 사용한다. 전체 ChallengeStore/게임 구현으로 세지 않는다.
function scene(t) {
    const state=createRootConnectionState(),events=[],challenges=new Map([[11,new Uint8Array(0x2b80)],[22,new Uint8Array(0x2b80)]]),defaults={identity:new Uint8Array(6).fill(7),core:new Uint8Array(10).fill(8),position:new Uint8Array(8).fill(9)};
    const transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>{throw new Error('직접 호출 시각 금지');},captureNow:()=>1,record:()=>{throw new Error('직접 호출 기록 금지');},assertion:(...args)=>events.push(['assert',...args]),exit:(code)=>events.push(['exit',code]),log:()=>{}},{}),hooks={log:(...args)=>events.push(['log',...args]),participantClock:()=>123},routing=new RootRouting(state,transport,{bytes:(token)=>{const bytes=challenges.get(token);if(!bytes)throw new RangeError('현재 CCh token');return bytes;}},defaults,hooks);state.challengeStateCount=3;state.challenges[1]=11;state.challenges[2]=22;t.after(()=>transport.dispose());return{state,events,challenges,defaults,transport,hooks,routing};
}
// 같은 CCh 물리의 지정188BYTE 참가자를 빌린다.
const player=(bytes,index)=>bytes.subarray(0xd78+index*188,0xd78+(index+1)*188);
// 실제17h 고정14BYTE 요청이며 가입/삭제·signed존/가입자의wire 레벨을 쓴다.
function change(adding,zone=1,subscriber=42,level=19) { const packet=rootChallengePacket(0x17,14,14);put(packet,4,adding,1);put(packet,5,zone);put(packet,9,subscriber);put(packet,13,level,1);return packet; }
// 비동기 receiver의 복귀를 시험에서 직접 제어한다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }

test('17h는 같은 실제 표에 길이14/버전1·NULL 직접 receiver를 등록하고 원격 첫 빈1..39를 초기화한다',async(t)=>{
    const{routing,transport,state,challenges,events}=scene(t),bytes=challenges.get(11),first=player(bytes,0),busy=player(bytes,1),selected=player(bytes,2);first.fill(0xa5);put(busy,0x64,1);selected.fill(0xa5);put(selected,0x64,0);const before=selected.slice();routing.install();const registration=transport.packetHandlers().registration(0x17);assert.equal(registration.length,14);assert.equal(registration.version,1);assert.equal(registration.mismatch,0);assert.equal(typeof registration.packetObserver,'function');assert.equal(typeof registration.directReceive,'function');
    state.modeFlags=2;await invokeRootPacketDirect(transport.packetHandlers(),0x17,0,null,change(1));assert.equal(read(selected,0),2);assert.equal(read(selected,4),42);assert.equal(selected[0x26],0);assert.deepEqual(selected.subarray(0x27,0x4e),before.subarray(0x27,0x4e));assert.deepEqual([...selected.subarray(0x4e,0x54)],Array(6).fill(7));assert.deepEqual([...selected.subarray(0x54,0x5e)],Array(10).fill(8));assert.equal(selected[0x5e],19);assert.equal(read(selected,0x64),1);assert.equal(read(selected,0x6c),123);assert.deepEqual([...selected.subarray(0x9c,0xa4)],Array(8).fill(9));assert.deepEqual([...first],Array(188).fill(0xa5));assert.equal(read(busy,0x64),1);assert.deepEqual(events,[['log',29,'RootNotifyPlayerChange: id == 0, chalId == 1\n']]);
});

test('삭제는 비활성0번도 포함한 첫 subscriber만 지우고 로컬 CCh/가득 찬 가입은 보존한다',(t)=>{
    const{routing,challenges}=scene(t),bytes=challenges.get(11);player(bytes,0).fill(17);player(bytes,1).fill(18);put(player(bytes,0),4,42);put(player(bytes,1),4,42);routing.receiveChange(0,change(0));assert.deepEqual([...player(bytes,0)],Array(188).fill(0));assert.equal(player(bytes,1)[0],18);
    put(bytes,4,1);const before=bytes.slice();routing.receiveChange(0,change(1));assert.deepEqual(bytes,before);put(bytes,4,0);
    // 모든 실제 가입 가능 칸을 활성화해 잘못된 신규 참가자 생성/clock 선택을 막는다.
    for(let index=1;index<40;index++)put(player(bytes,index),0x64,1);
    const full=bytes.slice();routing.receiveChange(0,change(1));assert.deepEqual(bytes,full);
});

test('종료·음수 sender·signed/개수/물리 존과 로그 callback 뒤 현재 표를 원문 순서대로 처리한다',(t)=>{
    const{routing,state,events,hooks,challenges,transport}=scene(t);routing.receiveChange(-1,new Uint8Array());assert.deepEqual(events.pop(),['log',9,'RootNotifyPlayerChange received from invalid transceiver, id == -1\n']);state.exitRequested=1;assert.throws(()=>routing.receiveChange(-1,new Uint8Array()),/_exit/u);assert.deepEqual(events.pop(),['exit',0]);state.exitRequested=0;
    routing.receiveChange(0,change(1,-1));assert.equal(events.at(-1)[2],'notify player change came from unexpected challenge state id\n');state.challengeStateCount=100;assert.throws(()=>routing.receiveChange(0,change(1,51)),/표 물리/u);state.challengeStateCount=3;
    hooks.log=(level)=>{if(level===29)state.challenges[1]=22;};routing.receiveChange(0,change(1));assert.equal(read(player(challenges.get(11),1),0x64),0);assert.equal(read(player(challenges.get(22),1),4),42);transport._hooks.assertion=(expression,file,line)=>events.push([expression,file,line]);routing.rootPostChange();assert.deepEqual(events.at(-1),['smModeFlags & smROOT','c:\\ns\\r\\r.cpp',358]);
});

test('Relay는 진단 뒤 현재 일반1번을 await하고 Root는 현재 등록을 sender0/NULL·무검증으로 직접 호출한다',async(t)=>{
    const{routing,state,transport,events}=scene(t),hold=deferred(),entered=deferred(),packet=rootChallengePacket(0x21,5,5);transport._hooks.assertion=(...args)=>{events.push(['assert',...args]);state.transceivers[1]=77;};transport.send=async(token,bytes)=>{events.push(['send',token,bytes]);entered.resolve();await hold.promise;events.push('sent');};const pending=routing.relay(999,packet);await entered.promise;assert.equal(events[1][1],77);assert.equal(events.includes('sent'),false);hold.resolve();await pending;assert.equal(events.at(-1),'sent');
    state.modeFlags=6;const dispatch=transport.packetHandlers();dispatch.requireLength(0x21,99);dispatch.version(0x21,7,255);dispatch.registerDirect(0x21,async(sender,connection,bytes)=>{assert.equal(sender,0);assert.equal(connection,null);assert.equal(bytes,packet);await Promise.resolve();events.push('direct');});await routing.relay(0,packet);assert.equal(events.at(-1),'direct');await routing.relay(0,Uint8Array.of(0,0x7f));await routing.relay(0,Uint8Array.of(0,0x80));await routing.relay(0,Uint8Array.of(0,0));await routing.relay(0,Uint8Array.of(0,0xff));
    const lease=dispatch.registrations.bindSession({});dispatch.registerDirect(0x21,()=>{throw new Error('receiver IO');});await assert.rejects(()=>routing.relay(0,packet),/receiver IO/u);lease.detach();assert.equal(lease.active,false);assert.doesNotThrow(()=>dispatch.registrations.resetCallbacks());
});
