// NSInfo 목록의 현재 참가자 정렬과 행 메타데이터를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {refreshNativeNsInfoRoster} from '../src/editor/native-ns-roster.js';

test('정렬 행 번호와 현재 참가자, 소유 색을 구분한다',()=>{
 const records=Array.from({length:40},()=>new Uint8Array(0xc0)),order=new Uint32Array(40);order[0]=99;
 // 두 참가자는 다른 레벨과 소유자를 사용한다.
 for(const [id,level,minor,owner] of [[2,3,78,7],[4,1,79,8]]) {const record=records[id];record[0x64]=1;record[0x58]=level;record[0x26]=64+id;record[0xb2]=minor;new DataView(record.buffer).setUint32(0xb8,owner,true);}
 const globals={metamap:1,known:1,owner:7,info:{rosterOrder:order}},rows=[],h={read:address=>address===0x5c78d0?5:address===0x59afd8?6:1,root:()=>({roster:12}),replace:()=>{},wrap:()=>{},participant:id=>records[id],weight:()=>0,objectOwner:id=>id,append:(...args)=>rows.push(args)};
 refreshNativeNsInfoRoster(1,globals,h);assert.equal(order[0],99);assert.equal(rows.length,2);
 assert.deepEqual(rows.map(row=>[row[1],row[3]]),[[' 2.0 D\n',2],[' 4.0 B\n',4]]);assert.equal(rows[0][2][2],0x9d);assert.equal(rows[1][2][2],6);
});

test('관문이 닫히면 실제 장치를 읽지 않는다',()=>{refreshNativeNsInfoRoster(1,{metamap:0,known:1},{});});


// 독립 C++ 목록 관측과 같은 CS 입력에서 출력 및 40DWORD 정렬표를 비교한다.
test('cpppj 참가자 목록 세 분기와 일치한다',async()=>{
 const {readFile}=await import('node:fs/promises');const lines=(await readFile(new URL('./fixtures/cpp-ns-roster-e2474.tsv',import.meta.url),'utf8')).trimEnd().split(/\r?\n/u);assert.equal(lines.length,3);
 for(const line of lines) { // 각 관측은 독립된 현재 CS와 정렬표를 소유한다.
  const [id,expectedTrace,expectedOrder]=line.split('\t'),scenario=Number(id),records=Array.from({length:40},()=>new Uint8Array(460)),order=new Uint32Array(40);order[0]=99;let trace='';
  for(const [player,level,minor,owner] of [[2,3,78,7],[4,scenario===2?3:1,79,8]]) { // C++ 관측과 동일한 실제 기록을 채운다.
   const record=records[player];record[0x64]=1;record[0x58]=level;record[0x54]=player;record[0x26]=64+player;record[0xb2]=minor;record[0xb8]=owner;
  }
  const h={root:()=>({roster:12}),read:address=>address===0x5c78d0?5:address===0x59afd8?6:1,replace:()=>{trace+='replace;';},wrap:()=>{trace+='wrap;';},participant:id=>records[id],weight:bytes=>bytes[0],objectOwner:id=>id,append:(_token,text,context,row)=>{trace+=`${row}:${text.replace(/\n$/u,'')}:${context[2]};`;}};
  refreshNativeNsInfoRoster(1,{metamap:scenario!==0,known:1,owner:7,info:{rosterOrder:order}},h);assert.equal(trace,expectedTrace);assert.equal([...order].join(','),expectedOrder);
 }
});
