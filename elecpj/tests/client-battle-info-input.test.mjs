// 실제 Client·NSInfo Gump와 전투 CS에서 BattleInfo 입력 장치를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {ClientNsHud} from '../src/editor/client-ns-hud.js';
import {createClientBattleInfoInput} from '../src/editor/client-battle-info-input.js';
import {ClientBattleInfoMenus} from '../src/editor/client-battle-info-menus.js';
import {readClientNsInfo} from '../src/editor/client-ns-info-read.js';

// 실제 입력은 전투 옵션을 수정하고 현재 메타 송신 뒤 같은 Gump를 다시 부착한다.
test('BattleInfo 옵션 입력은 현재 CS와 네트워크 및 Gump 수명을 사용한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner,unregister;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),menus=Object.fromEntries(['sort','options','option','exclude','remove'].map(name=>[name,()=>{throw new Error('선택되지 않은 메뉴:'+name);}]));
  owner=new ClientNsHud(app,root,production.ui,{devices:{battle:()=>createClientBattleInfoInput(app,root,parts,menus)}});const info=root.node(owner.create()),panel=root.node(info.battle),record=app._clientChallenge.battle(1),sent=[];
  panel.battle=1;panel.changed=1;record[0]=1;app._surfaceStorage.ownerMode.challenge=1;app._clientGameplay.player.playerKnown=0;
  unregister=app.platform.extensions.register('network.client',()=>({sendMetaData:(key,data,count)=>sent.push([key,Uint8Array.from(data),count])}));
  assert.equal(root.handle(info.battle,app._clientNsInfo.setOptionCommand,0,(1<<16)|1),0);assert.equal(record[0x5a],1);assert.equal(sent.length,1);assert.equal(sent[0][0],1);assert.equal(sent[0][1][1],1);assert.equal(sent[0][2],0x57);assert.ok(root.node(info.battle));
 }finally{unregister?.();owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 실제 BattleInfo 제목 사건은 같은 공유 메뉴에 정렬 항목을 연다.
test('BattleInfo 정렬 입력은 실제 공유 메뉴 작성기를 사용한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),menu=parts.menu,opened=[],attach=menu.attach.bind(menu);
  const menus=new ClientBattleInfoMenus(parts,{mouse:()=>({x:20,y:30}),translate:text=>text,read:address=>readClientNsInfo(app,parts.buttonState,parts.titleState,address)});
  menu.attach=(point,parent)=>{opened.push(menu.current());assert.deepEqual(point,{x:20,y:30});return attach(point,parent);};
  owner=new ClientNsHud(app,root,production.ui,{devices:{battle:()=>createClientBattleInfoInput(app,root,parts,menus)}});const info=root.node(owner.create()),panel=root.node(info.battle);panel.battle=1;app._clientChallenge.battle(1)[0]=1;app._surfaceStorage.ownerMode.challenge=1;
  assert.equal(root.handle(info.battle,parts.titleState.rightTagEvent,root.node(panel.title).serial,24),1);assert.equal(opened.length,1);assert.equal(root.node(opened[0]).itemCount,2);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});
