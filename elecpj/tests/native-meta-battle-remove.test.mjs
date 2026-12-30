// 실제 CPP 24h 전투 제거의 기록·배열·진단 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {receiveNativeMetaBattleRemove} from '../src/network/native-meta-battle-remove.js';

// 활성·비활성·범위·실패·패킷 변경의 다섯 경계다.
test('24h 전투섬 제거는 CPP 다섯 경계의 물리와 순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-battle-remove-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // CPP가 관측한 다섯 경계 모드를 하나씩 실행해 24h 전투 제거 결과를 대조한다.
 for(const [mode,name] of ['active','inactive','range','failure','mutate'].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const record=cs.battle(2),put=(data,at,value)=>new DataView(data.buffer,data.byteOffset,data.byteLength).setUint32(at,value,true);record[0]=mode===1?0:1;put(record,0x20,42);const a=cs.allocateArray(3),b=cs.allocateArray(4);put(record,0x24,a);put(record,0x28,b);put(record,0x2c,71);put(record,0x30,72);put(cs.participant(1),0xa4,2);put(cs.participant(2),0xa4,2);const packet=Uint8Array.of(1,0x24,5,0,mode===2?10:2);let trace='',error='-';
  const h={log:text=>{trace+=`L:${text.slice(0,-1)};`;},leave:id=>{trace+=`leave:${id};`;if(mode===3)throw new Error('stop');},assertion:(expr,_file,line)=>{trace+=`A:${expr}:${line};`;if(mode===4)packet[4]=3;}};try{receiveNativeMetaBattleRemove(cs,packet,h);}catch(cause){if(cause.message==='stop')error='stop';else if(cause instanceof RangeError)error='range';else throw cause;}const alive=token=>{try{cs.arrayBytes(token);return 1;}catch{return 0;}};assert.equal(`${name}\t${error}\t${trace}\t${alive(a)}${alive(b)}\t${Buffer.from(record).toString('hex')}\t${Buffer.from(packet).toString('hex')}`,rows[mode]);cs.dispose();
 }
});
