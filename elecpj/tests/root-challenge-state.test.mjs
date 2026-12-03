// 실제 CPP CCh 생성자의 전체2b80BYTE·최초/재사용 geometry float32 저장 비트를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {createRootChallengeGeometry,constructRootChallengeState,resetRootChallengeState,ROOT_CHALLENGE_BYTES} from '../src/root/challenge-state.js';

// 실제 CPP probe와 같은 입력 전역이다. 기대 좌표/기록은 독립 TSV에서 읽는다.
function geometry(mode) { const current=createRootChallengeGeometry();current.grid[0].set([1.25,-2.5]);current.ring[0].set([3.5,-4.75]);if(mode===2){current.initialized=7;current.width=-13;current.height=29;current.radii.set([11.5,12.5]);current.origin.set([13.5,14.5]);}return current; }
// 실제 float32 typed view의 저장 비트만 관측한다.
const bits=(point,index)=>new DataView(point.buffer,point.byteOffset,point.byteLength).getUint32(index*4,true);

test('실제 CPP3사례의 전체 CCh BYTE·162행 좌표/상태가 IEEE 저장 비트까지 같다',()=>{
    const fixture=fs.readFileSync(new URL('./fixtures/root-challenge-state-cpp-20261203.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/root-challenge-state-cpp-20261203.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').trimEnd().split(/\r?\n/u).map((row)=>row.split('\t'));assert.equal(rows.length,162);assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),meta.fixtureSha256);let current,bytes;
    // 생성자 출력을 행 순서로 읽으며 기대값을 JS 계산으로 다시 만들지 않는다.
    for(const row of rows){
        if(row[0]==='case'){const mode=Number(row[1]);current=geometry(mode);bytes=Uint8Array.from({length:ROOT_CHALLENGE_BYTES},(_,at)=>(at*37+mode*11)&255);constructRootChallengeState(bytes,current);assert.equal(current.initialized,Number(row[2]));assert.equal(current.width,Number(row[3]));assert.equal(current.height,Number(row[4]));}
        else if(row[0]==='bytes')assert.equal(Buffer.from(bytes).toString('hex'),row[1]);
        else{const point=row[0]==='grid'||row[0]==='ring'?current[row[0]][Number(row[1])]:current[row[0]];assert.equal(bits(point,0),Number(row[2]),row[0]+row[1]+' x');assert.equal(bits(point,1),Number(row[3]),row[0]+row[1]+' y');}
    }
});

test('Reset은 주변 view와 미작성 마지막DWORD를 보존하고 실제 폭 오류는 앞선 물리를 쓰지 않는다',()=>{
    const storage=new Uint8Array(ROOT_CHALLENGE_BYTES+16).fill(0xa5),view=storage.subarray(7,7+ROOT_CHALLENGE_BYTES);resetRootChallengeState(view);assert.ok(view.subarray(0,0x2b7c).every((byte)=>byte===0));assert.deepEqual([...view.subarray(0x2b7c)],[165,165,165,165]);assert.deepEqual([...storage.subarray(0,7)],Array(7).fill(165));assert.deepEqual([...storage.subarray(7+ROOT_CHALLENGE_BYTES)],Array(9).fill(165));const short=new Uint8Array(ROOT_CHALLENGE_BYTES-1).fill(17);assert.throws(()=>resetRootChallengeState(short),/2b80BYTE/u);assert.ok(short.every((byte)=>byte===17));
});

test('같은 프로세스 geometry는 다음 CCh 생성에서도 초기화되지 않으며 Reset 앞선 효과를 유지한다',()=>{
    const current=geometry(0),bytes=new Uint8Array(ROOT_CHALLENGE_BYTES).fill(255);constructRootChallengeState(bytes,current);current.ring[2][0]=-77.5;current.grid[3][1]=123.25;const ring=current.ring[2],grid=current.grid[3];constructRootChallengeState(new Uint8Array(ROOT_CHALLENGE_BYTES),current);assert.equal(current.ring[2],ring);assert.equal(current.grid[3],grid);assert.equal(ring[0],-77.5);assert.equal(grid[1],123.25);const broken=new Uint8Array(ROOT_CHALLENGE_BYTES).fill(255);assert.throws(()=>constructRootChallengeState(broken,null));assert.ok(broken.subarray(0,0x2b7c).every((byte)=>byte===0));assert.equal(broken[0x2b7c],255);
});
