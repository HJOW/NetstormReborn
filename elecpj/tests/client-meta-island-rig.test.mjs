// 실제 Client·World의 화면·Pool·ProcessHost를 섬 Rig에 연결한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {NativeIslandRig} from '../src/network/native-island-rig.js';

// 별도 창 없이 실제 Fort World와 Client 장기 저장소를 사용한다.
test('Client 섬 Rig는 현재 Pool·공통 Host와 화면 장치를 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),storage=app._surfaceStorage;
 try{
  app._gameData.set('lastMultiplayerFort','MetaRig');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'RigOwner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const object=storage.factory.create(74,2),raw=storage.pool.physical(object);raw[10]=cs.participantType;new DataView(raw.buffer,raw.byteOffset,raw.byteLength).setUint16(0xc,2,true);
  const rig=client.acquireMetaIslandRig(object,-12,0);assert.ok(rig instanceof NativeIslandRig);assert.equal(rig.parent,object);assert.equal(client.acquireMetaIslandRig(object,0,0),rig);rig.target(0,0,0,8);rig.runFrame();storage.processes.host.kill(rig,0);
 }finally{await scene.finish();}
 assert.throws(()=>client.acquireMetaIslandRig(1,0,0),/반납/u);
});
