// 메타→전투 초기 Login 경합(EL-CP1563-1)의 27h 보관 판정과 TCP 입력 복원 시험이다. cpppj CP1563·dotnetpj 2.443과 같은 조건이다. (2026-12-24 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import {pauseNativeMetaLoginFrame} from '../src/network/native-login-packet-receivers.js';
import {TcpWireBuffer} from '../src/network/tcp-wire-buffer.js';

// 자기(owner 2, 준비된 master)와 상대(참가자 5, 좌석 sender-1=2)를 같은 전투 3에 앉힌 CS 대역이다.
function seated({ownFlags=0x2007,peerSeat=2}={}) {
    const participants=Array.from({length:40},()=>new Uint8Array(0xc0)),battles=Array.from({length:10},()=>new Uint8Array(0x80));
    const put=(bytes,at,value)=>{bytes[at]=value&255;bytes[at+1]=value>>>8&255;bytes[at+2]=value>>>16&255;bytes[at+3]=value>>>24&255;};
    put(participants[2],0x64,ownFlags);put(participants[2],0xa4,3);put(battles[3],0x38+2*4,5);put(participants[5],0x64,3);put(participants[5],0xa4,3);put(participants[5],0xa8,peerSeat);
    return {current:1,participant:(index)=>participants[index],battle:(index)=>battles[index]};
}
// 길이 WORD가 맞는 패킷 하나다.
const packet=(type,length)=>{const bytes=new Uint8Array(length);bytes[0]=1;bytes[1]=type;bytes[2]=length&255;bytes[3]=length>>>8;return bytes;};
// 기본 조건에 extra를 덮어써 메타 로그인 27h 보관 판정의 입력을 만든다.
const base=(extra={})=>({server:false,playerKnown:1,challengeMode:true,battleMode:false,challenge:seated(),owner:2,sender:3,frame:packet(0x27,20),...extra});

// 배정 상대의 완성 27h와 27h를 담은 평탄한 집합만 보관한다.
test('배정 상대 27h만 보관한다',()=>{
    assert.equal(pauseNativeMetaLoginFrame(base()),true);
    const aggregate=new Uint8Array([1,4,28,0,...packet(0x64,4),...packet(0x27,20)]);
    assert.equal(pauseNativeMetaLoginFrame(base({frame:aggregate})),true);
    assert.equal(pauseNativeMetaLoginFrame(base({frame:packet(0x64,4)})),false);
});
// 다른 모드·좌석·길이는 보관하지 않는다.
test('서버·전투·메타 아님·미확정·sender·좌석·master 통지 전·길이 불일치는 거짓',()=>{
    // 조건 하나씩을 어긋나게 바꿔 가며 보관 판정이 거짓인지 확인한다.
    for(const extra of [{server:true},{battleMode:true},{challengeMode:false},{playerKnown:0},{sender:9},{sender:4},{challenge:seated({ownFlags:7})},{challenge:seated({peerSeat:1})}])
        assert.equal(pauseNativeMetaLoginFrame(base(extra)),false,JSON.stringify(Object.keys(extra)));
    const wrong=packet(0x27,20);wrong[2]=19;assert.equal(pauseNativeMetaLoginFrame(base({frame:wrong})),false);
});
// 보관한 frame은 IO 없이 같은 receive가 다시 돌려준다.
test('TcpWireBuffer.restore는 빈 입력에 완성 frame을 되돌린다',()=>{
    const frame=packet(0x27,20);let reads=0;const wire=new TcpWireBuffer({io:{receive:()=>{reads++;return 0;},send:()=>0,lastError:()=>0},active:()=>true,ready:()=>true,failed:()=>{}});
    wire.restore(frame);assert.equal(wire.receive(),frame);assert.equal(reads,0);
    wire.restore(frame);assert.throws(()=>wire.restore(frame));
});
