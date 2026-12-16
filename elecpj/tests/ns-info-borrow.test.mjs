// 실제 HUD 조립물의 글자 장치를 같은 Client와 메뉴 수명에서 빌리는 검사다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientNsCreateControls} from '../src/editor/client-ns-create-controls.js';
import {ClientGumpBackground} from '../../webpj/www/ui/client-gump-background.js';
import {createClientSharedProductionMenu} from '../../webpj/www/ui/client-production-menu.js';

// World 없이 실제 생산 메뉴를 만들고 빌린 파생 자식과 소멸을 확인한다.
test('NSInfo는 실제 생산 메뉴의 글자와 스크롤을 빌리고 종료 뒤 다시 빌리지 못한다',(t)=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try {
  app._createCampaignProductionHud(production);const root=app._clientGump,ui=production.ui,parts=ui.borrowNsInfoParts();
  assert.strictEqual(parts,ui.borrowNsInfoParts());assert.ok(Object.isFrozen(parts));
  assert.throws(()=>parts.playerMenu(7),/Player 메뉴 미연결/u);assert.throws(()=>parts.playerViewInfo(),/Player 명령 미연결/u);
  assert.strictEqual(parts.stones,parts.scroll.stones());assert.equal(parts.buttonState.clickEvent,0x0200002c);assert.equal(parts.titleState.changeEvent,0x02000036);
  const token=parts.scrolling.allocate();parts.scrolling.construct(token,40,40,0,0);parts.scrolling.setWrap(token,0);
  assert.equal(parts.buffers.binding(root.node(token).buffer).state.noWrap,1);parts.scrolling.setWrap(token,1);
  assert.equal(parts.buffers.binding(root.node(token).buffer).state.noWrap,0);root.remove(token);assert.equal(root.node(token),null);
  const text=parts.text.allocate();parts.text.construct(text,0,0,0,0);root.remove(text);assert.equal(root.node(text),null);
  ui.close();assert.throws(()=>ui.borrowNsInfoParts(),/반납된 공유 메뉴/u);assert.throws(()=>parts.playerMenu(7),/Player 메뉴 미연결/u);assert.throws(()=>parts.playerViewInfo(),/Player 명령 미연결/u);
 } finally {production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// 같은 공유 돌 버튼과 글자 공장을 빌려 전체 자식을 만든 뒤 메뉴보다 먼저 반납한다.
test('NSInfo는 공유 돌 버튼 공장으로 생성하고 메뉴 종료 전에 반납한다',(t)=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let ns;
 try{
  app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),type=app._gameAssets.find('fortGump').block+70;
  const values={0x540421:6,0x540440:37,0x540457:60,0x5ca920:type,0x5ca924:1,0x5467b8:0,0x5411c8:type,0x5bec3c:49,0x540bac:0x50c894,0x594fc8:0,0x595344:0};
  const devices={read:address=>{if(!(address in values))throw new Error('미지 전역');return values[address];},type:value=>value+0x100000,
   translate:token=>({0x50c894:'~w~E%s\nPlayers in Zone %d\n',0x50cd3c:'~r~EBATTLEMASTER',0x50cd2c:'Start Battle'}[token]),
   serverName:()=>'',formatZone:(format,name,zone)=>format.replace('%s',name).replace('%d',String(zone)),assertion:line=>{throw new Error(String(line));},handle:()=>0,draw:()=>{},metamapLayout:()=>{throw new Error('선택되지 않은 메타 배치');}};
  const count=root.createState().count;ns=new ClientNsCreateControls(root,parts,parts.stones,{current:0},devices);const token=ns.create();
  assert.ok(root.node(token));assert.equal(root.createState().count,count+130);ns.dispose();assert.equal(root.createState().count,count);
  production.ui.close();assert.throws(()=>production.ui.borrowNsInfoParts(),/반납된 공유 메뉴/u);
 }finally{ns?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;}
});

// 글자 측정을 사용하지 않는 기존 HUD 생성은 측정 API를 미리 요구하지 않는다.
test('공유 돌 글꼴 측정 장치는 실제 측정 요청 전에는 필요하지 않다',(t)=>{
 const {app}=netstormEditorClientScene(t),root=app._clientGump,screen=app._clientPaletteScreen,game=app._gameAssets,fonts=app._resources.fonts;
 const unavailable=new Proxy(fonts,{get:(target,key,receiver)=>key==='measureFont'?undefined:Reflect.get(target,key,receiver)});
 const base=()=>0,background=new ClientGumpBackground(root,game,()=>35,()=>screen.shadeMaps(),()=>screen.colors(),base),type=game.find('fortGump').block+70;
 const devices={formHost:base,baseHandle:base,sound:base,translate:value=>value,ownerName:()=>'',helpWord:base,affordable:base,now:base,poll:base,cursor:base,command:base,invalidate:base};
 const menu=createClientSharedProductionMenu(root,game,app._gameData,unavailable,screen,app._clientColorSort,background,type,devices);
 try{assert.ok(menu.borrowNsInfoParts().stones);}finally{menu.close();}
});
