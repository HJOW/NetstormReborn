// 실제 CPP 준비→전체 snapshot의15사례/17호출과 파일·부분 상태를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortDescendSnapshotCase} from './native-fort-descend-snapshot-support.mjs';

// 호스트 경로/오류 문구를 결과로 합성하지 않고 전체 실제 행을 비교한다.
test('CPP Native FortDescend와 전체 저장15사례/17호출의 모든35섹션·지도·현재값·실제 파일이 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-descend-snapshot-cpp-20261206.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-descend-snapshot-cpp-20261206.tsv.json',import.meta.url),'utf8')),sha=(value)=>createHash('sha256').update(value).digest('hex');
    assert.equal(sha(bytes),meta.sha256);let current=[],index=0,name='',cases=0,calls=0,rows=0,warnings=0;
    // 기대 파일의 각 행을 돌며 경고 행, 사례 시작, 관측 행을 구분해 대조한다.
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){
        const row=line.split('\t');rows++;
        if(line==='WARNING: You cannot descend with a read-only fort.'){
            assert.equal(name,'last');assert.equal(index,current.length);warnings++;continue;
        } // CPP 콘솔의 실제 경고는 별도 한 행으로 검증하며 다음 read-only의 warning BYTE도 전부 비교한다.
        if(row[0]==='case'){calls++;if(row[2]==='0'){assert.equal(index,current.length,name+' 이전 전체 행');name=row[1];current=nativeFortDescendSnapshotCase(name).map((values)=>values.map(String));index=0;cases++;}}
        const actual=current[index++];assert.ok(actual,name+' 실제 행 존재');assert.equal(actual.length,row.length,name+' '+row[0]+' 열 수');
        // case 행은 다음 사례를 실행해 실제 행을 준비하고, 그 밖의 행은 현재 실제 행과 비교한다.
        for(let field=0;field<row.length;field++){
            // 한 행의 모든 열을 비교하며, 긴 값은 처음 다른 위치와 길이만 알린다.
            if(actual[field]!==row[field]&&row[field].length>512){let at=0;while(at<row[field].length&&actual[field][at]===row[field][at])at++;assert.fail(name+' '+row[0]+' 열'+field+' 전체 BYTE 문자열 차이 위치'+at+' / 길이'+actual[field].length+','+row[field].length);}
            assert.equal(actual[field],row[field],name+' '+row[0]+' 열'+field);
        } // 출력만 첫 차이 위치로 제한하며 기대값/전체 물리는 바꾸지 않는다.
    } // 정상/반복·지역/정책 오류·snapshot 부분 실패·재시도도 동일한 행으로 비교한다.
    assert.equal(index,current.length);assert.equal(warnings,1);assert.equal(cases,15);assert.equal(calls,17);assert.equal(rows,1480);assert.equal(meta.cases,cases);assert.equal(meta.calls,calls);assert.equal(meta.rows,rows);
    for(const[path,hash]of Object.entries(meta.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(path.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+path,import.meta.url))),hash,path);} // 관측/재생 출처 원문도 고정한다.
});
