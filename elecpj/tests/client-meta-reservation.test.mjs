// 실제 Client 상태 Poll이 메타 표시와 Gump 예약을 소비하는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {MessageChannel} from 'node:worker_threads';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {NetstormNetworkClient} from '../src/network/netstorm-network-client.js';
// 같은 main MessagePort 수신 외형을 사용한다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js');
// Node 사건을 Electron main의 MessageEvent 형태로 전달한다.
function mainPort(port){const listeners=new Map();return{on:(name,callback)=>{const wrapped=name==='message'?data=>callback({data}):callback;listeners.set(callback,wrapped);port.on(name,wrapped);},off:(name,callback)=>port.off(name,listeners.get(callback)),start:()=>port.start(),postMessage:value=>port.postMessage(value),close:()=>port.close()};}
// 실제 메타 예약은 현재 객체와 레이블에 반영된 뒤에만 지워진다.
test('현재 Client 메타 예약은 장면과 주기 클리핑을 실제 UI에 적용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app}=scene,{port1,port2}=new MessageChannel(),channel=new LanSocketPort(port2),hostSession=new LanSocketSession(mainPort(port1));let previous;
 try{app._gameData.set('lastMultiplayerFort','MetaScheduledScene');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');scene.host.rootServers.load=()=>null;const network=new NetstormNetworkClient(app,scene.host,{openChannel:async()=>channel}),client=network.client(),cs=client.challengeGlobals();cs.prepare(()=>{});previous=app._surfaceStorage.ownerMode.challenge;app._surfaceStorage.ownerMode.challenge=true;client.gameplayGlobals().player.playerKnown=1;client.gameplayGlobals().player.battleOwner=1;const local=client.localStateGlobals(),zones=local.metaZones().records,v=new DataView(zones.buffer,zones.byteOffset,zones.byteLength);v.setUint32(144,1,true);v.setUint32(288,2,true);v.setUint32(292,4,true);v.setUint32(296,17,true);zones[288+0x5c]=90;client.nsInfoGlobals().zone=1;const unused=()=>{},ui={progress:unused,request:unused,processState:unused,tell:unused,recreateHud:unused,battleState:unused,chatReceive:unused},driver=await network.activateState(ui);local.metaRefresh().value=1;assert.equal(await driver.poll(),true);assert.equal(local.metaRefresh().value,0);const sid=v.getUint32(288+0x4c,true);assert.ok(sid);const pool=app._surfaceStorage.pool,raw=pool.physical(sid),rd=new DataView(raw.buffer,raw.byteOffset,raw.byteLength),form=pool.physical(rd.getUint16(6,true)),fd=new DataView(form.buffer,form.byteOffset,form.byteLength),root=app._clientGump,label=root.node(root.createState().entries[fd.getUint32(0x12,true)]);assert.ok(label);assert.equal(label.flags&1,1);cs.projection().camera.height=22;cs.projection().camera.animating=1;local.metaRebuild().value=1;assert.equal(await driver.poll(),true);assert.equal(local.metaRebuild().value,0);assert.equal(label.flags&1,0);network.leaveMetaDisplay();
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;channel.dispose();await hostSession.dispose();await scene.finish();}
});
