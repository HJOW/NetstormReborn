// 실제 C++ 22h 이동의 참가자·전투·mutable packet과 효과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {receiveNativeMetaParticipantMove} from '../src/network/native-meta-participant-move.js';

// 대기·진입·자기 입장·이탈·좌석 변경·범위 오류의 아홉 실제 입력이다.
test('22h 이동은 CPP 아홉 경계의 전체 물리와 순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-participant-move-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // CPP의 아홉 가지 22h 이동 경계를 하나씩 실행해 결과를 대조한다.
 for(const [mode,name] of ['idle','join','self','leave','change-slot','bad-slot','mutate','sign','zero'].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const p=cs.participant(2),own=cs.participant(3),b=cs.battle(1),put=(bytes,at,value)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(at,value,true);put(p,4,123);p[0x64]=1;put(p,0x9c,0x3f800000);put(p,0xa0,0x40000000);b[0]=1;put(b,4,11);const owner=mode===2?2:3;if(mode===1||mode===4)put(own,0xa4,1);if([3,4,5].includes(mode)){put(p,0xa4,1);put(p,0xa8,1);put(b,0x3c,2);}if(mode===4)put(b,0x40,7);const packet=new Uint8Array(17);packet[4]=2;packet[5]=mode===2?5:mode===3?9:1;put(packet,7,0x40400000);put(packet,11,0x40800000);packet[15]=[1,2,4,5].includes(mode)?1:0;packet[16]=mode===5?9:mode===4?2:1;if(mode===7)packet[6]=0x80;if(mode===8){put(p,0x9c,0);put(packet,7,0x80000000);put(p,0xa0,0x40000000);put(packet,11,0x40000000);}let trace='',error='-';
  const h={owner:()=>{trace+='owner;';return owner;},assertion:(expr,_file,line)=>{trace+=`A:${expr}:${line};`;},kick:(a,c)=>{trace+=`kick:${a}:${c};`;},battle:n=>{trace+=`battle:${n};`;},kickedSound:()=>{trace+='kicked;';},dropSound:()=>{trace+='drop;';},thunder:()=>{trace+='thunder;';},music:()=>{trace+='music;';},seat:(_r,a,c)=>{trace+=`seat:${a}:${c};`;return[1.25,-2.5];},animate:r=>{trace+='animate;';if(mode===6){put(r,0x9c,0x42c80000);packet[4]=3;}},resetOptions:options=>{trace+='reset;';options[0]=77;},sendOptions:(n,options)=>{trace+=`send:${n}:${options[0]};`;},chatMode:n=>{trace+=`chat:${n};`;},chatMembers:()=>{trace+='members;';},refreshInfo:()=>{trace+='info;';},update:(a,c)=>{trace+=`update:${a}:${c};`;},refreshCore:()=>{trace+='core;';},rebuildName:n=>{trace+=`name:${n};`;}};
  try{receiveNativeMetaParticipantMove(cs,packet,{value:123},{value:1},h);}catch(cause){if(!(cause instanceof RangeError))throw cause;error='range';}assert.equal(`${name}\t${error}\t${trace}\t${Buffer.from(p).toString('hex')}\t${Buffer.from(b).toString('hex')}\t${Buffer.from(packet).toString('hex')}`,rows[mode]);cs.dispose();
 }
});
