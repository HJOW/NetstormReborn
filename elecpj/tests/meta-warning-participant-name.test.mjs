// 메타 경고가 실제 Client의 참가자 이름 물리와 진단을 빌리는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {multiplayerFortScene} from './netstorm-multiplayer-connect-support.mjs';
import {metaWarningParticipantName} from '../src/network/meta-warning-participant-name.js';

// 활성·비활성과 Client 교체 뒤 조회를 각각 확인한다.
test('메타 경고는 현재 CS의 같은 이름과 활성 관문을 사용한다',async t=>{
 const scene=multiplayerFortScene(t,{nativeClientDevices:true}),{app}=scene,challenge=app._clientChallenge;
 try{
  challenge.prepare(()=>{});const record=challenge.participant(2);record.set([80,101,101,114,0],0x26);assert.deepEqual([...metaWarningParticipantName(2,app)],[0]);
  record[0x64]=1;const view=metaWarningParticipantName(2,app);assert.equal(view.buffer,record.buffer);assert.equal(view.byteOffset,record.byteOffset+0x26);assert.equal(Buffer.from(view).toString('latin1').split('\0')[0],'Peer');record[0x26]=88;assert.equal(view[0],88);
  let called=0;const old=app._surfaceStorage.assertDisplay;app._surfaceStorage.assertDisplay=(expression,_file,line)=>{called++;assert.equal(expression,'pId > 0 && pId < CL_NUM_CHAL_PLAYERS');assert.equal(line,0x48c);};try{assert.throws(()=>metaWarningParticipantName(40,app),RangeError);assert.equal(called,1);}finally{app._surfaceStorage.assertDisplay=old;}
 }finally{await scene.finish();}
 assert.throws(()=>metaWarningParticipantName(2,app),/반납/u);
});

// Electron 경고 확장이 호출한 앱의 현재 CS와 실제 이름 뷰를 선택한다.

// 서로 다른 앱의 같은 참가자 번호가 섞이지 않고 실제 기록을 빌린다.
test('메타 경고 이름은 호출한 Client의 현재 CS에서 읽는다',async t=>{
 const first=multiplayerFortScene(t,{nativeClientDevices:true}),second=multiplayerFortScene(t,{nativeClientDevices:true});
 try{
  const a=first.app._clientChallenge,b=second.app._clientChallenge;a.prepare(()=>{});b.prepare(()=>{});const left=a.participant(2),right=b.participant(2);left.set([65,108,112,104,97,0],0x26);right.set([66,101,116,97,0],0x26);left[0x64]=right[0x64]=1;
  const leftContext=first.app._campaignWarningDevices(null).context,rightContext=second.app._campaignWarningDevices(null).context,leftName=leftContext.challengePlayerText(2),rightName=rightContext.challengePlayerText(2);assert.equal(Buffer.from(leftName).toString('latin1').split('\0')[0],'Alpha');assert.equal(Buffer.from(rightName).toString('latin1').split('\0')[0],'Beta');left[0x26]=88;assert.equal(leftName[0],88);assert.equal(rightName[0],66);assert.doesNotThrow(()=>leftContext.challengePlayerName(2));right[0x64]=0;assert.deepEqual([...rightContext.challengePlayerText(2)],[0]);
 }finally{await first.finish();await second.finish();}
});
