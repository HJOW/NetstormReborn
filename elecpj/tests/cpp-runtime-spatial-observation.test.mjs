// 실제 풀과 명시 합성 원문으로 재생 비교의 차이 위치와 구자료 처리를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {gunzipSync} from 'node:zlib';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {compareCppSurfaceSpatialObservations} from '../tools/cpp-runtime-spatial-observation.mjs';

// 독립 C++ 프로브와 같은 실제 풀·해시 입력을 만든다.
function makeSpatial() {
    const pool=new SidPool(24000),hash=new SquidHash(),spots=new Uint8Array(65536);
    const first=pool.allocate(2),second=pool.allocate(0); // 실제 자유 목록의 두 영역이다.
    pool.allocated(first)[10]=173;pool.release(first);pool.allocated(second)[10]=174;
    hash.select(3);hash.setCell(0,255,255,first);hash.setCell(1,127,127,second);hash.setCell(2,63,63,12345);hash.setCell(3,15,15,54321);
    spots[0]=1;spots[65535]=255;return {pool,hash,spots};
}

test('공간 재생 비교는 모든 원문을 읽고 BYTE 및 해시 차이를 식별한다',()=>{
    const storage=makeSpatial(),text=gunzipSync(fs.readFileSync(new URL('./fixtures/surface-spatial-cpp-20261215.tsv.gz',import.meta.url))).toString('utf8'),client={surfaceSpatial:{begin:{text}}};
    assert.deepEqual(compareCppSurfaceSpatialObservations(storage,client,'begin'),{count:0,examples:[]});
    assert.deepEqual(compareCppSurfaceSpatialObservations(null,{surfaceSpatial:null},'begin'),{count:0,examples:[]});
    storage.spots[42]=99; // 원래 0인 spot BYTE 하나만 바꾼다.
    assert.deepEqual(compareCppSurfaceSpatialObservations(storage,client,'begin'),{count:1,examples:[{row:10,column:2,byte:42,expected:'00',actual:'63'}]});
    storage.spots[42]=0;storage.hash.setCell(3,0,0,1); // 별도 해시 WORD 차이도 찾는다.
    assert.deepEqual(compareCppSurfaceSpatialObservations(storage,client,'begin'),{count:1,examples:[{row:9,column:3,expected:'0',actual:'1'}]});
    assert.throws(()=>compareCppSurfaceSpatialObservations(storage,client,'settled'),/원문 누락/u);
    assert.throws(()=>compareCppSurfaceSpatialObservations(storage,client,'wrong'),/시점/u);
});
