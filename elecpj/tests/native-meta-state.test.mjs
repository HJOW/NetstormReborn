// State19 요청 세 갈래와 부분 효과를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {installNativeMetaState} from '../src/network/native-meta-state.js';

// 공통 State 확정 전 원본 순서와 callback이 바꾼 현재 owner 재조회를 비교한다.
test('State19는 현재 요청 분기와 파일·UI 순서를 유지한다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-state-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 // State 19의 세 요청 분기를 돌며 요청 번호와 파일·UI 호출 순서를 확인한다.
 for(const [index,[flag,server,requested]] of [[1,0,25],[0,0xffffffff,34],[0,2,21]].entries()){
  const cs=new ClientChallengeGlobals(),state={current:new Uint32Array(36),immediate:new Uint32Array(36)};state.current[0]=19;state.current[16]=flag;state.current[17]=server;state.immediate[16]=7;const g={state,background:Uint8Array.of(65,66),cdPresent:8,metamap:false,server:true,boss:true,pending:9,player:{templateOwner:3,playerKnown:1},hudCommand:44,activity:{deadline:0},challenge:cs};const calls=[],h={fortPalette:()=>{calls.push('palette');return 'fort.pal';},applyPalette:p=>calls.push('apply:'+p),cleanup:x=>calls.push('cleanup:'+x),checkCd:()=>{calls.push('cd');return 4;},initializeRenderer:()=>calls.push('renderer'),request:n=>calls.push('request:'+n),selectCore:(a,b)=>calls.push(`core:${a}:${b}`),currentFortPath:()=>{calls.push('path');return 'owner.fort';},loadFort:(owner,path)=>{calls.push(`fort:${owner}:${path}`);g.player.templateOwner=5;},loadCore:(owner,mode)=>calls.push(`loadcore:${owner}:${mode}`),hud:(...args)=>calls.push('hud:'+args.join(':')),wallSeconds:()=>{calls.push('wall');return 100.25;},loadNewsTime:()=>calls.push('news'),battleChannel:n=>calls.push('channel:'+n),inputVisible:n=>calls.push('input:'+n)};
  assert.equal(installNativeMetaState(g,h),'Commit');assert.deepEqual(calls,['palette','apply:fort.pal','cleanup:0','cd','renderer','request:'+requested,'core:1:1','path','fort:3:owner.fort','loadcore:5:0','hud:44:4:0:1','wall','news','channel:0','input:1']);assert.deepEqual([...g.background],[0,66]);assert.equal(g.cdPresent,4);assert.equal(g.metamap,true);assert.equal(g.server,false);assert.equal(g.boss,false);assert.equal(g.pending,0);assert.equal(g.player.playerKnown,0);assert.equal(g.activity.deadline,110.25);assert.equal(state.immediate[16],0);assert.equal(state.current[0],19);const physical=[...g.background,g.cdPresent,Number(g.metamap),Number(g.server),Number(g.boss),g.pending,g.player.playerKnown,g.player.templateOwner,g.activity.deadline,state.immediate[16],state.current[0]].join(',');assert.equal(`${flag}\t${server}\tCommit\t${calls.join(';')};\t${physical}`,rows[index]);cs.dispose();
 }
});
// 실패는 도달 전 장치를 요구하지 않고 완료된 접두 효과를 되돌리지 않는다.
test('State19 누락 장치는 앞선 쓰기만 유지한다',()=>{const current=new Uint32Array(36);current[0]=19;const background=Uint8Array.of(8,9),g={state:{current},background};assert.throws(()=>installNativeMetaState(g,{}),/fortPalette/);assert.deepEqual([...background],[0,9]);});

// 원문 nothrow 할당 실패도 뒤의 요청·파일·HUD를 이어간다.
test('State19 CS 할당 실패는 후단 준비를 임의 중단하지 않는다',()=>{
 const cs=new ClientChallengeGlobals({allocate:()=>null}),current=new Uint32Array(36),immediate=new Uint32Array(36);current[0]=19;current[17]=2;const calls=[],g={state:{current,immediate},background:Uint8Array.of(5),cdPresent:0,metamap:false,server:true,boss:true,pending:1,player:{templateOwner:1,playerKnown:1},hudCommand:9,activity:{deadline:0},challenge:cs},h={fortPalette:()=>'',applyPalette:()=>{},cleanup:()=>{},checkCd:()=>0,initializeRenderer:()=>{},request:n=>calls.push(n),selectCore:()=>{},currentFortPath:()=>'',loadFort:()=>{},loadCore:()=>{},hud:()=>calls.push('hud'),wallSeconds:()=>1,loadNewsTime:()=>{},battleChannel:()=>{},inputVisible:()=>{}};
 assert.equal(installNativeMetaState(g,h),'Commit');assert.equal(cs.current,0);assert.deepEqual(calls,[21,'hud']);assert.equal(g.activity.deadline,11);cs.dispose();
});

// 동기 준비에서 잘못 반환한 거절 Promise는 명시 오류로 끝내고 미처리 거절을 남기지 않는다.
test('State19 동기 장치는 거절 Promise를 명시 거부한다',async()=>{const current=new Uint32Array(36);current[0]=19;const g={state:{current},background:Uint8Array.of(1)},h={fortPalette:()=>Promise.reject(new Error('실제 실패'))};assert.throws(()=>installNativeMetaState(g,h),/동기/u);await new Promise(setImmediate);assert.equal(g.background[0],0);});
