// 실제 cpppj spring의 초기화·목표 설정 후 전체 물리를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {NativeSpring3d} from '../src/network/native-spring-3d.js';

// 독립 C++ 관측에 같은 초기 바이트와 시각·플래그만 전달한다.
test('메타 spring 초기화와 목표는 CPP 전체 필드와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-spring-target-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,6);
 const cases={init:[0,false,false],none:[0,false,true],xy:[4,false,true],height:[8,false,true],fast:[12,true,true],lock:[16,false,true]};
 for(const row of rows){ // 각 독립 입력은 현재 전역을 호출 시점에 조회한다.
  const [name,expected]=row.split('\t'),[flags,fast,target]=cases[name],fields=new Uint8Array(0x5c).fill(0xa5);let now=12.25;const spring=new NativeSpring3d(fields,{now:()=>now,fast:()=>fast,cameraHeight:()=>7});spring.initialize();if(target){now=42.5;spring.target(3.25,-4.5,-6.75,flags);}assert.equal(Buffer.from(fields).toString('hex'),expected,name);
 }
});

// 양의 double 바로 다음 비트를 사용해 엄격한 1/30초 경계를 재현한다.
function nextDouble(value){const data=new DataView(new ArrayBuffer(8));data.setFloat64(0,value,true);data.setBigUint64(0,data.getBigUint64(0,true)+1n,true);return data.getFloat64(0,true);}

// 시간 진행의 반환·가속·완료·높이 고정과 전체 92바이트를 CPP와 비교한다.
test('메타 spring 시간 진행은 CPP 경계와 전체 필드가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-spring-advance-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,7);const step=1/30;
 const cases={zero:[0,12,false,3.25,-4.5,2],exact:[step,12,false,3.25,-4.5,2],above:[nextDouble(step),12,false,3.25,-4.5,2],moving:[0.5,12,false,3.25,-4.5,2],fast:[2,12,true,3.25,-4.5,-6],near:[0.2,12,false,0.1,0.1,0],lock:[0.2,16,false,0,0,0]};
 for(const row of rows){ // 각 입력의 장기 시각과 실제 원문 물리를 따로 보유한다.
  const [name,advanced,expected]=row.split('\t'),[elapsed,flags,fast,x,y,z]=cases[name],fields=new Uint8Array(0x5c).fill(0xa5);let now=0;const spring=new NativeSpring3d(fields,{now:()=>now,fast:()=>fast,cameraHeight:()=>7});spring.initialize();spring.target(x,y,z,flags);now=elapsed;
  assert.equal(Number(spring.advance()),Number(advanced),name);assert.equal(Buffer.from(fields).toString('hex'),expected,name);
 }
});

// 독립 CPP가 같은 고정 입력 생성기로 관측한 두 차례 진행 결과를 전수 비교한다.
test('메타 spring은 CPP 다양한 목표와 연속 진행 240사례가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-spring-matrix-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,240);let seed=0x12345678;
 // 게임 난수와 별도인 관측 입력 생성기의 DWORD 감김을 유지한다.
 const next=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed;};
 for(let index=0;index<120;index++){ // 각 목표는 새 원문 물리에서 시작한다.
  const fast=next()&1,camera=(next()%81-40)/4,x=(next()%801-400)/8,y=(next()%801-400)/8,z=(next()%321-160)/8,flags=(next()%4)*4,delta=(next()%121)/60,fields=new Uint8Array(0x5c).fill(0xa5);let now=0;const spring=new NativeSpring3d(fields,{now:()=>now,fast:()=>fast,cameraHeight:()=>camera});spring.initialize();spring.target(x,y,z,flags);
  for(let pass=0;pass<2;pass++){ // 두 번째 실행은 첫 결과와 현재 시각을 그대로 이어 쓴다.
   const [expectedIndex,expectedPass,advanced,expected]=rows[index*2+pass].split('\t');assert.equal(Number(expectedIndex),index);assert.equal(Number(expectedPass),pass);now+=delta;assert.equal(Number(spring.advance()),Number(advanced),`${index}:${pass}`);assert.equal(Buffer.from(fields).toString('hex'),expected,`${index}:${pass}`);
  }
 }
});
