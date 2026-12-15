// 합성 청크 물리와 형식 오류를 검사하며 실제 LAN 관측으로 취급하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ChunkMap} from '../../webpj/www/assets/territory.js';
import {dumpCppChunkMap,parseCppChunkMap} from '../tools/cpp-chunk-map.mjs';

// 현재 범위 밖 꼬리와 side 0·부호 있는 순번을 보존한다.
test('청크 지도 전체 물리와 잘못된 원문을 구분한다',()=>{
    const map=new ChunkMap(2,3);map.mode=0xffffffff;const last=map.entries[255];last.side=String.fromCharCode(255);last.ordinal=-2147483648;last.record[5]=255;
    const text=dumpCppChunkMap(map),rows=parseCppChunkMap(text);assert.deepEqual(rows[1],['map','4294967295','2','3']);
    assert.equal(rows[257][3],'255');assert.equal(rows[257][9],'255');assert.equal(rows[257][10],'-2147483648');
    assert.throws(()=>parseCppChunkMap(text.replace('entry\t255','entry\t254')),/항목/u);
    assert.throws(()=>parseCppChunkMap(text.replace('entry\t255\t127\t255','entry\t255\t127\t256')),/항목/u);
    assert.throws(()=>parseCppChunkMap(text.replace('-2147483648','-2147483649')),/항목/u);
    assert.throws(()=>parseCppChunkMap(text.slice(0,-1)),/개행/u);
    last.side='가';assert.throws(()=>dumpCppChunkMap(map),/항목/u);
    // Native 섬 배치가 남기는 숫자 BYTE도 문자열 방향과 같은 원문으로 보존한다.
    last.side=70;assert.equal(parseCppChunkMap(dumpCppChunkMap(map))[257][3],'70');
    last.side=256;assert.throws(()=>dumpCppChunkMap(map),/방향 BYTE/u);
    last.side=-1;assert.throws(()=>dumpCppChunkMap(map),/방향 BYTE/u);
    last.side=1.5;assert.throws(()=>dumpCppChunkMap(map),/방향 BYTE/u);
});
