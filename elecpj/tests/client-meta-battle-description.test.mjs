// 실제 Client의 현재 전투 섬과 가상 표시로 71h 본문을 처리한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {receiveClientMetaBattleAdd} from '../src/network/client-meta-battle-add.js';
import {installClientMetaBattleDescriptionReceiver} from '../src/network/client-meta-battle-description.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';
// 현재 전투의 실제 설명과 Sprite를 같은 한 번의 호출로 갱신한다.
test('전투 설명은 실제 Client 전투 객체와 표시를 갱신한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaDescription');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;const add=new Uint8Array(20),av=new DataView(add.buffer);add[4]=2;av.setFloat32(12,20,true);av.setFloat32(16,30,true);receiveClientMetaBattleAdd(app,client,add);const packet=new Uint8Array(20);packet[4]=2;packet[9]=10;packet.set([84,101,115,116,10,78,97,109,101,0],10);const unused=()=>assert.fail('선택하지 않은 소켓 효과'),table=new SocketPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused});installClientMetaBattleDescriptionReceiver(client,table);const receiver=table.snapshotReceiver(0x71);assert.equal(receiver.nativeEntry,0x004b49c0);assert.equal(table.registration(0x71).length,0xffff);const before=cs.battle(2).slice(),prior=cs.current;cs.current=0;receiver.invoke(1,null,packet);cs.current=prior;assert.deepEqual(cs.battle(2),before);receiver.invoke(1,null,packet);const battle=cs.battle(2);assert.equal(Buffer.from(battle.subarray(0xf9,0xf9+10)).toString('latin1'),'Test Name\0');
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
});
