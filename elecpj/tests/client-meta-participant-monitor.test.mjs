// 실제 Client 설정과 Chat manager에서 메타 입장 감시를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';

// 현재 이름과 설정을 읽어 실제 Chat 제출 경로와 임시 서식 복원을 확인한다.
test('메타 입장 감시는 현재 Client의 이름·설정·Chat manager를 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 let world;
 try{
  app._gameData.set('lastMultiplayerFort','MetaMonitor');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  app._gameData.set('monitorMessage','hello');app._gameData.set('monitorFormat','%s');
  const state=client.localStateGlobals().monitorTime(),sent=[],submitted=[];state.monitor=1;state.alert=0;
  world=app._campaignWorld;app._campaignWorld={session:()=>({sendMutableLocalPacket:(target,bytes)=>sent.push({target,bytes:bytes.slice()})})};
  const chatDevices=app._campaignChatDevices.bind(app);app._campaignChatDevices=(...args)=>{const devices=chatDevices(...args),send=devices.sendChat;return {...devices,sendChat:(token,bytes)=>{submitted.push(bytes.slice());return send(token,bytes);}};};
  app._ensureClientChatInitialized();const manager=client.chatManagerGlobals(),token=manager.current().value,before=manager.bytes(token).slice(20,80);
  client.monitorMetaParticipant(Uint8Array.from([111,87,110,101,114,0]));
  assert.equal(sent.length,1);assert.ok(Buffer.from(submitted[0]).includes(Buffer.from('EVERYONE: hello\n')));assert.ok(Buffer.from(sent[0].bytes).includes(Buffer.from('hello')));assert.deepEqual(manager.bytes(token).slice(20,80),before);
  client.monitorMetaParticipant(Uint8Array.from([80,101,101,114,0]));
  assert.equal(submitted.length,2);assert.ok(Buffer.from(submitted[1]).includes(Buffer.from('Peer: hello\n')));assert.deepEqual(manager.bytes(token).slice(20,80),before);
  state.monitor=0;let focused=0;state.alert=1;app._root.ownerDocument.hasFocus=()=>false;app._root.ownerDocument.defaultView.focus=()=>{focused++;};
  client.monitorMetaParticipant(Uint8Array.of(0));assert.equal(focused,1);assert.equal(submitted.length,2);
 }finally{if(world)app._campaignWorld=world;await scene.finish();}
 assert.throws(()=>client.monitorMetaParticipant(Uint8Array.of(0)),/반납/u);
});
