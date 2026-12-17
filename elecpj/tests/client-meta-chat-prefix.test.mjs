// 실제 Client 채팅 입력줄의 메타 전투 수신자를 갱신한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {refreshProductMetaChatMode} from '../src/network/client-meta-chat.js';
// 현재 Gump·CS·채널을 그대로 사용해 전투 접두를 추가하고 제거한다.
test('메타 Chat 접두는 실제 입력창에서 추가·제거된다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 try{app._gameData.set('lastMultiplayerFort','MetaChatPrefix');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const chat=app._campaignProduction.ui.chat();assert.ok(chat.current());assert.throws(()=>chat.changeRecipient(chat.current()+1,'BATTLE',0),/토큰/u);client.gameplayGlobals().player.playerKnown=0;refreshProductMetaChatMode(app,client,1);assert.ok(chat.inputText().includes('BATTLE'));refreshProductMetaChatMode(app,client,0);assert.equal(chat.inputText().includes('BATTLE'),false);}finally{await scene.finish();}
});
