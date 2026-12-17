// 현재 Client의 실제 참가자 생성·채팅·표시와 20h 부모를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {receiveClientMetaParticipantAdd,installClientMetaParticipantAddReceiver} from '../src/network/client-meta-participant-add.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';
import {installClientMetaParticipantObserver} from '../src/network/client-meta-participant-observer.js';

// 일반 모드의 조기 반환과 메타 모드에서 원격 참가자의 전체 장치 경로를 확인한다.
test('20h 부모는 메타 관문 뒤 실제 참가자·채팅·표시를 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previousMode;
 try{
  receiveClientMetaParticipantAdd(app,client,null,()=>assert.fail('일반 모드 Gump 조회'));app._gameData.set('lastMultiplayerFort','MetaReceive');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const game=client.gameplayGlobals(),surface=app._surfaceStorage;previousMode=surface.ownerMode.challenge;surface.ownerMode.challenge=true;game.player.playerKnown=1;game.player.battleOwner=2;
  const packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=0x41;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([80,101,101,114,0],0x35);
  receiveClientMetaParticipantAdd(app,client,packet,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
  const record=cs.participant(2),data=new DataView(record.buffer,record.byteOffset,record.byteLength),object=data.getUint32(0xb8,true),token=data.getUint32(0xd4,true),label=app._clientGump.node(token);assert.equal(record[0x64]&1,1);assert.ok(object);assert.ok(label.parent);assert.ok(label.baseWidth>0);assert.ok(Buffer.from(app._clientChatRecords).includes(Buffer.from('Peer')));
  // 실제 부모 삭제의 Form 통지가 같은 이름표를 Kill 예약하며 공통 Cleanup이 반납한다.
  app._campaignWorld.session().world().destroy(object,0);assert.ok(label.flags&0x10000);app._clientGump.lifetime().cleanup();assert.equal(app._clientGump.node(token),null);
 }finally{if(previousMode!==undefined)app._surfaceStorage.ownerMode.challenge=previousMode;await scene.finish();}
});

// 실제 등록표의 고정 수신기는 기존 관찰기를 유지하고 현재 Client에만 배송한다.
test('20h 고정 수신 등록은 관찰기를 보존하고 현재 메타 참가자를 생성한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),unused=()=>assert.fail('선택하지 않은 소켓 장치'),table=new SocketPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused});let previousMode;
 try{
  installClientMetaParticipantObserver(client,table);const observer=table.registration(0x20).packetObserver;installClientMetaParticipantAddReceiver(client,table);const receiver=table.snapshotReceiver(0x20);assert.equal(receiver.nativeEntry,0x004b4710);assert.equal(table.registration(0x20).packetObserver,observer);receiver.invoke(0,null,null);
  app._gameData.set('lastMultiplayerFort','MetaDispatch');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const game=client.gameplayGlobals(),surface=app._surfaceStorage;previousMode=surface.ownerMode.challenge;surface.ownerMode.challenge=true;game.player.playerKnown=1;game.player.battleOwner=2;
  const packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=0x41;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([80,101,101,114,0],0x35);receiver.invoke(9,null,packet);
  const record=cs.participant(2),data=new DataView(record.buffer,record.byteOffset,record.byteLength),object=data.getUint32(0xb8,true),token=data.getUint32(0xd4,true);assert.ok(app._clientGump.node(token)?.baseWidth>0);app._campaignWorld.session().world().destroy(object,0);app._clientGump.lifetime().cleanup();assert.equal(app._clientGump.node(token),null);
 }finally{if(previousMode!==undefined)app._surfaceStorage.ownerMode.challenge=previousMode;await scene.finish();}
});

// 전투 좌석 참가자는 같은 전투 객체·SHP 포구와 현재 이름표까지 갱신한다.
test('20h 원격 참가자는 실제 전투섬과 좌석 위치를 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let gumps,previousMode;
 try{
  app._gameData.set('lastMultiplayerFort','MetaBattleReceive');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const game=client.gameplayGlobals(),surface=app._surfaceStorage;previousMode=surface.ownerMode.challenge;surface.ownerMode.challenge=true;game.player.playerKnown=1;game.player.battleOwner=2;
  const battle=cs.battle(3),b=new DataView(battle.buffer,battle.byteOffset,battle.byteLength),battleObject=surface.createAsset(cs.battleType,2);battle[0]=1;b.setUint32(4,3,true);b.setUint32(0x20,battleObject,true);b.setFloat32(0x10,75,true);b.setFloat32(0x14,80,true);
  const packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=0x41;packet[0x2f]=3;packet[0x30]=1;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([80,101,101,114,0],0x35);
  gumps=new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui);receiveClientMetaParticipantAdd(app,client,packet,()=>gumps);
  const record=cs.participant(2),data=new DataView(record.buffer,record.byteOffset,record.byteLength);assert.equal(b.getUint32(0x3c,true),2);assert.deepEqual([data.getFloat32(0x9c,true),data.getFloat32(0xa0,true)],client.metaSeatPosition(record,3,1));assert.equal(surface.pool.physical(battleObject)[0x23],10);assert.ok(gumps.node(data.getUint32(0xd4,true)).baseWidth>0);
 }finally{if(previousMode!==undefined)app._surfaceStorage.ownerMode.challenge=previousMode;gumps?.dispose();await scene.finish();}
});

// 자기 수신은 현재 Core 선택과 메타 대기·갱신을 앞세우고 자기 Chat 기록을 만들지 않는다.
test('20h 자기 참가자는 현재 Core와 메타 대기를 먼저 선택한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let gumps,previousMode;
 try{
  app._gameData.set('lastMultiplayerFort','MetaSelfReceive');app._gameData.set('noShowChalIntro',1);app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const game=client.gameplayGlobals(),surface=app._surfaceStorage,local=client.localStateGlobals();previousMode=surface.ownerMode.challenge;surface.ownerMode.challenge=true;game.subscribers().mySubscriber().value=456;const pending=local.metaPending().value,refresh=local.metaRefresh().value;
  const packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=0x41;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([79,119,110,101,114,0],0x35);
  gumps=new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui);receiveClientMetaParticipantAdd(app,client,packet,()=>gumps);
  assert.equal(game.player.playerKnown,1);assert.equal(game.player.battleOwner,2);assert.equal(local.metaPending().value,(pending+1)>>>0);assert.equal(local.metaRefresh().value,(refresh+1)>>>0);assert.ok(!Buffer.from(app._clientChatRecords).includes(Buffer.from('Owner')));assert.equal(cs.participant(2)[0x64]&1,1);
 }finally{if(previousMode!==undefined)app._surfaceStorage.ownerMode.challenge=previousMode;gumps?.dispose();await scene.finish();}
});
