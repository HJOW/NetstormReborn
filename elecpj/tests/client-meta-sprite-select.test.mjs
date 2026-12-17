// 실제 선택 경로가 Sprite를 갱신할 때 같은 Pool 물리를 사용한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
// 현재 Session의 사용자 선택이 존 Sprite를 처리한다.
test('메타 Sprite 선택은 현재 슬롯 표시를 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaSpriteSelect');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const storage=app._surfaceStorage;previous=storage.ownerMode.challenge;storage.ownerMode.challenge=true;const sid=storage.createAsset(cs.zoneGlyphType,2);storage.popAsset(sid,20,30,0);const game=client.gameplayGlobals(),session=game.requireSession(),selection=session.makeUserSelection(game.selection.selectionState(),{paused:()=>false,enabled:()=>true,highlight:()=>{},dump:()=>{}});assert.equal(selection.select(sid,0,1),sid);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
