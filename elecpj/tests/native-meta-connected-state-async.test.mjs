// 실제 비동기 접속 완료와 현재 owner 검사 경계를 보존한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {runNativeMetaConnectedStateAsync} from '../src/network/native-meta-connected-state.js';

// 실제 listen Promise가 끝나기 전에는 다음33을 기록하지 않는다.
test('State29는 listen 완료와 현재 owner 검사 뒤 다음 상태를 쓴다',async()=>{
 const current=new Uint32Array(36),next=new Uint32Array(36);current[0]=29;const g={state:{current,next},metadataMode:0,connected:0,notified:1,cache:{index:0,value:0,battle:0,slot:0},gamePort:6799};let resolve,checks=0;const gate=new Promise(done=>{resolve=done;}),events=[],h={closeProgress:()=>events.push('close'),display:()=>events.push('display'),rootLogin:id=>events.push('root:'+id),listen:port=>{events.push('listen:'+port);return gate;}};
 const pending=runNativeMetaConnectedStateAsync(29,g,h,()=>{checks++;});assert.equal(next[0],0);assert.deepEqual(events,['close','display','root:11','listen:6799']);assert.equal(g.connected,1);resolve();assert.equal(await pending,'Commit');assert.equal(checks,1);assert.equal(next[0],33);
});
// 원격 접속 대기 중 State가 교체되면 선행 캐시는 남기되 다음 상태를 쓰지 않는다.
test('State33 접속 대기 뒤 교체된 owner는 후속 쓰기 전에 거부한다',async()=>{
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const own=cs.participant(2),master=cs.participant(3),battle=cs.battle(1),put=(data,at,value)=>new DataView(data.buffer,data.byteOffset,data.byteLength).setUint32(at,value,true);put(own,0xa4,1);put(own,0xa8,5);put(battle,0x38,3);master[0x64]=4;put(master,0xa8,7);const current=new Uint32Array(36),next=new Uint32Array(36);current[0]=33;const g={state:{current,next},challenge:cs,player:{playerKnown:1,battleOwner:2},notified:1,cache:{index:0xffffffff,value:0xffffffff,battle:0xffffffff,slot:0xffffffff},gamePort:6799};let resolve;const gate=new Promise(done=>{resolve=done;}),events=[],h={open:id=>{events.push('open:'+id);return true;},closePending:()=>events.push('pending'),closeConnection:id=>events.push('close:'+id),connect:(id,_address,port)=>{events.push(`connect:${id}:${port}`);return gate;}};
 const pending=runNativeMetaConnectedStateAsync(33,g,h,()=>{if(current[0]!==33)throw new Error('현재 상태 교체');});assert.equal(g.cache.index,3);assert.equal(next[0],0);assert.equal(events.at(-1),'connect:9:6799');current[0]=3;resolve();await assert.rejects(pending,/현재 상태 교체/u);assert.equal(next[0],0);cs.dispose();
});
// 검사 Promise를 상태 유효성 확인 완료로 오인하지 않는다.
test('State29는 비동기 소유권 검사자를 거부한다',async()=>{const current=new Uint32Array(36),next=new Uint32Array(36);current[0]=29;const g={state:{current,next},metadataMode:0,connected:0,notified:1,cache:{index:0,value:0,battle:0,slot:0},gamePort:6799},h={closeProgress:()=>{},display:()=>{},rootLogin:()=>{},listen:()=>Promise.resolve()};await assert.rejects(runNativeMetaConnectedStateAsync(29,g,h,async()=>{}),/동기/u);assert.equal(next[0],0);});
