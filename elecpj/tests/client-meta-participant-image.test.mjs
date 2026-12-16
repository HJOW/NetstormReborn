// 실제 Client의 현재 Fort Session에서 메타 참가자 bitmap과 Runtime 수명을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';

// 별도 창 없이 현재 Session owner와 실제 지형 자산을 사용한다.
test('Client 참가자 bitmap은 현재 Fort Session을 pin하고 편집 모드를 요구하지 않는다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 try{
  assert.throws(()=>client.buildMetaParticipantImage(new Uint8Array(6)),/Session|Runtime/u);
  app._gameData.set('lastMultiplayerFort','MetaBitmap');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'BitmapOwner');
  const game=client.gameplayGlobals(),session=game.requireSession(),record=Uint8Array.of(0,1,0,37,0,0),before=app._surfaceStorage.pool.bytes().slice(),seed=app._clientRandom.game.state;
  assert.equal(game.world.editor,0);const first=client.buildMetaParticipantImage(record),second=client.buildMetaParticipantImage(record);
  assert.equal(first.width,224);assert.equal(first.height,224);assert.ok(first.pixels.some(Boolean));assert.deepEqual(second,first);assert.deepEqual(app._surfaceStorage.pool.bytes(),before);assert.equal(app._clientRandom.game.state,seed);assert.equal(game.runtimeCallActive(session),false);
 }finally{await scene.finish();}
 assert.throws(()=>client.buildMetaParticipantImage(new Uint8Array(6)),/반납/u);
});
