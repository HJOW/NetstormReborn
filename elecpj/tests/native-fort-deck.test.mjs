// 실제 공개 Native Battle의 Deck 접두와 같은 장기 메모리/기존 writer 조합을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortDeckCase} from './native-fort-deck-support.mjs';

// 전체 BYTE와 빈 관측을 같은 형식으로 표현한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP Native Deck31사례의 전체352BYTE·공장/금지표·진단 재조회·압축·저장 접두와 부분 실패가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-deck-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-deck-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortDeckCase(name);count++;assert.deepEqual([Number(current.failed),current.trace?Buffer.from(current.trace).toString('hex'):'-'],[Number(row[2]),row[3]],name);}else if(row[0]==='deck'||row[0]==='saved')assert.equal(hex(current[row[0]]),row[1],name+' '+row[0]);else if(row[0]==='outer'){assert.notEqual(row[1],'-',name+' 전체 Native는 후단에서 중단');assert.equal(Number(row[2]),Number(!current.failed),name+' 뒤따른 Terr00 생성 수명');}else assert.fail('미등록 CPP 관측 행:'+row[0]);} // 각 사례의 전체 원문 결과를 비교하며 전체 저장 완료로 세지 않는다.
    assert.equal(count,31);
});
