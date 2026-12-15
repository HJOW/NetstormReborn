// 실제 JS 표면 목록을 사용한 명시 합성 입력으로 범위와 차이 검출을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {RawStateSidLists} from '../../webpj/www/core/raw-state-sid-lists.js';
import {dumpCppSurfaceLists} from '../tools/cpp-surface-lists.mjs';
import {compareCppSurfaceListsObservations} from '../tools/cpp-runtime-surface-lists-observation.mjs';

// 관측 유무·목록 꼬리·섬의 다른 BYTE와 실제 owner 실패를 구분한다.
test('표면 목록은 같은 시점의 전체 목록과 섬 바이트를 대조한다',()=>{
    const storage={sidLists:new RawStateSidLists(),islands:new Uint8Array(3204)},text=dumpCppSurfaceLists(storage.sidLists,storage.islands),client={surfaceLists:{begin:{text}}};
    assert.equal(compareCppSurfaceListsObservations(null,{},'begin'),null);
    assert.deepEqual(compareCppSurfaceListsObservations(storage,client,'begin'),{count:0,examples:[]});
    storage.sidLists.factories.entries[499]=9;storage.islands[3203]=255;
    assert.deepEqual(compareCppSurfaceListsObservations(storage,client,'begin'),{count:2,examples:[{row:2,column:503,expected:'0',actual:'9'},{row:10,column:2,byte:3203,expected:'00',actual:'ff'}]});
    assert.throws(()=>compareCppSurfaceListsObservations(storage,client,'settled'),/원문 누락/u);
    assert.throws(()=>compareCppSurfaceListsObservations(null,client,'begin'),/소유자 누락/u);
    assert.throws(()=>compareCppSurfaceListsObservations(storage,client,'wrong'),/시점/u);
});

// 독립 C++ 실제 최초 원문으로 재생 비교를 검사하며 LAN 기록으로 간주하지 않는다.
test('독립 C++ 최초 표면 목록을 실제 JS 소유자와 대조한다',()=>{
    const marker='netstorm_surface_lists\t1\n';
    const fixture=fs.readFileSync(new URL('./fixtures/surface-lists-cpp-20261215.tsv',import.meta.url),'utf8');
    const text=marker+fixture.split(marker)[1];
    const storage={sidLists:new RawStateSidLists(),islands:new Uint8Array(3204)};
    assert.deepEqual(compareCppSurfaceListsObservations(storage,{surfaceLists:{begin:{text}}},'begin'),{count:0,examples:[]});
});
