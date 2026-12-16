// 20h 참가자 추가 수신의 실제 CPP 기록과 하위 호출을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {receiveNativeMetaParticipantAdd} from '../src/network/native-meta-participant-add.js';

// 각 참가자·전투 기록 전체와 조기 실패 전 효과를 원문 관측에 비교한다.
test('참가자 추가 수신은 CPP 네 입력의 물리와 호출 순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-participant-add-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // 전투 없음·좌석 갱신·중복 진단·짧은 패킷을 같은 독립 CS로 만든다.
 for(const [index,[name,battle,duplicate,shortPacket]] of [['no-battle',false,false,false],['battle',true,false,false],['duplicate',true,true,false],['short',false,false,true]].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const p=cs.participant(2),b=cs.battle(1),packet=new Uint8Array(shortPacket?52:56),put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true);b[0]=1;put(b,4,99);if(duplicate){p[0x64]=1;put(b,0x3c,77);}packet[4]=2;put(packet,5,123);let trace='',error='-';
  const h={assertion:(expression,_file,line)=>{trace+=`A:${expression}:${line};`;},construct:r=>{trace+='C;';r[0x64]=1;put(r,0xa4,battle?1:0);put(r,0xa8,1);r[0xb2]=3;r[0xb4]=9;},battle:id=>{trace+=`B:${id};`;},seat:(_r,id,slot)=>{trace+=`S:${id}:${slot};`;return[1.25,-2.5];},chat:(id,_name,flags)=>{trace+=`H:${id}:${flags};`;},update:(id,mask)=>{trace+=`U:${id}:${mask};`;},refreshInfo:()=>{trace+='R;';}};
  try{receiveNativeMetaParticipantAdd(cs,packet,h);}catch(cause){if(!(cause instanceof RangeError))throw cause;error='range';}
  assert.equal(`${name}\t${error}\t${trace}\t${Buffer.from(p).toString('hex')}\t${Buffer.from(b).toString('hex')}`,rows[index]);
 }
});
