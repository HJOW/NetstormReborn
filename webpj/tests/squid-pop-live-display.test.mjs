// 실제 Pop의 표시 가상 호출은 같은 SID Pool 물리를 사용한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {SidPool} from '../www/core/sid-pool.js';
import {SquidHash} from '../www/core/squid-hash.js';
import {SquidPop} from '../www/core/squid-pop.js';
// Sprite 표시가 현재 필드에 쓴 값은 원본처럼 Pool에도 반영된다.
test('Pop 표시 갱신은 살아 있는 Sprite 슬롯을 빌린다',()=>{
 const pool=new SidPool(24000,{server:false}),sid=pool.allocate(2),raw=pool.physical(sid);raw.fill(0);new DataView(raw.buffer,raw.byteOffset,raw.byteLength).setUint32(0,0x50cc08,true);raw[10]=74;raw[11]=4;const types=Array.from({length:188},()=>({cost:0,flags1:0,flags2:0,footX:1,footY:1,maxHitPoints:91,zOrder:7}));types[74].flags2=1;let calls=0;const display={update:current=>{calls++;assert.equal(current.buffer,raw.buffer);assert.equal(current.byteOffset,raw.byteOffset);current[0x23]=20;}};const pop=new SquidPop(pool,new SquidHash(),new Uint8Array(65536),{display});pop.bindDiagnostics({types,frameSize:()=>[1,1],metamap:()=>true,assertion:()=>{}});pop.popCurrent(sid,30,40);assert.equal(calls,1);assert.equal(pool.physical(sid)[0x23],20);
});
