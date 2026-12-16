// 실제 cpppj 메타 배치 통지의 부분 효과와 현재 바이트 조회를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createChallengeGeometry} from '../src/network/raw-challenge-state.js';
import {observeNativeMetaGeometry,receiveNativeMetaGeometry} from '../src/network/native-meta-geometry.js';

// float의 실제 단정도 저장 비트를 원문 DWORD로 읽는다.
function bits(value){const data=new DataView(new ArrayBuffer(4));data.setFloat32(0,value,true);return data.getUint32(0,true);}

// 접점 길이·부분 실패·Renderer 재진입을 독립 CPP의 전체 선택 효과와 비교한다.
test('메타 배치 수신은 CPP 현재 접점과 부분 쓰기 순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-geometry-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,5);
 for(const row of rows){ // 각 입력의 현재 패킷과 장기 배치 값을 독립 구성한다.
  const [name,...expected]=row.split('\t'),packet=new Uint8Array(27),view=new DataView(packet.buffer),geometry=createChallengeGeometry(),mode={value:7};packet[4]=2;packet[6]=name==='empty'?8:name==='three'?12:16;packet[7]=80;packet[8]=60;[1.25,-2.5,3.75,4.5].forEach((value,index)=>view.setFloat32(11+index*4,value,true));geometry.origin.set([11,22]);geometry.radii.set([33,44]);const input=name==='short'?packet.subarray(0,17):packet;let width=0,height=0,error=false;
  try{receiveNativeMetaGeometry(input,geometry,mode,(w,h)=>{width=bits(w);height=bits(h);if(name==='mutate')packet[6]=12;});}catch(caught){if(!(caught instanceof RangeError))throw caught;error=true;}
  assert.deepEqual([Number(error),width,height,mode.value,...[...geometry.origin].map(bits),...[...geometry.radii].map(bits),packet[6]],expected.map(Number),name);
 }
});

// 송신 진단이 바꾼 길이를 다시 읽으며 수신 관측은 패킷을 바꾸지 않는다.
test('메타 배치 송신 관측은 진단 복귀 뒤 현재 길이를 사용한다',()=>{
 const packet=new Uint8Array(12);packet[4]=255;packet[5]=255;packet[6]=255;const calls=[];
 observeNativeMetaGeometry(packet,true,(message,line)=>{calls.push([message,line]);if(line===0x5eb){packet[4]=3;packet[5]=0;}else packet[6]=4;});assert.deepEqual(calls,[['modLen != (unsigned short)-1',0x5eb],['contactLen != (unsigned char)-1',0x5ec]]);assert.equal(packet[2],16);assert.equal(packet[3],0);
 const before=packet.slice();observeNativeMetaGeometry(packet,false);assert.deepEqual(packet,before);
});

// 독립 CPP의 송수신 분기·진단·부분 패킷 전체를 같은 입력으로 비교한다.
test('메타 배치 송신 관측은 CPP 진단과 패킷 바이트가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-geometry-observer-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);assert.equal(rows.length,5);
 for(const row of rows){ // 각 관측은 별도 패킷과 해당 진단 장치만 사용한다.
  const [name,failed,trace,expected]=row.split('\t'),packet=new Uint8Array(name==='short'?5:12);packet[0]=1;packet[1]=0x26;packet[2]=42;packet[3]=43;packet[4]=name==='mutate'||name==='missing'?255:3;if(name!=='short'){packet[5]=name==='mutate'||name==='missing'?255:0;packet[6]=name==='mutate'?255:4;}let calls='',error=false;
  const assertion=name==='missing'?undefined:(_message,line)=>{calls+=`${line},`;if(name==='mutate'&&line===0x5eb){packet[4]=3;packet[5]=0;}if(name==='mutate'&&line===0x5ec)packet[6]=4;};
  try{observeNativeMetaGeometry(packet,name!=='receive',assertion);}catch(caught){if(!(caught instanceof Error))throw caught;error=true;}
  assert.equal(Number(error),Number(failed),name);assert.equal(calls||'-',trace,name);assert.equal(Buffer.from(packet).toString('hex'),expected,name);
 }
});
