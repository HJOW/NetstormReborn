// 실제 참가자 이동을 현재 CS·Rig·Gump로 보낸다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {receiveClientMetaParticipantAdd} from '../src/network/client-meta-participant-add.js';
import {receiveClientMetaParticipantMove,installClientMetaParticipantMoveReceiver} from '../src/network/client-meta-participant-move.js';
import {receiveClientMetaBattleAdd} from '../src/network/client-meta-battle-add.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';
// 현재 참가자의 실제 Rig 목표와 mutable 22h 등록을 확인한다.
test('22h는 현재 참가자 위치와 Rig를 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{receiveClientMetaParticipantMove(app,client,null);app._gameData.set('lastMultiplayerFort','MetaMove');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.battleOwner=3;client.gameplayGlobals().player.playerKnown=0;
 const add=new Uint8Array(70),av=new DataView(add.buffer);add[4]=2;av.setUint32(5,456,true);add.set([0,1,0,37,0,0],0x13);add[0x23]=0x41;av.setFloat32(0x27,90,true);av.setFloat32(0x2b,125,true);add.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,add,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
 const record=cs.participant(2),d=new DataView(record.buffer,record.byteOffset,record.byteLength),x=d.getFloat32(0x9c,true),y=d.getFloat32(0xa0,true),packet=new Uint8Array(17),p=new DataView(packet.buffer);packet[4]=2;packet[5]=record[0x64];p.setFloat32(7,x+1,true);p.setFloat32(11,y,true);const unused=()=>assert.fail(),table=new SocketPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused});installClientMetaParticipantMoveReceiver(client,table);const receiver=table.snapshotReceiver(0x22);assert.equal(receiver.nativeEntry,0x004b4820);assert.equal(table.registration(0x22).length,17);receiver.invoke(1,null,packet);assert.equal(d.getFloat32(0x9c,true),x+1);const rig=client.acquireMetaIslandRig(d.getUint32(0xb8,true),0,0);assert.ok(rig);assert.ok(Buffer.from(record.subarray(0xd8)).includes(Buffer.from('Peer')));
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});

// 실제 전투섬으로 이동해 표시·좌석·음향·Rig를 같은 Client에서 수행한다.
test('22h 전투 진입은 실제 좌석과 Rig를 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaJoin');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.battleOwner=3;client.gameplayGlobals().player.playerKnown=0;
 const b=new Uint8Array(20),bv=new DataView(b.buffer);b[4]=2;bv.setFloat32(12,20,true);bv.setFloat32(16,30,true);receiveClientMetaBattleAdd(app,client,b);
 const add=new Uint8Array(70),av=new DataView(add.buffer);add[4]=2;av.setUint32(5,456,true);add.set([0,1,0,37,0,0],0x13);add[0x23]=0x41;av.setFloat32(0x27,90,true);av.setFloat32(0x2b,125,true);add.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,add,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
 const record=cs.participant(2),d=new DataView(record.buffer,record.byteOffset,record.byteLength),packet=new Uint8Array(17);packet[4]=2;packet[5]=record[0x64];packet[15]=2;packet[16]=0;receiveClientMetaParticipantMove(app,client,packet);assert.equal(d.getUint32(0xa4,true),2);assert.equal(new DataView(cs.battle(2).buffer,cs.battle(2).byteOffset).getUint32(0x38,true),2);assert.ok(client.acquireMetaIslandRig(d.getUint32(0xb8,true),0,0));
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
// 자기 입장 시 두 채팅 접두 단계는 같은 실제 창 토큰에 전달된다.
test('22h 자기 전투 진입은 현재 채팅 창에 순서대로 통지한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaOwnJoin');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.battleOwner=2;client.gameplayGlobals().player.playerKnown=1;
 const b=new Uint8Array(20),bv=new DataView(b.buffer);b[4]=2;bv.setFloat32(12,20,true);bv.setFloat32(16,30,true);receiveClientMetaBattleAdd(app,client,b);
 const add=new Uint8Array(70),av=new DataView(add.buffer);add[4]=2;av.setUint32(5,456,true);add.set([0,1,0,37,0,0],0x13);add[0x23]=0x41;av.setFloat32(0x27,90,true);av.setFloat32(0x2b,125,true);add.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,add,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
 const record=cs.participant(2),packet=new Uint8Array(17);packet[4]=2;packet[5]=record[0x64];packet[15]=2;const chat=app._campaignProduction.ui.chat(),prior=chat.changeRecipient,calls=[];chat.changeRecipient=(...args)=>calls.push(args);try{receiveClientMetaParticipantMove(app,client,packet);assert.deepEqual(calls,[[chat.current(),'BATTLE',1],[chat.current(),'BATTLE',0]]);}finally{if(prior)chat.changeRecipient=prior;else delete chat.changeRecipient;}
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
