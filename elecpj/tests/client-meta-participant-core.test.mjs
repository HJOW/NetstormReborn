// 실제 Client의 참가자 기록을 같은 장기 Core 장부에 반영한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene} from './netstorm-multiplayer-connect-support.mjs';

// 미션·미확인·전투 없음은 쓰지 않고 활성 참가자만 같은 전투에서 기록한다.
test('메타 참가자 Core는 현재 전투의 활성 기록만 장기 장부에 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),client=scene.network.client(),game=client.gameplayGlobals(),challenge=client.challengeGlobals(),ledger=client.coreDataGlobals().records();
 try{
  const before=ledger.slice();client.refreshMetaParticipantCore();assert.deepEqual(ledger,before);
  challenge.prepare(()=>{});game.player.playerKnown=1;game.player.battleOwner=1;
  const own=challenge.participant(1),peer=challenge.participant(2),other=challenge.participant(3),ownView=new DataView(own.buffer,own.byteOffset,own.byteLength),peerView=new DataView(peer.buffer,peer.byteOffset,peer.byteLength),otherView=new DataView(other.buffer,other.byteOffset,other.byteLength);
  client.refreshMetaParticipantCore();assert.deepEqual(ledger,before);
  ownView.setUint32(0xa4,5,true);peer[0x64]=1;peerView.setUint32(0xa4,5,true);peerView.setUint32(0xa8,2,true);peerView.setUint32(4,12345,true);peer.set(Uint8Array.from({length:10},(_,i)=>i+1),0x54);
  other[0x64]=1;otherView.setUint32(0xa4,6,true);otherView.setUint32(0xa8,3,true);
  game.world.missionPost=1;client.refreshMetaParticipantCore();assert.deepEqual(ledger,before);game.world.missionPost=0;
  client.refreshMetaParticipantCore();assert.equal(new DataView(ledger.buffer,ledger.byteOffset,ledger.byteLength).getUint32(48,true),12345);assert.deepEqual(ledger.slice(52,62),peer.slice(0x54,0x5e));assert.deepEqual(ledger.slice(64,80),before.slice(64,80));
  game.player.playerKnown=0;
 }finally{game.world.missionPost=0;await scene.finish();}
 assert.throws(()=>client.refreshMetaParticipantCore(),/반납/u);
});
