// R 내부 전송 노드의 초기 상태/대여와 실제 집합 헤더·폐기 정책을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RootTransceiverNode,RootTransceiverCallGuard,rootPacketLength,writeRootPacketHeader,retiredRootPacket,needRootTransceiver} from '../src/root/transceiver-internals.js';

test('실제 노드 초기값은 독립 Connection/버퍼와4BYTE 예약 offset·100000 한계를 보존한다',()=>{
    const a=new RootTransceiverNode(),b=new RootTransceiverNode();assert.notEqual(a.connection,b.connection);assert.notEqual(a.input,b.input);assert.notEqual(a.write,b.write);assert.equal(a.connection.flags,0);assert.equal(a.socket,null);assert.equal(a.cursor,4);assert.equal(a.aggregate,0);assert.equal(a.writeLimit,100000);
    assert.deepEqual([a.token,a.bufferSize,a.acceptedCapacity,a.noMainTimeout,a.received],[0,0,0,0,0]);assert.deepEqual([a.listener,a.destroying,a.destroyed,a.retired],[false,false,false,false]);a.connection.address[0]=8;assert.equal(b.connection.address[0],0);
});

test('헤더는 현재 view의 타입/WORD만 쓰고 BYTE0·주변/후행 물리를 보존한다',()=>{
    const owner=new Uint8Array(12).fill(0xa5),packet=owner.subarray(3,9);writeRootPacketHeader(packet,0x104,65535);assert.deepEqual([...owner],[0xa5,0xa5,0xa5,0xa5,4,255,255,0xa5,0xa5,0xa5,0xa5,0xa5]);assert.equal(rootPacketLength(packet),65535);
    assert.throws(()=>rootPacketLength(new Uint8Array(3)),/헤더 물리/u);assert.throws(()=>writeRootPacketHeader(packet,4,65536),/쓰기 범위/u);assert.throws(()=>writeRootPacketHeader(packet,4,-1),/쓰기 범위/u);assert.equal(packet[1],4);
});

test('폐기 검증은 단일과 현재 집합 내부만 검사하고 선언 후행/다른 타입의 본문은 읽지 않는다',()=>{
    assert.equal(retiredRootPacket(Uint8Array.of(0,0x7f,0,0)),true);assert.equal(retiredRootPacket(Uint8Array.of(0,0x80,255,255)),true);assert.equal(retiredRootPacket(Uint8Array.of(0,0x21,255,255)),false);
    const group=Uint8Array.of(0,4,12,0,0,0x21,4,0,0,0x22,4,0,0,0x7f,4,0);assert.equal(retiredRootPacket(group),false);group[9]=0x80;assert.equal(retiredRootPacket(group),true);group[9]=0x7f;assert.equal(retiredRootPacket(group),true);
    group[9]=4;assert.throws(()=>retiredRootPacket(group),/중첩/u);group[5]=0x7f;assert.equal(retiredRootPacket(group),true); // 첫 폐기에서 복귀하므로 뒤 중첩은 선택하지 않는다.
});

test('집합의 짧은/넘친 헤더·내부 길이·선언 꼬리는 명시 거부하며 입력을 바꾸지 않는다',()=>{
    const cases=[new Uint8Array(3),Uint8Array.of(0,4,3,0),Uint8Array.of(0,4,9,0),Uint8Array.of(0,4,5,0,0),Uint8Array.of(0,4,8,0,0,1,3,0),Uint8Array.of(0,4,8,0,0,1,5,0)];
    // 손상 사례별로 거부 뒤 전체 원본 버퍼가 그대로인지 확인한다.
    for(const bytes of cases){const before=bytes.slice();assert.throws(()=>retiredRootPacket(bytes),RangeError);assert.deepEqual(bytes,before);}
});

test('외곽 대여는 중첩·예외·await 동안 물리를 유지하고 마지막 현재 수거만 한 번 호출한다',async()=>{
    const events=[],owner={activeCalls:0,collect:()=>events.push(owner.activeCalls)},outer=new RootTransceiverCallGuard(owner),inner=new RootTransceiverCallGuard(owner);assert.equal(owner.activeCalls,2);outer.release();assert.equal(owner.activeCalls,1);assert.deepEqual(events,[]);
    try{await Promise.resolve();assert.equal(owner.activeCalls,1);throw new Error('callback IO');}catch(error){assert.equal(error.message,'callback IO');}finally{inner.release();}
    assert.equal(owner.activeCalls,0);assert.deepEqual(events,[0]);outer.release();inner.release();assert.deepEqual(events,[0]);assert.throws(()=>new RootTransceiverCallGuard({activeCalls:-1,collect(){}}),/owner 필요/u);assert.equal(needRootTransceiver(owner.collect),owner.collect);assert.throws(()=>needRootTransceiver(null),/장치 미연결/u);
});
