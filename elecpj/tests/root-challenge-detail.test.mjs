// CCh helper의 실제 겹침·부분 실패·BYTE0/WORD 경계와 선택된 host 할당 입력을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {copyRootBytes,putRootText,rootTextBytes,rootChallengePacket,writeRootChallengeHeader,supplyRootAllocationInput,readRootField,putRootField,rootReachableAddress,rootNeedsReachableAddress} from '../src/root/challenge-detail.js';

test('동일 저장소의 겹침 복사와 raw 상위BYTE/첫NUL은 실제 view 주변을 보존한다',()=>{
    const storage=Uint8Array.of(9,1,2,3,4,5,6,8),view=storage.subarray(1,7);copyRootBytes(view,1,view.subarray(0,5));assert.deepEqual([...storage],[9,1,1,2,3,4,5,8]);copyRootBytes(view,0,view.subarray(1));assert.deepEqual([...storage],[9,1,2,3,4,5,5,8]);putRootText(view,1,Uint8Array.of(255,128,0,66));assert.deepEqual([...rootTextBytes(view,1)],[255,128]);assert.deepEqual([...storage],[9,1,255,128,0,5,5,8]);const text=rootTextBytes(view,1);text.fill(0);assert.equal(view[1],255);
});

test('CCh 헤더는 BYTE0 전체를 쓰고 선언 WORD만 절삭하며 필드·문자열 부분 실패를 보존한다',()=>{
    const bytes=rootChallengePacket(0x141,10,0x10008);assert.deepEqual([...bytes],[1,0x41,8,0,255,255,255,255,255,255]);bytes[0]=255;writeRootChallengeHeader(bytes,0x10,4);assert.equal(bytes[0],1);putRootField(bytes,5,-1,4);assert.equal(readRootField(bytes,5),0xffffffff);putRootField(bytes,5,0x10003,2);assert.equal(readRootField(bytes,5,2),3);assert.equal(bytes[7],255);assert.throws(()=>readRootField(bytes,8),/물리/u);assert.throws(()=>rootTextBytes(Uint8Array.of(255)),/NUL/u);
    const short=new Uint8Array(2).fill(17);assert.throws(()=>putRootText(short,0,'ab'),/물리/u);assert.deepEqual([...short],[97,98]);assert.throws(()=>rootChallengePacket(1,3),/capacity/u);
});

test('CRT 입력은 선택된 동기 host 장치에서 한 번 받아 복사하며 누락/폭 오류는 기존 물리를 보존한다',()=>{
    const target=new Uint8Array(8).fill(17),source=Uint8Array.from({length:8},(_,at)=>at*31);let calls=0;supplyRootAllocationInput(target,(length)=>{calls++;assert.equal(length,8);return source;});assert.equal(calls,1);assert.deepEqual(target,source);source.fill(0);assert.equal(target[1],31);const before=target.slice();assert.throws(()=>supplyRootAllocationInput(target),/미연결/u);assert.throws(()=>supplyRootAllocationInput(target,()=>new Uint8Array(7)),/입력 폭/u);assert.deepEqual(target,before);
});

// 서버 PC의 참가자 주소는 다른 PC에서 닿는 주소로 알리고, 같은 PC끼리나 두 원격 참가자 사이에는 바꾸지 않는다. (2026-12-28 E3043)
test('127.0.0.1로 들어온 참가자는 다른 PC의 참가자에게 서버에 닿은 주소로 알린다',()=>{
    const address=(...ip)=>Uint8Array.of(2,0,0,0,...ip,0,0,0,0,0,0,0,0,0,0,0,0),peers=new Map([[1,address(127,0,0,1)],[2,address(172,30,1,9)],[3,address(127,0,0,1)],[4,address(172,30,1,8)]]);
    let reached=address(172,30,1,2),own=0;const runtime={_transport:{connection:id=>({address:peers.get(id)}),socketLocalAddress:id=>{assert.equal(id,2);return reached;}},_hooks:{addressText:bytes=>[...bytes.subarray(4,8)].join('.'),localAddress:output=>{own++;output.set([10,0,0,5],4);}}};
    assert.equal(rootReachableAddress(runtime,1,2),'172.30.1.2');assert.equal(rootReachableAddress(runtime,1,3),'127.0.0.1');assert.equal(rootReachableAddress(runtime,2,1),'172.30.1.9');assert.equal(rootReachableAddress(runtime,2,4),'172.30.1.9');assert.equal(own,0);
    assert.deepEqual([[1,2],[1,3],[2,1],[2,4]].map(([from,to])=>rootNeedsReachableAddress(runtime,from,to)),[true,false,false,false]);
    reached=new Uint8Array(20);assert.equal(rootReachableAddress(runtime,1,2),'10.0.0.5');reached=address(127,0,0,1);assert.equal(rootReachableAddress(runtime,1,2),'10.0.0.5');assert.equal(own,2); // 닿은 주소를 모르면 이 서버의 LAN 주소를 쓴다.
    assert.deepEqual([...peers.get(1).subarray(4,8)],[127,0,0,1]); // 참가자의 실제 기록은 바꾸지 않는다.
});
