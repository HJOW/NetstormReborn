// 실제 Client·공유 메뉴·화면 장치의 NSInfo 조립을 창 없이 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {GumpDrawState, GumpPixelTarget, setGumpDrawClip} from '../../webpj/www/render/gump-draw.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {ClientNsHud} from '../src/editor/client-ns-hud.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {createClientNsHudRootDevices} from '../src/editor/client-ns-root-input.js';
import {createClientNsHudRootMenu} from '../src/editor/client-ns-hud-root-menu.js';

// 실제 글자·돌 버튼·배경과 현재 Client 전역을 쓰며 입력·메타 배치만 시험 장치다.
test('NSInfo HUD 조립은 실제 자식 생성·버튼 출력·수명 정리를 수행한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{
  app._createCampaignProductionHud(production);const root=app._clientGump,count=root.createState().count,calls=[];
  owner=new ClientNsHud(app,root,production.ui,{handle:(...args)=>(calls.push(args),0),metamapLayout:()=>{throw new Error('선택되지 않은 메타 배치');}});
  const events=production.ui.borrowNsInfoParts().titleState; assert.equal(events.cursorEvent,0x0200003b); assert.equal(events.leftTagEvent,0x02000025); assert.equal(events.rightTagEvent,0x02000026);
  const token=owner.create(),info=root.node(token),player=root.node(info.players[0]),button=player.button;
  assert.equal(app._clientNsInfo.current,token);assert.equal(root.createState().count,count+130);
  const parts=production.ui.borrowNsInfoParts(),buffer=parts.buffers.binding(root.node(info.roster).buffer);parts.scrolling.appendText(info.roster,Uint8Array.of(65,10,0),Uint32Array.of(2,0,1,0,0,0,1,1),7);parts.scrolling.appendTextDefault(info.roster,Uint8Array.of(66,10,0),8);assert.equal(buffer.state.lineCount,2);assert.equal(buffer.state.dirty,1);
  root.handle(button,0x0200003d,1,2);assert.deepEqual(calls[0],['button',button,0x0200003d,1,2]);
  const width=app._layout.logicalWidth,height=app._layout.logicalHeight,state=new GumpDrawState();setGumpDrawClip(state,{left:0,top:0,right:width,bottom:height});
  const pixels=new Uint8Array(width*height).fill(255),target=new GumpPixelTarget(pixels,width,height,state);root.draw(button,state,target);assert.ok(pixels.some(value=>value!==255));
  pixels.fill(255);root.draw(player.start,state,target);assert.ok(pixels.some(value=>value!==255)); // 실제 돌 버튼의 글자와 테두리 출력도 같은 표면이다.
  owner.dispose();assert.equal(root.createState().count,count);assert.equal(root.node(token),null);assert.throws(()=>owner.create(),/반납된 NSInfo HUD/u);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// 실제 생성한 NSInfo 루트 사건을 현재 Client의 정렬 CS와 메뉴 장치에 전달한다.
test('NSInfo HUD 루트 입력은 실제 CS와 현재 화면 좌표를 사용한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,calls=[],hud={baseHandle:(...args)=>(calls.push(['base',...args]),4)};
  const devices=createClientNsHudRootDevices(app,production.ui,hud,(...args)=>calls.push(['menu',...args]));owner=new ClientNsHud(app,root,production.ui,{devices});const token=owner.create();
  const record=app._clientChallenge.participant(3);record[0x64]=1;app._clientNsInfo.rosterOrder[2]=3;app._input.pointer.x=1;app._input.pointer.y=2;app._clientGameplay.selection.mouse.x=41;app._clientGameplay.selection.mouse.y=53;
  assert.equal(root.handle(token,0x02000026,0,2),1);assert.deepEqual(calls,[['menu',3,{x:41,y:53}]]);
  assert.equal(root.handle(token,2,3,4),4);assert.deepEqual(calls.at(-1),['base',token,2,3,4]);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 실제 루트 행 사건에서 같은 Client의 자기 참가자 공유 메뉴를 작성한다.
test('NSInfo HUD 루트는 실제 자기 참가자 메뉴를 연다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,menu=production.ui.borrowNsInfoParts().menu,calls=[],attach=menu.attachObject.bind(menu);
  menu.attachObject=(object,x,y)=>{calls.push([menu.current(),object,x,y]);return attach(object,x,y);};
  const devices=createClientNsHudRootMenu(app,production.ui,{baseHandle:()=>0},{command:address=>address,playerMenu:()=>{throw new Error('타인 메뉴 불필요');}});owner=new ClientNsHud(app,root,production.ui,{devices});const token=owner.create();
  const record=app._clientChallenge.participant(3);record[0x64]=1;new DataView(record.buffer,record.byteOffset,record.byteLength).setUint32(4,7,true);record[0x26]=65;app._clientSubscriber.mySubscriber().value=7;app._clientNsInfo.rosterOrder[2]=3;app._input.pointer.x=1;app._input.pointer.y=2;app._clientGameplay.selection.mouse.x=41;app._clientGameplay.selection.mouse.y=53;
  assert.equal(root.handle(token,0x02000026,0,2),1);assert.equal(calls.length,1);const [opened,object,x,y]=calls[0];assert.deepEqual([object,x,y],[0,41,53]);assert.equal(root.node(opened).itemCount,1);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 자기 명령은 장기 상태에서 읽고 타인 메뉴만 현재 Session에서 작성한다.
test('NSInfo 루트 메뉴 기본 장치는 메타 Player 명령과 현재 Session을 조회한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,ui=production.ui,parts=ui.borrowNsInfoParts(),menu=parts.menu,calls=[],attach=menu.attachObject.bind(menu),originalSession=app._clientGameplay.requireSession;
  menu.attachObject=(object,x,y)=>{calls.push(['self',menu.current(),object,x,y]);return attach(object,x,y);};menu.attachObjectToken=(...args)=>calls.push(['other',...args]);
  const devices=createClientNsHudRootMenu(app,ui,{baseHandle:()=>0});owner=new ClientNsHud(app,root,ui,{devices});const token=owner.create(),record=app._clientChallenge.participant(3);record[0x64]=1;new DataView(record.buffer,record.byteOffset,record.byteLength).setUint32(4,7,true);record[0x26]=65;app._clientNsInfo.rosterOrder[2]=3;app._clientSubscriber.mySubscriber().value=7;app._input.pointer.x=91;app._input.pointer.y=92;app._clientGameplay.selection.mouse.x=0;app._clientGameplay.selection.mouse.y=0;
  assert.equal(root.handle(token,0x02000026,0,2),1);assert.deepEqual(calls[0].slice(2),[0,0,0]);assert.equal(root.node(calls[0][1]).items[0].command,0x0200009b);app._clientSubscriber.mySubscriber().value=9;
  app._clientGameplay.requireSession=()=>({makePlayerMenu:(_identity,_hooks,state)=>({state,open:subscriber=>(calls.push(['player',subscriber]),11)}),battleOption:()=>0});
  try{assert.equal(root.handle(token,0x02000026,0,2),1);assert.deepEqual(calls.slice(1),[['player',7],['other',11,0,0,0,menu.root(),0]]);}finally{app._clientGameplay.requireSession=originalSession;}
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 실제 생성된 루트 입력을 같은 Client 등록표의 분배기에 전달한다.
test('NSInfo HUD는 종류별 장치가 있으면 실제 파생 입력으로 분배한다',t=>{
 const {app}=netstormEditorClientScene(t); app._ensureClientChatInitialized(); app._clientNsInfo=new ClientLanNsInfoGlobals();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try {
  app._createCampaignProductionHud(production);const root=app._clientGump,calls=[];
  owner=new ClientNsHud(app,root,production.ui,{devices:{root:token=>({command:()=>99,base:(...args)=>(calls.push([token,...args]),4)})},metamapLayout:()=>{throw new Error('선택되지 않은 메타 배치');}});
  const token=owner.create();assert.equal(root.handle(token,2,3,4),4);assert.deepEqual(calls,[[token,2,3,4]]);
 } finally { owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null; }
});
