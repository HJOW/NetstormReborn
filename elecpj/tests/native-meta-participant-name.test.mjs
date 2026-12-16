// 실제 CS를 사용해 원본 메타 이름표의 버퍼·수신·갱신 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {writeNativeMetaParticipantLabel,receiveNativeMetaParticipantName,refreshNativeMetaPlayers} from '../src/network/native-meta-participant-name.js';

// 이름표는 긴 길드만 줄이며 실패한 작은 버퍼에도 잘린 출력을 남긴다.
test('메타 이름표 길드 축소와 목적지 경계',()=>{
 const record=new Uint8Array(0xd8+80);record.set([66,111,98,0],0x26);const h={translate:x=>x,weight:()=>3};
 writeNativeMetaParticipantLabel(record,'~aABC:',h);assert.match(String.fromCharCode(...record.subarray(0xd8)).split('\0')[0],/^~j~aABC:~wBob\n/u);
 writeNativeMetaParticipantLabel(record,`~a${'T'.repeat(200)}:`,h);assert.match(String.fromCharCode(...record.subarray(0xd8)).split('\0')[0],/^~j~aT+:~wBob\n/u);
 assert.throws(()=>writeNativeMetaParticipantLabel(record.subarray(0,0xd8+20),'',h),/물리 초과/u);assert.equal(record[0xd8+19],0);
});
// 활성 참가자의 갱신만 수행하고 88h는 복사 후 현재 기록 번호를 전달한다.
test('메타 이름 수신과 전체 갱신은 현재 CS와 장치 순서를 사용한다',()=>{
 const challenge=new ClientChallengeGlobals();challenge.prepare(()=>{});try{const row=challenge.participant(2),view=new DataView(row.buffer,row.byteOffset,row.byteLength);view.setUint32(0,2,true);view.setUint32(4,77,true);row[0x64]=1;row.set([66,111,98,0],0x26);const events=[],h={translate:x=>(events.push('translate'),x),weight:()=>(events.push('weight'),3),update:(...x)=>events.push(x),refreshInfo:()=>events.push('refresh')},packet=new Uint8Array(12);new DataView(packet.buffer).setUint32(4,77,true);packet.set([65,66,0],8);
  receiveNativeMetaParticipantName(challenge,packet,h);assert.deepEqual(events,['translate','weight',[2,255],'refresh']);assert.match(String.fromCharCode(...row.subarray(0xd8)).split('\0')[0],/^~j~aAB:~wBob/u);
  events.length=0;refreshNativeMetaPlayers(challenge,h);assert.deepEqual(events,['translate','weight',[2,255],'refresh']);row[0x64]=0;events.length=0;receiveNativeMetaParticipantName(challenge,packet,h);assert.deepEqual(events,[]);new DataView(packet.buffer).setUint32(4,123,true);assert.throws(()=>receiveNativeMetaParticipantName(challenge,packet,h),/포인터 없음/u);
 }finally{challenge.dispose();}
});
