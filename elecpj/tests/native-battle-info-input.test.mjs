// 실제 전투 물리와 입력 장치의 호출 순서를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {HudBattleInfoNode} from '../../webpj/www/ui/hud-ns-info-create.js';
import {handleNativeBattleInfo} from '../src/editor/native-battle-info-input.js';

// 각 사건은 독립된 노드와 전투 물리, 호출 기록을 사용한다.
function setup() {
 const node = new HudBattleInfoNode(); Object.assign(node,{battle:1,title:9,changed:1,mode:2,x:3,y:4});
 const battle = new Uint8Array(0x59 + 87); battle[0]=1; const trace=[];
 const commands = new Map([[0x54278c,1],[0x542b80,2],[0x542b7c,3],[0x5429e0,4],[0x5429e4,5]]);
 const h = {metamap:()=>1,battle:()=>battle,command:address=>commands.get(address),serial:()=>19,guySound:()=>trace.push('sound'),data:(id,options,length)=>trace.push(`data:${id}:${options.length}:${length}`),push:()=>{trace.push('push');node.x=7;},attach:(id,x,y)=>trace.push(`attach:${id}:${x}:${y}`),sortMenu:()=>trace.push('sort'),optionsMenu:()=>trace.push('options'),optionMenu:(n,o,index)=>trace.push(`option:${index}`),excludeMenu:()=>trace.push('exclude'),removeMenu:type=>trace.push(`remove:${type}`)};
 return {node,battle,trace,h};
}

test('전투 관문과 메뉴 반환 및 변경 뒤 송신 순서를 지킨다',()=>{
 const {node,battle,trace,h}=setup(); assert.equal(handleNativeBattleInfo(2,node,1,19,24,h),1); assert.deepEqual(trace,['sort']); trace.length=0;
 assert.equal(handleNativeBattleInfo(2,node,1,19,1,h),1); assert.deepEqual(trace,['sound','data:1:87:87','push','attach:2:7:4']); assert.equal(battle[0x59],1);
 trace.length=0; assert.equal(handleNativeBattleInfo(2,node,4,0,7,h),1); assert.deepEqual(trace,['sound','data:1:87:87','push','attach:2:7:4']); assert.equal(battle[0x59+0x17],7);
 trace.length=0; node.changed=0; assert.equal(handleNativeBattleInfo(2,node,4,0,8,h),0); assert.deepEqual(trace,[]);
 battle[0]=0; assert.equal(handleNativeBattleInfo(2,node,1,19,24,h),0);
});

test('직접 설정과 모드 변경은 원문 반환 및 현재 위치를 사용한다',()=>{
 const {node,battle,trace,h}=setup(); assert.equal(handleNativeBattleInfo(2,node,3,0,(1<<16)|2,h),0); assert.equal(battle[0x5a],2); assert.deepEqual(trace,['data:1:87:87','push','attach:2:7:4']);
 trace.length=0; assert.equal(handleNativeBattleInfo(2,node,2,0,5,h),0); assert.equal(node.mode,5); assert.deepEqual(trace,['push','attach:2:7:4']);
 assert.throws(()=>handleNativeBattleInfo(2,node,-1,0,0,h),/DWORD 범위/u);
});

// 독립 C++ 입력 관측의 분기·반환·효과와 옵션 87BYTE를 비교한다.
test('cpppj 전투 정보 입력 아홉 분기와 일치한다',async()=>{
 const {readFile} = await import('node:fs/promises'); const lines=(await readFile(new URL('./fixtures/cpp-battle-input-e2464.tsv',import.meta.url),'utf8')).trim().split(/\r?\n/u);
 const inputs=[[1,19,24],[1,19,1],[3,0,65538],[4,0,7],[5,0,7],[2,0,5],[4,0,8],[1,19,24],[1,19,27]]; assert.equal(lines.length,inputs.length);
 for (const line of lines) { // 각각 별도 물리와 현재 장치를 사용한다.
  const [id,result,trace,mode,options]=line.split('\t'), scenario=Number(id), state=setup();
  if (scenario===6) state.node.changed=0; if (scenario===7) state.battle[0]=0;
  assert.equal(handleNativeBattleInfo(2,state.node,...inputs[scenario],state.h),Number(result)); assert.equal(state.trace.join(';'),trace); assert.equal(state.node.mode,Number(mode)); assert.equal([...state.battle.subarray(0x59)].join(','),options);
 }
});
