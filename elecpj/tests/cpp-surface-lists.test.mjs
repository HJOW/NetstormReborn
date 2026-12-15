// 합성 입력으로 목록 관측의 형식·꼬리·오류 검사를 준비한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {RawStateSidLists} from '../../webpj/www/core/raw-state-sid-lists.js';
import {dumpCppSurfaceLists,parseCppSurfaceLists} from '../tools/cpp-surface-lists.mjs';

// 아직 독립 C++ 관측과 실제 LAN 수집을 대체하지 않는 합성 형식 검사다.
test('정적 목록의 전체 물리와 섬 padding을 보존한다',()=>{
    const lists=new RawStateSidLists(),islands=new Uint8Array(3204);
    lists.factories.count=1;lists.factories.entries[0]=123;lists.factories.entries[499]=0xffffffff;
    lists.registeredHeaders[19]=99;islands[3203]=255;
    const text=dumpCppSurfaceLists(lists,islands),rows=parseCppSurfaceLists(text);
    assert.equal(rows[1][21],'99');assert.equal(rows[2][2],'1');assert.equal(rows[2][503],'4294967295');assert.ok(rows[10][2].endsWith('ff'));
    assert.throws(()=>parseCppSurfaceLists(text.replace('registry\t20','registry\t21')),/등록/u);
    assert.throws(()=>parseCppSurfaceLists(text.replace('list\tfactories\t1\t500','list\tfactories\t1\t499')),/목록/u);
    assert.throws(()=>parseCppSurfaceLists(text.slice(0,-1)),/개행/u);
    assert.throws(()=>parseCppSurfaceLists(text.replace('list\tfactories\t1\t500','list\tfactories\t4294967296\t500')),/목록/u);
    assert.equal(parseCppSurfaceLists(text.replace('list\tfactories\t1\t500','list\tfactories\t4294967295\t500'))[2][2],'4294967295'); // 손상된 count도 관측 원문으로 보존한다.
});

// 정적 목록에 다른 물리가 연결된 경우 콜백을 실행하지 않고 거부한다.
test('연결된 목록은 물리 조회 콜백 전에 거부한다',()=>{
    const lists=new RawStateSidLists(),islands=new Uint8Array(3204),list=lists.factories;let calls=0;
    list.entries=[];list.bindCurrent({storage:()=>{calls+=1;return [];},capacity:()=>{calls+=1;return 500;},readCount:()=>{calls+=1;return 0;},writeCount:()=>{calls+=1;}});
    assert.throws(()=>dumpCppSurfaceLists(lists,islands),/독립 물리/u);assert.equal(calls,0);
    list.entries=new Array(500).fill(0); // 잘못 변경된 독립 배열도 실제 결합을 숨기지 않는다.
    assert.throws(()=>dumpCppSurfaceLists(lists,islands),/독립 물리/u);assert.equal(calls,0);
});
