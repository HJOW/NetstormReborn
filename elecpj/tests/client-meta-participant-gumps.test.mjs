// 실제 Client 공유 글자·Slider·등록표로 메타 이름표를 생성하고 반납한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';

// 같은 HUD 공장으로 만든 이름표의 실제 등록·버퍼·Slider 수명을 확인한다.
test('메타 참가자 이름표는 공유 글자 공장과 같은 Gump 수명을 쓴다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let gumps;
 try{
  app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),before=root.createState().count;gumps=new ClientMetaParticipantGumps(root,production.ui);const token=gumps.createName(),node=gumps.node(token),buffer=node.buffer;
  assert.ok(node.slider);assert.ok(parts.buffers.binding(buffer));assert.ok(root.createState().count>before);gumps.selectable(token,0);assert.equal(node.flags&0x200,0x200);gumps.selectable(token,1);assert.equal(node.flags&0x200,0);gumps.scrollable(token,0);gumps.replaceText(token,'',0);
  gumps.dispose();assert.equal(root.node(token),null);assert.equal(root.createState().count,before);assert.throws(()=>parts.buffers.binding(buffer),/등록 토큰 없음/u);assert.throws(()=>gumps.createName(),/반납/u);gumps.dispose();
  const construct=parts.scrolling.construct;gumps=new ClientMetaParticipantGumps(root,production.ui);parts.scrolling.construct=()=>{throw new Error('생성 중단');};
  try{assert.throws(()=>gumps.createName(),/생성 중단/u);}finally{parts.scrolling.construct=construct;}gumps.dispose();assert.equal(root.createState().count,before);
 }finally{gumps?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// 실제 World의 Form 호스트를 통해 같은 이름표를 객체에 붙이고 같이 반납한다.
test('메타 이름표는 실제 Client World의 객체 Form을 참조한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app}=scene,storage=app._surfaceStorage;let gumps;
 try{
  app._gameData.set('lastMultiplayerFort','MetaName');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'NameOwner');
  const root=app._clientGump,object=storage.factory.create(74,2);gumps=new ClientMetaParticipantGumps(root,app._campaignProduction.ui);const token=gumps.createName();gumps.reference(token,object);const node=gumps.node(token),form=node.form;
  assert.equal(node.object,object);assert.ok(form);assert.equal(storage.pool.slot(form)[10],3);gumps.attach(token,0,0,root.createState().entries[0],1);gumps.dispose();assert.equal(root.node(token),null);assert.equal(storage.pool.slot(form)[11]&1,1);
 }finally{gumps?.dispose();await scene.finish();}
});
