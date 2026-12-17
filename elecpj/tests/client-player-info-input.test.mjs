// 실제 Client·NSInfo·공유 메뉴에서 PlayerInfo 입력 장치를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {displayTextCodec} from '../../webpj/www/assets/display-text.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {ClientNsHud} from '../src/editor/client-ns-hud.js';
import {createClientPlayerInfoInput} from '../src/editor/client-player-info-input.js';
import {handleNativePlayerInfo} from '../src/editor/native-player-info-input.js';

// 현재 CS·버튼 상태와 교체 가능한 네트워크 소유자로 준비 상태를 송신한다.
test('PlayerInfo 준비 입력은 현재 Client의 CS와 네트워크를 사용한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner,unregister;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts();owner=new ClientNsHud(app,root,production.ui,{devices:{player:()=>createClientPlayerInfoInput(app,root,parts)}});const info=root.node(owner.create()),panel=root.node(info.players[0]),record=app._clientChallenge.participant(3),packets=[];
  panel.player=3;record[0x64]=1;app._clientGameplay.player.battleOwner=3;app._clientSubscriber.mySubscriber().value=42;root.node(panel.button).value=1;
  unregister=app.platform.extensions.register('network.client',()=>({sendMetaStatus:writer=>{const packet=new Uint8Array(12);writer(packet);packets.push(packet);}}));
  assert.equal(root.handle(info.players[0],parts.buttonState.clickEvent,root.node(panel.button).serial,0),1);
  assert.equal(new DataView(record.buffer,record.byteOffset,record.byteLength).getUint32(0x64,true),3);assert.equal(new DataView(packets[0].buffer).getUint32(4,true),42);assert.equal(new DataView(packets[0].buffer).getUint32(8,true),3);
 }finally{unregister?.();owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});

// 번역된 한국어와 참가자 이름은 BYTE 서식을 거친 뒤 공유 메뉴에 표시 문자열로 전달한다.
test('PlayerInfo 추방 확인은 한국어 표시 부호화를 보존한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),menu=parts.menu;owner=new ClientNsHud(app,root,production.ui,{handle:()=>0});const info=root.node(owner.create()),panel=root.node(info.players[0]),record=app._clientChallenge.participant(3),titles=[],attach=menu.attach.bind(menu),title=menu.title.bind(menu);
  panel.player=3;record.set(displayTextCodec.encode('가'),0x26);app._input.pointer.x=1;app._input.pointer.y=2;app._clientGameplay.selection.mouse.x=15;app._clientGameplay.selection.mouse.y=21;app._menuLabel=text=>({'Kickoff "%s"?\n':'"%s" 추방?\n',Yes:'예',No:'아니요'}[text]??text);
  menu.title=text=>{titles.push(text);return title(text);};menu.attach=(point,parent)=>{assert.deepEqual(point,{x:15,y:21});return attach(point,parent);};
  const hooks=createClientPlayerInfoInput(app,root,parts);assert.equal(handleNativePlayerInfo(panel,parts.titleState.rightTagEvent,root.node(panel.text).serial,403,hooks),1);assert.deepEqual(titles,['"가" 추방?\n']);assert.equal(menu.instances()>0,true);
 }finally{owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});
