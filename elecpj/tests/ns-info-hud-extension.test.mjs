// 실제 생산 HUD가 선택적 NSInfo 공장과 같은 메뉴 수명을 연결한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';

// 재생성·종료 시 빌린 메뉴보다 NSInfo 소유자를 먼저 반납한다.
test('선택 NSInfo 공장은 실제 HUD 생성·재생성·반납 순서에 참여한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();const events=[];
 const off=app.platform.extensions.register('hud.createNsInfo',(_app,root,ui)=>{
  let token=0,closed=false;events.push('factory');
  return {create:()=>{events.push('create');token=root.createBase(0,1,1,1,()=>0);return token;},
   dispose:()=>{if(closed)return;ui.borrowNsInfoParts();events.push('dispose');if(token&&root.node(token))root.remove(token);token=0;closed=true;}};
 });
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{
  app._createCampaignProductionHud(production);const first=production.hud.node().knowledge;assert.ok(first);assert.ok(app._clientGump.node(first));
  production.hud.recreateForState();const second=production.hud.node().knowledge;assert.ok(second);assert.notEqual(second,first);assert.equal(app._clientGump.node(first),null);
  app._releaseCampaignWorld();assert.equal(app._clientGump.node(second),null);assert.deepEqual(events,['factory','create','dispose','factory','create','dispose']);
 }finally{production.knowledge?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;off();}
});

// 부분 생성 실패는 같은 소유자를 먼저 반납하고 원래 오류를 전파한다.
test('선택 NSInfo 생성 실패는 부분 소유자를 반납하고 오류를 유지한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();const first=new Error('NSInfo 실패');let disposed=0;
 const off=app.platform.extensions.register('hud.createNsInfo',()=>({create:()=>{throw first;},dispose:()=>{disposed++;}}));
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{assert.throws(()=>app._createCampaignProductionHud(production),error=>error===first);assert.equal(disposed,1);assert.equal(production.knowledge,null);}
 finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;off();}
});
