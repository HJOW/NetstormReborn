// 실제 CPP 20h 관측과 현재 Client 등록 장치를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {observeNativeMetaParticipantAdd,installClientMetaParticipantObserver} from '../src/network/client-meta-participant-observer.js';

// 각 입력의 실패·진단·전체 패킷을 독립 CPP 출력과 비교한다.
test('메타 참가자 추가 관측은 CPP 송신·수신·진단 복귀와 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-participant-observer-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 const cases=[['send',true,6,25,false],['receive',false,255,25,false],['change',true,255,25,true],['short',true,0,18,false]];
 // 원문 각 사례의 실제 패킷을 만들고 선택한 효과만 관측한다.
 for(const [index,[name,sending,length,size,mutate]] of cases.entries()){
  const packet=new Uint8Array(size).fill(0x77);if(size>0x12)packet[0x12]=length;let error='-',trace='-';
  try{observeNativeMetaParticipantAdd(packet,sending,(expression,line)=>{trace=`${expression}|${line}`;if(mutate)packet[0x12]=7;});}catch(cause){if(!(cause instanceof RangeError))throw cause;error='range';}
  assert.equal(`${name}\t${error}\t${trace}\t${Buffer.from(packet).toString('hex')}`,rows[index]);
 }
});

// 현재 Client 표면의 진단 장치가 실제 등록된 송신 관측에서 호출된다.
test('메타 참가자 관측은 현재 전송표와 표면 진단에 연결된다',()=>{
 let handler,type,diagnostic;const storage={assertDisplay:(...args)=>{diagnostic=args;}},client={surfaceStorage:()=>storage},dispatch={observePacket:(number,callback)=>{type=number;handler=callback;},version:(number,version,policy)=>assert.deepEqual([number,version,policy],[0x20,1,0]),requireLength:(number,length)=>assert.deepEqual([number,length],[0x20,0xffff])};
 installClientMetaParticipantObserver(client,dispatch);const packet=new Uint8Array(19);packet[18]=255;handler(packet,true);
 assert.equal(type,0x20);assert.deepEqual(diagnostic,['nameLen != (unsigned char)-1','\\Ns\\O\\_p_packets.cpp',0x534]);assert.equal(packet[2]|packet[3]<<8,308);
});
