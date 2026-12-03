// CPP83h21사례와 실제 TCP의 하위 소켓 닫힘/현재 선택·실패 접두를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {ROOT_CHALLENGE_ADMIN_OPERATIONS} from '../src/root/challenge-admin.js';
import {readRootField as read,putRootField as put,putRootText,rootChallengePacket} from '../src/root/challenge-detail.js';
import {invokeRootPacketDirect} from '../src/root/packet-dispatch-async.js';
import {makeLaunchScene,launchHex as hex,attachLaunchTcp} from './root-challenge-launch-support.mjs';

// 실제 CPP 관측과 출처를 로드하고 빈 마지막 열도 보존한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-admin-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-admin-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 독립 CPP와 같은 현재 참가자/전투 초기 입력을 설정한다.
function scene(t) {
    const s=makeLaunchScene(t,ROOT_CHALLENGE_ADMIN_OPERATIONS),bytes=s.store.bytes(s.challenge);bytes.fill(0);put(bytes,0,1);put(bytes,0x2b7c,0xa5a5a5a5);s.clock.game=0;s.runtime._options.clientAdmin='secret';const battle=s.runtime.battle(s.challenge,1);put(battle,0,1);put(battle,4,1);put(battle,0x10,0x43000000);put(battle,0x14,0x43000000);put(battle,0x18,0xffffffff);put(battle,0x1c,256);
    // 현재 두 명의 비연속 전투 자리와 버전만 작성한다.
    for(let id=1;id<=2;id++){const player=s.runtime.player(s.challenge,id);put(player,0,id);put(player,4,id===1?42:77);putRootText(player,0x26,id===1?'Sample':'Other');put(player,0x64,id===1?7:3);put(player,0xa4,1);put(player,0xa8,id===1?0:3);put(player,0xb0,10,2);put(player,0xb2,71,2);put(player,0xb4,78,2);put(battle,0x20+(id===1?0:3)*4,id);}
    s.challengeHooks.schedule=(kind,seconds)=>s.events.push('schedule\t'+kind+'\t'+seconds);s.challengeHooks.broadcastRoot=(output,extended)=>s.events.push('broadcast\t'+Number(extended)+'\t'+hex(output));return s;
}
// 원문 고정176BYTE 관리자 입력을 작성한다.
function request(command=9,target=1) { const input=rootChallengePacket(0x83,176,176);put(input,4,command);put(input,8,target);put(input,12,1);putRootText(input,16,'secret');putRootText(input,46,'Hello');put(input,166,0x3f800000);put(input,170,0xbf800000);put(input,174,0,1);put(input,175,0,1);return input; }
// 큰 물리 차이는 최초 위치와 폭으로 표시하고 전체를 비교한다.
function equalBytes(actual,expected,label) { const bytes=Buffer.from(expected,'hex');assert.equal(actual.length,bytes.length,label+' 폭');assert.equal(actual.findIndex((value,index)=>value!==bytes[index]),-1,label+' 최초 차이'); }

test('CPP83h21사례의 전체 CCh/scratch/RNG/입력/이벤트가 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,21);
    // 실제 작성한 전체 안내 접두는 독립 값으로 시작하고 미작성 tail만 CPP host 입력으로 빌린다.
    for(const row of rows){const mode=Number(row[0]),s=scene(t),command=mode<=10?mode:[11,12,19,20].includes(mode)?9:mode===14?0:mode===15?4:mode===16?5:mode===17?6:mode===18?7:99;let input=request(command,mode===0||mode===14?77:mode===3?0xfffffffe:mode===15?0:mode===16?10:1);if(mode===11)putRootText(input,16,'wrong');if(mode===12)putRootText(input,16,'Secret');if(mode===14)put(s.runtime.player(s.challenge,2),0,40);if(mode===17)input=input.slice(0,175);if(mode===18)putRootText(input,46,'A'.repeat(123));if(mode===20)s.runtime._options.clientAdmin='secret\0ignored';const events=Buffer.from(row[6],'hex').toString('utf8').replace(/\n$/u,'').split('\n').filter(Boolean),broadcast=events.find((event)=>event.startsWith('broadcast\t'));
        s.challengeHooks.allocate=(length)=>{assert.equal(length,124);const allocation=new Uint8Array(124).fill(0xa5);if(broadcast)allocation.set(Buffer.from(broadcast.split('\t')[2],'hex').subarray(7),7);return allocation;};const run=()=>invokeRootPacketDirect(s.transport.packetHandlers(),0x83,mode===19?296:257,null,input);if(row[1]==='ok')await run();else await assert.rejects(run,/범위|미초기화/u);equalBytes(s.store.bytes(s.challenge),row[2],mode+' CCh');equalBytes(s.runtime.sharedPacket(),row[3],mode+' scratch');assert.equal(s.random.state(),Number(row[4]),mode+' RNG');equalBytes(input,row[5],mode+' input');assert.deepEqual(s.events,events,mode+' events');
    }
});

test('관리자 종료는 실제 TCP 하위 소켓만 닫고 같은 CCh token/참가자와 상위 노드를 보존한다',async(t)=>{
    const s=scene(t);await attachLaunchTcp(s);const token=read(s.store.bytes(s.challenge),0x2ae0),node=s.transport._get(token),before=s.runtime.player(s.challenge,2).slice();await invokeRootPacketDirect(s.transport.packetHandlers(),0x83,257,null,request(0,77));assert.equal(node.socket.isOpen(),false);assert.equal(node.destroyed,false);assert.equal(node.retired,false);assert.equal(read(s.store.bytes(s.challenge),0x2ae0),token);assert.deepEqual(s.runtime.player(s.challenge,2),before);assert.equal(s.events.some((event)=>event.startsWith('relay\t')),false);
});

test('전체 안내의 실제122BYTE/확장 선택과 allocator·예약 실패 접두를 보존한다',async(t)=>{
    const s=scene(t),input=request(7);let sent;s.challengeHooks.allocate=(length)=>new Uint8Array(length).fill(0x6d);s.challengeHooks.broadcastRoot=async(bytes,extended)=>{await Promise.resolve();sent=[bytes.slice(),extended];};await s.runtime.invoke('adminCommand',s.challenge,1,input);assert.equal(sent[0].length,122);assert.deepEqual([...sent[0].subarray(0,7)],[72,101,108,108,111,10,0]);assert.ok(sent[0].subarray(7).every((value)=>value===0x6d));assert.equal(sent[1],false);put(input,4,8);await s.runtime.invoke('adminCommand',s.challenge,1,input);assert.equal(sent[1],true);
    s.challengeHooks.allocate=()=>{throw new Error('allocator IO');};await assert.rejects(()=>s.runtime.invoke('adminCommand',s.challenge,1,input),/allocator IO/u);s.challengeHooks.schedule=async(kind,seconds)=>{assert.equal(kind,0);assert.equal(seconds,-2147483648);throw new Error('schedule IO');};await assert.rejects(()=>s.runtime.invoke('adminCommand',s.challenge,1,request(3,0x80000000)),/schedule IO/u);
});

test('관리자 암호/미선택 명령은 하위 장치를 요구하지 않고 이동은 원문 필드 순서와 실제 완료를 따른다',async(t)=>{
    const s=scene(t),wrong=request();putRootText(wrong,16,'wrong');delete s.challengeHooks.schedule;delete s.challengeHooks.allocate;await s.runtime.invoke('adminCommand',s.challenge,40,wrong);await s.runtime.invoke('adminCommand',s.challenge,40,request(99));let movement;const input=request(6,2),runtime={_options:{clientAdmin:'secret'},invoke:async(name,...args)=>{await Promise.resolve();movement=[name,...args];}};await ROOT_CHALLENGE_ADMIN_OPERATIONS.adminCommand(runtime,7,1,input);assert.equal(movement[0],'moveParticipant');assert.deepEqual(movement.slice(1,3),[7,2]);assert.equal(read(movement[3],4),0x3f800000);assert.equal(read(movement[3],8),0xbf800000);assert.equal(movement[3][12],0);assert.equal(movement[3][13],0);
});
