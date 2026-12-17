// 실제 전투섬과 Session 지면 효과까지 연결한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {receiveClientMetaBattleAdd} from '../src/network/client-meta-battle-add.js';
import {explodeClientMetaBattleSlot} from '../src/network/client-meta-slot-explosion.js';
// 실제 SHP 좌표에서 실제 Session 공유 게임 난수와 음향을 사용한다.
test('메타 슬롯 폭발은 실제 Session 지면 효과를 실행한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaSlotGround');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;const packet=new Uint8Array(20),view=new DataView(packet.buffer);packet[4]=2;view.setFloat32(12,20,true);view.setFloat32(16,30,true);receiveClientMetaBattleAdd(app,client,packet);const player=app._clientSoundPlayer,oldSound=player.playNameAt,calls=[],before=app._clientRandom.game.state;player.playNameAt=(...args)=>calls.push(args);try{explodeClientMetaBattleSlot(app,client,2,0);assert.notEqual(app._clientRandom.game.state,before);assert.equal(calls.length,1);assert.equal(calls[0][2],'explodeSlot.wav');}finally{player.playNameAt=oldSound;}}finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
