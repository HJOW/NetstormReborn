// 실제 Client의 현재 Renderer·화면·CS와 Pool이 투영을 공유하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene} from './netstorm-multiplayer-connect-support.mjs';

// World와 CS 할당이 없어도 장기 투영과 실제 Pool 쓰기를 사용한다.
test('메타 투영은 현재 Client의 화면·카메라·Pool과 장기 CS를 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),challenge=client.challengeGlobals(),camera=client.gameplayGlobals().camera(),pool=app._surfaceStorage.pool;
 try{
  assert.equal(app._campaignWorld,null);assert.equal(challenge.current,0);camera.rendererView().initialize();const state=challenge.projection();client.calibrateMetaProjection();assert.equal(state.calibrated,1);assert.equal(state.referenceHeight,60);
  const normal=client.projectMetaObject(7,3,4,0,false),raw=pool.slot(7);assert.equal(normal.scale,1);assert.equal(new DataView(raw.buffer,raw.byteOffset,raw.byteLength).getUint32(0x1a,true),1);
  const first=client.projectMetaObject(7,3,4,4,false),viewport=app._clientGump.mapView(),left=viewport.left,right=viewport.right;viewport.left+=64;viewport.right+=64;
  try{const changed=client.projectMetaObject(7,3,4,4,false);assert.notEqual(changed.position[0],first.position[0]);}finally{viewport.left=left;viewport.right=right;}
  assert.throws(()=>client.projectMetaObject(pool.capacity,0,0,0,false),/SID 범위/u);challenge.prepare(()=>{});assert.equal(challenge.projection(),state);assert.equal(state.calibrated,1);
 }finally{await scene.finish();}
 assert.throws(()=>client.calibrateMetaProjection(),/반납/u);
});
