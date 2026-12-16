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
