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
import {createClientBattleOptionMenus} from '../src/editor/client-battle-option-menus.js';

// 실제 입력은 전투 옵션을 수정하고 현재 메타 송신 뒤 같은 Gump를 다시 부착한다.
test('BattleInfo 옵션 입력은 현재 CS와 네트워크 및 Gump 수명을 사용한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner,unregister;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),menus=Object.fromEntries(['sort','options','option','exclude','remove'].map(name=>[name,()=>{throw new Error('선택되지 않은 메뉴:'+name);}]));
  owner=new ClientNsHud(app,root,production.ui,{devices:{battle:()=>createClientBattleInfoInput(app,root,parts,menus)}});const info=root.node(owner.create()),panel=root.node(info.battle),record=app._clientChallenge.battle(1),sent=[];
  panel.battle=1;panel.changed=1;record[0]=1;app._surfaceStorage.ownerMode.challenge=1;app._clientGameplay.player.playerKnown=0;
  unregister=app.platform.extensions.register('network.client',()=>({sendMetaData:(key,data,count)=>sent.push([key,Uint8Array.from(data),count])}));
  assert.equal(root.handle(info.battle,app._clientNsInfo.setOptionCommand,0,(1<<16)|1),1); /* 재부착한 명령은 여기서 전달을 끝낸다. */assert.equal(record[0x5a],1);assert.equal(sent.length,1);assert.equal(sent[0][0],1);assert.equal(sent[0][1][1],1);assert.equal(sent[0][2],0x57);assert.ok(root.node(info.battle));
 }finally{unregister?.();owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 실제 선택 메뉴는 현재 BYTE에 해당하는 행만 비활성화하고 현재 선택 좌표에 부착한다.
test('BattleInfo 실제 선택 메뉴는 현재 옵션과 좌표를 사용한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),menu=parts.menu,opened=[],attach=menu.attach.bind(menu),options=new Uint8Array(87);
  options[1]=1;app._input.pointer.x=1;app._input.pointer.y=2;app._clientGameplay.selection.mouse.x=20;app._clientGameplay.selection.mouse.y=30;
  menu.attach=(point,parent)=>{opened.push(menu.current());assert.deepEqual(point,{x:20,y:30});return attach(point,parent);};const menus=createClientBattleOptionMenus(app,parts);menus.option(options,1);
  const node=root.node(opened[0]);assert.equal(node.itemCount,3);assert.deepEqual(node.items.slice(0,3).map(item=>Boolean(item.flags&0x200)),[false,true,false]);assert.deepEqual(node.items.slice(0,3).map(item=>item.parameter),[65536,65537,65538]);
  assert.throws(()=>menus.option(new Uint8Array(0),1),/BYTE 범위/u);
 }finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// CPP1550: 현재 값이 '50%'처럼 끝에 단독 %인 비활성 항목도 실제 공유 메뉴(무인자 서식)로 열린다. 전에는 TypeError로 호스트가 끝났다. (2026-12-24 E2995, WB/EL-CP1550-1)
test('BattleInfo Kill Reward 메뉴는 현재 50% 비활성 항목을 원본처럼 % 없이 연다(CPP1550)',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),menu=parts.menu,opened=[],attach=menu.attach.bind(menu),options=new Uint8Array(87);
  options[15]=2;menu.attach=(point,parent)=>{opened.push(menu.current());return attach(point,parent);};const menus=createClientBattleOptionMenus(app,parts);menus.option(options,15);
  const node=root.node(opened[0]);assert.equal(node.itemCount,6);assert.deepEqual(node.items.slice(0,6).map(item=>Boolean(item.flags&0x200)),[false,false,true,false,false,false]);
 }finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// 실제 BattleInfo 제목 사건은 같은 공유 메뉴에 정렬 항목을 연다.
test('BattleInfo 정렬 입력은 실제 공유 메뉴 작성기를 사용한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),menu=parts.menu,opened=[],attach=menu.attach.bind(menu);
  const menus=new ClientBattleInfoMenus(parts,{mouse:()=>({x:20,y:30}),translate:text=>text,read:address=>readClientNsInfo(app,parts.buttonState,parts.titleState,address)});
  menu.attach=(point,parent)=>{opened.push(menu.current());assert.deepEqual(point,{x:20,y:30});return attach(point,parent);};
  owner=new ClientNsHud(app,root,production.ui,{devices:{battle:()=>createClientBattleInfoInput(app,root,parts,menus)}});const info=root.node(owner.create()),panel=root.node(info.battle);panel.battle=1;app._clientChallenge.battle(1)[0]=1;app._surfaceStorage.ownerMode.challenge=1;
  assert.equal(root.handle(info.battle,parts.titleState.leftTagEvent,root.node(panel.title).serial,24),1);assert.equal(opened.length,1);assert.equal(root.node(opened[0]).itemCount,2);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 제외 목록은 같은 Client의 현재 전역 옵션과 Session TYPE·생산 장치를 사용한다.
test('BattleInfo 제외 메뉴는 현재 TYPE과 전역 제외를 다시 읽는다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const parts=production.ui.borrowNsInfoParts(),menu=parts.menu,items=[],reads=[],contains=[],original=app._clientGameplay.requireSession;
  app._clientGameplay.requireSession=()=>({metaMenuType:address=>(reads.push(address),address===0x5412d0?71:0),production:()=>({contains:type=>(contains.push(type),false)})});
  const options=app._clientGameplay.battleOptionsOwner();options[0x16]=1;options[0x17]=70;
  const entry=menu.entry.bind(menu);menu.entry=(text,command,parameter,...rest)=>{items.push(parameter);return entry(text,command,parameter,...rest);};
  const menus=createClientBattleOptionMenus(app,parts);menus.exclude();assert.ok(reads.includes(0x5412d0));assert.ok(contains.length>0);assert.ok(!contains.includes(70));assert.ok(!contains.includes(71));assert.ok(!items.includes(70));assert.ok(!items.includes(71));
  options[0x16]=0;reads.length=0;contains.length=0;menus.exclude();assert.ok(contains.includes(70));assert.ok(!contains.includes(71));app._clientGameplay.requireSession=original;
 }finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// 실제 Session이 없으면 임의 TYPE으로 제외 메뉴를 완성하지 않는다.
test('BattleInfo 제외 메뉴는 현재 Session이 없으면 실패한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const menus=createClientBattleOptionMenus(app,production.ui.borrowNsInfoParts());assert.throws(()=>menus.exclude(),/현재 게임 Runtime 미연결/u);}finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// 원문 80BYTE 배열은 설정 치환 전과 후의 문자열을 각각 검사한다.
test('BattleInfo 설명은 치환 전후의 80BYTE 범위를 검사한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const menus=createClientBattleOptionMenus(app,production.ui.borrowNsInfoParts());let substitutions=0;app._menuLabel=()=> 'x'.repeat(80);app._gameData.substitute=()=>{substitutions+=1;return 'ok';};assert.throws(()=>menus.remove(70),/설명 BYTE 범위/u);assert.equal(substitutions,0);app._menuLabel=()=> 'ok';app._gameData.substitute=()=> 'x'.repeat(80);assert.throws(()=>menus.remove(70),/설명 치환 BYTE 범위/u);
 }finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});
