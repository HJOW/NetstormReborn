// 실제 Sprite 경계는 snapshot의 Q16 확대율을 사용해야 한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
// 표시 무효화 폭이 현재 SHP와 실제 카메라 배율을 반영한다.
test('메타 Sprite 무효화는 실제 카메라 배율을 반영한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous,priorInvalidate;
 try{app._gameData.set('lastMultiplayerFort','MetaSpriteZoom');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const storage=app._surfaceStorage;previous=storage.ownerMode.challenge;storage.ownerMode.challenge=true;const snapshot=client.gameplayGlobals().camera().snapshot(),view=app._clientGump.mapView(),pixels=snapshot.pixels,sid=storage.createAsset(cs.zoneGlyphType,2),rectangles=[];priorInvalidate=app._clientRenderer.invalidate;app._clientRenderer.invalidate=(rect)=>rectangles.push({...rect});storage.popAsset(sid,(pixels.x+view.left+100)/16,(pixels.y+view.top+100)/11,0);assert.ok(rectangles.some(r=>r.right-r.left>1&&r.bottom-r.top>1));
 }finally{if(priorInvalidate)app._clientRenderer.invalidate=priorInvalidate;if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
