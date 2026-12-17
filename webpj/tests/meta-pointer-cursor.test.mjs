// 메타 장치의 커서 잠금·폴링 순서가 일반 입력과 섞이지 않는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {CampaignUserInput} from '../www/core/campaign-user-input.js';
// 실제 공통 입력기의 도달 장치를 세어 메타 잠금과 해제 시점을 구별한다.
test('메타 포인터는 잠금에 따라 원문 커서 입력과 폴링을 구분한다',()=>{
 const calls=[],drop={lockDepth:1},cursor={snapToGrid:{value:0},placement:{placementFlags:0},handleInput:()=>{calls.push('handle');return false;},update:()=>calls.push('update')},session={cursor:()=>cursor,cursorDropSettings:()=>drop,localOwner:()=>1},world={session:()=>session,cursorRotationMode:()=>0,setMousePoint:()=>calls.push('point'),updateMovementCursor:()=>calls.push('movement')},config={readInt:()=>{calls.push('config');return{value:0};}},user=new CampaignUserInput(world,config,{paused:()=>false,queue:{pushCommand:()=>assert.fail()}}),release=user.bindMetaPointer(()=>{calls.push('meta');return true;});
 user.event({code:0x10000,x:1,y:2});assert.deepEqual(calls,['config','config','meta']);calls.length=0;user.updateCursor({code:0,x:1,y:2});assert.deepEqual(calls,['point','movement']);calls.length=0;drop.lockDepth=0;user.event({code:0x10000,x:1,y:2});assert.deepEqual(calls,['config','config','handle','meta']);calls.length=0;user.updateCursor({code:0,x:1,y:2});assert.deepEqual(calls,['point','update']);release();calls.length=0;user.updateCursor({code:0,x:1,y:2});assert.deepEqual(calls,['point','config','config','update']);
});
