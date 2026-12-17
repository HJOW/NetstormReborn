// 실제 Client의 CS·World·Gump와 현재 존 장면을 결합한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {ClientMetaSceneGumps} from '../src/editor/client-meta-scene-gumps.js';
import {buildClientMetaScene} from '../src/network/client-meta-scene.js';
// 실제 존 마커를 만들고 같은 장면 재구축에서 기존 마커를 정리한다.
test('메타 장면은 현재 Client에서 존 마커와 카메라 예약을 처리한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous,gumps,participantGumps;
 try{app._gameData.set('lastMultiplayerFort','MetaZoneScene');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.playerKnown=1;client.gameplayGlobals().player.battleOwner=1;const local=client.localStateGlobals(),zones=local.metaZones().records,v=new DataView(zones.buffer,zones.byteOffset,zones.byteLength);v.setUint32(144,1,true);v.setUint32(288,2,true);v.setUint32(292,4,true);v.setUint32(296,17,true);zones[288+0x5c]=90;client.nsInfoGlobals().zone=1;local.metaPending().value=1;const root=app._clientGump,ui=app._campaignProduction.ui;gumps=new ClientMetaSceneGumps(root,ui,app._resources.fonts);participantGumps=new ClientMetaParticipantGumps(root,app._campaignProduction.ui);const participant=cs.participant(1),add=new Uint8Array(70),av=new DataView(add.buffer);add[4]=1;av.setUint32(5,456,true);add.set([0,1,0,37,0,0],0x13);add[0x23]=0x41;av.setFloat32(0x27,90,true);av.setFloat32(0x2b,125,true);add.set([79,119,110,0],0x35);client.constructMetaParticipant(participantGumps,participant,add,()=>{});buildClientMetaScene(app,client,gumps);assert.equal(local.metaPending().value,0);const id=v.getUint32(288+0x4c,true);assert.ok(id);assert.equal(app._surfaceStorage.pool.physical(id)[10],cs.zoneGlyphType);buildClientMetaScene(app,client,gumps);const replacement=v.getUint32(288+0x4c,true);assert.ok(replacement);assert.equal(app._surfaceStorage.pool.physical(replacement)[10],cs.zoneGlyphType);
 }finally{gumps?.dispose();participantGumps?.dispose();if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
