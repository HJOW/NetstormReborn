// 실제 CPP 생성자96관측의188BYTE 전체와 현재 clock/고정 입력 복사·부분 실패 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {ROOT_PARTICIPANT_BYTES,initializeRootParticipant} from '../src/root/participant-state.js';

// 독립 CPP probe의 고정 초기 입력이며 기대188BYTE는 TSV에서만 읽는다.
const initial=(seed)=>Uint8Array.from({length:ROOT_PARTICIPANT_BYTES},(_,at)=>(at*37+seed*11)&255);
// 생성자의 실제6/10/8BYTE 입력을 매번 독립 소유한다.
const fields=()=>[Uint8Array.of(1,2,3,4,5,6),Uint8Array.from({length:10},(_,at)=>10+at),Uint8Array.from({length:8},(_,at)=>30+at)];
// 특정 필드의 현재 little endian DWORD만 관측한다.
const word=(bytes,at)=>new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(at,true);

test('실제 CPP96행의 NULL/UTF8/상위BYTE/13종 제거/39·40BYTE·flags가188BYTE 전체와 같다',()=>{
    const fixture=fs.readFileSync(new URL('./fixtures/root-participant-cpp-20261203.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/root-participant-cpp-20261203.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').trimEnd().split(/\r?\n/u).slice(1);assert.equal(rows.length,96);assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),meta.fixtureSha256);assert.equal(meta.cases,96);
    // 기대 결과/clock은 실제 CPP 실행에서 읽으며 JS에서 재계산하지 않는다.
    for(const [at,row] of rows.entries()){
        const [id,subscriber,flags,seed,name,expected,clock,hex]=row.split('\t'),player=initial(Number(seed)),selected=name==='-'?null:Uint8Array.from(Buffer.from(name,'hex'));let result='ok',calls=0;
        try{initializeRootParticipant(player,Number(id),Number(subscriber),selected,...fields(),Number(flags),()=>{calls++;return Number(clock);});}catch(error){if(!(error instanceof RangeError))throw error;result='range';}
        assert.equal(result,expected,'결과 행'+at);assert.equal(Buffer.from(player).toString('hex'),hex,'전체 BYTE 행'+at);assert.equal(calls,expected==='ok'?1:0,'시계 선택 행'+at);
    }
});

test('같은188BYTE view 주변을 보존하고 string UTF8·첫NUL·NULL 뒤의 기존 tail을 유지한다',()=>{
    const storage=new Uint8Array(210).fill(0xa5),player=storage.subarray(9,197);player.set(initial(3));const before=player.slice();initializeRootParticipant(player,-1,-2,null,...fields(),0xffffffff,()=>-1);assert.equal(player[0x26],0);assert.deepEqual(player.subarray(0x27,0x4e),before.subarray(0x27,0x4e));assert.equal(word(player,0),0xffffffff);assert.equal(word(player,4),0xfffffffe);assert.equal(word(player,0x6c),0xffffffff);assert.equal(word(player,0x64),0x1901);assert.deepEqual([...storage.subarray(0,9)],Array(9).fill(0xa5));assert.deepEqual([...storage.subarray(197)],Array(13).fill(0xa5));
    initializeRootParticipant(player,0,0,'한글 사제\0'+('A'.repeat(80)),...fields(),0,()=>1);const end=player.indexOf(0,0x26);assert.equal(new TextDecoder().decode(player.subarray(0x26,end)),'한글사제');
    const raw=initial(0);initializeRootParticipant(raw,0,0,Uint8Array.of(255,46,128,0,66),...fields(),0,()=>1);assert.deepEqual([...raw.subarray(0x26,0x29)],[255,128,0]);
});

test('현재 clock은 이름 뒤·고정복사 전에 선택되며 callback이 바꾼 실제 입력을 복사한다',()=>{
    const player=initial(0),[identity,core,position]=fields();let calls=0;initializeRootParticipant(player,3,4,'a b',identity,core,position,0,()=>{calls++;assert.equal(word(player,0),3);assert.equal(word(player,4),4);assert.deepEqual([...player.subarray(0x26,0x29)],[97,98,0]);identity.fill(7);core.fill(8);position.fill(9);player[0x75]=11;return 0x100000001;});assert.equal(calls,1);assert.equal(word(player,0x6c),1);assert.deepEqual([...player.subarray(0x4e,0x54)],Array(6).fill(7));assert.deepEqual([...player.subarray(0x54,0x5e)],Array(10).fill(8));assert.deepEqual([...player.subarray(0x9c,0xa4)],Array(8).fill(9));assert.equal(player[0x75],11);
});

test('실제 크기·이름/장치/고정 입력 실패는 선택 시점까지의 쓰기만 남긴다',()=>{
    const wrong=new Uint8Array(180).fill(17);assert.throws(()=>initializeRootParticipant(wrong,1,2,null,...fields(),0,()=>1),/188BYTE/u);assert.deepEqual([...wrong],Array(180).fill(17));
    const large=initial(1),before=large.slice();assert.throws(()=>initializeRootParticipant(large,5,6,'B'.repeat(40),...fields(),0,()=>{throw new Error('시계까지 가면 안 됨');}),/40BYTE/u);assert.equal(word(large,0),5);assert.equal(word(large,4),6);assert.deepEqual(large.subarray(8),before.subarray(8));
    const missing=initial(0);assert.throws(()=>initializeRootParticipant(missing,1,2,'x y',...fields(),0),/CRT 시계/u);assert.deepEqual([...missing.subarray(0x26,0x29)],[120,121,0]);
    const partial=initial(2),old=partial.slice(),[,core,position]=fields();assert.throws(()=>initializeRootParticipant(partial,1,2,null,new Uint8Array(5),core,position,0,()=>7),/실제 BYTE 폭/u);assert.equal(word(partial,0x6c),7);assert.equal(word(partial,0x70),0);assert.equal(partial[0x74],0);assert.deepEqual(partial.subarray(0x4e,0x64),old.subarray(0x4e,0x64));assert.equal(word(partial,0x64),word(old,0x64));assert.deepEqual(partial.subarray(0x9c),old.subarray(0x9c));
});
