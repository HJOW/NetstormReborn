// 실제 Client 장기 상태와 같은 Pool·Kernel에 메타 카메라를 결선한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene} from './netstorm-multiplayer-connect-support.mjs';
import {NativeCameraRig} from '../src/network/native-camera-rig.js';

// 현재 참가자의 부모와 같은 장기 카메라 및 갱신 상자를 사용한다.
test('Client 메타 카메라는 현재 참가자의 실제 부모와 Kernel을 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),storage=app._surfaceStorage,game=client.gameplayGlobals(),challenge=client.challengeGlobals();
 try{
  const camera=challenge.projection().camera;client.startMetaIntroCamera();assert.equal(camera.animating,0);
  challenge.prepare(()=>{});const parent=storage.factory.create(74,2),participant=challenge.participant(1);new DataView(participant.buffer,participant.byteOffset,participant.byteLength).setUint32(0xb8,parent,true);
  storage.ownerMode.challenge=true;game.player.playerKnown=1;game.player.battleOwner=1;
  client.startMetaIntroCamera();let rig=null;
  // 현재 Kernel 슬롯의 해당 클래스와 부모를 직접 찾는다.
  for(let pid=0;pid<=app._clientKernel.capacity;pid+=1){const process=app._clientKernel.get(pid);if(process instanceof NativeCameraRig&&process.parent===parent){rig=process;break;}}
  assert.ok(rig);assert.equal(camera.animating,1);rig.runFrame();assert.equal(camera.height,-12);client.animateMetaCamera(40,4);assert.equal(camera.animating,1);assert.equal(new DataView(rig.fields().buffer).getFloat32(0x18,true),4);
  app._clientKernel.remove(rig.pid);assert.equal(camera.animating,0);storage.ownerMode.challenge=false;
  const records=app._clientCoreData.players;new DataView(records.buffer,records.byteOffset,records.byteLength).setUint32(180+0x9c,parent,true);client.startMetaIntroCamera();
  let ordinary=null;
  // 일반 모드도 같은 현재 Player 기록을 통해 부모를 찾는다.
  for(let pid=0;pid<=app._clientKernel.capacity;pid+=1){const process=app._clientKernel.get(pid);if(process instanceof NativeCameraRig&&process.parent===parent){ordinary=process;break;}}
  assert.ok(ordinary);app._clientKernel.remove(ordinary.pid);assert.equal(camera.animating,0);game.player.playerKnown=0;
 }finally{await scene.finish();}
 assert.throws(()=>client.startMetaIntroCamera(),/반납/u);
});
