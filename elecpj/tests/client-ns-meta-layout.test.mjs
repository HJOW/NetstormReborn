// 실제 Client NSInfo·CS·공유 글자와 버튼에서 메타 배치를 조립한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {ClientNsHud} from '../src/editor/client-ns-hud.js';
import {ClientNsMetaLayout} from '../src/editor/client-ns-meta-layout.js';

test('실제 빈 CS와 공유 UI에서 참가자·전투 메타 자식을 배치한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts();owner=new ClientNsHud(app,root,production.ui,{handle:()=>0,metamapLayout:()=>{}});const token=owner.create(),info=root.node(token),panel=root.node(info.players[0]),meta=new ClientNsMetaLayout(app,root,parts);
  meta.layout('player',info.players[0]);const buffer=parts.buffers.binding(root.node(panel.text).buffer);assert.equal(buffer.state.lineCount,1);assert.ok(root.node(panel.button).buttonFlags&2);
  meta.layout('battle',info.battle);assert.equal(root.node(info.battle).bytes[0],1);
  const battle=root.node(info.battle),record=app._clientChallenge.battle(1);record[0]=1;battle.battle=1;battle.mode=2;meta.layout('battle',info.battle);assert.ok(root.node(battle.title).textFlags&8);assert.ok(parts.buffers.binding(root.node(battle.title).buffer).state.lineCount>1);
  meta.layout('root',token);assert.equal(root.node(info.roster).flags&1,1);
  assert.throws(()=>meta.layout('invalid',token),/배치 종류/u);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 원문 생성기의 숫자 종류를 실제 가상 부착에서 메타 배치기로 전달한다.
test('실제 PlayerInfo와 BattleInfo 부착은 숫자 종류로 메타 배치를 호출한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),meta=new ClientNsMetaLayout(app,root,parts),kinds=[];
  owner=new ClientNsHud(app,root,production.ui,{handle:()=>0,metamapLayout:(kind,token)=>{kinds.push(kind);return meta.layout(kind,token);}});
  const token=owner.create(),info=root.node(token);app._surfaceStorage.ownerMode.challenge=1;app._clientGameplay.player.playerKnown=1;
  root.tree().push(info.players[0]);root.attach(info.players[0],0,0,info.background,0);root.tree().push(info.battle);root.attach(info.battle,0,0,info.background,0);
  assert.deepEqual(kinds,[0,1]);assert.equal(parts.buffers.binding(root.node(root.node(info.players[0]).text).buffer).state.lineCount,1);assert.equal(root.node(info.battle).bytes[0],1);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 별도 메타 대역 없이 HUD가 실제 공유 Client의 배치 장치를 빌린다.
test('NSInfo HUD의 기본 메타 배치는 실제 자식 부착에 사용된다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts();owner=new ClientNsHud(app,root,production.ui,{handle:()=>0});
  const token=owner.create(),info=root.node(token);app._surfaceStorage.ownerMode.challenge=1;app._clientGameplay.player.playerKnown=1;
  root.tree().push(info.players[0]);root.attach(info.players[0],0,0,info.background,0);root.tree().push(info.battle);root.attach(info.battle,0,0,info.background,0);
  assert.equal(parts.buffers.binding(root.node(root.node(info.players[0]).text).buffer).state.lineCount,1);assert.equal(root.node(info.battle).bytes[0],1);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});
