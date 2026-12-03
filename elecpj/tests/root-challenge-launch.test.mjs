// 실제 CPP 순수18사례·TCP2peer 시작/종료 전체와 선택된 실패 앞 효과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {readRootField as read,putRootField as put} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';
import {RootRandom} from '../src/root/random.js';
import {makeLaunchScene,launchHex as hex,launchReadyRequest,attachLaunchTcp,collectLaunchTcp,attachLaunchContract} from './root-challenge-launch-support.mjs';

// CPP 실제 실행이 작성한 두 출력과 출처를 읽으며 빈 마지막 TSV 열도 보존한다.
const base=new URL('./fixtures/root-challenge-launch-cpp-20261204',import.meta.url),pure=fs.readFileSync(new URL(base.href+'-pure.tsv')),tcp=fs.readFileSync(new URL(base.href+'-tcp.tsv')),metadata=JSON.parse(fs.readFileSync(new URL(base.href+'.json'),'utf8'));
// 입력 기대값은 JS 재계산 대신 실제 CPP stdout 행에서만 읽는다.
const rows=(bytes)=>bytes.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t')),pureRows=rows(pure),tcpRows=rows(tcp),digest=(bytes)=>crypto.createHash('sha256').update(bytes).digest('hex');

test('CPP 순수18사례의 퇴장/재배치·Ready 결합과 전체 CCh/scratch/RNG/입력/이벤트가 같다',async(t)=>{
    assert.equal(digest(pure),metadata.pureSha256);assert.equal(pureRows.length,18);
    // 각 사례는 독립 실제 owner/난수와 동일 초기 물리로 실행한다.
    for(const row of pureRows){
        const mode=Number(row[0]),s=makeLaunchScene(t),{runtime,challenge}=s;let input=new Uint8Array();if(mode===6)put(s.battle,0,0);if(mode===9)put(runtime.player(challenge,1),0,2);if(mode===10){put(runtime.player(challenge,0),0x64,1);put(runtime.player(challenge,0),0xa4,1);put(runtime.player(challenge,0),0xa8,6);}if(mode===11){put(runtime.player(challenge,0),0x10,0x7fc00000);put(s.battle,0x10,0x7fc00000);}if(mode===13)put(runtime.player(challenge,1),0x64,0);
        // 실제 준비 입구와 동일한 선택 하위 본문을 호출한다.
        const run=()=>{if(mode>=15){input=launchReadyRequest(mode===15?43:mode===16?0xfffffffe:0,mode===15?8:mode===16?0x12:0x10);return invokeRootPacketDirect(s.transport.packetHandlers(),0x1f,257,null,input);}if(mode===2||mode===6)return runtime.invoke('repositionBattle',challenge,1);if([3,4,5,10,13,14].includes(mode))return runtime.invoke('repositionBattle',challenge,1,mode===3?2:mode===4||mode===10?0:mode===5?99:1);return runtime.invoke('sailOut',challenge,mode===7?40:1,mode===8?10:mode===12?0:1,mode===1||mode===8);};
        if(row[1]==='ok')await run();else await assert.rejects(run,/범위|미초기화/u);assert.equal(hex(s.store.bytes(challenge)),row[2],mode+' CCh');assert.equal(hex(runtime.sharedPacket()),row[3],mode+' scratch');assert.equal(s.random.state(),Number(row[4]),mode+' RNG');assert.equal(hex(input),row[5],mode+' input');assert.equal(hex(Buffer.from(s.events.map((event)=>event+'\n').join(''))),row[6],mode+' events');
    }
});

test('실제 TCP2peer Ready→Start→EndParticipant의 CPP 논리/원시 wire·이벤트·최종 상태가 같다',async(t)=>{
    assert.equal(digest(tcp),metadata.tcpSha256);assert.equal(metadata.tcpPeers,2);const s=makeLaunchScene(t),peers=await attachLaunchTcp(s),expectedConnect=Buffer.from(tcpRows.find((row)=>row[0]==='wire'&&row[2].slice(2,4)==='1b')[2],'hex'),unwritten=expectedConnect.slice(),end=unwritten.indexOf(0,8);assert.ok(end>=8);unwritten.fill(0xa5,0,end+1);s.challengeHooks.allocate=(length)=>{assert.equal(length,38);return unwritten.slice();};const input=launchReadyRequest(0xfffffffe,0x12);await invokeRootPacketDirect(s.transport.packetHandlers(),0x1f,257,null,input);
    const eventRows=tcpRows.filter((row)=>['wire','address','local','log','relay','assert'].includes(row[0]));assert.deepEqual(s.events,eventRows.map((row)=>row.join('\t')));assert.equal(hex(s.store.bytes(s.challenge)),tcpRows.find((row)=>row[0]==='state')[1]);assert.equal(hex(s.runtime.sharedPacket()),tcpRows.find((row)=>row[0]==='scratch')[1]);assert.equal(s.random.state(),Number(tcpRows.find((row)=>row[0]==='random')[1]));assert.equal(hex(input),tcpRows.find((row)=>row[0]==='input')[1]);
    // 두 OS 채널의 실제 EOF까지 모은 바이트도 CPP의 수신 결과와 전체 비교한다.
    for(let index=0;index<peers.length;index++)assert.equal(hex(await collectLaunchTcp(peers[index])),tcpRows.find((row)=>row[0]==='peer'&&Number(row[1])===index+1)[2]);assert.equal(s.transport.callbacksActive(),false);assert.equal(read(s.battle,0),0);assert.equal(read(s.battle,0x18),0xffffffff);assert.equal(read(s.battle,0x1c),256);assert.equal(new DataView(s.battle.buffer,s.battle.byteOffset).getFloat64(0x150,true),100);
});

test('시작 주소30BYTE 실패는 이미 보낸1Ah/네 난수와 참가자 bit20만 남기고 접속/종료를 합성하지 않는다',async(t)=>{
    const s=makeLaunchScene(t),{calls}=attachLaunchContract(s);s.challengeHooks.addressText=()=>new Uint8Array(30).fill(65);await assert.rejects(()=>s.runtime.invoke('startBattle',s.challenge,1),/30BYTE/u);assert.equal(calls.filter((call)=>call[0]==='send'&&call[2]===0x1a).length,1);assert.equal(calls.some((call)=>call[0]==='send'&&call[2]===0x1b),false);assert.equal(calls.some((call)=>call[0]==='flush'||call[0]==='terminate'),false);const random=new RootRandom();random.next();random.next();random.next();random.next();assert.equal(s.random.state(),random.state());assert.equal(read(s.runtime.player(s.challenge,1),0x64)&0x20,0x20);assert.equal(read(s.runtime.player(s.challenge,2),0x64)&0x20,0x20);assert.equal(read(s.battle,0),1);const launch=calls.find((call)=>call[2]===0x1a)[3];assert.ok(launch.subarray(56,85).every((byte)=>byte===65));assert.equal(launch[85],0);
});

test('실제 선택된 allocator/flush 실패는 앞선 시작 송신만 보존하고 전투 삭제를 실행하지 않는다',async(t)=>{
    const first=makeLaunchScene(t),a=attachLaunchContract(first);first.challengeHooks.allocate=()=>{throw new Error('allocator IO');};await assert.rejects(()=>first.runtime.invoke('startBattle',first.challenge,1),/allocator IO/u);assert.equal(a.calls.some((call)=>call[0]==='flush'),false);assert.equal(read(first.battle,0),1);
    const second=makeLaunchScene(t),b=attachLaunchContract(second);second.challengeHooks.allocate=(length)=>new Uint8Array(length).fill(17);second.transport.flush=async()=>{throw new Error('flush IO');};await assert.rejects(()=>second.runtime.invoke('startBattle',second.challenge,1),/flush IO/u);assert.equal(b.calls.filter((call)=>call[0]==='send'&&call[2]===0x1b).length,2);assert.equal(b.calls.some((call)=>call[0]==='terminate'),false);assert.equal(read(second.battle,0),1);
});

test('접속 전송 뒤 현재40연결을 flush하고 실제 정리 뒤 현재 게임 시각으로 전투를 삭제한다',async(t)=>{
    const s=makeLaunchScene(t),{calls,nodes}=attachLaunchContract(s);s.challengeHooks.allocate=(length)=>new Uint8Array(length).fill(17);let flushed=0;s.transport.flush=async(token)=>{await Promise.resolve();calls.push(['flush',token]);flushed++;s.clock.game=123.5;};await s.runtime.invoke('startBattle',s.challenge,1);assert.equal(flushed,2);const firstTerminate=calls.findIndex((call)=>call[0]==='terminate');assert.equal(calls.slice(0,firstTerminate).filter((call)=>call[0]==='flush').length,2);assert.ok([...nodes.values()].every((node)=>node.closed));assert.equal(read(s.store.bytes(s.challenge),0x2adc),0);assert.equal(read(s.store.bytes(s.challenge),0x2ae0),0);assert.equal(read(s.battle,0),0);assert.equal(new DataView(s.battle.buffer,s.battle.byteOffset).getFloat64(0x150,true),123.5);
});
