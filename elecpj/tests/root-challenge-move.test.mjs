// 실제 CPP 이동 receiver의 전체 바이트와 비동기 현재 상태·오류 응답/소속 보존을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS as send} from '../src/root/challenge-send.js';
import {ROOT_CHALLENGE_PARTICIPANT_OPERATIONS as participants} from '../src/root/challenge-participants.js';
import {ROOT_CHALLENGE_CONTROL_OPERATIONS as control} from '../src/root/challenge-battle-control.js';
import {ROOT_CHALLENGE_MOVE_OPERATIONS as move} from '../src/root/challenge-move.js';
import {readRootField as read,putRootField as put,putRootText,writeRootChallengeHeader as header} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';

// 같은 실제 저장소/전송/함수 표를 구성하고 OS 소켓은 열지 않는다.
function scene(t,overrides={}) {
    const state=createRootConnectionState(),log=[],transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>0,captureNow:()=>0,record:()=>{},log:()=>{},assertion:(expression,file,line)=>log.push('assert:'+line+':'+expression+'\n')},{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),options={},hooks={log:(level,text)=>log.push(level+':'+text),allocate:(length)=>Uint8Array.from({length},(_,at)=>0xa0+at)},runtime=new RootChallengeRuntime(state,transport,store,options,{}, {game:0},null,hooks,{...send,...participants,...control,...move,...overrides}),challenge=store.create();put(store.bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;runtime.installPacketObservers();
    const player=runtime.player(challenge,1);put(player,0,1);put(player,4,42);putRootText(player,0x26,'Sample');put(player,0x64,1);put(player,0xb0,10,2);put(player,0xb2,71,2);put(player,0xb4,78,2);
    // 실제 두 전투의 유효성/버전 기본값·옵션 입력이다.
    for(let battle=1;battle<=2;battle++){const record=runtime.battle(challenge,battle);put(record,0,1);put(record,4,battle);put(record,0x18,0xffffffff);put(record,0x1c,256);record[0x40]=3;record.set([11,22,33],0x41);}
    // 기존 master2·참가자3의 소속과 실제 명단 자리를 일치시킨다.
    for(let member=2;member<=3;member++){const record=runtime.player(challenge,member);put(record,0,member);put(record,4,40+member);put(record,0x64,member===2?5:3);put(record,0xb2,71,2);put(record,0xb4,78,2);put(record,0xa4,1);put(record,0xa8,member-2);put(runtime.battle(challenge,1),0x20+(member-2)*4,member);}
    t.after(()=>{store.dispose();transport.dispose();});return{state,log,transport,store,options,hooks,runtime,challenge};
}
// 실제1Eh 좌표/목적지/자리를 입력하며 좌표의 raw -0 비트를 보존한다.
function request(destination=1,slot=7) { const bytes=new Uint8Array(14);header(bytes,0x1e,14);put(bytes,4,0x80000000);put(bytes,8,0x3fa00000);put(bytes,12,destination,1);put(bytes,13,slot,1);return bytes; }
// 실제 CCh/로그를 CPP fixture의 hex와 비교한다.
const hex=(bytes)=>Buffer.from(bytes).toString('hex');
// 독립 CPP 실행에서 얻은18사례만 기대값으로 사용한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-move-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-move-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));

test('실제 CPP 이동18사례의 CCh/scratch/입력 전체 BYTE와 로그·실패가 같다',async(t)=>{
    assert.equal(rows.length,18);assert.equal(metadata.rows,18);assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);
    // 각 입력은 새 실제 owner에서 독립 실행한다.
    for(const row of rows){
        const mode=Number(row[0]),s=scene(t),{runtime,challenge}=s,player=runtime.player(challenge,1),battle=runtime.battle(challenge,1),input=mode===15?runtime.sharedPacket().subarray(0,14):new Uint8Array(14);input.set(request(mode===0||mode===10||mode===15?0:1));
        if(mode===1)put(input,12,10,1);if(mode===2)put(input,13,8,1);if(mode===3)put(battle,0,0);if(mode===4)put(battle,0x148,42);if(mode===5)put(input,13,0,1);
        if(mode===6)for(let slot=0;slot<8;slot++)put(battle,0x20+slot*4,2); // 현재8칸을 같은 유효 참가자로 채운다.
        if(mode===7||mode===14||mode===16)put(player,0x64,0x401);if(mode===8)put(battle,0x18,100);if(mode===14){put(player,0xb0,1,2);put(player,0xb2,1,2);}if(mode===16)s.options.badVersionNoBattle='Local build only\n';
        if(mode===10||mode===11||mode===12||mode===15){put(player,0xa4,1);put(player,0xa8,2);put(battle,0x28,1);if(mode===11)put(input,12,2,1);if(mode===12)put(input,13,6,1);if(mode===15){put(player,0x64,5);put(runtime.player(challenge,2),0x64,1);}}
        if(mode===13){put(input,12,2,1);put(player,0x64,0x801);}if(mode===17){put(input,12,2,1);put(player,0xb2,0,2);put(player,0xb4,65535,2);}
        if(row[1]==='ok')await invokeRootPacketDirect(s.transport.packetHandlers(),0x1e,257,null,input);else await assert.rejects(()=>invokeRootPacketDirect(s.transport.packetHandlers(),0x1e,257,null,input),/범위|NULL/u);
        assert.equal(hex(s.store.bytes(challenge)),row[2],mode+' CCh');assert.equal(hex(runtime.sharedPacket()),row[3],mode+' scratch');assert.equal(hex(input),row[4],mode+' input');assert.equal(hex(Buffer.from(s.log.join(''))),row[5],mode+' log');
    }
});

test('잘못된 참가 요청은 실제25h 미작성 입력/상태→현재22h 뒤에도 기존 소속/명단을 보존한다',async(t)=>{
    const s=scene(t),player=s.runtime.player(s.challenge,1),battle=s.runtime.battle(s.challenge,1),sent=[];put(player,0xa4,1);put(player,0xa8,2);put(battle,0x28,1);s.runtime.send=async(challenge,participant,packet)=>{await Promise.resolve();sent.push(packet.slice());};await s.runtime.invoke('moveParticipant',s.challenge,1,request(10));assert.deepEqual([...sent[0]],[1,0x25,8,0,0xa4,0xa5,2,0]);assert.equal(sent[1][1],0x22);assert.equal(read(player,0xa4),1);assert.equal(read(player,0xa8),2);assert.equal(read(battle,0x28),1);
    s.hooks.allocate=undefined;await assert.rejects(()=>s.runtime.invoke('moveParticipant',s.challenge,1,request(10)),/미연결/u);assert.equal(read(player,0xa4),1);
});

test('기존 명단 제거→현재 버전/master 인자→자기 소속/flags→좌표/방송 순서를 await한다',async(t)=>{
    const events=[],s=scene(t,{recalculateBattleVersions:(runtime,challenge,battle)=>{events.push(['versions',battle,read(runtime.battle(challenge,1),0x28)]);put(runtime.player(challenge,1),0xa4,2);},updateBattleMaster:async(runtime,challenge,battle)=>{await Promise.resolve();events.push(['master',battle,read(runtime.player(challenge,1),0xa4)]);}}),player=s.runtime.player(s.challenge,1);put(player,0xa4,1);put(player,0xa8,2);put(player,0x64,0xa007);put(s.runtime.battle(s.challenge,1),0x28,1);s.runtime.broadcast=async(challenge,packet)=>{await Promise.resolve();events.push(['broadcast',read(player,0xa4),read(player,0x64),packet[1]]);};await s.runtime.invoke('moveParticipant',s.challenge,1,request(0));assert.deepEqual(events,[['versions',1,0],['master',2,2],['broadcast',0,1,0x22]]);assert.equal(read(player,0x9c),0x80000000);assert.equal(read(player,0xa0),0x3fa00000);
});

test('기존 정리 중 요청이 바뀌면 원문 NULL 목적지 오류가 발생하고 앞선 소속 제거만 남긴다',async(t)=>{
    const input=request(0),s=scene(t,{updateBattleMaster:async()=>{await Promise.resolve();input[12]=1;}}),player=s.runtime.player(s.challenge,1);put(player,0xa4,1);put(player,0xa8,2);put(s.runtime.battle(s.challenge,1),0x28,1);s.runtime.broadcast=()=>{throw new Error('오류 뒤 방송 금지');};await assert.rejects(()=>s.runtime.invoke('moveParticipant',s.challenge,1,input),/NULL 목적/u);assert.equal(read(player,0xa4),0);assert.equal(read(s.runtime.battle(s.challenge,1),0x28),0);assert.match(s.log.at(-1),/assert:3121:b/u);
});

test('허용된 입장은 방송 뒤 현재 명단과 송신 뒤 현재 옵션 길이만 읽어 새 참가자에게 보낸다',async(t)=>{
    const s=scene(t),battle=s.runtime.battle(s.challenge,2),sent=[];s.runtime.broadcast=async()=>{await Promise.resolve();put(battle,0x20,3);};s.runtime.send=async(challenge,participant,packet)=>{await Promise.resolve();assert.equal(participant,1);sent.push(packet.slice());if(sent.length===1){battle[0x40]=5;battle.set([1,2,3,4,5],0x41);}};await s.runtime.invoke('moveParticipant',s.challenge,1,request(2));assert.deepEqual(sent.map((packet)=>[packet[1],packet[4]]),[[0x22,3],[0x22,1],[0x67,2]]);assert.equal(sent[2].length,12);assert.equal(read(sent[2],5,2),5);assert.deepEqual([...sent[2].subarray(7)],[1,2,3,4,5]);assert.equal(read(s.runtime.player(s.challenge,1),0x64)&4,4);
});

test('pirate 수는 관측만 하고 외부 검증 없이 입장하며 master는 진단 복귀 뒤 현재 bit4를 읽는다',async(t)=>{
    const s=scene(t),second=s.runtime.player(s.challenge,2);put(second,0x64,0x205);assert.equal(s.runtime.invoke('countBattlePirates',s.challenge,1),1);await s.runtime.invoke('moveParticipant',s.challenge,1,request());assert.equal(read(s.runtime.player(s.challenge,1),0xa4),1);put(second,0x64,0);s.transport._hooks.assertion=(expression,file,line)=>{assert.equal(line,5537);put(second,0x64,5);};assert.equal(s.runtime.invoke('hasBattleMaster',s.challenge,1),true);
});
