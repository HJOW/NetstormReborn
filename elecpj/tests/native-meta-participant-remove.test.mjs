// 21h 제거에서 실제 CPP의 전체 CS 물리와 장치 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {receiveNativeMetaParticipantRemove,observeNativeMetaParticipantRemove} from '../src/network/native-meta-participant-remove.js';

// 독립 CPP 여섯 입력의 참가자·전투 전체와 오류 전 효과를 비교한다.
test('21h 제거는 CPP의 여섯 경계와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-participant-remove-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // CPP의 여섯 가지 21h 제거 경계를 하나씩 실행해 전체 물리와 호출 순서를 대조한다.
 for(const [mode,name] of ['normal','battle','invalid','illegal','short','up'].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const p=cs.participant(2),b=cs.battle(1),put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true);p[0x64]=mode===2?0:(mode===5?0xa1:1);put(p,4,123);put(p,0xb8,17);b[0]=1;put(b,4,99);if(mode===1){put(p,0xa4,1);put(p,0xa8,1);put(b,0x3c,2);p[0xb2]=3;p[0xb4]=9;}const packet=new Uint8Array(mode===4?5:6);packet[4]=1;if(packet.length>5)packet[5]=mode===3?40:2;let trace='',error='-';
  const h={checking:()=>true,assertion:(expr,_file,line)=>{trace+=`A:${expr}:${line};`;},log:text=>{trace+=`L:${text.slice(0,-1)};`;},battle:id=>{trace+=`B:${id};`;},chat:id=>{trace+=`C:${id};`;},leave:(id,down)=>{trace+=`D:${id}:${Number(down)};`;},refreshInfo:()=>{trace+='R;';}};
  try{receiveNativeMetaParticipantRemove(cs,packet,h);}catch(cause){if(!(cause instanceof RangeError))throw cause;error='range';}
  assert.equal(`${name}\t${error}\t${trace}\t${Buffer.from(p).toString('hex')}\t${Buffer.from(b).toString('hex')}`,rows[mode]);
 }
});
// 수신·송신·진단 중 개수 변경의 관찰 결과를 실제 CPP와 비교한다.
test('21h 송신 관찰은 CPP와 같은 현재 인원 수를 다시 읽는다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-participant-remove-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // 수신과 송신, 도중 변경 사례에서 21h 송신 관찰의 단언 순서를 비교한다.
 for(const [index,[name,sending,mutate]] of [['receive',false,true],['send',true,false],['send-mutate',true,true]].entries()){
  const p=Uint8Array.of(1,0x21,0,0,mutate?255:3);let trace='';observeNativeMetaParticipantRemove(p,sending,(expression,line)=>{trace+=`A:${expression}:${line};`;if(mutate)p[4]=4;});assert.equal(`${name}\t${trace}\t${Buffer.from(p).toString('hex')}`,rows[6+index]);
 }
});
