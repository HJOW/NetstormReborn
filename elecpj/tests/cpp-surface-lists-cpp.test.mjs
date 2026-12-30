// 창 없이 독립 C++ 소유자의 전체 목록·섬 원문과 JS의 같은 명시 입력을 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {RawStateSidLists} from '../../webpj/www/core/raw-state-sid-lists.js';
import {dumpCppSurfaceLists,parseCppSurfaceLists} from '../tools/cpp-surface-lists.mjs';

// 두 관측과 빌드 출처는 독립 C++ 프로브의 실제 출력이다.
const bytes=fs.readFileSync(new URL('./fixtures/surface-lists-cpp-20261215.tsv',import.meta.url));
const metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/surface-lists-cpp-20261215.tsv.json',import.meta.url),'utf8'));
const marker='netstorm_surface_lists\t1\n',snapshots=bytes.toString('utf8').split(marker).slice(1).map(part=>marker+part);

// 초기 및 모든 원소의 별도 명시 입력을 비교하며 실제 LAN 자료로 취급하지 않는다.
test('정적 목록과 섬 물리는 독립 C++ 관측과 같다',()=>{
    assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(snapshots.length,2);
    const lists=new RawStateSidLists(),islands=new Uint8Array(3204);
    assert.equal(dumpCppSurfaceLists(lists,islands),snapshots[0]);
    const names=['factories','dudes','outposts','providers','geysers','priests','residences','temples'];
    for(let i=0;i<names.length;i+=1) { // C++ 프로브와 같은 명시 입력이다.
        const list=lists[names[i]];list.count=i+1;
        // 각 목록의 모든 항목을 목록 번호와 위치에서 정해지는 값으로 채운다.
        for(let j=0;j<list.entries.length;j+=1) list.entries[j]=(0x90000000+i*1000+j)>>>0;
    }
    lists.registeredHeaders[19]=0xfedcba98;
    for(let i=0;i<islands.length;i+=1) islands[i]=i*17; // padding까지 동일한 원래 BYTE다.
    const actual=dumpCppSurfaceLists(lists,islands);assert.equal(actual,snapshots[1]);assert.equal(dumpCppSurfaceLists(lists,islands),actual);
    const rows=parseCppSurfaceLists(actual);assert.equal(rows[2][503],String(0x90000000+499));assert.ok(rows[10][2].endsWith(((3203*17)&255).toString(16).padStart(2,'0')));
});
