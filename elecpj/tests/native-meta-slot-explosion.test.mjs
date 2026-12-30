// 실제 CPP 메타 좌석 폭발의 포구·좌표·효과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {explodeNativeMetaBattleSlot} from '../src/network/native-meta-slot-explosion.js';

// 여덟 포구·비활성·진단 재활성·범위 오류를 현재 CS로 비교한다.
test('좌석 폭발은 CPP 열두 경계의 포구와 float 비트가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-slot-explosion-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),cases=[...Array.from({length:8},(_,i)=>[`slot${i}`,i,0]),['inactive',0,1],['reactivate',0,2],['bad',8,0],['ground-failure',0,3]];
 // 좌석 0~7과 경계 사례의 전투 폭발을 실행해 포구 좌표의 float 비트를 대조한다.
 for(const [index,[name,seat,mode]] of cases.entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const battle=cs.battle(1),raw=new Uint8Array(50),put=(data,at,value)=>new DataView(data.buffer,data.byteOffset,data.byteLength).setUint32(at,value,true),floatBits=value=>{const d=new DataView(new ArrayBuffer(4));d.setFloat32(0,value,true);return d.getUint32(0,true);};battle[0]=mode===1||mode===2?0:1;put(battle,0x20,42);raw[10]=109;put(raw,0xe,floatBits(12.25));put(raw,0x12,floatBits(-3.5));let trace='',error='-';
  const h={assertion:(expression,_file,line)=>{trace+=`A:${expression}:${line};`;if(mode===2)battle[0]=1;},raw:id=>{trace+=`raw:${id};`;return raw;},shape:{firstFrame:type=>{trace+=`first:${type};`;return 100;},muzzle:(type,frame)=>{trace+=`muzzle:${type}:${frame};`;return[7,-9];}},ground:(x,y)=>{trace+=`ground:${floatBits(x)}:${floatBits(y)};`;if(mode===3)throw new Error('stop');},sound:(x,y)=>{trace+=`sound:${floatBits(x)}:${floatBits(y)};`;}};
  try{explodeNativeMetaBattleSlot(cs,1,seat,{baseCellFloatBits:[floatBits(16),floatBits(11)]},h);}catch(cause){if(cause.message==='stop')error='stop';else if(cause instanceof RangeError)error='range';else throw cause;}assert.equal(`${name}\t${error}\t${trace}`,rows[index]);cs.dispose();
 }
});
