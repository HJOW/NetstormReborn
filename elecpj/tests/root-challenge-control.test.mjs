// 실제 CPP 제어 receiver 관측과 비동기 현재 값·물리 범위·송신 실패를 대조한다.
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
import {readRootField as read,putRootField as put,putRootText,writeRootChallengeHeader as header} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';

// 같은 실제 owner/등록표/물리를 사용하며 외부 OS 장치는 선택하지 않는다.
function scene(t,overrides={}) {
    const state=createRootConnectionState(),log=[],transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>0,captureNow:()=>0,record:()=>{},log:()=>{},assertion:(expression,file,line)=>log.push('assert:'+line+':'+expression+'\n')},{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),hooks={log:(level,text)=>log.push(level+':'+text)},runtime=new RootChallengeRuntime(state,transport,store,{}, {},{game:0},null,hooks,{...send,...control,...overrides}),challenge=store.create();put(store.bytes(challenge),0x2b7c,0xa5a5a5a5);state.challenges[1]=challenge;state.challengeStateCount=2;state.modeFlags=4;runtime.installPacketObservers();
    const player=runtime.player(challenge,1),battle=runtime.battle(challenge,1);put(player,0,1);put(player,4,0xfffffffe);putRootText(player,0x26,'Sample');put(player,0x64,5);put(player,0xa4,1);put(battle,0,1);put(battle,4,1);put(battle,0x20,2);put(battle,0x24,3);battle.fill(17,0x40,0x10c);
    // 실제 초기 명단2명은 bit2가 켜진 상태다.
    for(let member=2;member<=3;member++){const record=runtime.player(challenge,member);put(record,0,member);put(record,0x64,3);}
    t.after(()=>{store.dispose();transport.dispose();});return{state,log,transport,store,hooks,runtime,challenge};
}
// 실제 바이트/로그를 fixture의 ASCII hex와 비교한다.
const hex=(bytes)=>Buffer.from(bytes).toString('hex');
// 실제 CPP21사례의 기대값을 독립 TSV에서만 읽는다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-control-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-control-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));

test('CPP 실제 receiver21사례의 전체 CCh/scratch/입력·로그와 명시 실패가 같다',async(t)=>{
    assert.equal(rows.length,21);assert.equal(metadata.rows,21);assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);
    // 각 행은 새 제품 owner에서 독립 초기 물리로 실행한다.
    for(const row of rows){
        const type=Number(row[0]),mode=Number(row[1]),s=scene(t),{runtime,challenge}=s,player=runtime.player(challenge,1);let input=mode===8?runtime.sharedPacket().subarray(0,180):new Uint8Array(180);input.fill(165);header(input,type,180);put(input,4,1,1);
        if(type===0x67){put(input,5,mode===3?0:mode===5?160:mode===6?161:3,2);if(mode===0)put(player,0xa4,0);if(mode===1)put(input,4,2,1);if(mode===2)put(player,0x64,1);if(mode===7)input=input.subarray(0,8);}
        else if(type===0x71){put(input,9,mode===5?0:mode===6?41:mode===7?42:3,1);if(mode===0)put(player,0xa4,0);if(mode===1)put(input,4,2,1);if(mode===2)put(player,0x64,1);if(mode===3)put(player,0x74,1,1);if(mode===4){put(player,0xa4,0);put(player,0x64,1);put(player,0x74,1,1);put(player,0x75,1,1);put(input,4,2,1);}if(mode===9)input=input.subarray(0,11);}
        else put(input,4,mode?0xffffffff:0);
        if(row[2]==='ok')await invokeRootPacketDirect(s.transport.packetHandlers(),type,257,null,input);else await assert.rejects(()=>invokeRootPacketDirect(s.transport.packetHandlers(),type,257,null,input),/물리/u);
        assert.equal(hex(s.store.bytes(challenge)),row[3],type+'/'+mode+' CCh');assert.equal(hex(runtime.sharedPacket()),row[4],type+'/'+mode+' scratch');assert.equal(hex(input),row[5],type+'/'+mode+' input');assert.equal(hex(Buffer.from(s.log.join(''))),row[6],type+'/'+mode+' log');
    }
});

test('제어 receiver는 signed 존/진단 뒤 현재 CCh와 같은 mutable 입력을 await 동안 빌린다',async(t)=>{
    let release,entered=false;const s=scene(t,{moveParticipant:async(runtime,challenge,participant,input)=>{assert.equal(challenge,s.challenge);assert.equal(participant,1);input[4]=77;entered=true;await new Promise((done)=>{release=done;});}}),dispatch=s.transport.packetHandlers(),lease=dispatch.registrations.bindSession({}),input=new Uint8Array(14);s.runtime.installPacketObservers();header(input,0x1e,14);const pending=invokeRootPacketDirect(dispatch,0x1e,257,null,input);assert.equal(entered,true);assert.equal(lease.calls,1);assert.equal(input[4],77);release();await pending;assert.equal(lease.calls,0);lease.detach();
    await s.runtime.invoke('receiveBattleControl',0x67,0xffffffff,new Uint8Array());s.state.modeFlags=0;s.transport._hooks.assertion=(expression,file,line)=>{assert.equal(expression,'smModeFlags & smCHAL');assert.equal(file,'c:\\ns\\r\\r.cpp');assert.equal(line,1333);s.state.challenges[1]=0;};await s.runtime.invoke('receiveBattleControl',0x10,257,new Uint8Array());assert.equal(read(s.store.bytes(s.challenge),0x2b78),0);
    s.state.exitRequested=1;let exited=0;s.transport._hooks.exit=(code)=>{exited++;assert.equal(code,0);};await assert.rejects(()=>s.runtime.invoke('receiveBattleControl',0x10,257,new Uint8Array()),/_exit 장치가 복귀/u);assert.equal(exited,1);
});

test('옵션 변경은 공유 입력 별칭·await 뒤 현재 요청/명단과 첫 송신 실패의 접두를 보존한다',async(t)=>{
    const s=scene(t),input=s.runtime.sharedPacket();input.fill(165);header(input,0x67,10);put(input,4,1,1);put(input,5,3,2);const sent=[];s.runtime.sendBattle=async(challenge,battle,packet)=>{await Promise.resolve();sent.push([battle,packet===input,packet[1]]);};await s.runtime.invoke('battleOptions',s.challenge,1,input);assert.deepEqual(sent,[[2,true,0x22],[3,true,0x22],[3,true,0x22]]);assert.equal(read(s.runtime.player(s.challenge,2),0x64),1);assert.equal(read(s.runtime.player(s.challenge,3),0x64),1);assert.deepEqual([...s.runtime.battle(s.challenge,1).subarray(0x41,0x44)],[165,165,165]);
    const failed=scene(t),packet=new Uint8Array(10);packet[4]=1;put(packet,5,3,2);failed.runtime.sendBattle=async()=>{throw new Error('send IO');};await assert.rejects(()=>failed.runtime.invoke('battleOptions',failed.challenge,1,packet),/send IO/u);assert.equal(read(failed.runtime.player(failed.challenge,2),0x64),1);assert.equal(read(failed.runtime.player(failed.challenge,3),0x64),3);assert.equal(failed.runtime.battle(failed.challenge,1)[0x40],3);
});

test('조회는 논리10칸 대신 실제 CCh를 읽고 소속·master·보관 길이와 무관하게160BYTE를 응답한다',async(t)=>{
    const s=scene(t),input=new Uint8Array(5),bytes=s.store.bytes(s.challenge),sent=[];put(input,4,10,1);put(bytes,0xd78,1);bytes.fill(91,0xd78+0x41,0xd78+0x41+160);put(s.runtime.player(s.challenge,1),0xa4,0xffffffff);put(s.runtime.player(s.challenge,1),0x64,0);s.runtime.send=async(challenge,participant,packet)=>{await Promise.resolve();sent.push([challenge,participant,packet.slice()]);};await s.runtime.invoke('queryBattleOptions',s.challenge,1,input);assert.equal(sent.length,1);assert.equal(sent[0][1],1);const reply=sent[0][2];assert.equal(reply.length,167);assert.equal(read(reply,2,2),4);assert.equal(reply[4],10);assert.equal(read(reply,5,2),160);assert.ok(reply.subarray(7).every((byte)=>byte===91));put(input,4,255,1);await assert.rejects(()=>s.runtime.invoke('queryBattleOptions',s.challenge,1,input),/물리/u);
});

test('관리자 설명은 자기 전투의 길이0 직전BYTE를 지우고 초과 길이도 방송하며 marked 일반 요청은 멈춘다',async(t)=>{
    const s=scene(t),player=s.runtime.player(s.challenge,1),battle=s.runtime.battle(s.challenge,1),input=new Uint8Array(52),sent=[];input[4]=2;player[0x74]=1;player[0x75]=1;s.runtime.broadcast=async(challenge,packet)=>{await Promise.resolve();sent.push(packet);};await s.runtime.invoke('updateBattleDescription',s.challenge,1,input);assert.equal(battle[0xe0],0);assert.equal(battle[0xe1],17);assert.equal(sent[0],input);input[9]=42;await s.runtime.invoke('updateBattleDescription',s.challenge,1,input);assert.equal(sent.length,2);assert.match(s.log.at(-1),/desc too long/u);player[0x75]=0;input[4]=1;input[9]=3;await s.runtime.invoke('updateBattleDescription',s.challenge,1,input);assert.equal(sent.length,2);
});
