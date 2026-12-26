// 실제 CPP 저장소의 고정 this/현재 헤더·전체 병합/부분 실패와 원본 복사 수명을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {replayTemplateRemoteImage} from './template-remote-image-support.mjs';
import { originalInputUrl } from './original-input.mjs'; // 원본 입력의 저장소 사본이다.
// 실제 CPP 관측/원본·도구 출처이며 결과를 정규화하지 않는다.
const fixture=new URL('./fixtures/template-remote-image-cpp-20261205.jsonl',import.meta.url),data=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex'),word=(hex,at)=>Buffer.from(hex,'hex').readUInt32LE(at);
test('CPP24사례와 실제 입력/관측 도구 전체 해시를 보존한다',()=>{
    assert.equal(rows.length,24);assert.equal(metadata.cases,24);assert.equal(sha(data),metadata.sha256);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:24},(_,index)=>index));
    for(const[name,hash]of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // CPP 해시는 실행 라이브러리 출처이며 OS 개행 차이를 현재 수정으로 세지 않는다.
    for(const[name,hash]of Object.entries(metadata.inputs))assert.equal(sha(fs.readFileSync(originalInputUrl(name))),hash,name); // 보호 원본은 읽기만 한다.
});
for(const row of rows)test('CPP 실제 원격 Template 수신 '+row.id,()=>{assert.deepEqual(replayTemplateRemoteImage(row.id),row);}); // 모든 manager276·전체 섹션16BYTE/물리 용량과 전후 관측을 비교한다.

test('서명 callback의 헤더 교체는 최초 this의 서명과 재조회 manager의 본문을 구별한다',()=>{
    const result=replayTemplateRemoteImage(16);assert.equal(result.error,'none');assert.equal(word(result.result.headers,20),2);assert.equal(word(result.result.managers[0],0x10c),0x46);assert.equal(word(result.result.managers[1],0x10c),0);assert.ok(result.result.images[0].sections.length>0);assert.deepEqual(result.events,['types','changed']);
});

test('Changed 실패도 실제 병합을 유지하며 고정 헤더의 기존 정책 필드를 임의 초기화하지 않는다',()=>{
    const failed=replayTemplateRemoteImage(11);assert.equal(failed.error,'hook:changed');assert.ok(failed.result.images[0].sections.length>0);const flags=replayTemplateRemoteImage(23);assert.equal(flags.result.headers,flags.input.headers);assert.equal(flags.error,'none');assert.deepEqual(flags.events,['types','changed']);
});

test('서명 callback이 원래 입력을 바꿔도 먼저 복사한 지역 수신 이미지로 본문을 읽는다',()=>{
    const storage=new CampaignTemplateStorage(),input=new Uint8Array(fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort',import.meta.url))),events=[];storage.install(1,{},'Receiver.fort');
    try{storage.readImage(1,input,true,{typeCount:()=>{input.fill(0);events.push('types');return 188;},tooManyTypes:()=>{throw new Error('선택하지 않은 타입 진단');},assertion:()=>{throw new Error('정상 복사 입력의 예상 밖 진단');},rejectFile:()=>{throw new Error('정상 복사 입력의 예상 밖 삭제');},changed:()=>events.push('changed')});assert.deepEqual(events,['types','changed']);assert.ok(storage.sectionOrder(1).length>0);assert.equal(input[0],0);}finally{storage.clearAll();}
});
