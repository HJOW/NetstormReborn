// 메뉴 기록 입력이 큐 순서와 현재 모달·World 경계를 지키는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {InputCode,InputQueue} from '../../webpj/www/core/input-queue.js';
import {dispatchMenuBuildRecordFrame} from '../src/platform/menu-build-record-input.js';

// 실제 입력 큐와 선택된 Gump/Guide의 호출 순서를 관찰한다.
function scene(){const events=[],app={_campaignWorld:null,_modPanel:null,_clientInputQueue:new InputQueue(),_clientGuide:null,_mainMenu:{dialog:null},_clientGump:{input:()=>({route:(...args)=>{events.push(['gump',...args]);return false;}})}};const recording={key:(_app,event)=>{events.push(['record',event.code]);return true;}};return{app,recording,events};}

// Guide→Gump→기록 순서이며 잘못된 큐 머리를 추월하지 않는다.
test('메뉴 기록은 실제 큐 맨 앞의 F6만 선택한다',()=>{
 const {app,recording,events}=scene(),code=0x750000|InputCode.control;app._clientInputQueue.push(123,0,0);app._clientInputQueue.push(code,2,3);
 assert.equal(dispatchMenuBuildRecordFrame(app,recording),false);assert.equal(app._clientInputQueue.pop(false).code,123);
 assert.equal(dispatchMenuBuildRecordFrame(app,recording),true);assert.deepEqual(events,[['gump',code,2,3],['record',code]]);assert.equal(app._clientInputQueue.empty,true);
});

// 모달과 Guide/Gump의 소비, 키 뗌은 기록 파일을 열지 않는다.
test('모달과 선행 수신 및 뗌은 기록을 호출하지 않는다',()=>{
 const s=scene(),code=0x750000|InputCode.control;s.app._mainMenu.dialog={};s.app._clientInputQueue.push(code,0,0);assert.equal(dispatchMenuBuildRecordFrame(s.app,s.recording),true);
 s.app._mainMenu.dialog=null;s.app._clientGuide={current:()=>({runtime:{tutorial:{event:()=>true}}})};s.app._clientInputQueue.push(code,0,0);assert.equal(dispatchMenuBuildRecordFrame(s.app,s.recording),true);
 s.app._clientGuide=null;s.app._clientGump.input=()=>({route:()=>true});s.app._clientInputQueue.push(code,0,0);assert.equal(dispatchMenuBuildRecordFrame(s.app,s.recording),true);
 s.app._clientGump.input=()=>({route:()=>false});s.app._clientInputQueue.push((code|InputCode.release)>>>0,0,0);assert.equal(dispatchMenuBuildRecordFrame(s.app,s.recording),false);assert.equal(s.app._clientInputQueue.empty,false);assert.equal(s.events.some(row=>row[0]==='record'),false);
});

// World 전환과 실제 Gump 부재를 빈 성공으로 바꾸지 않는다.
test('다음 World의 큐는 남기고 실제 Gump 부재는 거부한다',()=>{
 const s=scene();s.app._clientInputQueue.push(0x10750000,0,0);s.app._campaignWorld={};assert.equal(dispatchMenuBuildRecordFrame(s.app,s.recording),false);assert.equal(s.app._clientInputQueue.empty,false);
 s.app._campaignWorld=null;s.app._clientGump=null;assert.throws(()=>dispatchMenuBuildRecordFrame(s.app,s.recording),/Gump 미연결/u);assert.equal(s.app._clientInputQueue.empty,false);
});
