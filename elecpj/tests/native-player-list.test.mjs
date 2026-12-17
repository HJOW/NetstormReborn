// 독립 원본 Player 목록 관측의 전체 입력·반환·효과 순서를 재생한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {nativePlayerList} from '../src/editor/native-player-list.js';
// 관측과 같은 BYTE 문자열의 소문자 16진수 표현이다.
const hex=text=>Buffer.from(text,'latin1').toString('hex');
// 현재 Player9·전역·GUI 스택과 원문 효과 관측을 한 사례씩 만든다.
function replay(line){
 const input=line.split(',').map(Number),globals=new Map(),addresses=[0x5c85a4,0x594fbc,0x594fa4,0x594fb8,0x594fc8,0x594fa0,0x59507c,0x595344,0x531860,0x531864,0x5c78d4,0x5c7b14,0x531900,0x531904,0x55b4b0],indices=[1,2,3,4,5,6,9,10,11,12,13,14,15,16,17],players=Array.from({length:9},()=>new Uint8Array(180)),events=[],stack=[];let created=0;
 // 원문의 독립 전역 입력과 각 현재 Player 행을 준비한다.
 for(let i=0;i<indices.length;i++)globals.set(addresses[i],input[indices[i]]);globals.set(0x563e38,0x01001234);
 /* 아홉 Player의 이름·구독자·관전 비트를 각각 준비한다. */for(let owner=0;owner<9;owner++){const row=players[owner],active=owner&&((input[18]>>>(owner-1))&1),view=new DataView(row.buffer);view.setUint32(0x2c,active?owner*100:0,true);row[0x50]=(owner%2?1:0x20)|(owner%3===0?8:0);row.set(Buffer.from('Player'+owner),0xc);globals.set(0x52f81e+owner,(input[15]>>>owner)&1);}
 const add=value=>events.push(value),begin=value=>{add(value);stack.push((0x01001000+(++created)*0x100)>>>0);},h={
  global:address=>{if(!globals.has(address))throw new Error('미명시 전역 '+address);if(address===0x55b4b0)add('PA');return globals.get(address);},
  player:owner=>players[owner],translate:value=>{add('T,'+hex(value));return value;},vertical:()=>begin('V'),fancy:()=>begin('F'),title:value=>add('TITLE,'+hex(value)),
  refreshPriest:owner=>{add('RF,'+owner);if(input[19]&16)players[owner][0x50]^=0x21;},rank:index=>{add('RANK,'+index);return index+3;},rankPicture:rank=>{add('PIC,'+rank);return '~[Iicon.B'+rank+']';},
  level:owner=>{add('LEVEL,'+owner);if(input[19]&32)globals.set(0x594fa4,1);return 0x100+owner+4;},format:(pattern,value)=>{add('FMT,'+hex(pattern)+','+value);return pattern.replace('%d',String(value));},
  playerMenu:subscriber=>{add('PM,'+subscriber);return 200+subscriber/100;},submenu:(label,child,enabled,checked)=>add('S,'+hex(label)+','+child+','+enabled+','+checked),
  current:()=>{add('N');return stack.at(-1);},take:()=>{add('Q');return stack.pop();},node:()=>({baseWidth:130.5,baseHeight:201.25}),attachCurrent:(x,y,parent)=>{add('A,'+(x>>>0)+','+(y>>>0)+','+parent);stack.pop();},
 };
 const result=nativePlayerList(h,Boolean(input[7]));assert.equal(stack.length,0);return result+'|'+events.join(';');
}
// 원본 두 실행기의 모든 행을 각 독립 상태로 대조한다.
test('원본 Players 530관측의 결과와 전체 효과 순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('../../cpppj/tests/fixtures/player-list-menu-x86.tsv',import.meta.url),'utf8').trimEnd().split(/\r?\n/u).slice(1);assert.equal(rows.length,530);
 /* 각 독립 원본 관측의 반환과 전체 효과를 비교한다. */for(const row of rows){const [name,input,expected]=row.split('\t');assert.equal(replay(input),expected,name);}
});
