// 실제 Client의 master 플래그와 현재 연결표를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {notifyClientMetaMaster} from '../src/network/client-meta-master-notify.js';

// 실제 TCP11이 없어도 참가자 비트는 원문처럼 먼저 기록한다.
test('master 통지는 실제 현재 참가자에 먼저 플래그를 기록한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 try{app._gameData.set('lastMultiplayerFort','MetaMasterNotify');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const player=client.gameplayGlobals().player;player.battleOwner=2;const p=cs.participant(2),d=new DataView(p.buffer,p.byteOffset,p.byteLength);d.setUint32(0x64,0x12340001,true);assert.equal(client.connectionGlobals().cleanup().transceivers[11],0);notifyClientMetaMaster(client);assert.equal(d.getUint32(0x64,true),0x12342001);}finally{await scene.finish();}
 assert.throws(()=>notifyClientMetaMaster(client),/반납/u);
});
