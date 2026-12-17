// 실제 Client·Fort World의 메타 참가자 생성 장치와 수명을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {ClientMetaParticipantGumps} from '../src/editor/client-meta-participant-gumps.js';

// 원격 참가자 한 명을 실제 Pool·Gump·지형·Host에 생성하고 반환한다.
test('메타 참가자 생성은 실제 현재 Client의 화면과 지형을 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let gumps;
 try{
  app._gameData.set('lastMultiplayerFort','MetaCreate');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const root=app._clientGump,record=cs.participant(2),packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=1;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([82,101,109,111,116,101,0],0x35);
  gumps=new ClientMetaParticipantGumps(root,app._campaignProduction.ui);client.constructMetaParticipant(gumps,record,packet,()=>assert.fail('원격 참가자는 감시하지 않음'));
  const bytes=new DataView(record.buffer,record.byteOffset,record.byteLength),object=bytes.getUint32(0xb8,true),label=bytes.getUint32(0xd4,true),node=gumps.node(label);
  assert.ok(bytes.getUint32(0xc0,true));assert.equal(app._surfaceStorage.pool.physical(object)[10],cs.participantType);assert.equal(node.object,object);assert.equal(node.serial,bytes.getUint32(0xd0,true));assert.ok(node.parent);
  // 실제 표시 dispatch가 같은 Form의 등록 Gump에 가상 다시 그리기를 요청한다.
  let redraws=0;root.bindRedraw(label,(token,erase)=>{redraws+=1;return root.redrawBase(token,erase);});app._surfaceStorage.display.update(app._surfaceStorage.pool.physical(object));assert.equal(redraws,1);
  // 일반 Sprite의 가상 표에는 다른 버퍼를 실제 Pool 슬롯으로 가장하지 않는다.
  const copy=app._surfaceStorage.pool.physical(object).slice();new DataView(copy.buffer).setUint32(0,0x50cc08,true);assert.throws(()=>app._surfaceStorage.display.update(copy),/실제 Pool 슬롯/u);
  gumps.dispose();assert.equal(root.node(label),null);
 }finally{gumps?.dispose();await scene.finish();}
});

// 자기 참가자에는 실제 안내를 갱신하고 현재 Client 입장 감시를 호출한다.
test('자기 메타 참가자 생성은 현재 안내와 입장 감시를 실행한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let gumps;
 try{
  app._gameData.set('lastMultiplayerFort','MetaSelf');app._gameData.set('noShowChalIntro',1);app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});const record=cs.participant(2),packet=new Uint8Array(70),view=new DataView(packet.buffer);packet[4]=2;view.setUint32(5,456,true);packet.set([0,1,0,37,0,0],0x13);packet[0x23]=1;view.setFloat32(0x27,90,true);view.setFloat32(0x2b,125,true);packet.set([79,119,110,101,114,0],0x35);client.gameplayGlobals().subscribers().mySubscriber().value=456;
  let focused=0;client.localStateGlobals().monitorTime().alert=1;app._root.ownerDocument.hasFocus=()=>false;app._root.ownerDocument.defaultView.focus=()=>{focused++;};
  gumps=new ClientMetaParticipantGumps(app._clientGump,app._campaignProduction.ui);client.constructMetaParticipant(gumps,record,packet);
  assert.equal(focused,1);assert.equal(client.gameplayGlobals().gameAux().subscriberMarker,1);assert.ok(new DataView(record.buffer,record.byteOffset,record.byteLength).getUint32(0xb8,true));
 }finally{gumps?.dispose();await scene.finish();}
});
