// State19 비동기 완료 경계는 원래 State owner의 후속 쓰기를 보호한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {installNativeMetaStateAsync} from '../src/network/native-meta-state.js';
// 실제 CS와 단일 상태 물리 및 지연할 팔레트 장치를 만든다.
function setup(){const cs=new ClientChallengeGlobals(),current=new Uint32Array(36),immediate=new Uint32Array(36),calls=[];current[0]=19;current[17]=2;const g={state:{current,immediate},background:Uint8Array.of(7),cdPresent:9,metamap:false,server:true,boss:true,pending:1,player:{templateOwner:1,playerKnown:1},hudCommand:9,activity:{deadline:0},challenge:cs},h={fortPalette:()=>{calls.push('palette');return 'fort.pal';},applyPalette:()=>{calls.push('apply');},cleanup:()=>calls.push('cleanup'),checkCd:()=>0,initializeRenderer:()=>{},request:n=>calls.push('request:'+n),selectCore:()=>{},currentFortPath:()=>'',loadFort:()=>{},loadCore:()=>{},hud:()=>{},wallSeconds:()=>1,loadNewsTime:()=>{},battleChannel:()=>{},inputVisible:()=>{}};return{cs,g,h,calls};}
// 완료 이전에는 cleanup과 CD 쓰기가 일어나지 않는다.
test('State19는 실제 비동기 팔레트 완료를 기다린 뒤 진행한다',async()=>{const {cs,g,h,calls}=setup();let release;h.applyPalette=()=>{calls.push('apply');return new Promise(resolve=>{release=resolve;});};let checks=0;const pending=installNativeMetaStateAsync(g,h,()=>{checks++;});assert.deepEqual(calls,['palette','apply']);assert.equal(g.cdPresent,9);release();assert.equal(await pending,'Commit');assert.equal(checks,1);assert.ok(calls.includes('cleanup'));assert.ok(calls.includes('request:21'));assert.equal(g.activity.deadline,11);cs.dispose();});
// 대기 중 소유권이 바뀌면 이전 상태에 다음 효과를 기록하지 않는다.
test('State19 대기 뒤 소유권 교체는 다음 장치를 호출하지 않는다',async()=>{const {cs,g,h,calls}=setup();let release;h.applyPalette=()=>{calls.push('apply');return new Promise(resolve=>{release=resolve;});};const pending=installNativeMetaStateAsync(g,h,()=>{if(g.state.current[0]!==19)throw new Error('교체');});g.state.current[0]=20;release();await assert.rejects(pending,/교체/u);assert.deepEqual(calls,['palette','apply']);assert.equal(g.cdPresent,9);cs.dispose();});
// 비동기 소유권 검사를 완료로 간주하지 않는다.
test('State19는 비동기 소유권 검사자를 거부한다',async()=>{const {cs,g,h,calls}=setup();h.applyPalette=()=>{calls.push('apply');return Promise.resolve();};await assert.rejects(installNativeMetaStateAsync(g,h,async()=>{}),/동기/u);assert.deepEqual(calls,['palette','apply']);assert.equal(g.cdPresent,9);cs.dispose();});
// 시계 callback은 Promise를 원문 숫자 대신 사용할 수 없다.
test('State19는 비동기 시계를 거부한다',async()=>{const {cs,g,h}=setup();h.wallSeconds=async()=>1;await assert.rejects(installNativeMetaStateAsync(g,h,()=>{}),/시계.*동기/u);assert.equal(g.activity.deadline,0);cs.dispose();});
// 시계 callback이 참조를 교체해도 평가 시점의 activity를 갱신한다.
test('State19는 시계 호출 전 activity 참조를 보존한다',async()=>{const {cs,g,h}=setup(),original=g.activity;h.wallSeconds=()=>{g.activity={deadline:23};return 1;};await installNativeMetaStateAsync(g,h,()=>{});assert.equal(original.deadline,11);assert.equal(g.activity.deadline,23);cs.dispose();});
// Fort 로딩 중 현재 owner가 바뀌면 완료 뒤 다시 조회한 owner를 사용한다.
test('State19 파일 대기 뒤 현재 owner를 다시 읽는다',async()=>{const {cs,g,h,calls}=setup();let release;h.loadFort=()=>new Promise(resolve=>{release=resolve;});h.loadCore=(owner,mode)=>calls.push(`core:${owner}:${mode}`);const pending=installNativeMetaStateAsync(g,h,()=>{});assert.equal(typeof release,'function');g.player.templateOwner=5;release();assert.equal(await pending,'Commit');assert.ok(calls.includes('core:5:0'));cs.dispose();});
