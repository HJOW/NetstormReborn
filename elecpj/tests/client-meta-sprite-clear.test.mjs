// Client의 다중 선택 정리도 현재 Sprite 슬롯을 갱신한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {clearClientUserSelection} from '../../webpj/www/core/client-user-selection-cleanup.js';
// 현재 Session에 선택된 존 Sprite를 넣고 실제 정리를 실행한다.
test('메타 Sprite 다중 선택 정리는 현재 슬롯을 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaSpriteClear');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const storage=app._surfaceStorage;previous=storage.ownerMode.challenge;storage.ownerMode.challenge=true;const sid=storage.createAsset(cs.zoneGlyphType,2);storage.popAsset(sid,20,30,0);const game=client.gameplayGlobals(),selection=game.selection;selection.enabled=1;selection.multiple[0]=sid;selection.multipleCount=1;clearClientUserSelection(game,storage,()=>{});assert.equal(selection.multipleCount,0);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
