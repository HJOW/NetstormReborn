// 실제 현재 Client 데이터와 메뉴 작성기로 일반 Player 목록을 구성한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientGameMenuBar} from '../../webpj/www/ui/client-game-menu-bar.js';
import {NativeGeneralGameMenus} from '../src/editor/general-game-menus.js';
// 실제 일반 Fort의 Player·옵션·Core·자산을 그대로 사용한다.
test('현재 일반 World의 Player 목록은 실제 랭크·Core와 같은 메뉴 장치를 쓴다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app}=scene;
 try{app._gameData.set('lastMultiplayerFort','PlayersScene');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');
  const row=app._clientPlayers.records().subarray(180,360);new DataView(row.buffer,row.byteOffset,row.byteLength).setUint32(0x2c,app._clientSubscriber.mySubscriber().value,true);row.set(new TextEncoder().encode('Owner\0'),0xc);row[0x50]=9;row.fill(0,0x6c,0x76);row[0x6c+5]=7;app._clientGameplay.battleOptionsOwner()[0x4f]=3;app._campaignWorld.session().hiddenPlayers()[1]=1;const ui=app._campaignProduction.ui,parts=ui.borrowNsInfoParts(),h={};parts.menu.bindGameMenus({},h,value=>app._clientChatWindows.store(value));const devices=app._campaignGameMenuDevices(app._campaignProduction);Object.assign(h,{global:devices.global,translate:value=>app._menuLabel(value),player:devices.player,refreshPriest:devices.refreshPriest,playerMenu:parts.playerMenu,decodeName:devices.decodeName});
  const original=h.submenu,labels=[];h.submenu=(label,...args)=>{labels.push(label);return original(label,...args);};const parent=new NativeGeneralGameMenus(app,h);const result=parent.players(false);assert.ok(result);assert.ok(labels.some(label=>label.includes('~[Iicon.B3]')&&label.includes('Owner')&&label.includes('Level 7')&&label.includes('SERVER')&&label.includes('OBSERVER')),JSON.stringify(labels));assert.equal(app._campaignWorld.session().loaded,true);
  const barLabels=[],devicesBar={...devices,translate:value=>app._menuLabel(value),playerMenu:parts.playerMenu,createMenus:hooks=>{const selected=app.platform.extensions.invoke('gameMenu.parents',()=>null,app,{...hooks,submenu:(label,...args)=>{barLabels.push(label);return hooks.submenu(label,...args);}});assert.ok(selected instanceof NativeGeneralGameMenus);return selected;}},bar=new ClientGameMenuBar(app._clientGump,parts.menu,devicesBar);assert.ok(bar.openPlayerList());assert.ok(barLabels.some(label=>label.includes('Owner')&&label.includes('Level 7')),JSON.stringify(barLabels));barLabels.length=0;parts.menu.closePopups();const oldBattle=app._surfaceStorage.ownerMode.battle;try{app._surfaceStorage.ownerMode.battle=true;assert.ok(bar.open());assert.ok(barLabels.some(label=>label.includes('Owner')&&label.includes('Level 7')),JSON.stringify(barLabels));bar.close();}finally{app._surfaceStorage.ownerMode.battle=oldBattle;}
 }finally{await scene.finish();}
});
// 메타 관문은 World와 다른 장치를 읽기 전에 원문처럼 빈 토큰을 반환한다.
test('메타 Players 조기 반환은 World 설치를 요구하지 않는다',()=>{const parent=new NativeGeneralGameMenus({}, {global:address=>{assert.equal(address,0x594fc8);return 1;}});assert.equal(parent.players(),0);});
// 음수 아이콘 개수의 진단은 C++처럼 기록 후 진행하고 실제 0 나눗셈은 별도로 실패한다.
test('랭크 진단은 기록 뒤 원문 나눗셈을 계속한다',()=>{
 const records=new Uint8Array(1620),row=records.subarray(180,360),options=new Uint8Array(87),session={},labels=[],diagnostics=[];
 new DataView(row.buffer,row.byteOffset,row.byteLength).setUint32(0x2c,1,true);row.set(new TextEncoder().encode('Player\0'),12);
 let minor=-1;const storage={frames:Array.from({length:71},()=>null),types:[]};storage.frames[70]={run:letter=>({count:letter==='B'?minor:-1})};
 const world={session:()=>session},game={requireSession:()=>session,battleOptionsOwner:()=>options},app={_surfaceStorage:storage,_campaignWorld:world,_clientGameplay:game,_gameAssets:{find:()=>({block:0})},_clientPlayers:{records:()=>records}};
 const hooks={global:()=>0,translate:value=>value,player:owner=>records.subarray(owner*180,owner*180+180),refreshPriest:()=>{},vertical:()=>{},playerMenu:()=>1,submenu:label=>labels.push(label),current:()=>1,take:()=>1},previous=console.info;
 try{console.info=(...args)=>diagnostics.push(args);assert.equal(new NativeGeneralGameMenus(app,hooks).players(),1);assert.deepEqual(diagnostics,[['Players 랭크 원문 진단:',0x9aa]]);assert.ok(labels[0].includes('~[Iicon.B0]Player, Level 0'));minor=0;assert.throws(()=>new NativeGeneralGameMenus(app,hooks).players(),/idiv fault/);assert.equal(diagnostics.length,2);}finally{console.info=previous;}
});
