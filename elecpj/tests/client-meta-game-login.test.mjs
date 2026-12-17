// 실제 Client의 없는 master 진단과 선행 효과를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {sendClientMetaGameLogin} from '../src/network/client-meta-game-login.js';

// 진단 복귀 뒤에도 저장된 master=-1은 다른 참가자로 바꾸지 않고 실제 범위 오류다.
test('master 미발견은 진단 뒤 송신 전 실제 범위 오류를 유지한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 try{app._gameData.set('lastMultiplayerFort','MetaMasterMissing');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});client.gameplayGlobals().player.battleOwner=2;const surface=client.surfaceStorage(),original=surface.assertDisplay;let diagnostics=0;surface.assertDisplay=(expression,file,line)=>{diagnostics++;assert.equal(expression,'master >= 0');assert.equal(file,'.\\State.cpp');assert.equal(line,0x6f7);};try{assert.throws(()=>sendClientMetaGameLogin(client,()=>assert.fail('범위 오류 전에 송신')),RangeError);assert.equal(diagnostics,1);}finally{surface.assertDisplay=original;}}finally{await scene.finish();}
});
