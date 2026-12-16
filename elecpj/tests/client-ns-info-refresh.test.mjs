// 실제 제품 Client의 NSInfo 갱신과 재진입 시 현재 슬롯 재조회를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene} from './netstorm-multiplayer-connect-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';

// UI 대역 없이 제품 HUD를 사용하며 Push 중 바뀐 현재 노드를 다시 읽는다.
test('메타 수신 NSInfo 갱신은 제품 HUD와 현재 슬롯을 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,root=app._clientGump;let second=0;
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{
  assert.equal(app._clientNsInfo.current,0);assert.throws(()=>network.refreshNativePacketInfo(),/현재 NSInfo UI 없음/u);
  app._createCampaignProductionHud(production);const first=app._clientNsInfo.current,node=root.node(first);assert.ok(first&&node.parent);assert.equal(node.flags&1,0);app._clientNsInfo.current=0;network.refreshNativePacketInfo();app._clientNsInfo.current=first;
  network.refreshNativePacketInfo();assert.equal(node.flags&1,1);assert.ok(node.parent);
  second=root.createBase(0,10,10,1,()=>0);root.attach(second,4,5,node.parent,0);const tree=root.tree(),push=tree.push.bind(tree);let called=0;
  tree.push=token=>{called++;push(second);push(token);app._clientNsInfo.current=second;}; // 재진입이 교체 대상도 실제 트리에서 먼저 분리한다.
  try{network.refreshNativePacketInfo();assert.equal(called,1);assert.equal(root.node(second).flags&1,1);assert.equal(app._clientNsInfo.current,second);}finally{tree.push=push;app._clientNsInfo.current=first;}
 }finally{if(second&&root.node(second))root.remove(second);production.knowledge?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;await scene.finish();}
});
