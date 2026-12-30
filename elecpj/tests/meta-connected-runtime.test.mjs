// 실제 Client·현재 CS와 loopback TCP에서 State33 인계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {MessageChannel} from 'node:worker_threads';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {MetaConnectionRuntime} from '../src/network/meta-connection-runtime.js';
import {NetstormNetworkState} from '../src/network/netstorm-network-state.js';
// CommonJS 모듈인 LAN 소켓 세션과 Root 소켓 장치를 불러온다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// Node MessagePort의 event 형식을 Electron과 맞춘다.
function mainPort(port){const listeners=new Map();return{on:(name,callback)=>{const wrapped=name==='message'?data=>callback({data}):callback;listeners.set(callback,wrapped);port.on(name,wrapped);},off:(name,callback)=>port.off(name,listeners.get(callback)),start:()=>port.start(),postMessage:value=>port.postMessage(value),close:()=>port.close()};}
// 실제 로컬 소켓 준비·수신만 기다린다.
async function until(check){for(let i=0;i<3000;i++){if(check())return;await new Promise(resolve=>setTimeout(resolve,1));}throw new Error('메타 State33 실제 TCP 관측 기한 초과');}
// 실제 master 주소를 선택해 연결하고 준비 뒤 7ch 패킷을 보낸다.
test('State33은 실제 현재 CS의 master에 접속하고 TCP9 로그인을 보낸다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),{port1,port2}=new MessageChannel(),channel=new LanSocketPort(port2),hostSession=new LanSocketSession(mainPort(port1)),listener=new RootSocketDevice();let runtime,peer;
 try{
  app._gameData.set('lastMultiplayerFort','MetaState33');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const game=client.gameplayGlobals(),local=client.localStateGlobals(),cs=client.challengeGlobals();cs.prepare(()=>{});game.player.playerKnown=1;game.player.battleOwner=2;game.subscribers().mySubscriber().value=456;const own=cs.participant(2),master=cs.participant(3),battle=cs.battle(1),put=(data,at,value)=>new DataView(data.buffer,data.byteOffset,data.byteLength).setUint32(at,value,true);put(own,0xa4,1);put(own,0xa8,5);put(battle,0x38,3);master[0x64]=4;put(master,4,999);put(master,0xa8,7);master.set(Buffer.from('127.0.0.1\0','ascii'),0x1a0);assert.equal(await listener.listen(0),true);const address=listener.localAddress(),port=address[2]<<8|address[3];game.gameServerPort().value=port;local.state().current[0]=33;const unused=()=>{},ui={progress:unused,request:unused,processState:unused,tell:unused,refreshInfo:unused,recreateHud:unused,battleState:unused,chatReceive:unused,options:game.battleOptionsOwner()};runtime=new MetaConnectionRuntime(client,channel,scene.host,ui);
  // challenge 서버의 실제 open 관문은 기존 TCP11에서 확인하므로 별도 loopback 연결을 연다.
  const root=new RootSocketDevice();assert.equal(await root.listen(0),true);const rootAddr=root.localAddress(),rootPort=rootAddr[2]<<8|rootAddr[3];try{assert.equal(await runtime.connect('127.0.0.1',rootPort,1),true);let rootPeer;await until(()=>{const result=root.accept();if(result.result===1){rootPeer=result.device;return true;}return false;});try{await until(()=>{runtime.pump();return runtime.sharedNetwork().tcp.status(11)>0;});assert.equal(await runtime.runConnectedState(33),'Commit');await until(()=>{const result=listener.accept();if(result.result===1){peer=result.device;return true;}return false;});await until(()=>{runtime.pump();return runtime.sharedNetwork().tcp.status(9)>0;});assert.equal(await runtime.runConnectedState(33),'Commit');const bytes=[],buffer=new Uint8Array(512);await until(()=>{runtime.pump();const n=peer.receive(buffer);if(n>0)bytes.push(...buffer.subarray(0,n));return bytes.length>=32;});assert.deepEqual(bytes.slice(-32),[255,4,32,0,1,0x7c,28,0,0,0,0,0,0xe7,3,0,0,2,0,0,0,0xc8,1,0,0,1,0,0,0,5,0,0,0]);assert.equal(local.connectionNotified().value,1);assert.equal(local.state().next[0],33);}finally{rootPeer?.close();if(rootPeer)await rootPeer.waitClosed();}}finally{root.close();await root.waitClosed();}
 }finally{if(runtime)await runtime.dispose();if(peer){peer.close();await peer.waitClosed();}listener.close();await listener.waitClosed();channel.dispose();await hostSession.dispose();await scene.finish();}
});

// State29의 UI 경계는 시험 장치이며 listener는 실제 OS 장치다.
test('State29는 실제 listener 준비 뒤에만 다음33을 예약한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),{port1,port2}=new MessageChannel(),channel=new LanSocketPort(port2),hostSession=new LanSocketSession(mainPort(port1));let runtime;
 try{
  app._gameData.set('lastMultiplayerFort','MetaState29');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const game=client.gameplayGlobals(),local=client.localStateGlobals(),cs=client.challengeGlobals();cs.prepare(()=>{});const reserve=new RootSocketDevice();assert.equal(await reserve.listen(0),true);const addr=reserve.localAddress(),port=addr[2]<<8|addr[3];reserve.close();await reserve.waitClosed();game.gameServerPort().value=port;local.state().current[0]=29;const events=[],unused=()=>{},ui={progress:unused,request:unused,processState:unused,tell:unused,refreshInfo:unused,recreateHud:unused,battleState:unused,chatReceive:unused,options:game.battleOptionsOwner(),metaCloseProgress:()=>events.push('close'),metaDisplay:()=>events.push('display')};runtime=new MetaConnectionRuntime(client,channel,scene.host,ui);const driver=new NetstormNetworkState(client,runtime,()=>{},ui),pending=driver.run();assert.equal(local.state().next[0],0);await pending;assert.equal(local.state().phase[0],29);assert.deepEqual(events,['close','display']);assert.equal(runtime.sharedNetwork().tcp.isListening(),true);assert.equal(local.metadataMode().value,1);assert.equal(local.metaConnected().value,1);assert.equal(local.state().next[0],33);
 }finally{if(runtime)await runtime.dispose();channel.dispose();await hostSession.dispose();await scene.finish();}
});
