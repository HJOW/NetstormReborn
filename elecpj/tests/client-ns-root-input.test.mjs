// 실제 Client CS·정렬표를 NSInfo 루트 사건과 현재 장치에 연결한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {createClientNsRootDevices,createClientNsRootInput} from '../src/editor/client-ns-root-input.js';
import {handleNativeNsInfo} from '../src/editor/native-ns-info-input.js';

test('실제 정렬 CS의 메뉴·중심 이동·추방은 현재 장치와 원문 패킷을 사용한다',t=>{const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;try{app._createCampaignProductionHud(production);const parts=production.ui.borrowNsInfoParts(),record=app._clientChallenge.participant(3),view=new DataView(record.buffer,record.byteOffset,record.byteLength),events=[];record[0x64]=1;view.setUint32(4,55,true);view.setUint32(0xb8,99,true);app._clientNsInfo.rosterOrder[2]=3;parts.titleState.leftTagEvent=0x02000025;parts.titleState.rightTagEvent=0x02000026;const hooks=createClientNsRootInput(app,parts,{mouse:()=>({x:4,y:5}),menu:(...args)=>events.push(['menu',...args]),center:sid=>events.push(['center',sid]),network:()=>({sendMetaStatus:writer=>{const packet=new Uint8Array(12);writer(packet);events.push(['packet',...packet]);}}),sound:(...args)=>events.push(['sound',...args]),base:(...args)=>(events.push(['base',...args]),17)},123);assert.equal(handleNativeNsInfo(0x02000026,0,2,hooks),1); /* 오른쪽 태그는 참가자 메뉴, 왼쪽 태그는 중심 이동이다(원본 PE). */assert.equal(handleNativeNsInfo(0x02000025,0,2,hooks),1);assert.equal(handleNativeNsInfo(app._clientNsInfo.kickoffCommand,0,3,hooks),1);assert.equal(handleNativeNsInfo(0,4,5,hooks),17);assert.deepEqual(events,[['menu',3,{x:4,y:5}],['center',99],['sound','chalKickedoff.wav',0,0,0,1,0],['packet',0,0,0,0,55,0,0,0,8,0,0,0],['base',123,0,4,5]]);}finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}});

// 좌표·World·네트워크 소유자는 생성 시 복사하지 않고 선택된 입력에서 다시 읽는다.
test('NSInfo 루트 장치는 현재 Client와 HUD 효과를 지연 조회한다',t=>{
 const {app}=netstormEditorClientScene(t),events=[],hud={baseHandle:(...args)=>(events.push(['base',...args]),7)};app._clientSoundPlayer.playByName=(...args)=>events.push(['sound',...args]);
 let owner={id:1};const unregister=app.platform.extensions.register('network.client',current=>{assert.equal(current,app);return owner;});
 const devices=createClientNsRootDevices(app,hud,(...args)=>events.push(['menu',...args]));
 try{app._input.pointer.x=99;app._input.pointer.y=98;app._clientGameplay.selection.mouse.x=4;app._clientGameplay.selection.mouse.y=5;assert.deepEqual(devices.mouse(),{x:4,y:5});app._clientGameplay.selection.mouse.x=9;assert.equal(devices.mouse().x,9);
  assert.equal(devices.network(),owner);owner={id:2};assert.equal(devices.network(),owner);assert.throws(()=>devices.center(8));
  const camera=app._clientGameplay.camera(),screen=app._clientPaletteScreen;app._clientGameplay.requireSession=()=>({centerCameraOn:(sid,state,apply)=>{events.push(['center',sid,state.width,state.height]);apply();}});
  app._campaignCameraDevice=()=>({commitCameraNow:()=>{events.push(['commit']);camera.rendererView().setPixels(11,12);}});app._displayDirty=false;devices.center(8);assert.equal(app._displayDirty,true);
  app._campaignWorld={cameraApplied:()=>events.push(['world'])};camera.rendererView().setPixels(0,0);devices.center(8);devices.menu(3,{x:9,y:5});devices.sound('chalKickedoff.wav',0,0,0,1,0);assert.equal(devices.base(1,2,3,4),7);
  assert.deepEqual(events,[['center',8,screen.width,screen.height],['commit'],['center',8,screen.width,screen.height],['commit'],['world'],['menu',3,{x:9,y:5}],['sound','chalKickedoff.wav',0,0,0,1,0],['base',1,2,3,4]]);
 }finally{app._campaignWorld=null;delete app._clientGameplay.requireSession;delete app._campaignCameraDevice;unregister();}
});
