// 실제 CCh store/등록표의 공유 scratch·현재 token/물리 전투·수신 대여·종료 순서를 검사한다. 실제로 연결하지 않는 하위 본문은 명시 계약이다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {readRootField as read,putRootField as put,rootChallengePacket} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';

// 실제 물리/표를 공유하며 이 시험에서 선택하지 않는 IO/시계/난수 본체는 만들지 않는다.
function scene(t,operations={}) {
    const state=createRootConnectionState(),events=[],transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>{throw new Error('직접 시각 금지');},captureNow:()=>1,record:()=>{throw new Error('직접 기록 금지');},assertion:(...args)=>events.push(['assert',...args]),log:()=>{}},{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),runtime=new RootChallengeRuntime(state,transport,store,{}, {news:null,newsChecksum:0},{game:0},null,{log:(...args)=>events.push(['log',...args])},operations),challenge=store.create();state.challenges[1]=challenge;t.after(()=>{store.dispose();transport.dispose();});return{state,events,transport,store,runtime,challenge};
}
// receiver await를 명시적으로 제어한다.
function deferred() { let resolve;const promise=new Promise((done)=>{resolve=done;});return{promise,resolve}; }

test('같은 CCh view/5000BYTE scratch는 현재 길이의 헤더만 쓰고 기존 본문·주변 물리를 보존한다',(t)=>{
    const{runtime,transport,store,challenge}=scene(t),scratch=runtime.sharedPacket();assert.equal(scratch.length,5000);assert.ok(scratch.every((byte)=>byte===0));scratch.fill(0xa5);transport.packetHandlers().requireLength(0x20,17);assert.equal(runtime.shared(0x20),scratch);assert.deepEqual([...scratch.subarray(0,6)],[1,0x20,17,0,165,165]);transport.packetHandlers().requireLength(0x20,0xffff);runtime.shared(0x20);assert.equal(read(scratch,2,2),4);const player=runtime.player(challenge,39),battle=runtime.battle(challenge,9);assert.equal(player.length,188);assert.equal(battle.length,344);put(player,4,123);assert.equal(read(store.bytes(challenge),0xd78+39*188+4),123);assert.throws(()=>runtime.player(challenge,40),/40칸/u);assert.throws(()=>runtime.player(challenge,-1),/40칸/u);assert.throws(()=>runtime.battle(challenge,10),/10칸/u);assert.throws(()=>runtime.login(challenge,1,new Uint8Array()),/하위 본문 미연결:login/u);assert.throws(()=>runtime.tick(challenge),/하위 본문 미연결:tick/u);
});

test('Broadcast는 진단/await 뒤 현재 token을 다시 읽고 SendBattle은 논리10칸 대신 실제 DWORD 물리로 조회한다',async(t)=>{
    const{runtime,transport,store,challenge,events}=scene(t),bytes=store.bytes(challenge),packet=rootChallengePacket(0x21,6,6);put(bytes,0x2ad8,11);put(bytes,0x2adc,22);put(runtime.player(challenge,1),0x64,1);transport._hooks.assertion=(expression,file,line)=>{events.push(['assert',expression,file,line]);put(bytes,0x2ad8,33);};transport.send=async(token,current)=>{assert.equal(current,packet);events.push(['send',token]);await Promise.resolve();if(token===33)put(bytes,0x2adc,44);};await runtime.broadcast(challenge,packet);assert.deepEqual(events,[['assert','chalPlayer[i].isValid()','c:\\ns\\o\\ch.cpp',2253],['send',33],['send',44]]);
    put(bytes,0xd78,1);put(bytes,0xd78+0x20,1);put(bytes,0x2ad8,0);events.length=0;await runtime.sendBattle(challenge,10,packet);assert.deepEqual(events,[['send',44]]);await assert.rejects(()=>runtime.sendBattle(challenge,0xffffffff,packet),/물리/u);
});

test('20종 observer/길이와 NULL mutable receiver는 실제 Session 핀을 await 동안 유지하며83은 수신 전용이다',async(t)=>{
    const hold=deferred(),entered=deferred(),operations={receiveChat:async(runtime,sender,packet)=>{assert.equal(sender,0xffffffff);packet[4]=7;entered.resolve();await hold.promise;},receiveBattleControl:(runtime,type,sender,packet)=>{assert.equal(type,0x83);assert.equal(sender,256);packet[4]=9;}},s=scene(t,operations),dispatch=s.transport.packetHandlers(),lease=dispatch.registrations.bindSession({});s.runtime.installPacketObservers();operations.receiveChat=()=>{throw new Error('구성 뒤 외부 교체 금지');};assert.equal(dispatch.registration(0x41).version,1);assert.equal(dispatch.registration(0x83).version,0);assert.equal(dispatch.registration(0x83).packetObserver,null);assert.equal(dispatch.registration(0x83).length,176);assert.equal(dispatch.registration(0x88).length,98);assert.equal(dispatch.registration(0x1b).length,38);assert.equal(dispatch.registration(0x24).length,5);assert.equal(dispatch.registration(0x25).length,8);
    const packet=rootChallengePacket(0x41,20),pending=invokeRootPacketDirect(dispatch,0x41,0xffffffff,null,packet);await entered.promise;assert.equal(lease.calls,1);assert.equal(packet[4],7);hold.resolve();await pending;assert.equal(lease.calls,0);const control=rootChallengePacket(0x83,176,176);await invokeRootPacketDirect(dispatch,0x83,256,null,control);assert.equal(control[4],9);lease.detach();assert.doesNotThrow(()=>dispatch.registrations.resetCallbacks());
});

test('EndParticipant는 기존 전투 snapshot·현재 연결 close/0·삭제 명단 뒤 기존 전투 master 순서를 지킨다',async(t)=>{
    const operations={notifyRoot:async(runtime,challenge,participant,joined,level)=>{assert.equal(joined,false);assert.equal(level,0);await Promise.resolve();runtime._hooks.trace.push('notify');put(runtime._store.bytes(challenge),0x2adc,12);},deletePlayer:(runtime,challenge,participant)=>{runtime._hooks.trace.push('delete');runtime.player(challenge,participant).fill(0);},updateBattleMaster:async(runtime,challenge,battle)=>{runtime._hooks.trace.push(['master',battle]);}},s=scene(t,operations),bytes=s.store.bytes(s.challenge);s.runtime._hooks.trace=s.events;put(s.runtime.player(s.challenge,1),0xa4,2);put(s.runtime.player(s.challenge,2),0x64,1);put(bytes,0x2adc,11);put(bytes,0x2ae0,22);s.runtime._hooks.log=(level,text)=>{s.events.push(['log',level,text]);if(text==='Terminating 1\n')put(s.runtime.player(s.challenge,1),0xa4,5);};s.transport.socketFlags=(token)=>{assert.equal(token,12);s.events.push('flags');return 0x2000;};s.transport.close=(token)=>{assert.equal(token,12);s.events.push('close');};s.transport.send=async(token,packet)=>{assert.equal(token,22);assert.equal(read(bytes,0x2adc),0);assert.deepEqual([...packet.subarray(0,6)],[1,0x21,4,0,1,1]);await Promise.resolve();s.events.push('broadcast');};await s.runtime.endParticipant(s.challenge,1);assert.deepEqual(s.events,[['log',29,'Terminating 1\n'],'notify','delete','flags',['log',29,'Remote Shutdown 1\n'],'close','broadcast',['master',2]]);
});

test('선택된 종료 하위 본문 실패는 앞선 통지만 남기며 연결/명단을 성공 처리하지 않는다',async(t)=>{
    const s=scene(t,{notifyRoot:async(runtime)=>{runtime._hooks.trace.push('notify');},deletePlayer:()=>{throw new Error('delete IO');}});s.runtime._hooks.trace=s.events;put(s.store.bytes(s.challenge),0x2adc,11);s.transport.close=()=>{throw new Error('close까지 가면 안 됨');};await assert.rejects(()=>s.runtime.endParticipant(s.challenge,1),/delete IO/u);assert.equal(read(s.store.bytes(s.challenge),0x2adc),11);assert.deepEqual(s.events,[['log',29,'Terminating 1\n'],'notify']);
});
