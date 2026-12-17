// 실제 Client의 생성된 전투섬을 24h로 이탈시킨다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {receiveClientMetaBattleAdd} from '../src/network/client-meta-battle-add.js';
import {receiveClientMetaBattleRemove,installClientMetaBattleRemoveReceiver} from '../src/network/client-meta-battle-remove.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';

// 실제 기존 Rig에 위쪽 이동·지연·삭제를 예약하고 같은 전투 기록을 초기화한다.
test('24h는 실제 전투섬의 Rig 이탈과 CS 정리를 수행한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{receiveClientMetaBattleRemove(client,null);app._gameData.set('lastMultiplayerFort','MetaBattleRemove');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const surface=app._surfaceStorage;previous=surface.ownerMode.challenge;surface.ownerMode.challenge=true;const packet=new Uint8Array(20),view=new DataView(packet.buffer);packet[4]=2;view.setFloat32(12,20,true);view.setFloat32(16,30,true);receiveClientMetaBattleAdd(app,client,packet);const battle=cs.battle(2),d=new DataView(battle.buffer,battle.byteOffset,battle.byteLength),object=d.getUint32(0x20,true),rig=client.acquireMetaIslandRig(object,0,1);const unused=()=>assert.fail(),table=new SocketPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused});installClientMetaBattleRemoveReceiver(client,table);const receiver=table.snapshotReceiver(0x24);assert.equal(receiver.nativeEntry,0x004b4600);assert.equal(table.registration(0x24).length,5);receiver.invoke(1,null,Uint8Array.of(1,0x24,5,0,2));assert.equal(battle[0],0);assert.equal(d.getUint32(0x18,true),0xffffffff);assert.equal(d.getUint32(0x1c,true),0x100);const fields=rig.fields(),state=new DataView(fields.buffer,fields.byteOffset,fields.byteLength);assert.equal(state.getUint32(0x70,true),30);assert.equal(state.getUint32(0x74,true)&1,1);}finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
 assert.throws(()=>receiveClientMetaBattleRemove(client,null),/반납/u);
});
