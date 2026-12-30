// 실제 TCP의 peer 주소 물리와 기존 연결 재사용 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';
import {MessageChannel} from 'node:worker_threads';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {LocalTcpTransport} from '../src/network/local-tcp-transport.js';
// CommonJS 모듈인 LAN 소켓 세션과 Root 소켓 장치를 불러온다.
const require=createRequire(import.meta.url),{LanSocketSession}=require('../main/lan-socket-session.js'),{RootSocketDevice}=require('../main/root-socket-device.js');
// Electron main과 Node MessagePort의 전달 형식을 맞춘다.
function mainPort(port){const listeners=new Map();return{on:(name,callback)=>{const wrapped=name==='message'?data=>callback({data}):callback;listeners.set(callback,wrapped);port.on(name,wrapped);},off:(name,callback)=>port.off(name,listeners.get(callback)),start:()=>port.start(),postMessage:value=>port.postMessage(value),close:()=>port.close()};}
// 실제 소켓 상태만 제한 시간까지 조회한다.
async function until(check){for(let i=0;i<3000;i++){if(check())return;await new Promise(resolve=>setTimeout(resolve,1));}throw new Error('메타 주소 실제 TCP 관측 기한 초과');}
// NUL 없는 문자열도 원문처럼 받아들이고 기존 소켓은 주소를 읽기 전에 재사용한다.
test('peer BYTE는 실제 연결과 주소 읽기 전 재사용 순서를 지킨다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client(),{port1,port2}=new MessageChannel(),channel=new LanSocketPort(port2),hostSession=new LanSocketSession(mainPort(port1)),listener=new RootSocketDevice();let tcp,peer;
 try{
  app._gameData.set('lastMultiplayerFort','MetaPeerBytes');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail(),app);scene.poll();acceptPlayerName(app,'Owner');const game=client.gameplayGlobals(),players=client.playerRecords(),hooks={now:()=>client.wallSeconds()>>>0,players:()=>players.records(),delay:client.packetDelays(),execution:client.executionLedger(),executionChannel:'meta',record:()=>{},sent:()=>{},terminate:node=>{node.flags|=0x40;},close:()=>{},release:()=>{}};client.connectionGlobals().closeAll();client.connectionGlobals().closePending();tcp=new LocalTcpTransport(players.records(),game.server(),hooks,channel,client.connectionGlobals());
  await assert.rejects(tcp.connectPeerBytes(null,1,9),TypeError);assert.equal(await listener.listen(0),true);const address=listener.localAddress(),port=address[2]<<8|address[3],bytes=Uint8Array.from(Buffer.from('tcp,127.0.0.1:1,cn','ascii'));assert.equal(await tcp.connectPeerBytes(bytes,port,9),true);await until(()=>{const result=listener.accept();if(result.result===1){peer=result.device;return true;}return false;});await until(()=>{tcp.poll();return tcp.status(9)>0;});assert.equal(await tcp.connectPeerBytes(null,0,9),true);
 }finally{if(tcp)await tcp.dispose();if(peer){peer.close();await peer.waitClosed();}listener.close();await listener.waitClosed();channel.dispose();await hostSession.dispose();await scene.finish();}
});
