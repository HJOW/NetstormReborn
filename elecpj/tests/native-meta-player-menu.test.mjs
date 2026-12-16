// 실제 참가자 기록의 자기/타인 메뉴 분기와 신뢰도를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {openNativeMetaParticipantMenu,nativeMetaPlayerReliability} from '../src/editor/native-meta-player-menu.js';

// CS 비정렬 DWORD를 원문 순서로 저장한다.
function put(bytes,offset,value){new DataView(bytes.buffer).setUint32(offset,value,true);}

test('자기 메뉴는 현재 전투와 subscriber를 읽고 같은 객체에 부착한다',()=>{
 const record=new Uint8Array(460);put(record,4,7);put(record,0xa4,2);put(record,0xb8,33);record[0x26]=65;const calls=[];
 const h={subscriber:()=>7,beginFancy:()=>calls.push('begin'),translate:text=>text,title:text=>calls.push(`title:${text}`),command:key=>key,item:(...args)=>calls.push(args),attachCurrentObject:(...args)=>calls.push(args)};
 openNativeMetaParticipantMenu(record,4,5,h);assert.deepEqual(calls,['begin','title:Player A\n',['Leave this Battle',0x542714,0],['View your Player Info',0x542960,7],[33,4,5]]);
});

test('타인 메뉴는 자신 메뉴 장치를 요구하지 않고 신뢰도의 0과 상한을 보존한다',()=>{
 const record=new Uint8Array(460);put(record,4,7);put(record,0xb8,33);const calls=[];openNativeMetaParticipantMenu(record,4,5,{subscriber:()=>9,playerMenu:id=>(calls.push(id),11),root:()=>12,attachObject:(...args)=>calls.push(args)});assert.deepEqual(calls,[7,[11,33,4,5,12,0]]);
 assert.equal(nativeMetaPlayerReliability(false,1),100);assert.equal(nativeMetaPlayerReliability(true,1,()=>record),100);record[0x54]=4;record[0x56]=3;assert.equal(nativeMetaPlayerReliability(true,1,()=>record),75);record[0x56]=5;assert.equal(nativeMetaPlayerReliability(true,1,()=>record),100);
});

// 독립 cpppj 관측과 같은 세 CS 입력의 메뉴 효과와 신뢰도를 비교한다.
test('cpppj 메타 참가자 메뉴 세 분기와 일치한다',async()=>{
 const {readFile}=await import('node:fs/promises');const lines=(await readFile(new URL('./fixtures/cpp-meta-player-menu-e2495.tsv',import.meta.url),'utf8')).trim().split(/\r?\n/u);assert.equal(lines.length,3);
 for(const line of lines){ // 각 분기마다 원본과 같은 독립 참가자 기록을 쓴다.
  const [id,expectedTrace,expectedReliability]=line.split('\t'),scenario=Number(id),record=new Uint8Array(460);put(record,4,scenario===2?0:7);put(record,0xa4,scenario===0?2:0);put(record,0xb8,33);record[0x26]=65;record[0x54]=4;record[0x56]=3;let trace='';
  const h={subscriber:()=>scenario===1?9:scenario===2?0:7,root:()=>12,command:key=>key,translate:text=>text,beginFancy:()=>{trace+='begin;';},title:text=>{trace+=`title:${text.replaceAll('\n','|')};`;},item:(text,command,parameter)=>{trace+=`item:${text}:${command}:${parameter};`;},attachCurrentObject:(object,x,y)=>{trace+=`current:${object}:${x}:${y};`;},playerMenu:id=>{trace+=`player:${id};`;return 11;},attachObject:(menu,object,x,y,parent,mode)=>{trace+=`attach:${menu}:${object}:${x}:${y}:${parent}:${mode};`;}};
  openNativeMetaParticipantMenu(record,4,5,h);assert.equal(trace,expectedTrace);assert.equal(nativeMetaPlayerReliability(true,1,()=>record),Number(expectedReliability));
 }
});
