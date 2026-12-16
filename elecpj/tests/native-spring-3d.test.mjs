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
