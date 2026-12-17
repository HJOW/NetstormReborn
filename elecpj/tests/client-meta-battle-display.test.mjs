// 실제 Client의 전투 기록·Pool·카메라를 메타 전투 표시에 연결한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';

// 실제 생성 객체의 종류·배율을 갱신하고 Client 교체 뒤 접근을 거부한다.
test('메타 전투 표시는 현재 Client의 실제 CS와 Pool을 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();
 try{
  app._gameData.set('lastMultiplayerFort','MetaBattleDisplay');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals(),surface=app._surfaceStorage;cs.prepare(()=>{});const record=cs.battle(2),data=new DataView(record.buffer,record.byteOffset,record.byteLength),object=surface.createAsset(cs.battleType,2),raw=surface.pool.physical(object);record[0]=1;data.setUint32(0x20,object,true);data.setFloat32(0x10,32.5,true);data.setFloat32(0x14,40.25,true);
  client.updateMetaBattle(2);assert.equal(raw[12]|raw[13]<<8,2);assert.equal(raw[0x23],10);assert.notEqual(new DataView(raw.buffer,raw.byteOffset,raw.byteLength).getUint32(0x1a,true),0);
 }finally{await scene.finish();}
 assert.throws(()=>client.updateMetaBattle(2),/반납/u);
});
