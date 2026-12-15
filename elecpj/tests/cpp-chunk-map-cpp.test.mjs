// 창 없는 독립 C++ ChunkMap과 같은 명시 입력의 실제 JS 소유자를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ChunkMap} from '../../webpj/www/assets/territory.js';
import {dumpCppChunkMap} from '../tools/cpp-chunk-map.mjs';

// 같은 독립 실행의 출력과 출처 해시를 보존한다.
const bytes=fs.readFileSync(new URL('./fixtures/chunk-map-cpp-20261215.tsv',import.meta.url));
const metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/chunk-map-cpp-20261215.tsv.json',import.meta.url),'utf8'));
const marker='netstorm_chunk_map\t1\n',snapshots=bytes.toString('utf8').split(marker).slice(1).map(part=>marker+part);

// 초기와 전체 칸 명시 입력은 실제 LAN 기록이 아니다.
test('청크 지도 물리는 독립 C++의 같은 입력과 같다',()=>{
    assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(snapshots.length,2);
    const map=new ChunkMap();assert.equal(dumpCppChunkMap(map),snapshots[0]);map.mode=0xfedcba98;
    for(let index=0;index<map.entries.length;index+=1) { // 고정 256칸의 실제 물리 모두를 채운다.
        const item=map.entries[index];item.island=index;item.side=String.fromCharCode(index);item.ordinal=index-128;
        for(let j=0;j<item.record.length;j+=1) item.record[j]=index+j; // BYTE 변환은 실제 저장소에 맡긴다.
    }
    assert.equal(dumpCppChunkMap(map),snapshots[1]);assert.equal(dumpCppChunkMap(map),snapshots[1]);
});
