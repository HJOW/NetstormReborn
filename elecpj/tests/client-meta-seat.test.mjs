// 실제 Client의 카메라·프레임·SHP 포구에서 메타 좌석을 구한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene,acceptPlayerName} from './netstorm-multiplayer-connect-support.mjs';
import {nativeMetaSeatPosition} from '../src/network/native-meta-seat.js';

// 같은 Client 자산의 실제 포구를 쓰고 수명 종료 뒤 이전 저장소를 사용하지 않는다.
test('메타 좌석은 현재 Client의 SHP 포구와 Renderer를 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app,network}=scene,client=network.client();let participant;
 try{
  app._gameData.set('lastMultiplayerFort','MetaSeat');app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('입력 장치 누락'),app);scene.poll();acceptPlayerName(app,'Owner');
  const cs=client.challengeGlobals();cs.prepare(()=>{});participant=cs.participant(2);const battle=cs.battle(3),p=new DataView(participant.buffer,participant.byteOffset,participant.byteLength),b=new DataView(battle.buffer,battle.byteOffset,battle.byteLength);p.setInt32(0xc4,41,true);p.setInt32(0xc8,25,true);b.setFloat32(0x10,32.5,true);b.setFloat32(0x14,-40.25,true);
  const storage=app._surfaceStorage,type=cs.battleType,frame=storage.frames[type].run('C').first,camera=client.gameplayGlobals().camera().rendererView(),order=[4,0,6,2,7,3,5,1];
  for(let seat=0;seat<8;seat++){ // 실제 SHP 헤더와 선택된 프레임을 독립 조회해 비교한다.
   const header=storage.shapes[type].frames[frame+order[seat]];assert.ok(header);const expected=nativeMetaSeatPosition(cs,participant,3,seat,camera,{firstFrame:()=>frame,muzzle:()=>[header.muzzleX,header.muzzleY]});assert.deepEqual(client.metaSeatPosition(participant,3,seat),expected);
  }
 }finally{await scene.finish();}
 assert.throws(()=>client.metaSeatPosition(participant,3,0),/반납/u);
});
