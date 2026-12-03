// 실제 CPP 준비 본문 관측과 종료/시작/퇴장 선택 경계·현재 조회 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS as send} from '../src/root/challenge-send.js';
import {ROOT_CHALLENGE_CONTROL_OPERATIONS as control} from '../src/root/challenge-battle-control.js';
import {ROOT_CHALLENGE_READY_OPERATIONS as ready} from '../src/root/challenge-ready.js';
import {readRootField as read,putRootField as put,putRootText,writeRootChallengeHeader as header} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';

// 같은 실제 CCh/전송/등록표를 사용한다. 이 검사 구성에 미연결인 전투 시작 본문을 성공값으로 등록하지 않는다.
function scene(t,overrides={}) {
    const state=createRootConnectionState(),log=[],transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>0,captureNow:()=>0,record:()=>{},log:()=>{},assertion:(expression,file,line)=>log.push('assert:'+line+':'+expression+'\n')},{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),runtime=new RootChallengeRuntime(state,transport,store,{}, {},{game:0},null,{log:(level,text)=>log.push(level+':'+text)},{...send,...control,...ready,...overrides}),challenge=store.create();put(store.bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;runtime.installPacketObservers();const battle=runtime.battle(challenge,1);put(battle,0,1);put(battle,4,1);
    // master1/참가자2의 이름·subscriber·소속과 명단 자리를 맞춘다.
    for(let member=1;member<=2;member++){const player=runtime.player(challenge,member);put(player,0,member);put(player,4,41+member);putRootText(player,0x26,member===1?'Alice':'Bob');put(player,0x64,member===1?5:3);put(player,0xa4,1);put(player,0xa8,member-1);put(battle,0x20+(member-1)*4,member);}
    t.after(()=>{store.dispose();transport.dispose();});return{state,log,transport,store,runtime,challenge};
}
// 현재1Fh의 subscriber/flags 입력이다.
function request(subscriber=42,flags=0) { const input=new Uint8Array(12);header(input,0x1f,12);put(input,4,subscriber);put(input,8,flags);return input; }
// 실제 callback을 임의 대기 시간 없이 시험이 직접 완료한다.
function deferred() { let resolve,reject;const promise=new Promise((done,fail)=>{resolve=done;reject=fail;});return{promise,resolve,reject}; }
// 전체 바이트/로그를 독립 CPP 출력과 같은 hex로 비교한다.
const hex=(bytes)=>Buffer.from(bytes).toString('hex');
// 직접 처리14사례의 기대값은 실제 CPP 실행 TSV에서 읽는다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-ready-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-ready-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));

test('CPP 준비 직접 처리14사례의 전체 CCh/scratch/입력·로그와 늦은 범위 실패가 같다',async(t)=>{
    assert.equal(rows.length,14);assert.equal(metadata.rows,14);assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);
    // 각 행은 독립 실제 owner와 현재 초기 입력으로 실행한다.
    for(const row of rows){
        const mode=Number(row[0]),s=scene(t),{runtime,challenge}=s,input=mode===9?runtime.sharedPacket().subarray(0,12):new Uint8Array(12);input.set(request());const caller=mode===10||mode===12?40:1;
        if(mode===0||mode===12)put(input,4,999);if(mode===1||mode===13)put(input,4,0);if(mode===2)put(runtime.player(challenge,1),0xa4,10);if(mode===3)put(input,8,0x4002);if(mode===4||mode===10)put(input,8,2);if(mode===5)put(input,8,0x10);if(mode===6){put(input,8,0x12);put(runtime.player(challenge,2),0x64,1);}
        if(mode===7||mode===8||mode===11){put(input,4,43);put(input,8,mode===7?0xffffffff:2);put(runtime.player(challenge,1),0x64,1);}if(mode===9)put(input,8,0x4000);if(mode===11)put(runtime.player(challenge,2),0xa4,0);if(mode===13){put(input,8,0xffffffff);put(runtime.player(challenge,1),0x64,1);}
        if(row[1]==='ok')await invokeRootPacketDirect(s.transport.packetHandlers(),0x1f,256+caller,null,input);else await assert.rejects(()=>invokeRootPacketDirect(s.transport.packetHandlers(),0x1f,256+caller,null,input),/범위/u);
        assert.equal(hex(s.store.bytes(challenge)),row[2],mode+' CCh');assert.equal(hex(runtime.sharedPacket()),row[3],mode+' scratch');assert.equal(hex(input),row[4],mode+' input');assert.equal(hex(Buffer.from(s.log.join(''))),row[5],mode+' log');
    }
});

test('미발견 대상의 실제 종료 완료 뒤에만 Kicking 로그를 쓰고 실패는 전파한다',async(t)=>{
    const s=scene(t),hold=deferred(),entered=deferred();put(s.store.bytes(s.challenge),0x2adc,77);s.transport.terminate=async(token)=>{assert.equal(token,77);entered.resolve();await hold.promise;};const pending=s.runtime.invoke('readyParticipant',s.challenge,1,request(999));await entered.promise;assert.equal(s.log.length,1);hold.resolve();await pending;assert.equal(s.log.at(-1),'0:Kicking Player\n');s.transport.terminate=async()=>{throw new Error('terminate IO');};await assert.rejects(()=>s.runtime.invoke('readyParticipant',s.challenge,1,request(999)),/terminate IO/u);assert.match(s.log.at(-1),/could not find player/u);
});

test('준비된 시작 요청은 현재 target 전투의 시작 API를 await하고 후속22h를 만들지 않는다',async(t)=>{
    const hold=deferred(),entered=deferred(),s=scene(t,{startBattle:async(runtime,challenge,battle)=>{assert.equal(challenge,s.challenge);assert.equal(battle,1);assert.equal(read(runtime.player(challenge,1),0x64),0x17);entered.resolve();await hold.promise;}});const pending=s.runtime.invoke('readyParticipant',s.challenge,1,request(42,0x12));await entered.promise;assert.equal(s.runtime.sharedPacket()[1],0);hold.resolve();await pending;assert.equal(s.runtime.sharedPacket()[1],0);
});

test('선택된 퇴장 본문이 없으면 금지16칸의 앞선 이동만 남기고 성공 방송을 합성하지 않는다',async(t)=>{
    const s=scene(t),battle=s.runtime.battle(s.challenge,1);
    //16칸의 현재 금지 목록은 고정 입력으로 독립 작성한다.
    for(let index=0;index<16;index++)put(battle,0x10c+index*4,100+index);
    s.runtime.broadcast=()=>{throw new Error('미연결 뒤 방송 금지');};await assert.rejects(()=>s.runtime.invoke('readyParticipant',s.challenge,1,request(42,8)),/하위 본문 미연결:sailOut/u);assert.deepEqual(Array.from({length:16},(_,index)=>read(battle,0x10c+index*4)),[101,102,103,104,105,106,107,108,109,110,111,112,113,114,115,42]);
});

test('reset 송신 뒤 현재 subscriber의 소속이 다르면 퇴장/금지 쓰기를 실행하지 않는다',async(t)=>{
    const s=scene(t),input=request(42,0x4008),battle=s.runtime.battle(s.challenge,1);let sends=0;s.runtime.sendBattle=async()=>{await Promise.resolve();sends++;put(input,4,43);put(input,8,8);put(s.runtime.player(s.challenge,2),0xa4,2);};await s.runtime.invoke('readyParticipant',s.challenge,1,input);assert.equal(sends,2);assert.ok(battle.subarray(0x10c,0x14c).every((byte)=>byte===0));assert.equal(s.runtime.sharedPacket()[4],2);
});

test('reset은 각 await 뒤 현재 다음 명단/소속을 읽고 초기 target 전투의 현재 명단에 최종 변경을 보낸다',async(t)=>{
    const s=scene(t),hold=deferred(),entered=deferred(),battle=s.runtime.battle(s.challenge,1),third=s.runtime.player(s.challenge,3),destinations=[],sent=[];put(third,0,3);put(third,0x64,3);let calls=0;s.runtime.sendBattle=async(challenge,destination,packet)=>{destinations.push([destination,packet[4]]);if(!calls++){entered.resolve();await hold.promise;put(battle,0x24,3);put(s.runtime.player(s.challenge,1),0xa4,2);}};s.runtime.send=async(challenge,participant)=>{await Promise.resolve();sent.push(participant);};const pending=s.runtime.invoke('readyParticipant',s.challenge,1,request(42,0x4002));await entered.promise;assert.equal(read(s.runtime.player(s.challenge,2),0x64),3);hold.resolve();await pending;assert.deepEqual(destinations,[[1,1],[2,3]]);assert.deepEqual(sent,[1,3]);assert.equal(read(third,0x64),1);assert.equal(read(s.runtime.player(s.challenge,2),0x64),3);
});
