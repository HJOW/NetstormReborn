// 실제 로컬 TCP11에서 현재 참가자의 1eh 항해 패킷을 관측한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {MessageChannel} from 'node:worker_threads';
import {setTimeout} from 'node:timers';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';
import {receiveClientMetaParticipantAdd} from '../src/network/client-meta-participant-add.js';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {MetaConnectionRuntime} from '../src/network/meta-connection-runtime.js';
import {dispatchClientMetaCommand} from '../src/network/client-meta-command.js';
// CommonJS 모듈인 LAN 소켓 세션과 Root 소켓 장치를 불러온다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// MessagePort event 형식만 Electron main과 맞춘다.
function mainPort(port){const listeners=new Map();return{on:(name,callback)=>{const wrapped=name==='message'?data=>callback({data}):callback;listeners.set(callback,wrapped);port.on(name,wrapped);},off:(name,callback)=>port.off(name,listeners.get(callback)),start:()=>port.start(),postMessage:value=>port.postMessage(value),close:()=>port.close()};}
// 실제 소켓 준비·수신만 제한 시간 안에서 기다린다.
async function until(check){for(let i=0;i<3000;i++){if(check())return;await new Promise(resolve=>setTimeout(resolve,1));}throw new Error('메타 항해 실제 TCP 관측 기한 초과');}
// 현재 CS와 실제 TCP에서 좌표 패킷과 Rig 목표를 함께 검사한다.
test('메타 항해 명령은 실제 TCP11에 좌표를 보내고 같은 Rig를 움직인다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),{port1,port2}=new MessageChannel(),channel=new LanSocketPort(port2),hostSession=new LanSocketSession(mainPort(port1)),listener=new RootSocketDevice();let runtime,peer,previous;
 try{
  app._gameData.set('lastMultiplayerFort','MetaSailWire');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const game=client.gameplayGlobals(),cs=client.challengeGlobals(),surface=app._surfaceStorage;cs.prepare(()=>{});previous=surface.ownerMode.challenge;surface.ownerMode.challenge=true;game.player.playerKnown=1;game.player.battleOwner=2;const add=new Uint8Array(70),view=new DataView(add.buffer);add[4]=2;view.setUint32(5,456,true);add.set([0,1,0,37,0,0],0x13);add[0x23]=0x41;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);add.set([80,101,101,114,0],0x35);receiveClientMetaParticipantAdd(app,client,add,()=>new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui));game.subscribers().mySubscriber().value=456;
  assert.equal(await listener.listen(0),true);const address=listener.localAddress(),port=address[2]<<8|address[3],unused=()=>{},ui={progress:unused,request:unused,processState:unused,tell:unused,refreshInfo:unused,recreateHud:unused,battleState:unused,chatReceive:unused,options:game.battleOptionsOwner()};runtime=new MetaConnectionRuntime(client,channel,scene.host,ui);assert.equal(await runtime.connect('127.0.0.1',port,1),true);await until(()=>{const result=listener.accept();if(result.result===1){peer=result.device;return true;}return false;});await until(()=>{runtime.pump();return runtime.sharedNetwork().tcp.status(11)>0;});assert.equal(dispatchClientMetaCommand(app,client,{code:0x0200006c,x:0,y:0x00030004}),true);const bytes=[],buffer=new Uint8Array(512);await until(()=>{runtime.pump();const n=peer.receive(buffer);if(n>0)bytes.push(...buffer.subarray(0,n));return bytes.length>=18;});assert.deepEqual(bytes.slice(-18),[255,4,18,0,1,0x1e,14,0,0,0,0x40,0x40,0,0,0x80,0x40,0,0]);const p=cs.participant(2),d=new DataView(p.buffer,p.byteOffset,p.byteLength);assert.equal(d.getFloat32(0x9c,true),3);assert.equal(d.getFloat32(0xa0,true),4);
 }finally{if(previous!==undefined)app._surfaceStorage.ownerMode.challenge=previous;if(runtime)await runtime.dispose();if(peer){peer.close();await peer.waitClosed();}listener.close();await listener.waitClosed();channel.dispose();await hostSession.dispose();await scene.finish();}
});
