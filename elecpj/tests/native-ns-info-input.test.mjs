// 독립 C++ 실행의 열 입력과 원래 호출 순서·패킷 바이트를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {handleNativeNsInfo} from '../src/editor/native-ns-info-input.js';

// 원문과 별도 JS 장치를 만들고 선택된 효과만 기록한다.
function observe(mode,event,second){
 const record=new Uint8Array(256),packet=new Uint8Array(12).fill(0xaa),trace=[];record[0x64]=mode==='inactive'||mode==='inactiveHigh'?0:1;record.set([0x78,0x56,0x34,0x12],4);record.set([0x10,0x32,0x54,0x76],0xb8);
 const hooks={command:address=>{trace.push('cmd:'+address);return address===0x542790?0x02000101:address===0x54278c?0x02000102:0x02000103;},
  roster:row=>{trace.push('roster:'+row);return mode==='rosterwrap'?-1:row+1;},participant:index=>{trace.push('participant:'+index);return mode==='short'?record.subarray(0,1):record;},
  mouse:()=>{trace.push('mouse');return{x:12,y:-3};},menu:(index,point)=>trace.push(`menu:${index}:${point.x}:${point.y}`),center:sid=>trace.push('center:'+sid),
  status:fill=>{trace.push('status');if(mode==='mutate')record[4]=0x42;fill(packet);trace.push('send');},kickoffSound:()=>{trace.push('sound');if(mode==='throw')throw new Error('sound failure');},
  base:(original,first,last)=>{trace.push(`base:${original}:${first}:${last}`);return 7;}};
 if(mode==='missing')delete hooks.center;let outcome;try{outcome='ok:'+handleNativeNsInfo(event,9,second,hooks);}catch(error){outcome='error:'+error.message;}
 return [mode,String(event),String(second),outcome,trace.join(';'),Buffer.from(packet).toString('hex')];
}

// C++ 표의 입력만 장치에 공급하고 뒤의 호출/패킷은 생성 결과와 비교한다.
test('독립 C++ NSInfo 루트 입력 열세 사례의 호출과 패킷이 같다',()=>{
 const bytes=fs.readFileSync(new URL('./fixtures/ns-info-input-cpp-20261216.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/ns-info-input-cpp-20261216.tsv.json',import.meta.url),'utf8'));
 assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);const lines=bytes.toString('utf8').trim().split(/\r?\n/u);assert.equal(lines.length,meta.observations);assert.equal(lines.length,13);
 // 관측 행마다 같은 입력으로 다시 실행해 여섯 열의 호출 순서와 패킷 바이트를 비교한다.
 for(const line of lines){const columns=line.split('\t');assert.equal(columns.length,6);assert.deepEqual(observe(columns[0],Number(columns[1]),Number(columns[2])),columns);}
});

// 바이트 범위와 잘못된 입력을 기본 성공으로 바꾸지 않는다.
test('실제 참가자와 송신 바이트의 범위 오류를 유지한다',()=>{
 const common={command:address=>address===0x542790?1:address===0x54278c?2:3,participant:()=>Uint8Array.of(1),roster:()=>1,base:()=>0};
 assert.throws(()=>handleNativeNsInfo(1,0,1,{...common,roster:()=>undefined}),/DWORD 반환 필요/u);assert.throws(()=>handleNativeNsInfo(1,0,1,common),/flag BYTE 부족/u);assert.throws(()=>handleNativeNsInfo(-1,0,1,common),/DWORD 범위/u);
 const active=new Uint8Array(0x65);active[0x64]=1;assert.throws(()=>handleNativeNsInfo(1,0,1,{...common,participant:()=>active,mouse:()=>null,menu:()=>{}}),/화면 좌표 필요/u);assert.throws(()=>handleNativeNsInfo(2,0,1,{...common,participant:()=>active,center:()=>{}}),/CS DWORD 부족/u);
 assert.throws(()=>handleNativeNsInfo(3,0,1,{...common,participant:()=>active,status:fill=>fill(new Uint8Array(7)),kickoffSound:()=>{}}),/패킷 DWORD 부족/u);
});
