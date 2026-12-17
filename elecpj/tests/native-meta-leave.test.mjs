// 실제 CPP 메타 이탈의 부분 효과와 CS·존 전체 기록을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {leaveNativeMetaDisplay} from '../src/network/native-meta-leave.js';

// 실제 DWORD의 해당 폭만 기록한다.
function put(bytes,at,value){new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true);}
// 정상·재진입·실패에서 호출 순서와 배열 반납 시점을 확인한다.
test('메타 이탈은 CPP 존·참가자·전투 삭제와 부분 실패가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-leave-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,3);
 for(const row of rows){ // 각 독립 장면은 같은 초기 배열과 현재 기록으로 시작한다.
  const [name,expectedError,expectedTrace,expectedAlive,expectedZones,expectedFirst,expectedSecond,expectedBattle]=row.split('\t'),challenge=new ClientChallengeGlobals();challenge.prepare(()=>{});const zones=new Uint8Array(7344);put(zones,0,1);put(zones,76,10);put(zones,144,1);put(zones,220,11);
  const first=challenge.participant(1),second=challenge.participant(2),battle=challenge.battle(1);put(first,0xb8,20);put(second,0xb8,21);put(battle,0x20,30);const a=challenge.allocateArray(3),b=challenge.allocateArray(4);put(first,0xbc,a);put(first,0xc0,b);put(first,0xc4,71);put(first,0xc8,72);let trace='',error='-';
  try{leaveNativeMetaDisplay(challenge,zones,{destroy:(sid,flags)=>{trace+=`${sid}:${flags};`;if(name==='mutate'&&sid===20){put(challenge.participant(1),0xb8,999);put(challenge.participant(1),0xc4,111);}if(name==='failure'&&sid===21)throw new Error('stop');}});}catch(caught){if(caught.message!=='stop')throw caught;error='stop';}
  const alive=token=>{try{challenge.arrayBytes(token);return 1;}catch{return 0;}};assert.equal(error,expectedError,name);assert.equal(trace,expectedTrace,name);assert.equal(`${alive(a)}${alive(b)}`,expectedAlive,name);assert.equal(Buffer.from(zones.subarray(0,288)).toString('hex'),expectedZones,name);assert.equal(Buffer.from(first).toString('hex'),expectedFirst,name);assert.equal(Buffer.from(second).toString('hex'),expectedSecond,name);assert.equal(Buffer.from(battle).toString('hex'),expectedBattle,name);challenge.dispose();
 }
});
