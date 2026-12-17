// 22h 추방은 실제 전투 좌석과 지면 효과를 사용하고 같은 패킷 비트를 지운다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {receiveClientMetaParticipantAdd} from '../src/network/client-meta-participant-add.js';
import {receiveClientMetaBattleAdd} from '../src/network/client-meta-battle-add.js';
import {receiveClientMetaParticipantMove} from '../src/network/client-meta-participant-move.js';
// 같은 참가자를 실제 전투에 넣고 추방 입력만 전달한다.
test('22h 추방은 실제 지면 효과와 원본 패킷 변경을 수행한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaKick');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.battleOwner=3;client.gameplayGlobals().player.playerKnown=0;
 const b=new Uint8Array(20),bv=new DataView(b.buffer);b[4]=2;bv.setFloat32(12,20,true);bv.setFloat32(16,30,true);receiveClientMetaBattleAdd(app,client,b);const add=new Uint8Array(70),av=new DataView(add.buffer);add[4]=2;av.setUint32(5,456,true);add.set([0,1,0,37,0,0],0x13);add[0x23]=0x41;av.setFloat32(0x27,90,true);av.setFloat32(0x2b,125,true);add.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,add,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));
 const record=cs.participant(2),d=new DataView(record.buffer,record.byteOffset,record.byteLength),join=new Uint8Array(17);join[4]=2;join[5]=record[0x64];join[15]=2;receiveClientMetaParticipantMove(app,client,join);const kick=new Uint8Array(17),k=new DataView(kick.buffer);kick[4]=2;kick[5]=record[0x64]|8;k.setFloat32(7,40,true);k.setFloat32(11,45,true);const before=app._clientRandom.game.state;receiveClientMetaParticipantMove(app,client,kick);assert.equal(kick[5]&8,0);assert.equal(d.getUint32(0xa4,true),0);assert.equal(new DataView(cs.battle(2).buffer,cs.battle(2).byteOffset).getUint32(0x38,true),0);assert.notEqual(app._clientRandom.game.state,before);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
