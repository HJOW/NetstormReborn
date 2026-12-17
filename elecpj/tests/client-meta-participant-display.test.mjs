// 실제 Client에서 생성한 메타 참가자 객체와 이름표를 표시 갱신한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';

// 실제 이름표·Pool·Renderer와 같은 Client 수명에서 표시를 갱신한다.
test('메타 참가자 표시는 실제 Client 이름표와 Pool을 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let gumps;
 try{
  app._gameData.set('lastMultiplayerFort','MetaDisplay');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const record=cs.participant(2),packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=1;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([82,101,109,111,116,101,0],0x35);
  gumps=new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui);client.constructMetaParticipant(gumps,record,packet,()=>assert.fail('원격 참가자는 감시하지 않음'));
  const data=new DataView(record.buffer,record.byteOffset,record.byteLength),object=data.getUint32(0xb8,true),label=gumps.node(data.getUint32(0xd4,true)),game=client.gameplayGlobals();game.player.playerKnown=1;game.player.battleOwner=2;
  client.updateMetaParticipant(2,7);assert.equal(app._surfaceStorage.pool.physical(object)[0x23],0);assert.ok(label.baseWidth>0);assert.ok(label.baseHeight>0);assert.ok(label.parent);assert.equal(label.textContext[2],app._clientPaletteScreen.colors().basic[7]);
 }finally{gumps?.dispose();await scene.finish();}
 assert.throws(()=>client.updateMetaParticipant(2,7),/반납/u);
});
