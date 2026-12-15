// 기본 JIT를 유지한 반복 호출에서 실제 CRT 출력이 바뀌지 않는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {formatBuildFloat} from '../src/editor/build-record-format.js';

// 원문의 4,096개 숫자 출력을 기본 실행 환경에서 반복 비교한다.
test('건설 기록 float 출력은 기본 JIT의 반복 호출에서도 유지된다',()=>{
    const rows=fs.readFileSync(new URL('./fixtures/build-record-format-cpp-20261216/random.tsv',import.meta.url),'utf8').trimEnd().split(/\r?\n/u),view=new DataView(new ArrayBuffer(4));
    assert.equal(rows.length,4096);
    for(let round=0;round<50;round+=1) { // 실행 중 최적화된 뒤에도 같은 문자열을 검사한다.
        for(const row of rows) { // 각 원문 입력을 그대로 읽는다.
            const [bits,expected]=row.split('\t');view.setUint32(0,Number.parseInt(bits,16),true);
            assert.equal(formatBuildFloat(view.getFloat32(0,true)),expected,round+':'+bits);
        }
    }
});
