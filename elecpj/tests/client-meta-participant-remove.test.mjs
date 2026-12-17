// 실제 Client 참가자의 21h 제거와 Rig 이탈을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {receiveClientMetaParticipantAdd} from '../src/network/client-meta-participant-add.js';
import {receiveClientMetaParticipantRemove,installClientMetaParticipantRemoveReceiver} from '../src/network/client-meta-participant-remove.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';

// 실제 참가자·채팅·Rig가 선택되고 CS 기록이 반납된다.
test('21h는 실제 참가자와 채팅 기록을 지우고 기존 Rig에 이탈을 예약한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{
  receiveClientMetaParticipantRemove(app,client,null);app._gameData.set('lastMultiplayerFort','MetaRemove');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.playerKnown=1;client.gameplayGlobals().player.battleOwner=2;
  const add=new Uint8Array(70),view=new DataView(add.buffer);add[4]=2;view.setUint32(5,456,true);add.set([0,1,0,37,0,0],0x13);add[0x23]=0x41;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);add.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,add,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
  const p=cs.participant(2),d=new DataView(p.buffer,p.byteOffset,p.byteLength),sid=d.getUint32(0xb8,true),rig=client.acquireMetaIslandRig(sid,0,1);assert.ok(sid);assert.ok(Buffer.from(app._clientChatRecords).includes(Buffer.from('Peer')));
  const unused=()=>assert.fail(),table=new SocketPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused});installClientMetaParticipantRemoveReceiver(client,table);const receiver=table.snapshotReceiver(0x21);assert.equal(receiver.nativeEntry,0x004b46d0);receiver.invoke(0,null,Uint8Array.of(1,0x21,6,0,1,2));
  assert.deepEqual(p,new Uint8Array(p.length));assert.ok(!Buffer.from(app._clientChatRecords).includes(Buffer.from('Peer')));const fields=rig.fields(),state=new DataView(fields.buffer,fields.byteOffset,fields.byteLength);assert.equal(state.getUint32(0x70,true),0xffffffe1);assert.equal(state.getUint32(0x74,true)&1,1);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
