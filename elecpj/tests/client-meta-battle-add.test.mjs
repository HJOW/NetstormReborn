// 실제 Client·World에서 23h 전투섬 생성과 Rig를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {receiveClientMetaBattleAdd,installClientMetaBattleAddReceiver} from '../src/network/client-meta-battle-add.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';

// 같은 CS 기록과 Pool 객체를 만들고 신규 전투의 Rig 목표를 설정한다.
test('23h는 현재 Client의 전투섬 객체와 Rig를 만든다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let previous;
 try{receiveClientMetaBattleAdd(app,client,null);app._gameData.set('lastMultiplayerFort','MetaBattleAdd');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const cs=client.challengeGlobals();cs.prepare(()=>{});const surface=app._surfaceStorage;previous=surface.ownerMode.challenge;surface.ownerMode.challenge=true;const packet=new Uint8Array(20),view=new DataView(packet.buffer);packet[4]=2;view.setFloat32(12,20,true);view.setFloat32(16,30,true);const unused=()=>assert.fail(),table=new SocketPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused});installClientMetaBattleAddReceiver(client,table);const receiver=table.snapshotReceiver(0x23);assert.equal(receiver.nativeEntry,0x004b4640);assert.equal(table.registration(0x23).length,20);receiver.invoke(1,null,packet);const battle=cs.battle(2),d=new DataView(battle.buffer,battle.byteOffset,battle.byteLength),object=d.getUint32(0x20,true),raw=surface.pool.physical(object);assert.equal(battle[0]&1,1);assert.ok(object);assert.equal(raw[10],cs.battleType);assert.equal(raw[12]|raw[13]<<8,2);const rig=client.acquireMetaIslandRig(object,12,0),fields=rig.fields(),state=new DataView(fields.buffer,fields.byteOffset,fields.byteLength);assert.equal(state.getUint32(0x70,true),10);assert.equal(state.getUint32(0x74,true)&1,0);}finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;await scene.finish();}
 assert.throws(()=>receiveClientMetaBattleAdd(app,client,null),/반납/u);
});
