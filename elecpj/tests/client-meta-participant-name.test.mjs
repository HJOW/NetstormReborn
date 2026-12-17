// 실제 참가자와 Gump를 통해 88h 이름 수신을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {receiveClientMetaParticipantAdd} from '../src/network/client-meta-participant-add.js';
import {receiveClientMetaParticipantName,installClientMetaParticipantNameReceiver} from '../src/network/client-meta-participant-name.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';

// 수신한 길드가 같은 CS와 실제 이름표에 반영되고 비활성 참가자는 건드리지 않는다.
test('88h 수신은 실제 참가자 길드와 Gump를 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{
  app._gameData.set('lastMultiplayerFort','MetaName');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.playerKnown=1;client.gameplayGlobals().player.battleOwner=2;
  const add=new Uint8Array(70),av=new DataView(add.buffer);add[4]=2;av.setUint32(5,456,true);add.set([0,1,0,37,0,0],0x13);add[0x23]=0x41;av.setFloat32(0x27,90,true);av.setFloat32(0x2b,125,true);add.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,add,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
  const record=cs.participant(2),d=new DataView(record.buffer,record.byteOffset,record.byteLength),token=d.getUint32(0xd4,true);assert.ok(app._clientGump.node(token));const packet=new Uint8Array(98);new DataView(packet.buffer).setUint32(4,456,true);packet.set([71,117,105,108,100,0],8);
  app._surfaceStorage.ownerMode.challenge=false;receiveClientMetaParticipantName(client,packet);assert.equal(Buffer.from(record.subarray(8,14)).toString('latin1'),'Guild\0');assert.ok(Buffer.from(record.subarray(0xd8)).includes(Buffer.from('Guild:')));assert.ok(app._clientGump.node(token).baseWidth>0);
  const unused=()=>assert.fail(),table=new SocketPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused});installClientMetaParticipantNameReceiver(client,table);const receiver=table.snapshotReceiver(0x88);assert.equal(receiver.nativeEntry,0x004b4680);record[0x64]=0;const before=record.slice();packet[8]=88;receiver.invoke(1,null,packet);assert.deepEqual(record,before);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
