// 실제 Session의 지면 효과가 같은 난수·Runtime을 사용하는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
// 실제 Fort Session을 pin하고 원래 지면 효과를 호출한다.
test('현재 Session 지면 효과는 실제 공유 난수를 소비한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 try{app._gameData.set('lastMultiplayerFort','GroundImpact');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const game=client.gameplayGlobals(),session=game.requireSession(),pin=game.pinCurrentRuntime(session),before=app._clientRandom.game.state;try{session.groundImpact(4,4);assert.notEqual(app._clientRandom.game.state,before);}finally{pin.release();}}finally{await scene.finish();}
});
