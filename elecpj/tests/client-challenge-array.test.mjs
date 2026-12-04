// 실제 CPP의 전체 배열/헤더와 실패 뒤 등록 상태를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {clientChallengeArrayCase} from './client-challenge-array-support.mjs';
// 빈 실제 바이트와 미선택 입력 모두 행의 존재/길이로 별도 구분한다.
function hex(bytes) { return bytes?.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP 가변 배열25사례의 토큰·전체 bytes·두 free와 실패 뒤 헤더/등록 상태가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/client-challenge-array-cpp-20261205.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/client-challenge-array-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);let current,name,cases=0;
    try {
        for(const line of bytes.toString('utf8').trimEnd().split('\n')) { // 원문 관측 순서를 유지하고 실제 배열 조회 실패도 결과로 비교한다.
            const row=line.split('\t');
            if(row[0]==='case'){current?.owner.dispose();name=row[1];current=clientChallengeArrayCase(name);cases++;assert.deepEqual([Number(current.failed),current.owner.current,current.result],[Number(row[2]),Number(row[3]),row[4]],name);}
            else if(row[0]==='array'){let present=0,size=0,value='-';try{const array=current.owner.arrayBytes(Number(row[1]));present=1;size=array.length;value=hex(array);}catch{/* 실제 미등록은 초기 부재값 그대로 비교한다. */}assert.deepEqual([present,size,value],[Number(row[2]),Number(row[3]),row[4]],name+' '+row[1]);}
            else assert.equal(hex(current[row[0]]),row[1],name+' '+row[0]);
        }
        assert.equal(cases,25);
    }finally{current?.owner.dispose();}
});

test('같은 Client 가변 배열은 실제 공급자 뷰를 빌리고 CS Reset에서 보존되며 최종 반납에서만 닫힌다',()=>{
    const storage=new Uint8Array(30).fill(0xa5),view=storage.subarray(3,11),owner=new ClientChallengeGlobals({allocateArray:()=>view});
    assert.equal(owner.allocateArray(8),1);assert.equal(owner.current,0);assert.equal(owner.arrayBytes(1),view);view[7]=77;assert.equal(owner.arrayBytes(1)[7],77);owner.prepare();owner.prepare();assert.equal(owner.arrayBytes(1),view);owner.current=99;assert.equal(owner.arrayBytes(1),view);
    owner.dispose();assert.throws(()=>owner.arrayBytes(1),/반납/u);assert.throws(()=>owner.allocateArray(0),/반납/u);assert.throws(()=>owner.clearArray(new Uint8Array(16)),/반납/u);owner.dispose();
});

test('가변 배열 공급자 오류·수명 변경은 새 토큰을 공개하지 않고 실제 size_t 폭과 실패를 지킨다',()=>{
    let mode=0,calls=0;const owner=new ClientChallengeGlobals({allocateArray:(size)=>{calls++;if(mode===0)return new Uint8Array(size+1);if(mode===1)throw new Error('장치 실패');if(mode===2)return null;return new Uint8Array(size);}});
    assert.throws(()=>owner.allocateArray(8),/폭 불일치/u);mode=1;assert.throws(()=>owner.allocateArray(8),/장치 실패/u);mode=2;assert.equal(owner.allocateArray(8),0);mode=3;assert.equal(owner.allocateArray(0x10000000000000000n),1);assert.equal(owner.arrayBytes(1).length,0);assert.equal(owner.allocateArray(-1),0);assert.equal(owner.allocateArray(0xffffffffffffffffn),0);assert.equal(calls,4);assert.throws(()=>owner.arrayBytes(0),/미등록/u);assert.throws(()=>owner.allocateArray(NaN),/size_t/u);owner.dispose();
    const late=new ClientChallengeGlobals({allocateArray:(size)=>{late.dispose();return new Uint8Array(size);}});assert.throws(()=>late.allocateArray(8),/반납/u);
});
