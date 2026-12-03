// CPP 명령 공통83행과 raw 쌍/모듈러 이동·현재 페이지 치환을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {RootCommandPage} from '../src/root/command-pages.js';
import {signedRootCommand,addRootCommand,pairRootCommand,navigateRootCommand} from '../src/root/command-detail.js';

// 기대값은 JS 재계산 대신 실제 CPP inline/std::atoi/페이지 관측에서만 읽는다.
const fixture=fs.readFileSync(new URL('./fixtures/root-command-detail-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-command-detail-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));

test('CPP Pair20·Signed6·Add48·Navigation9의 모든 raw BYTE/NUL/정수/치환 결과가 같다',()=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,83);
    // 각 독립 입력만 실제 JS 본문에 전달하며 타입별 출력 전체를 비교한다.
    for(const row of rows){if(row[0]==='pair')assert.deepEqual(pairRootCommand(Buffer.from(row[2],'hex')),row[3]==='none'?null:row.slice(3).map(Number),row[1]+' Pair');else if(row[0]==='signed')assert.equal(signedRootCommand(Number(row[1])),Number(row[2]),row[1]+' Signed');else if(row[0]==='add')assert.equal(addRootCommand(Number(row[1]),Number(row[2])),Number(row[3]),row[1]+'/'+row[2]+' Add');else if(row[0]==='nav'){const page=new RootCommandPage(Buffer.from(row[2],'hex'));navigateRootCommand(page,Number(row[3]),Number(row[4]),Number(row[5]),Buffer.from(row[6],'hex'));assert.equal(Buffer.from(page.bytes()).toString('hex'),row[7],row[1]+' Navigation');}}
});

test('대문자X는 전체 std::string에서 찾고 각 atoi는 자기 시작의 첫NUL/실제 CRT 포화를 따른다',()=>{
    assert.deepEqual(pairRootCommand(Buffer.from([55,0,88,57])),[7,9]);assert.deepEqual(pairRootCommand('1X2\0X3'),[1,2]);assert.equal(pairRootCommand('1x2'),null);assert.deepEqual(pairRootCommand('2147483648X-2147483649'),[2147483647,-2147483648]);assert.throws(()=>pairRootCommand(null),/BYTE/u);
});

test('행은 원문 마지막 태그에서 삽입해 앞서 치환한 태그를 재검색하지 않고 잘못된 mutable 페이지는 거부한다',()=>{
    const page=new RootCommandPage('{START}:{NEXTSTART}:{CURRENTLYOPEN}');navigateRootCommand(page,2147483647,0,0xffffffff,'{START}/{NEXTSTART}');assert.equal(Buffer.from(page.bytes()).toString(),'2147483647:-2147483643:{START}/{NEXTSTART}');assert.throws(()=>navigateRootCommand('text',1,6,0,'rows'),/mutable/u);
});
