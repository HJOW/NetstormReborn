// 실제 CPP 좌석 진입·항해의 기록·패킷·효과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {joinNativeMetaBattle,sailNativeMetaParticipant,dispatchNativeMetaSailInput} from '../src/network/native-meta-sail.js';

// 성공·송신 실패·송신 뒤 subscriber 교체·미발견의 다섯 경계다.
test('좌석 진입과 항해는 CPP의 패킷·현재 기록·순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-sail-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // 좌석 진입과 항해의 다섯 사례를 실행해 패킷, 기록, 효과 순서를 CPP와 대조한다.
 for(const [mode,name] of ['join','sail','send-failure','changed-subscriber','missing'].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const a=cs.participant(1),b=cs.participant(2),put=(data,at,value)=>new DataView(data.buffer,data.byteOffset,data.byteLength).setUint32(at,value,true);put(a,4,123);put(b,4,456);let subscriber=mode===4?999:123,trace='',error='-',wire='-';
  const h={subscriber:()=>{trace+='subscriber;';return subscriber;},seat:(_p,battle,seat)=>{trace+=`seat:${battle}:${seat};`;return[1.25,-2.5];},send:p=>{trace+='send;';wire=Buffer.from(p).toString('hex');if(mode===2)throw new Error('stop');if(mode===3)subscriber=456;},animate:p=>{trace+=`animate:${p[0]};`;}};
  try{if([0,2,4].includes(mode))joinNativeMetaBattle(cs,0x205,h);else sailNativeMetaParticipant(cs,[0x40400000,0x40800000],h);}catch(cause){if(cause.message==='stop')error='stop';else if(cause.message.includes('NULL 참가자'))error='missing';else throw cause;}assert.equal(`${name}\t${error}\t${trace}\t${wire}\t${Buffer.from(a).toString('hex')}\t${Buffer.from(b).toString('hex')}`,rows[mode]);cs.dispose();
 }
});

// 원문 네 메뉴 입력과 경고 단락의 열 경계를 비교한다.
test('메타 항해 입력은 CPP의 경고·좌표·억제 순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-sail-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u),cases=[['other',1,0,0],['release',0x8200006b,0,0],['sail-input',0x0200006c,0xfffe0003|0,0],['warn',0x0200006b,0x205,0],['passed',0x0200006b,0x205,1],['noshow',0x0200006b,0x205,2],['server',0x0200006b,0x205,3],['occupied',0x0200006b,0x205,4],['direct',0x020000e3,0x205,0],['suppress',0x020000fe,0x205,0]];
 // 메타 항해 입력 사례를 하나씩 넣어 경고, 좌표, 억제 순서를 대조한다.
 for(const [index,[name,code,y,mode]] of cases.entries()){
  let trace='';const h={passedDiags:()=>{trace+='passed;';return mode===1?1:0;},noShowWarn:()=>{trace+='noshow;';return mode===2?1:0;},serverSelection:()=>{trace+='server;';return mode===3?-1:0;},freeSlots:id=>{trace+=`free:${id};`;return mode===4?7:8;},tell:text=>{trace+=`tell:${text};`;},join:value=>{trace+=`join:${value};`;},sail:point=>{trace+=`sail:${point[0]}:${point[1]};`;},suppress:()=>{trace+='suppress;';}};const result=dispatchNativeMetaSailInput({code,x:0,y},h);assert.equal(`${name}\t${Number(result)}\t${trace}`,rows[5+index]);
 }
});
