// 실제 CPP TCP24사례와 로그인 소유권·현재 조회/await의 실패 경계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {RootLoginRequest} from '../src/root/login-request.js';
import {registerRootPending} from '../src/root/connection-lifecycle.js';
import {readRootField as read,putRootField as put} from '../src/root/challenge-detail.js';
import {makeLoginScene,prepareLoginRequest,closeLoginPeers,receiveLoginPeer} from './root-challenge-login-support.mjs';

// 기대 출력은 JS 재계산 대신 실제 CPP 실행에서만 가져온다.
const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-login-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-login-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 큰 물리 실패는 최초 다른 위치/폭을 표시하고 전체 바이트를 비교한다.
function equalBytes(actual,expected,label) { const bytes=Buffer.from(expected,'hex');assert.equal(actual.length,bytes.length,label+' 폭');assert.equal(actual.findIndex((value,index)=>value!==bytes[index]),-1,label+' 최초 차이'); }

test('실제 TCP24사례의 CPP 전체 CCh/scratch/입력/이벤트와 peer EOF 바이트가 같다',async(t)=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,24);
    // 각 독립 CPP 사례의 OS CRT clock4BYTE만 같은 participantClock 입력으로 공급한다.
    for(const row of rows){const mode=Number(row[0]),expected=Buffer.from(row[2],'hex'),s=await makeLoginScene(t,mode,()=>read(expected,0xd78+188+0x6c)),input=prepareLoginRequest(s,mode),expectedEvents=Buffer.from(row[5],'hex').toString('utf8').replace(/\n$/u,'').split('\n');
        if(mode===19||mode===23){const wire=Buffer.from(expectedEvents.find((line)=>line.startsWith('wire\t')&&line.split('\t')[2].slice(2,4)==='41').split('\t')[2],'hex');s.hooks.allocate=(length)=>{assert.equal(length,8);const object=new Uint8Array(8).fill(0xa5);object.set(wire.subarray(16,19),1);return object;};}
        if(row[1]==='ok')await s.runtime.login(s.challenge,3,input);else await assert.rejects(()=>s.runtime.login(s.challenge,3,input),mode===17?/NULL/u:/selected/u);await s.store.flush(s.challenge);equalBytes(s.store.bytes(s.challenge),row[2],mode+' CCh');equalBytes(s.runtime.sharedPacket(),row[3],mode+' scratch');equalBytes(input,row[4],mode+' input');assert.deepEqual(s.events,expectedEvents,mode+' events');await closeLoginPeers(s);
        // 원시 채널은 논리 packet 행과 별도로 실제 TCP의 EOF까지 대조한다.
        for(let index=0;index<s.peers.length;index++)equalBytes(await receiveLoginPeer(s.peers[index]),row[6+index],mode+' peer'+index);assert.equal(s.transport.callbacksActive(),false);
    }
});

test('미공개 거부/실패는 소켓을 닫고 게시 이후 실패는 현재 참가자/연결을 보존한다',async(t)=>{
    const before=await makeLoginScene(t,21),a=prepareLoginRequest(before);await assert.rejects(()=>before.runtime.login(before.challenge,3,a),/selected blocked/u);assert.equal(read(before.store.bytes(before.challenge),0x2adc),0);assert.equal((await receiveLoginPeer(before.peers[0])).length,0);
    const after=await makeLoginScene(t,22),b=prepareLoginRequest(after);await assert.rejects(()=>after.runtime.login(after.challenge,3,b),/selected relay/u);const token=read(after.store.bytes(after.challenge),0x2adc);assert.ok(token);assert.equal(after.transport.connection(token).sender,257);assert.equal(read(after.runtime.player(after.challenge,1),0x64)&1,1);assert.equal(after.events.some((event)=>event.startsWith('wire\t')),false);
});

test('autoBan 저장/차단과 Root 통지의 실제 await 뒤 현재 요청/버전을 사용한다',async(t)=>{
    const s=await makeLoginScene(t),input=prepareLoginRequest(s);put(input,30,141,1);const order=[];let release;s.hooks.banAndSave=async(subscriber)=>{order.push(['ban',subscriber]);await new Promise((resolve)=>{release=resolve;});put(input,11,99);};s.hooks.blockedSubscriber=async(subscriber)=>{order.push(['blocked',subscriber]);await Promise.resolve();return false;};const pending=s.runtime.login(s.challenge,3,input);
    // 실제 저장 완료 전 참가자를 게시하거나 차단 조회를 실행하지 않는다.
    while(!release)await new Promise((resolve)=>setTimeout(resolve,1));assert.equal(read(s.store.bytes(s.challenge),0x2adc),0);assert.equal(order.length,1);release();await pending;assert.deepEqual(order,[['ban',0x11223344],['blocked',99]]);assert.equal(read(s.runtime.player(s.challenge,1),4),99);
});

test('정리 뒤 현재 요청의 A0와 선언 이름 길이를 검사하고 미선택 파일 장치를 요구하지 않는다',async(t)=>{
    const s=await makeLoginScene(t),input=prepareLoginRequest(s),claim=s.hooks.claimSocket;s.hooks.claimSocket=(token)=>{assert.equal(input[46],88);input[46]=0xa0;return claim(token);};input[46]=255;s.hooks.blockedSubscriber=()=>{throw new Error('선택되면 안 되는 차단 장치');};await s.runtime.login(s.challenge,3,input);const event=s.events.find((line)=>line.startsWith('wire\t'));assert.equal(Buffer.from(event.split('\t')[2],'hex')[12],4);assert.equal(read(s.store.bytes(s.challenge),0x2adc),0);
});

test('실제 pending1Ch→LoginRequest claim→CCh Login의 같은 TCP가 로그인 응답 뒤에도 유지된다',async(t)=>{
    const s=await makeLoginScene(t),socket=s.hooks.claimSocket(91),pending=s.transport.adoptTransferredStream(socket);registerRootPending(s.state,pending,s.transport.lifecycle());const old=s.transport._get(pending),owner=new RootLoginRequest(s.state,s.transport,s.store,{localAddress:()=>old.connection.address,log:()=>{},login:(challenge,source,input)=>s.runtime.login(challenge,source,input)});t.after(()=>owner.dispose());owner.install();s.hooks.claimSocket=(token)=>owner.claimSocket(token);const input=prepareLoginRequest(s);put(input,45,6,1);put(input,2,52,2);assert.equal(s.peers[0].send(input.subarray(0,52)),52);const deadline=performance.now()+10000;
    // 실제 수신 준비만 반복하며 callback이 같은 CCh 본문 완료까지 소켓을 대여하게 한다.
    while(performance.now()<deadline&&!old.destroyed){await s.transport.receiveOne(pending);if(!old.destroyed)await new Promise((resolve)=>setTimeout(resolve,2));}
    assert.equal(old.destroyed,true);assert.equal(s.state.pending[1],0);const current=read(s.store.bytes(s.challenge),0x2adc);assert.ok(current);assert.notEqual(current,pending);assert.equal(s.transport.connection(current).sender,257);assert.equal(s.transport.socketFlags(current)&0x54,0x54);await s.store.flush(s.challenge);await closeLoginPeers(s);const output=await receiveLoginPeer(s.peers[0]);assert.ok(output.includes(Buffer.from([1,0x1d,13,0,10,0,71,0,0x44,0x33,0x22,0x11,1])));assert.equal(s.transport.callbacksActive(),false);
});
