// 현재 Sprite 프레임 변경도 같은 Pool 물리를 표시 갱신에 넘긴다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
// 같은 크기 프레임의 old/new 표시가 실제 Client에서 예외 없이 진행된다.
test('메타 Sprite 제자리 프레임 변경은 실제 슬롯을 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaSpriteFrame');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const storage=app._surfaceStorage;previous=storage.ownerMode.challenge;storage.ownerMode.challenge=true;const type=cs.zoneGlyphType,sid=storage.createAsset(type,2);storage.popAsset(sid,20,30,0);storage.frame.set(sid,0,0);assert.equal(new DataView(storage.pool.physical(sid).buffer,storage.pool.physical(sid).byteOffset).getInt32(0x24,true),0);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
