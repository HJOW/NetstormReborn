// 조립 공장이 실제 NSInfo의 세 입력을 같은 Client·공유 메뉴에 전달하는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {createClientNsHud} from '../src/editor/create-client-ns-hud.js';

// 루트 기본 입력과 참가자 준비·전투 옵션은 같은 생성 HUD와 현재 송신을 사용한다.
test('NSInfo 공장은 세 실제 입력을 한 HUD에 조립한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;let owner,unregister;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),calls=[],packets=[];owner=createClientNsHud(app,root,production.ui,{baseHandle:(...args)=>(calls.push(args),4)});const token=owner.create(),info=root.node(token),player=root.node(info.players[0]),battle=root.node(info.battle),participant=app._clientChallenge.participant(3),record=app._clientChallenge.battle(1);
  unregister=app.platform.extensions.register('network.client',()=>({sendMetaStatus:writer=>{const packet=new Uint8Array(12);writer(packet);packets.push(packet);},sendMetaData:(...args)=>packets.push(args)}));
  assert.equal(root.handle(token,2,3,4),4);assert.deepEqual(calls,[[token,2,3,4]]);
  player.player=3;participant[0x64]=1;app._clientGameplay.player.battleOwner=3;app._clientSubscriber.mySubscriber().value=42;root.node(player.button).value=1;
  assert.equal(root.handle(info.players[0],parts.buttonState.clickEvent,root.node(player.button).serial,0),1);assert.equal(new DataView(packets[0].buffer).getUint32(4,true),42);
  battle.battle=1;battle.changed=1;record[0]=1;app._surfaceStorage.ownerMode.challenge=1;app._clientGameplay.player.playerKnown=0;
  assert.equal(root.handle(info.battle,app._clientNsInfo.setOptionCommand,0,(1<<16)|1),1); /* 재부착한 명령은 여기서 전달을 끝낸다. */assert.equal(record[0x5a],1);assert.equal(packets[1][0],1);
 }finally{unregister?.();owner?.dispose();production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});
