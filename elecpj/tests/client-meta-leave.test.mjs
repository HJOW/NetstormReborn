// 현재 Client의 실제 메타 객체·Form·배열을 이탈 경로로 반납한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {receiveClientMetaParticipantAdd} from '../src/network/client-meta-participant-add.js';
import {leaveClientMetaDisplay} from '../src/network/client-meta-leave.js';

// 실제 GumpForm이 부착된 참가자와 전투·존 객체를 같은 Session에서 정리한다.
test('메타 이탈은 현재 Session의 객체·이름표·CS 배열을 반납한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previousMode;
 try{
  app._gameData.set('lastMultiplayerFort','MetaLeave');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const game=client.gameplayGlobals(),storage=app._surfaceStorage;previousMode=storage.ownerMode.challenge;storage.ownerMode.challenge=true;game.player.playerKnown=1;game.player.battleOwner=2;
  const packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=0x41;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,packet,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
  const record=cs.participant(2),data=new DataView(record.buffer,record.byteOffset,record.byteLength),object=data.getUint32(0xb8,true),token=data.getUint32(0xd4,true),shape=data.getUint32(0xc0,true),battle=cs.battle(3),b=new DataView(battle.buffer,battle.byteOffset,battle.byteLength),battleObject=storage.createAsset(cs.battleType,2),zones=client.localStateGlobals().metaZones().records,zoneView=new DataView(zones.buffer,zones.byteOffset,zones.byteLength),zoneObject=storage.createAsset(cs.participantType,2);b.setUint32(0x20,battleObject,true);zoneView.setUint32(0,1,true);zoneView.setUint32(76,zoneObject,true);
  leaveClientMetaDisplay(app,client);assert.equal(zoneView.getUint32(76,true),0);assert.equal(data.getUint32(0xb8,true),0);assert.deepEqual([...record.subarray(0xbc,0xcc)],Array(16).fill(0));assert.equal(b.getUint32(0x20,true),0);assert.throws(()=>cs.arrayBytes(shape),/미등록/u);assert.ok(app._clientGump.node(token).flags&0x10000);app._clientGump.lifetime().cleanup();assert.equal(app._clientGump.node(token),null);assert.ok(storage.pool.physical(object)[11]&1);
 }finally{if(previousMode!==undefined)app._surfaceStorage.ownerMode.challenge=previousMode;await scene.finish();}
 assert.throws(()=>leaveClientMetaDisplay(app,client),/반납/u);
});
