// 실제 CPP 난수/좌표/전체 CCh 관측과 async 현재 상태/실패 접두를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {RootChallengeRuntime} from '../src/root/challenge-runtime.js';
import {RootChallengeStore} from '../src/root/challenge-store.js';
import {RootTransceiverTransport} from '../src/root/transceiver-transport.js';
import {createRootConnectionState,createRootNetworkState} from '../src/root/connection-state.js';
import {RootRandom} from '../src/root/random.js';
import {ROOT_CHALLENGE_SEND_OPERATIONS as send} from '../src/root/challenge-send.js';
import {ROOT_CHALLENGE_PERIODIC_OPERATIONS as periodic} from '../src/root/challenge-periodic.js';
import {readRootField as read,putRootField as put} from '../src/root/challenge-detail.js';

// 실제 전송/저장소와 같은 현재 clock/난수를 사용하고 OS 소켓은 열지 않는다.
function scene(t,overrides={}) {
    const state=createRootConnectionState(),events=[],transport=new RootTransceiverTransport(state,createRootNetworkState(),{now:()=>0,captureNow:()=>0,record:()=>{},assertion:(...args)=>events.push(args),log:()=>{}},{}),store=new RootChallengeStore(state,transport,(length)=>new Uint8Array(length).fill(255)),options={fakePlayers:0,fakeBattles:10,battleDeadTime:0},clock={game:100},random=new RootRandom(),hooks={participantClock:()=>0},runtime=new RootChallengeRuntime(state,transport,store,options,{},clock,random,hooks,{...send,...periodic,...overrides}),challenge=store.create();put(store.bytes(challenge),0x2b7c,0xa5a5a5a5);runtime.installPacketObservers();t.after(()=>{store.dispose();transport.dispose();});return{state,transport,store,options,clock,random,hooks,runtime,challenge,events};
}
// 전체 바이트를 fixture와 같은 ASCII hex로 직렬화한다.
const hex=(bytes)=>Buffer.from(bytes).toString('hex');
// 현재 float32/double 레코드를 같은 비정렬 view로 읽고 쓴다.
const view=(bytes)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);
// 기대 결과는 독립 CPP 실행 TSV에서만 읽는다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-periodic-cpp-20261204.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-periodic-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));

test('실제 CPP21사례의 난수/좌표 IEEE 비트와 CCh·공유 scratch 전체 BYTE가 같다',async(t)=>{
    assert.equal(rows.length,21);assert.equal(meta.rows,21);assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),meta.fixtureSha256);
    // 각 관측 사례를 독립 제품 객체/난수로 재현한다.
    for(const row of rows){
        const s=scene(t),{runtime,challenge,random,options,clock,store}=s;
        if(row[0]==='random'){random.seed(Number(row[1]));assert.equal(hex(runtime.invoke('randomIdentity')),row[2]);assert.equal(hex(runtime.invoke('randomCore')),row[3]);assert.equal(random.state(),Number(row[4]));}
        else if(row[0]==='battle'){
            const bytes=runtime.battle(challenge,1);bytes.set(Uint8Array.from({length:bytes.length},(_,at)=>(at*37+11)&255));clock.game=77.25;runtime.invoke('initializeBattle',challenge,1,new Uint8Array([1,2,3,4,5,6]),new Float32Array([-0,1.25]));assert.equal(hex(bytes),row[1]);assert.equal(s.events[0][2],455);
        }else if(row[0]==='position'){
            const mode=Number(row[1]);random.seed(Number(row[2]));
            if(mode===1||mode===2){
                // 비활성10전투와 stale 참가자0의+10/+14만 독립 입력으로 채운다.
                for(let battle=0;battle<10;battle++){view(runtime.battle(challenge,battle)).setFloat32(0x10,128,true);view(runtime.battle(challenge,battle)).setFloat32(0x14,128,true);}
                const player=view(runtime.player(challenge,0));player.setUint32(0x10,mode===2?0x7fc00000:0x43000000,true);player.setFloat32(0x14,128,true);
            }
            let point;
            if(row[5]==='ok'){point=runtime.invoke('findPosition',challenge,new Float32Array([128,128]),Number(row[3]),Number(row[4]));assert.equal(view(point).getUint32(0,true),Number(row[6]));assert.equal(view(point).getUint32(4,true),Number(row[7]));}
            else assert.throws(()=>runtime.invoke('findPosition',challenge,new Float32Array([128,128]),Number(row[3]),Number(row[4])),row[5]==='domain'?/0 제수/u:/미초기화/u);
            assert.equal(random.state(),Number(row[8]));
        }else{
            const mode=Number(row[1]);options.fakePlayers=mode===0?0:mode===5?45:8;options.fakeBattles=mode===2?1:mode===3?0:mode===4?100:10;
            if(mode===5)for(let participant=1;participant<40;participant++)put(runtime.player(challenge,participant),0x64,1); // 빈칸 없는 현재39명 입력이다.
            if(mode===6||mode===7){options.fakePlayers=0;options.battleDeadTime=5;clock.game=mode===6?5:5.0000000001;}
            if(row[2]==='ok')assert.equal(await runtime.tick(challenge),Number(row[3]));else await assert.rejects(()=>runtime.tick(challenge),row[2]==='domain'?/0 제수/u:/10칸/u);
            assert.equal(random.state(),Number(row[4]),'tick '+mode+' rng');assert.equal(hex(store.bytes(challenge)),row[5],'tick '+mode+' CCh');assert.equal(hex(runtime.sharedPacket()),row[6],'tick '+mode+' scratch');
        }
    }
});

test('전투 생성의 좌표 snapshot과 송신 await 뒤 현재 deadTime·게임 시각을 유지한다',async(t)=>{
    const s=scene(t,{randomIdentity:(runtime)=>{runtime._store.geometry().ring[1].fill(-99);return periodic.randomIdentity(runtime);}}),original=s.store.geometry().ring[1].slice(),sent=[];s.runtime.broadcast=async(challenge,packet)=>{await Promise.resolve();sent.push(packet.slice(0,20));s.clock.game=0;};assert.equal(await s.runtime.tick(s.challenge),1);assert.equal(sent.length,1);assert.equal(view(s.runtime.battle(s.challenge,1)).getFloat32(0x10,true),original[0]);assert.equal(view(s.runtime.battle(s.challenge,1)).getFloat32(0x14,true),original[1]);assert.equal(view(s.runtime.battle(s.challenge,1)).getFloat64(0x150,true),100);assert.equal(read(s.runtime.battle(s.challenge,2),0),0);
});

test('가상 참가자 clock/송신 실패는 앞선 난수·생성 바이트를 보존하고 후속 명단을 보내지 않는다',async(t)=>{
    const s=scene(t),player=s.runtime.player(s.challenge,1);s.options.fakePlayers=1;s.clock.game=0;s.hooks.participantClock=()=>{throw new Error('clock IO');};await assert.rejects(()=>s.runtime.tick(s.challenge),/clock IO/u);assert.equal(read(player,0),1);assert.notEqual(player[0x26],0);assert.equal(read(player,0x64),0);assert.ok(player.subarray(0x4e,0x5e).every((byte)=>byte===0));assert.notEqual(s.random.state(),1);
    const other=scene(t);other.runtime.broadcast=async()=>{throw new Error('send IO');};await assert.rejects(()=>other.runtime.tick(other.challenge),/send IO/u);assert.equal(read(other.runtime.battle(other.challenge,1),0),1);assert.equal(read(other.runtime.battle(other.challenge,2),0),0);const expected=new RootRandom();expected.next();expected.next();assert.equal(other.random.state(),expected.state());
});

test('현재 옵션 재조회와 마지막39번 명단·count>39 후단 관문은 추가 생성/난수 없이 복귀한다',async(t)=>{
    const s=scene(t),packets=[];s.options.fakePlayers=45;s.clock.game=0;
    // 이미 활성39명일 때는 원문 마지막 포인터를 한 번 방송한 뒤40 반복에서 반환한다.
    for(let participant=1;participant<40;participant++)put(s.runtime.player(s.challenge,participant),0x64,1);
    s.runtime.broadcast=async(challenge,packet)=>{await Promise.resolve();packets.push(packet.slice());};assert.equal(await s.runtime.tick(s.challenge),1);assert.equal(packets.length,1);assert.equal(packets[0][1],0x20);assert.equal(s.random.state(),1);
    const other=scene(t);other.options.fakePlayers=8;other.clock.game=0;let sent=0;other.runtime.broadcast=async()=>{await Promise.resolve();sent++;other.options.fakePlayers=0;};assert.equal(await other.runtime.tick(other.challenge),1);assert.equal(sent,1);assert.equal(read(other.runtime.player(other.challenge,1),0x64)&1,1);assert.equal(read(other.runtime.player(other.challenge,2),0x64),0);
});
