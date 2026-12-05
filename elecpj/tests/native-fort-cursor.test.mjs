// 실제 CPP 내부 내용물 cursor와 공개 공간 검색의 후보 순서/진단/부분 실패를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortCursorCase} from './native-fort-cursor-support.mjs';

// 빈 문자열도 관측의 명시 빈 표시로 보존한다.
function hex(value) { return value?Buffer.from(value).toString('hex'):'-'; }

test('CPP 저장 cursor28사례의 현재 Content TYPE·선행 next·권한/진단·독립 공간 순서와 실패가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-cursor-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-cursor-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const [kind,name,failed,sequence,trace,type]=line.split('\t');assert.equal(kind,'case');const actual=nativeFortCursorCase(name);assert.deepEqual([Number(actual.failed),hex(actual.sequence),hex(actual.trace),actual.type],[Number(failed),sequence,trace,Number(type)],name);count++;} // 수집된 전체 CPP 사례를 그대로 진행한다.
    assert.equal(count,28);
});
