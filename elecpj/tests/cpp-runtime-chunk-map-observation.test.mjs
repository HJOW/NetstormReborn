// 합성 관측과 독립 C++ 최초 자료의 청크 비교 범위를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {ChunkMap} from '../../webpj/www/assets/territory.js';
import {dumpCppChunkMap} from '../tools/cpp-chunk-map.mjs';
import {compareCppChunkMapObservations} from '../tools/cpp-runtime-chunk-map-observation.mjs';

// 크기 밖 물리·mode 차이와 소유자/시점 누락을 분리한다.
test('청크는 현재 시점의 전체 물리와 차이를 비교한다',()=>{
    const storage={chunks:new ChunkMap(2,3)},text=dumpCppChunkMap(storage.chunks),client={chunkMap:{begin:{text}}};
    assert.equal(compareCppChunkMapObservations(null,{},'begin'),null);
    assert.deepEqual(compareCppChunkMapObservations(storage,client,'begin'),{count:0,examples:[]});
    storage.chunks.mode=7;storage.chunks.entries[255].ordinal=-8;
    assert.deepEqual(compareCppChunkMapObservations(storage,client,'begin'),{count:2,examples:[{row:1,column:1,expected:'1',actual:'7'},{row:257,column:10,expected:'0',actual:'-8'}]});
    assert.throws(()=>compareCppChunkMapObservations(storage,client,'settled'),/원문 누락/u);
    assert.throws(()=>compareCppChunkMapObservations(null,client,'begin'),/소유자 누락/u);
    assert.throws(()=>compareCppChunkMapObservations(storage,client,'wrong'),/시점/u);
});

// 독립 C++ 최초 원문만 비교하며 실제 LAN 수집이 아니다.
test('독립 C++ 최초 청크를 실제 JS 소유자와 비교한다',()=>{
    const marker='netstorm_chunk_map\t1\n',fixture=fs.readFileSync(new URL('./fixtures/chunk-map-cpp-20261215.tsv',import.meta.url),'utf8');
    const text=marker+fixture.split(marker)[1];
    assert.deepEqual(compareCppChunkMapObservations({chunks:new ChunkMap()},{chunkMap:{begin:{text}}},'begin'),{count:0,examples:[]});
});
