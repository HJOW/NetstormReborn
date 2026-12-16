// 같은 Client의 메타 Player 상태와 현재 CS·Session 조회를 창 없이 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ProductionMaintenancePanel} from '../../webpj/www/core/raw-production-maintenance.js';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {createClientMetaPlayerMenu} from '../src/editor/client-meta-player-menu.js';

// 자기 명령은 Session 없이 읽고 다른 참가자는 호출 시점의 실제 CS와 Session을 사용한다.
test('메타 Player 메뉴는 장기 상태와 현재 CS·Session을 사용한다',t=>{
 const {app}=netstormEditorClientScene(t);app._ensureClientChatInitialized();app._clientNsInfo=new ClientLanNsInfoGlobals();app._clientChallenge=new ClientChallengeGlobals();app._clientChallenge.prepare(()=>{});
 const production={session:null,panel:new ProductionMaintenancePanel(),maintenance:null,ui:null,worldBound:false};app._campaignProduction=production;
 try{app._createCampaignProductionHud(production);const root=app._clientGump,parts=production.ui.borrowNsInfoParts(),meta=createClientMetaPlayerMenu(app,root,parts),record=app._clientChallenge.participant(3),bytes=new DataView(record.buffer,record.byteOffset,record.byteLength);
  assert.equal(meta.viewInfo(),0x0200009b);assert.throws(()=>meta.open(77),/현재 게임 Runtime 미연결/u);
  bytes.setUint32(0,2,true);bytes.setUint32(4,77,true);bytes.setUint16(0x54,10,true);bytes.setUint16(0x56,9,true);record[0x26]=65;record[0x64]=1;app._surfaceStorage.ownerMode.challenge=1;app._clientSubscriber.mySubscriber().value=12;app._clientGameplay.player.battleOwner=1;
  const original=app._clientGameplay.requireSession;let currentState,opens=0;app._clientGameplay.requireSession=()=>({makePlayerMenu:(finder,hooks,state)=>{currentState=state;return {state,open:subscriber=>{opens+=1;assert.equal(subscriber,77);assert.equal(finder.nameForSubscriber(77),opens===1?'A':'B');assert.equal(hooks.reliability(3),90);return 99;}};},battleOption:()=>0});
  try{assert.equal(meta.open(77),99);currentState.viewInfo=0x02000042;record[0x26]=66;const again=createClientMetaPlayerMenu(app,root,parts);assert.equal(again.viewInfo(),0x02000042);assert.equal(again.open(77),99);}finally{app._clientGameplay.requireSession=original;}
 }finally{production.ui?.close();production.hud?.close();app._campaignProduction=null;app._clientChallenge.dispose();}
});
