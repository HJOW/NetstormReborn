// 실제188/344BYTE의 생성 후속·전투 버전/master/삭제와 실제 Root 통지 연결을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {RootRouting} from '../src/root/routing.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS as send} from '../src/root/challenge-send.js';
import {ROOT_CHALLENGE_PARTICIPANT_OPERATIONS as participants} from '../src/root/challenge-participants.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {readRootField as read,putRootField as put,putRootText,rootTextBytes,rootChallengePacket} from '../src/root/challenge-detail.js';

// 같은 실제 CCh store/실행 부모를 쓰고 선택된 외곽 주소·시계만 명시한다.
function scene(t,overrides={}) {
    const state=createRootConnectionState(),events=[],transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>1,captureNow:()=>1,record:()=>{},log:()=>{},assertion:(...args)=>events.push(['assert',...args])},{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),hooks={participantClock:()=>123,markedSubscriber:()=>false,addressText:()=>'tcp,x',log:(...args)=>events.push(['log',...args])},runtime=new RootChallengeRuntime(state,transport,store,{}, {},{game:0},null,hooks,{...send,...participants,...overrides}),challenge=store.create();state.challenges[1]=challenge;put(store.bytes(challenge),0,1);transport.connection=()=>({address:new Uint8Array(20)});t.after(()=>{store.dispose();transport.dispose();});return{state,events,transport,store,hooks,runtime,challenge};
}
// 실제1Ch 고정 필드와 첫NUL 이름을 입력한다.
function request() { const bytes=rootChallengePacket(0x1c,64,64);put(bytes,4,10,2);put(bytes,6,71,2);put(bytes,8,78,2);put(bytes,10,5,1);put(bytes,11,42);bytes.set([1,2,3,4,5,6],20);bytes.set([10,11,12,13,14,15,16,17,18,19],26);put(bytes,36,27,1);put(bytes,37,0x1b00);putRootText(bytes,46,'a b');return bytes; }
// 현재 이름은 로그 확인에만 UTF-8로 해석한다.
const text=(bytes,at)=>new TextDecoder().decode(rootTextBytes(bytes,at));

test('로컬 InitializePlayer는 위치 snapshot/현재 clock·marked/주소 뒤 버전/레벨 지정 필드만 쓴다',(t)=>{
    const{runtime,store,hooks,transport,challenge}=scene(t),input=request(),player=runtime.player(challenge,1),point=store.geometry().grid[1].slice();put(store.bytes(challenge),0x2adc,77);hooks.participantClock=()=>{put(input,11,99);input.fill(7,20,26);store.geometry().grid[1].fill(-99);return 123;};hooks.markedSubscriber=(subscriber)=>{assert.equal(subscriber,99);return true;};transport.connection=(token)=>{assert.equal(token,77);return{address:new Uint8Array(20)};};runtime.invoke('initializePlayer',challenge,1,input);assert.equal(read(player,0),1);assert.equal(read(player,4),42);assert.equal(text(player,0x26),'ab');assert.equal(text(player,8),'tcp,x');assert.equal(read(player,0x6c),123);assert.equal(player[0x74],1);assert.deepEqual([...player.subarray(0x4e,0x54)],Array(6).fill(7));assert.deepEqual([...player.subarray(0x54,0x5e)],[10,11,12,13,14,15,16,17,18,19]);assert.deepEqual([...new Float32Array(player.slice(0x9c,0xa4).buffer)],[...point]);assert.equal(read(player,0xb0,2),10);assert.equal(read(player,0xb2,2),71);assert.equal(read(player,0xb4,2),78);assert.equal(read(player,0xac),5);assert.equal(player[0x5e],27);assert.equal(read(player,0x64),0x1901);
});

test('주소30BYTE/선택 hook 실패는 생성자/marked 앞선 쓰기와 후속 버전 미작성을 보존한다',(t)=>{
    const{runtime,store,hooks,challenge}=scene(t),player=runtime.player(challenge,1);player.fill(17);put(store.bytes(challenge),0x2adc,77);hooks.markedSubscriber=()=>true;hooks.addressText=()=>'a'.repeat(30);assert.throws(()=>runtime.invoke('initializePlayer',challenge,1,request()),/30BYTE/u);assert.equal(read(player,4),42);assert.equal(player[0x74],1);assert.equal(read(player,0xb0,2),0x1111);hooks.addressText=()=>new Uint8Array([97,0,98]);runtime.invoke('initializePlayer',challenge,1,request());assert.equal(text(player,8),'a');hooks.markedSubscriber=undefined;assert.throws(()=>runtime.invoke('initializePlayer',challenge,1,request()),/미연결/u);assert.equal(player[0x74],0);
});

test('전투 버전 집계는 실제8명·signed 최대-1/최소256과 유효성 진단의 복귀를 유지한다',(t)=>{
    const{runtime,challenge,events}=scene(t),battle=runtime.battle(challenge,1);put(battle,0,1);runtime.invoke('recalculateBattleVersions',challenge,1);assert.equal(read(battle,0x18),0xffffffff);assert.equal(read(battle,0x1c),256);put(battle,0x20,1);put(battle,0x24,2);put(runtime.player(challenge,1),0xb4,65535,2);put(runtime.player(challenge,1),0xb2,300,2);put(runtime.player(challenge,2),0xb4,42,2);put(runtime.player(challenge,2),0xb2,1,2);runtime.invoke('recalculateBattleVersions',challenge,1);assert.equal(read(battle,0x18),65535);assert.equal(read(battle,0x1c),1);put(battle,0,0);runtime.invoke('recalculateBattleVersions',challenge,1);assert.equal(events.at(-1)[3],1107);assert.throws(()=>runtime.invoke('recalculateBattleVersions',challenge,10),/10칸/u);assert.equal(events.at(-1)[3],1104);
});

test('master 후보는 진단 전 flags snapshot을 쓰고 선택 안내→옵션/ready→설명 순서를 await한다',async(t)=>{
    const{runtime,challenge,transport,events}=scene(t),battle=runtime.battle(challenge,1);put(battle,0,1);put(battle,0x20,1);put(battle,0x24,2);put(battle,0x28,3);put(runtime.player(challenge,1),0,1);put(runtime.player(challenge,2),0,2);put(runtime.player(challenge,3),0,3);put(runtime.player(challenge,1),0x64,0x800);put(runtime.player(challenge,2),0x64,0x2001);put(runtime.player(challenge,3),0x64,0x2801);battle.fill(17,0x10c,0x14c);battle.fill(18,0x40,0xe1);putRootText(battle,0xe1,'before');transport._hooks.assertion=(expression,file,line)=>{events.push(['assert',line]);put(runtime.player(challenge,1),0x64,1);};runtime.broadcast=async(c,packet)=>{await Promise.resolve();events.push(['broadcast',packet[1],packet[4],battle[0x40]]);};runtime.sendBattle=async(c,b,packet)=>{await Promise.resolve();events.push(['sendBattle',packet[4],read(runtime.player(challenge,packet[4]),0x64)]);};await runtime.invoke('updateBattleMaster',challenge,1);assert.deepEqual(events,[['assert',5555],['broadcast',0x22,2,18],['sendBattle',1,1],['sendBattle',2,5],['sendBattle',3,0x801],['broadcast',0x71,0,0]]);assert.equal(battle[0x40],0);assert.ok(battle.subarray(0x41,0xe2).every((byte)=>byte===0));assert.ok(battle.subarray(0x10c,0x14c).every((byte)=>byte===0));
    events.length=0;put(runtime.player(challenge,1),0x64,5);await runtime.invoke('updateBattleMaster',challenge,1);assert.deepEqual(events,[['assert',5565]]);
});

test('삭제는 현재 전투 제거/버전/master 뒤 현재 이름·이유를 기록하고 로그 실패 전 물리는 유지한다',async(t)=>{
    const s=scene(t,{updateBattleMaster:async(runtime,challenge,battle)=>{await Promise.resolve();runtime._hooks.trace.push(['master',battle]);const player=runtime.player(challenge,1);put(player,4,99);put(player,0x64,0xa1);putRootText(player,0x26,'After');}}),player=s.runtime.player(s.challenge,1),battle=s.runtime.battle(s.challenge,1);s.hooks.trace=s.events;put(player,0x64,1);put(player,0xa4,1);put(player,0xa8,2);put(battle,0,1);put(battle,0x28,1);put(s.store.bytes(s.challenge),0x2adc,77);await s.runtime.invoke('deletePlayer',s.challenge,1);assert.equal(read(battle,0x28),0);assert.equal(read(battle,0x18),0xffffffff);assert.deepEqual(s.events,[['master',1],['log',0,'Logout by "After"[99]: newchal\n']]);assert.ok(player.every((byte)=>byte===0));assert.equal(read(s.store.bytes(s.challenge),0x2adc),77);await s.runtime.invoke('deletePlayer',s.challenge,0);assert.equal(s.events.at(-1)[2],'Cannot delete illegal player number 0\n');
    put(player,0x64,1);putRootText(player,0x26,'Keep');s.hooks.log=()=>{throw new Error('log IO');};const before=player.slice();await assert.rejects(()=>s.runtime.invoke('deletePlayer',s.challenge,1),/log IO/u);assert.deepEqual(player,before);
});

test('실제 RootRouting/17h·같은 CCh 참가자 삭제/종료 본문을 연결해 빈 연결의 반납을 수행한다',async(t)=>{
    const{runtime,store,transport,state,hooks,challenge,events}=scene(t),player=runtime.player(challenge,1);state.modeFlags=6;state.challengeStateCount=2;put(store.bytes(challenge),4,3);put(player,0,1);put(player,4,42);put(player,0x64,1);putRootText(player,0x26,'Alice');const routing=new RootRouting(state,transport,store,{}, {log:(...args)=>events.push(['rootlog',...args])});routing.install();hooks.relayRoot=(zone,packet)=>routing.relay(zone,packet);await runtime.endParticipant(challenge,1);assert.ok(player.every((byte)=>byte===0));assert.deepEqual(events,[['log',29,'Terminating 1\n'],['rootlog',29,'RootNotifyPlayerChange: id == 0, chalId == 1\n'],['log',0,'Logout by "Alice"[42]: disconnect\n']]);assert.equal(read(store.bytes(challenge),0x2adc),0);
});
