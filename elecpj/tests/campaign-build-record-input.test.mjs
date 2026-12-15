// 실제 공통 입력 큐의 F6 확장과 기존 F6 동작 순서를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {Netstorm} from '../../webpj/www/netstorm.js';
import {InputCode,InputQueue} from '../../webpj/www/core/input-queue.js';

// 현재 World·Guide·Gump의 실제 분배 경계만 제어하는 최소 장면이다.
function scene(extension){
    const events=[],app=new Netstorm({platform:{extensions:extension?{'input.buildRecordKey':extension}: {}}});app._clientInputQueue=new InputQueue();
    app._campaignWorld={session:()=>({cursorDropSettings:()=>({lockDepth:0})}),inputMode:()=>0};app._clientGuide=null;
    app._campaignUserInput={updateCursor:()=>{},event:event=>{events.push(['user',event.code]);}};
    app._clientGump={notifyPointer:()=>({overlay:1}),input:()=>({route:()=>false})};app._mainMenu={dialog:null};
    app._applyPendingViewSpot=()=>{};app._prepareClientPointer=()=>({});app._campaignCameraDevice=()=>({pollEdgeScroll:()=>{},pollCameraPan:()=>false});
    app._campaignInputDialogOpen=()=>false;app._campaignChatInputActive=()=>false;return{app,events};
}

// 선택된 단축키만 소비하며 웹과 미선택 F6는 기존 사용자 입력으로 간다.
test('F6 기록 확장은 Guide와 Gump 뒤에서 선택한 입력만 소비한다',()=>{
    const calls=[],s=scene((_app,event)=>{calls.push(event.code);return Boolean(event.code&InputCode.control);}),f6=0x750000;
    s.app._clientInputQueue.push(f6|InputCode.control,0,0);s.app._runCampaignInputFrame();assert.deepEqual(calls,[f6|InputCode.control]);assert.deepEqual(s.events,[]);
    s.app._clientInputQueue.push(f6,0,0);s.app._runCampaignInputFrame();assert.deepEqual(s.events,[['user',f6]]);
    s.app._clientInputQueue.push((f6|InputCode.control|InputCode.release)>>>0,0,0);s.app._runCampaignInputFrame();assert.equal(calls.length,2);
    s.app._mainMenu.dialog={};s.app._clientInputQueue.push(f6|InputCode.control,0,0);s.app._runCampaignInputFrame();assert.equal(calls.length,2);
    s.app._mainMenu.dialog=null;s.app._clientGump.input=()=>({route:()=>true});s.app._clientInputQueue.push(f6|InputCode.control,0,0);s.app._runCampaignInputFrame();assert.equal(calls.length,2);
    const web=scene();web.app._clientInputQueue.push(f6|InputCode.control,0,0);web.app._runCampaignInputFrame();assert.deepEqual(web.events,[['user',f6|InputCode.control]]);
});
