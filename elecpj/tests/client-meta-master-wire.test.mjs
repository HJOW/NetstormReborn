// 실제 로컬 TCP11에서 메타 master 통지 프레임을 관측한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {MessageChannel} from 'node:worker_threads';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {MetaConnectionRuntime} from '../src/network/meta-connection-runtime.js';
// CommonJS 모듈인 LAN 소켓 세션과 Root 소켓 장치를 불러온다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// MessagePort 전달 형식만 Electron main과 맞춘다.
function mainPort(port){const listeners=new Map();return{on:(name,callback)=>{const wrapped=name==='message'?data=>callback({data}):callback;listeners.set(callback,wrapped);port.on(name,wrapped);},off:(name,callback)=>port.off(name,listeners.get(callback)),start:()=>port.start(),postMessage:value=>port.postMessage(value),close:()=>port.close()};}
// 실제 소켓 준비와 수신을 제한 시간 안에서 기다린다.
async function until(check){for(let i=0;i<3000;i++){if(check())return;await new Promise(resolve=>setTimeout(resolve,1));}throw new Error('메타 master 실제 TCP 관측 기한 초과');}
// 실제 loopback TCP11의 프레임을 대조하며 게임 창은 열지 않는다.
test('master 통지는 실제 TCP11에 현재 subscriber와 flags를 보낸다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),{port1,port2}=new MessageChannel(),channel=new LanSocketPort(port2),hostSession=new LanSocketSession(mainPort(port1)),listener=new RootSocketDevice();let runtime,peer;
 try{
  app._gameData.set('lastMultiplayerFort','MetaMasterWire');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const game=client.gameplayGlobals(),cs=client.challengeGlobals();cs.prepare(()=>{});game.player.battleOwner=2;game.subscribers().mySubscriber().value=456;const p=cs.participant(2),d=new DataView(p.buffer,p.byteOffset,p.byteLength);d.setUint32(0x64,0x12340001,true);
  assert.equal(await listener.listen(0),true);const address=listener.localAddress(),port=address[2]<<8|address[3],unused=()=>{},ui={progress:unused,request:unused,processState:unused,tell:unused,refreshInfo:unused,recreateHud:unused,battleState:unused,chatReceive:unused,options:game.battleOptionsOwner()};runtime=new MetaConnectionRuntime(client,channel,scene.host,ui);assert.equal(await runtime.connect('127.0.0.1',port,1),true);await until(()=>{const result=listener.accept();if(result.result===1){peer=result.device;return true;}return false;});await until(()=>{runtime.pump();return runtime.sharedNetwork().tcp.status(11)>0;});runtime.notifyMetaMaster();const bytes=[],buffer=new Uint8Array(512);await until(()=>{runtime.pump();const n=peer.receive(buffer);if(n>0)bytes.push(...buffer.subarray(0,n));return bytes.length>=16;});assert.deepEqual(bytes.slice(-16),[255,4,16,0,1,0x1f,12,0,0xc8,1,0,0,1,0x20,0x34,0x12]);assert.equal(d.getUint32(0x64,true),0x12342001);
 }finally{if(runtime)await runtime.dispose();if(peer){peer.close();await peer.waitClosed();}listener.close();await listener.waitClosed();channel.dispose();await hostSession.dispose();await scene.finish();}
});
