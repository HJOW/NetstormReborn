// 실제 생산 HUD가 선택적 NSInfo 공장과 같은 메뉴 수명을 연결한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {createNetworkClientExtensions} from '../src/platform/network-client.js';
import {GumpDrawState, GumpPixelTarget, setGumpDrawClip} from '../../webpj/www/render/gump-draw.js';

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

// 제품 네트워크 확장 공장은 실제 NSInfo HUD의 생성·재생성·정리를 수행한다.
test('제품 NSInfo 공장은 실제 HUD 수명에 참여한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 // 제품 공장은 그대로 실행하고 생성 전후의 등록 수만 관측한다.
 const unused=()=>{throw new Error('선택하지 않은 실제 IO');};const extensions=createNetworkClientExtensions({lan:{open:unused},rootServers:{load:unused,save:unused},packetRecord:{open:unused,write:unused,close:unused}}),counts=[],off=app.platform.extensions.register('hud.createNsInfo',(...args)=>{const owner=extensions['hud.createNsInfo'](...args),root=args[1];return {create:()=>{const before=root.createState().count,token=owner.create();counts.push(root.createState().count-before);return token;},dispose:()=>owner.dispose()};});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,first=production.hud.node().knowledge,info=root.node(first);assert.ok(first);assert.equal(app._clientNsInfo.current,first);assert.ok(info);assert.equal(info.command,6);assert.equal(info.flags&1,0);assert.equal(info.players.length,8);
  // cpppj 실제 자식 검사와 같은 여덟 행·특수 버튼을 제품 공장에서 생성한다.
  for(const token of info.players){const player=root.node(token);assert.ok(player.text&&player.master&&player.button&&player.start);assert.ok(root.node(player.button));}
  const player=root.node(info.players[0]),state=new GumpDrawState(),width=app._layout.logicalWidth,height=app._layout.logicalHeight,pixels=new Uint8Array(width*height).fill(255);setGumpDrawClip(state,{left:0,top:0,right:width,bottom:height});root.draw(player.button,state,new GumpPixelTarget(pixels,width,height,state));assert.ok(pixels.some(value=>value!==255));
  const count=root.createState().count;production.hud.recreateForState();const second=production.hud.node().knowledge;assert.ok(second);assert.notEqual(second,first);assert.equal(root.node(first),null);assert.equal(app._clientNsInfo.current,second);assert.equal(root.createState().count,count);assert.deepEqual(counts,[130,130]);app._releaseCampaignWorld();assert.equal(root.node(second),null);}
 finally{production.knowledge?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;off();app._clientChallenge.dispose();}
});
