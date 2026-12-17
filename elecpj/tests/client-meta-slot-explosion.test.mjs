// 실제 전투섬과 현재 카메라·SHP로 지면 및 음향을 요청한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {receiveClientMetaBattleAdd} from '../src/network/client-meta-battle-add.js';
import {explodeClientMetaBattleSlot} from '../src/network/client-meta-slot-explosion.js';
// 지면 효과 경계만 관찰하며 좌석 좌표는 실제 객체에서 계산한다.
test('메타 슬롯은 실제 SHP 좌표로 현재 Session과 음향을 호출한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaSlot');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;const packet=new Uint8Array(20),view=new DataView(packet.buffer);packet[4]=2;view.setFloat32(12,20,true);view.setFloat32(16,30,true);receiveClientMetaBattleAdd(app,client,packet);const session=client.gameplayGlobals().requireSession(),calls=[],oldGround=session.groundImpact,player=app._clientSoundPlayer,oldSound=player.playNameAt;session.groundImpact=(x,y)=>calls.push(['ground',x,y]);player.playNameAt=(x,y,name,flag)=>calls.push(['sound',x,y,name,flag]);try{explodeClientMetaBattleSlot(app,client,2,0);assert.equal(calls.length,2);assert.equal(calls[0][0],'ground');assert.deepEqual(calls[1],['sound',calls[0][1],calls[0][2],'explodeSlot.wav',0]);assert.ok(Number.isFinite(calls[0][1]));assert.ok(Number.isFinite(calls[0][2]));}finally{if(oldGround)session.groundImpact=oldGround;else delete session.groundImpact;player.playNameAt=oldSound;}}finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
