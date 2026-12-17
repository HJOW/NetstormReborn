// 실제 Client의 Sprite Pop이 같은 슬롯에 표시 값을 기록한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
// 원본 존 글리프를 실제 Pool에 생성하고 현재 전용 표시를 호출한다.
test('메타 Sprite Pop은 실제 Pool 슬롯과 표시 갱신을 연결한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaSpritePop');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;const storage=app._surfaceStorage,sid=storage.createAsset(cs.zoneGlyphType,2);storage.popAsset(sid,20,30,0);assert.equal(storage.pool.physical(sid)[0x23],20);}finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
