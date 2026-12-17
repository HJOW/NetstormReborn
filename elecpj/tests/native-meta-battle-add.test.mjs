// 실제 C++ 23h 생성의 전투·객체·패킷 전체와 하위 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {receiveNativeMetaBattleAdd,constructNativeMetaBattle} from '../src/network/native-meta-battle-add.js';

// 신규·기존·중복·짧은 입력·callback 변이의 다섯 경계다.
test('23h 전투섬 추가는 CPP 다섯 경계의 물리와 순서가 같다',()=>{
 const rows=fs.readFileSync(new URL('./fixtures/meta-battle-add-cpp-20261217.tsv',import.meta.url),'utf8').trim().split(/\r?\n/u);
 /* 각 독립 입력의 전체 물리와 효과를 비교한다. */for(const [mode,name] of ['new','existing','duplicate','short','mutate'].entries()){
  const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const record=cs.battle(2),raw=new Uint8Array(50).fill(0xa5),put=(data,at,value)=>new DataView(data.buffer,data.byteOffset,data.byteLength).setUint32(at,value,true),bits=value=>{const d=new DataView(new ArrayBuffer(4));d.setFloat32(0,value,true);return d.getUint32(0,true);};if(mode===2)record[0]=1;const packet=new Uint8Array(mode===3?5:20);packet[4]=2;if(packet.length>5){packet[5]=mode===1?2:0;put(packet,6,0x12345678);packet[10]=0xab;packet[11]=0xcd;put(packet,12,bits(3.5));put(packet,16,bits(-7.25));}let trace='',error='-';
  const h={assertion:(e,_file,line)=>{trace+=`A:${e}:${line};`;},log:text=>{trace+=`L:${text.slice(0,-1)};`;},battleType:()=>{trace+='type;';return 109;},create:(type,flags)=>{trace+=`create:${type}:${flags};`;if(mode===4){put(record,4,9);put(record,0x10,bits(9));}return 42;},setKind:(id,kind)=>{trace+=`kind:${id}:${kind};`;},raw:id=>{trace+=`raw:${id};`;return raw;},pop:(id,x,y,flags)=>{trace+=`pop:${id}:${bits(x)}:${bits(y)}:${flags};`;},animate:(id,delay)=>{trace+=`animate:${id}:${delay};`;}};
  try{receiveNativeMetaBattleAdd(cs,packet,h);}catch(cause){if(!(cause instanceof RangeError))throw cause;error='range';}assert.equal(`${name}\t${error}\t${trace}\t${Buffer.from(record).toString('hex')}\t${Buffer.from(raw).toString('hex')}\t${Buffer.from(packet).toString('hex')}`,rows[mode]);cs.dispose();
 }
});

// 활성 진단 callback이 원래 caller 인자를 바꿔도 값 인자의 캡처는 바뀌지 않는다.
test('전투 생성은 callback 이전의 값 인자를 사용한다',()=>{
 const cs=new ClientChallengeGlobals();cs.prepare(()=>{});const record=cs.battle(2),raw=new Uint8Array(50),input={id:2,identity:Uint8Array.of(1,2,3,4,5,6),position:[0x3f800000,0x40000000],existing:1};record[0]=1;let kind=0;const h={assertion:()=>{input.id=9;input.identity.fill(0);input.position[0]=0;input.existing=0;},battleType:()=>109,create:()=>42,setKind:(_id,value)=>{kind=value;},raw:()=>raw,pop:()=>{},animate:()=>assert.fail('기존 전투에는 Rig 애니메이션 없음')};constructNativeMetaBattle(record,input,h);const data=new DataView(record.buffer,record.byteOffset,record.byteLength);assert.equal(kind,2);assert.deepEqual([...record.subarray(8,14)],[1,2,3,4,5,6]);assert.equal(data.getUint32(0x10,true),0x3f800000);cs.dispose();
});
