// 실제 Client의 장기 CS·Renderer와 26h 고정 수신을 창 없이 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene} from './netstorm-multiplayer-connect-support.mjs';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';
import {installClientMetaGeometryReceiver} from '../src/network/client-meta-geometry.js';

// World·현재 CS 할당 없이도 같은 Client 카메라와 장기 배치 전역을 갱신한다.
test('26h 고정 수신은 현재 화면과 Client 배치·카메라를 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),unused=()=>{throw new Error('선택하지 않은 네트워크 장치');},dispatch=new SocketPacketDispatch({now:unused,record:unused,terminate:unused,close:unused,release:unused});
 try{
  const challenge=client.challengeGlobals(),camera=client.gameplayGlobals().camera(),packet=new Uint8Array(27),view=new DataView(packet.buffer);camera.rendererView().initialize();assert.equal(challenge.current,0);assert.equal(app._campaignWorld,null);
  packet[0]=1;packet[1]=0x26;packet[4]=2;packet[6]=16;packet[7]=80;packet[8]=60;[1.25,-2.5,3.75,4.5].forEach((value,index)=>view.setFloat32(11+index*4,value,true));
  installClientMetaGeometryReceiver(client,dispatch);const receiver=dispatch.snapshotReceiver(0x26),registration=dispatch.registration(0x26);assert.equal(receiver.nativeEntry,0x004b45a0);assert.equal(registration.version,1);assert.equal(registration.length,0xffff);assert.equal(typeof registration.packetObserver,'function');registration.packetObserver(packet,true);assert.equal(view.getUint16(2,true),27);
  receiver.invoke(999,null,packet);assert.equal(challenge.geometryMode,1);assert.deepEqual([...challenge.geometry().origin],[1.25,-2.5]);assert.deepEqual([...challenge.geometry().radii],[3.75,4.5]);assert.deepEqual([...camera.target().limits],[0,46]);
  app._layout.logicalWidth=1024;app._layout.logicalHeight=768;packet[6]=12;view.setFloat32(19,6.5,true);receiver.invoke(0,null,packet);assert.deepEqual([...challenge.geometry().radii],[6.5,4.5]);assert.deepEqual([...camera.target().limits],[256,-1]);
 }finally{await scene.finish();}
});
