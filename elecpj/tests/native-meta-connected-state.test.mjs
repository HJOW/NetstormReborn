// State29~33의 현재 캐시와 연결 효과를 독립 CPP와 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {runNativeMetaConnectedState} from '../src/network/native-meta-connected-state.js';

// 성공·대기·실패·자기/원격 master·master 부재의 열한 경계를 관측한다.
test('State29~33은 CPP의 상태·호출·오류 효과와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-connected-state-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),cases=[['29',29,0],['30',30,0],['31',31,0],['32-retry',32,0],['32-wait',32,1],['33-lost',33,0],['33-unknown',33,1],['33-empty',33,2],['33-self',33,3],['33-peer',33,4],['33-nomaster',33,5]];
 // State 29~33의 사례를 하나씩 실행해 CPP의 호출 순서, 상태, 오류와 비교한다.
 for(const [index,[name,selected,mode]] of cases.entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const current=new Uint32Array(36),next=new Uint32Array(36);current[0]=selected;current[15]=42;const g={state:{current,next},challenge:cs,player:{battleOwner:2,playerKnown:mode===1?0:1},zone:8,metadataMode:0,connected:0,notified:1,cache:{index:0xffffffff,value:0xffffffff,battle:0xffffffff,slot:0xffffffff},gamePort:9999},own=cs.participant(2),other=cs.participant(3),battle=cs.battle(1),put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true);
  if(mode>=3){put(own,0xa4,1);put(own,0xa8,5);put(battle,0x38,mode===3?2:3);if(mode!==5){const master=mode===3?own:other;master[0x64]=4;put(master,0xa8,7);master[0x1a0]=105;master[0x1a1]=112;}}
  let trace='',error='-';const h={request:n=>{trace+=`request:${n};`;},translate:text=>{trace+=`translate:${text};`;return text;},progress:text=>{trace+=`progress:${text};`;},modalSerial:()=>{trace+='modal;';return mode===1?42:99;},closeProgress:()=>{trace+='closeProgress;';},display:()=>{trace+='display;';},rootLogin:n=>{trace+=`root:${n};`;},listen:n=>{trace+=`listen:${n};`;},closePending:()=>{trace+='closePending;';},closeConnection:n=>{trace+=`close:${n};`;},notifyMaster:()=>{trace+='notify;';},sendLogin:()=>{trace+='login;';},open:n=>{trace+=`open:${n};`;return !(selected===33&&mode===0)&&n===11;},status:n=>{trace+=`status:${n};`;return -1;},connect:(n,address,port)=>{trace+=`connect:${n}:${String.fromCharCode(...address.subarray(0,2))}:${port};`;}};
  try{runNativeMetaConnectedState(selected,g,h);}catch(cause){if(!(cause instanceof RangeError))throw cause;error='range';}const fields=[g.metadataMode,g.connected,g.notified,g.cache.index,g.cache.value,g.cache.battle,g.cache.slot,next[0]].join(',');// CPP1549(2026-12-23)부터 master 부재는 예외 없이 정리 뒤 다음33을 기다린다. 옛 CPP 관측 줄(range·next0)은 고정 자료로 보존하고 기대만 바꾼다. (2026-12-24 E2993, EL-CP1549-1)
  const expected=name==='33-nomaster'?rows[index].replace('\trange\t','\t-\t').replace(/,0$/u,',33'):rows[index];assert.equal(`${name}\t${error}\t${trace}\t${fields}`,expected);cs.dispose();
 }
});

// 로그인 성공의 CS Reset과 거부별 창·현재 immediate를 CPP와 비교한다.
test('State28은 CPP의 로그인 성공과 거부 결과를 따른다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-connected-state-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // 로그인 응답 코드별로 State 28의 호출 순서와 결과 상태, 참가자 바이트를 대조한다.
 for(const [index,code] of [1,3,4,5,6,99].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const p=cs.participant(2);p[2]=91;const current=new Uint32Array(36),phase=new Uint32Array(36),immediate=new Uint32Array(36);current[0]=28;current[14]=code;phase[13]=7;const g={state:{current,phase,immediate,next:new Uint32Array(36)},challenge:cs,zone:8};let trace='';const h={request:n=>{trace+=`request:${n};`;},translate:text=>{trace+=`translate:${text};`;return text;},progress:text=>{trace+=`progress:${text};`;},tell:text=>{trace+=`tell:${text};`;return 77;},resetCamera:()=>{trace+='camera;';}};
  assert.equal(runNativeMetaConnectedState(28,g,h),'Commit');assert.equal(`${code}\t${trace}\t${g.zone},${immediate[15]}\t${Buffer.from(p).toString('hex')}`,rows[11+index]);cs.dispose();
 }
});

// 256BYTE 지역 서식의 폭·정밀도와 초과 오류까지 비교한다.
test('State28 로그인 서식과 크기 경계는 CPP와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-connected-state-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // 서식 사례와 크기 초과 사례의 State 28 결과를 CPP 행과 비교한다.
 for(const [index,name] of ['format','overflow'].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const current=new Uint32Array(36),immediate=new Uint32Array(36);current[0]=28;current[14]=3;const g={state:{current,immediate,phase:new Uint32Array(36)},challenge:cs};let trace='',error='-';const h={translate:text=>{trace+='translate;';return text==='Challenge server login denied:%s'?(index===0?'X %% %10.3s':'A'.repeat(256)):text;},progress:text=>{trace+=`progress:${text};`;},tell:text=>{trace+=`tell:${text};`;return 77;},request:n=>{trace+=`request:${n};`;},resetCamera:()=>{trace+='camera;';}};
  try{runNativeMetaConnectedState(28,g,h);}catch(cause){if(!(cause instanceof RangeError))throw cause;error='range';}assert.equal(`${name}\t${error}\t${trace}\t${immediate[15]}`,rows[17+index]);cs.dispose();
 }
});

// 한국어 번역의 UTF-8 실제 BYTE 길이와 256BYTE 초과 효과를 비교한다.
test('State28 한국어 번역의 UTF-8 버퍼 경계는 CPP와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-connected-state-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // 한국어 번역의 UTF-8 길이가 맞는 경우와 넘치는 경우를 CPP 행과 비교한다.
 for(const [index,name] of ['utf8','utf8-overflow'].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const current=new Uint32Array(36),immediate=new Uint32Array(36);current[0]=28;current[14]=3;const g={state:{current,immediate,phase:new Uint32Array(36)},challenge:cs};let trace='',error='-';const h={translate:text=>{trace+='translate;';if(text==='Challenge server login denied:%s')return index?'한'.repeat(86):'거절:%s';return text==='Player already logged in'?'실패':text;},progress:text=>{trace+=`progress:${Buffer.from(text,'utf8').toString('hex')};`;},tell:text=>{trace+=`tell:${text};`;return 77;},request:n=>{trace+=`request:${n};`;},resetCamera:()=>{trace+='camera;';}};
  try{runNativeMetaConnectedState(28,g,h);}catch(cause){if(!(cause instanceof RangeError))throw cause;error='range';}assert.equal(`${name}\t${error}\t${trace}\t${immediate[15]}`,rows[19+index]);cs.dispose();
 }
});
// 동기 본문에 잘못 전달된 거절 Promise를 미처리 예외로 남기지 않는다.
test('State29 동기 장치는 거절 Promise를 명시 거부한다',async()=>{const current=new Uint32Array(36),next=new Uint32Array(36);current[0]=29;const g={state:{current,next},metadataMode:0,connected:0,notified:1,cache:{index:0,value:0,battle:0,slot:0},gamePort:6799},h={closeProgress:()=>{},display:()=>{},rootLogin:()=>{},listen:()=>Promise.reject(new Error('실제 실패'))};assert.throws(()=>runNativeMetaConnectedState(29,g,h),/동기/u);await new Promise(setImmediate);assert.equal(next[0],0);});

// CPP1549: master 부재(-1) 대기가 반복돼도 다시 닫거나 접속하지 않고, 새 master가 생기면 기존 원격 경로로 연결9에 접속한다. (2026-12-24 E2993, EL-CP1549-1)
test('State33 master 부재는 대기하고 새 master가 생기면 복구한다(CPP1549)',()=>{
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const current=new Uint32Array(36),next=new Uint32Array(36);current[0]=33;
 const g={state:{current,next},challenge:cs,player:{battleOwner:2,playerKnown:1},zone:8,metadataMode:0,connected:0,notified:1,cache:{index:0xffffffff,value:0xffffffff,battle:0xffffffff,slot:0xffffffff},gamePort:9999};
 const put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true),own=cs.participant(2),other=cs.participant(3),battle=cs.battle(1);
 put(own,0xa4,1);put(own,0xa8,5);put(battle,0x38,3);
 const calls=[];const h={open:n=>n===11,closePending:()=>calls.push('pending'),closeConnection:n=>calls.push(`close:${n}`),connect:n=>calls.push(`connect:${n}`),status:()=>0,notifyMaster:()=>calls.push('notify'),sendLogin:()=>calls.push('login')};
 assert.equal(runNativeMetaConnectedState(33,g,h),'Commit');assert.equal(calls.filter(call=>call.startsWith('connect')).length,0);assert.equal(next[0],33);assert.equal(g.cache.index,0xffffffff);
 calls.length=0;current[0]=33;runNativeMetaConnectedState(33,g,h);assert.deepEqual(calls,[]);assert.equal(next[0],33);
 other[0x64]=4;put(other,0xa8,7);calls.length=0;current[0]=33;runNativeMetaConnectedState(33,g,h);
 assert.equal(g.cache.index,3);assert.ok(calls.includes('connect:9'));assert.ok(!calls.includes('notify'));cs.dispose();
});
