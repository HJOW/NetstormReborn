// 후보: 독립 C++ 공간 관측과 JS 실제 풀/해시를 전체 원문으로 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {gunzipSync} from 'node:zlib';
import {spawnSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';
import {dumpCppSurfaceSpatial,parseCppSurfaceSpatial} from '../tools/cpp-surface-spatial.mjs';
// Linux·맥에는 python 이름이 없는 배포판이 많아 python3을 부른다. (2026-12-28 E3041)
const PYTHON = process.platform === 'win32' ? 'python' : 'python3';

// C++ 독립 프로브와 같은 공개 입력을 실제 JS 풀/해시에 작성한다.
function makeSpatial() {
    const pool=new SidPool(24000),hash=new SquidHash(),spots=new Uint8Array(65536);
    const first=pool.allocate(2),second=pool.allocate(0); // 두 영역의 실제 free 목록을 사용한다.
    pool.allocated(first)[10]=173;pool.release(first);pool.allocated(second)[10]=174;
    hash.select(3);hash.setCell(0,255,255,first);hash.setCell(1,127,127,second);hash.setCell(2,63,63,12345);hash.setCell(3,15,15,54321);
    spots[0]=1;spots[65535]=255;return {pool,hash,spots};
}

test('공간 관측은 C++ 실제 풀·삭제·네 해시·spot 전체와 같다',()=>{
    const {pool,hash,spots}=makeSpatial(),packed=fs.readFileSync(new URL('./fixtures/surface-spatial-cpp-20261215.tsv.gz',import.meta.url));
    const metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/surface-spatial-cpp-20261215.tsv.gz.json',import.meta.url),'utf8')); // 독립 C++ 프로브와 각 원문의 출처다.
    const raw=gunzipSync(packed),expected=raw.toString('utf8');
    assert.equal(createHash('sha256').update(packed).digest('hex'),metadata.gzipSha256);
    assert.equal(createHash('sha256').update(raw).digest('hex'),metadata.rawSha256);
    const actual=dumpCppSurfaceSpatial(pool,hash,spots);assert.equal(actual,expected);assert.equal(dumpCppSurfaceSpatial(pool,hash,spots),actual);
    const rows=parseCppSurfaceSpatial(actual);assert.equal(rows.length,11);assert.equal(rows[2][2].length,24000*50*2);assert.equal(rows[6].length,65536+3);
});

test('공간 관측은 형식·물리 길이·해시 및 삭제 기록 손상을 거부한다',()=>{
    const {pool,hash,spots}=makeSpatial(),text=dumpCppSurfaceSpatial(pool,hash,spots);
    assert.throws(()=>parseCppSurfaceSpatial(text.replace('surface_spatial\t1','surface_spatial\t2')),/판번호/u);
    assert.throws(()=>parseCppSurfaceSpatial(text.replace('poolBytes\t1200000','poolBytes\t1199999')),/BYTE/u);
    assert.throws(()=>parseCppSurfaceSpatial(text.replace('deletions\t0\t20','deletions\t0\t19')),/삭제/u);
    assert.throws(()=>parseCppSurfaceSpatial(text.replace('hash\t3\t256','hash\t3\t255')),/해시/u);
    assert.throws(()=>dumpCppSurfaceSpatial(pool,{},spots),/owner/u);
});

test('Python 공간 관측기는 독립 C++ 원문과 손상된 꼬리를 검사한다',()=>{
    const result=spawnSync(PYTHON,['-X','utf8',fileURLToPath(new URL('./surface-spatial-observation-python.py',import.meta.url))],{encoding:'utf8',windowsHide:true}); // 프로세스는 파서만 실행한다.
    assert.ifError(result.error);assert.equal(result.status,0,result.stdout+result.stderr);
});
