// 같은 CPP 함수가 직접 출력한 전체 BYTE/진단/물리 경계로 R 송신 관찰기를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { observeRootPacketFields } from '../src/root/packet-observers.js';

// 실제 C++ probe의 고정 입력 작성법이다. 기대 길이는 여기서 계산하지 않고 독립 TSV를 읽는다.
function input(type,mode,size) { return Uint8Array.from({length:size},(_,index)=>mode===0?0:mode===1||mode===3?255:(index*37+type*11+mode*19)&255); }

test('CPP 실제2770관측의138타입·송수신·진단 재조회·32종 물리 경계가 전체 BYTE와 같다',()=>{
    const text=fs.readFileSync(new URL('./fixtures/root-packet-observers-cpp-20261203.tsv',import.meta.url),'utf8'),rows=text.trimEnd().split(/\r?\n/u).slice(1);assert.equal(rows.length,2770);
    // 정상/빈/폐기 관찰기를 포함한 실제 CPP 관측을 하나씩 전체 바이트와 정확한 trace로 대조한다.
    for(const [index,row] of rows.entries()){
        const [typeText,modeText,sizeText,sendingText,expected,bytes,expectedTrace='']=row.split('\t'),[type,mode,size,sending]=[typeText,modeText,sizeText,sendingText].map(Number),packet=input(type,mode,size),trace=[];let result='ok';
        try{observeRootPacketFields(type,packet,sending,(expression,file,line)=>{trace.push(expression+'|'+file+'|'+line+';');if(mode===3)packet.fill(2);});}catch(error){result=error instanceof RangeError?'range':'logic';}
        assert.equal(result,expected,'결과 행'+index);assert.equal(Buffer.from(packet).toString('hex'),bytes,'BYTE 행'+index);assert.equal(trace.join(''),expectedTrace,'진단 행'+index);
    }
});

test('관찰기 진단 미연결/예외는 앞선 현재 필드만 남기고 헤더 확정을 실행하지 않는다',()=>{
    const packet=new Uint8Array(64).fill(255);assert.throws(()=>observeRootPacketFields(0x0f,packet,1),/장치 누락/u);assert.equal(packet[2],255);
    const events=[];assert.throws(()=>observeRootPacketFields(0x0f,packet,1,(expression,file,line)=>{events.push(line);packet[12]=1;throw new Error('assert IO');}),/assert IO/u);assert.deepEqual(events,[949]);assert.equal(packet[12],1);assert.equal(packet[2],255);
    const short=new Uint8Array(4).fill(17);assert.throws(()=>observeRootPacketFields(0x41,short,1),/물리 부족/u);assert.deepEqual([...short],[17,17,17,17]);
});

test('현재 packet view의 헤더만 확정하고 주변 저장소·실제 수신/빈 관찰기는 보존한다',()=>{
    const owner=new Uint8Array(24).fill(0xa5),packet=owner.subarray(5,17);packet.fill(0);packet[8]=3;observeRootPacketFields(0x0b,packet,1);assert.equal(packet[2],15);assert.equal(packet[3],0);assert.deepEqual([...owner.subarray(0,5)],Array(5).fill(0xa5));assert.deepEqual([...owner.subarray(17)],Array(7).fill(0xa5));
    assert.doesNotThrow(()=>observeRootPacketFields(0x0f,null,0));assert.doesNotThrow(()=>observeRootPacketFields(0x0f,null,0x100000000));assert.doesNotThrow(()=>observeRootPacketFields(0x7f,null,1));assert.doesNotThrow(()=>observeRootPacketFields(0x80,null,1));assert.doesNotThrow(()=>observeRootPacketFields(0x83,null,1));
    packet[2]=0;observeRootPacketFields(0x10b,packet,1);assert.equal(packet[2],15);
});
