// 실제 앱의 World 없는 메뉴 키 진입점에서 Electron만 큐에 기록 키를 넣는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {Netstorm} from '../../webpj/www/netstorm.js';
import {InputQueue} from '../../webpj/www/core/input-queue.js';

// 현재 Client 큐만 준비하고 DOM의 기본 동작 취소를 관측한다.
function scene(enabled){const app=new Netstorm({platform:{extensions:enabled?{'input.menuBuildRecordEnabled':()=>true}:{}}});app._state='mainMenu';app._clientInputQueue=new InputQueue();app._mainMenu={dialog:null};app._retryAudioOnGesture=()=>{};let prevented=0;const event={code:'F6',key:'F6',ctrlKey:true,preventDefault:()=>{prevented+=1;}};return{app,event,prevented:()=>prevented};}

// Electron의 수정키 F6만 큐에 넣고 웹·다이얼로그의 기존 경로는 유지한다.
test('메뉴 Ctrl+F6은 Electron의 현재 입력 큐에만 들어간다',()=>{
 const e=scene(true);e.app._onKeyDown(e.event);assert.equal(e.prevented(),1);assert.equal(e.app._clientInputQueue.pop(false).code,0x10750000);
 const web=scene(false);web.app._onKeyDown(web.event);assert.equal(web.app._clientInputQueue.empty,true);
 const modal=scene(true);modal.app._mainMenu.dialog={};modal.app._onKeyDown(modal.event);assert.equal(modal.app._clientInputQueue.empty,true);
 const panel=scene(true);panel.app._modPanel={};panel.app._onKeyDown(panel.event);assert.equal(panel.app._clientInputQueue.empty,true);
 const composition=scene(true);composition.event.isComposing=true;composition.app._onKeyDown(composition.event);assert.equal(composition.app._clientInputQueue.empty,true);
});
