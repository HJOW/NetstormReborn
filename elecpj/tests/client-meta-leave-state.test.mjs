// 실제 State 정리 부모가 메타 이탈을 원래 위치에서 호출하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {receiveClientMetaParticipantAdd} from '../src/network/client-meta-participant-add.js';
import {cleanupNetstormStateWorld} from '../../webpj/www/core/netstorm-state-world.js';

// 현재 Session·이름표를 실제 State 정리 순서로 반납하고 새 HUD를 만든다.
test('State 정리는 메타 표시 이탈 뒤 실제 World를 반납한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let oldFort,oldChallenge,completed=false;
 try{
  app._gameData.set('lastMultiplayerFort','MetaStateLeave');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const game=client.gameplayGlobals(),storage=app._surfaceStorage;oldFort=storage.ownerMode.fort;oldChallenge=storage.ownerMode.challenge;storage.ownerMode.challenge=true;game.player.playerKnown=1;game.player.battleOwner=2;
  const packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=0x41;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,packet,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
  const record=cs.participant(2),data=new DataView(record.buffer,record.byteOffset,record.byteLength),token=data.getUint32(0xd4,true);storage.ownerMode.fort=false;let calls=0;const leave=network.leaveMetaDisplay.bind(network);network.leaveMetaDisplay=()=>{calls++;return leave();};
  cleanupNetstormStateWorld(app,0);completed=true;assert.equal(calls,1);assert.equal(data.getUint32(0xb8,true),0);assert.equal(app._campaignWorld,null);assert.equal(app._clientGump.node(token),null);
 }finally{if(!completed&&oldFort!==undefined){app._surfaceStorage.ownerMode.fort=oldFort;app._surfaceStorage.ownerMode.challenge=oldChallenge;}await scene.finish();}
});
