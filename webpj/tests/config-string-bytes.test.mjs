// 실제 설정 계층의 고정 BYTE 쓰기·누락·실패 전 부분 효과를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ARCHIVE_PATH,GameData,SETUP_PATH} from '../www/assets/game-data.js';
import {readData} from './helpers.mjs';

// C++ ReadStringBytes의 비교/복사/NUL 순서를 실제 설정으로 검사한다.
test('설정 문자열은 원래 BYTE와 NUL까지 현재 대상에 반영한다',()=>{
    const data=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english'});
    const target=Uint8Array.of(65,0,77,88,99);assert.equal(data.readStringBytes('없는-키',target),false);assert.deepEqual([...target],[65,0,77,88,99]);
    data.set('testBytes','A');assert.equal(data.readStringBytes('testBytes',target),false);assert.deepEqual([...target],[65,0,77,88,99]);
    data.set('testBytes','AB');assert.equal(data.readStringBytes('testBytes',target),true);assert.deepEqual([...target],[65,66,0,88,99]);
    data.set('testBytes','€');assert.equal(data.readStringBytes('testBytes',target),true);assert.deepEqual([...target],[128,0,0,88,99]);
});

// 비교와 복사 단계의 오류에서 실제로 도달한 쓰기만 남긴다.
test('설정 BYTE 경계 오류는 앞선 복사를 보존한다',()=>{
    const data=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english'});
    data.set('testBytes','ABC');const same=Uint8Array.of(65,66,67);assert.throws(()=>data.readStringBytes('testBytes',same),/비교/u);assert.deepEqual([...same],[65,66,67]);
    data.set('testBytes','ABCDE');const short=Uint8Array.of(65,0,9);assert.throws(()=>data.readStringBytes('testBytes',short),/복사/u);assert.deepEqual([...short],[65,66,67]);
    data.set('testBytes','가');const valid=Uint8Array.of(7,8,9);assert.throws(()=>data.readStringBytes('testBytes',valid),/1252/u);assert.deepEqual([...valid],[7,8,9]);
});

// 같은 입력의 독립 C++ 실제 출력을 모두 대조하며 창이나 게임 실행은 하지 않는다.
test('설정 BYTE 읽기와 실패는 독립 C++ 결과와 같다',()=>{
    const data=GameData.build({files:new Map([[ARCHIVE_PATH,readData(ARCHIVE_PATH)],[SETUP_PATH,readData(SETUP_PATH)]]),language:'english'});
    const fixture=fs.readFileSync(new URL('./fixtures/config-string-bytes-cpp-20261215.tsv',import.meta.url));
    const metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/config-string-bytes-cpp-20261215.tsv.json',import.meta.url),'utf8'));
    assert.equal(createHash('sha256').update(fixture).digest('hex'),metadata.sha256);
    const rows=[];
    // 현재 대상의 반환과 전체 BYTE를 원래 순서대로 기록한다.
    function probe(label,key,target) { let result;try { result=data.readStringBytes(key,target)?1:0; } catch(error) { if(!(error instanceof RangeError)) throw error;result='range'; } rows.push([label,result,...target].join('\t')); }
    const target=Uint8Array.of(65,0,77,88,99);probe('missing','missing',target);
    data.set('testBytes','A');probe('equal','testBytes',target);data.set('testBytes','AB');probe('replace','testBytes',target);
    data.set('testBytes','€');probe('cp1252','testBytes',target);data.set('testBytes','ABC');probe('short-compare','testBytes',Uint8Array.of(65,66,67));
    data.set('testBytes','ABCDE');probe('short-copy','testBytes',Uint8Array.of(65,0,9));
    assert.equal(rows.join('\n')+'\n',fixture.toString('utf8'));
});
