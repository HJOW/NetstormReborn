// 공개 CPP Battle의 현재 Core 갱신 결과를 같은 장기 Player/캐시와 실제 가상 Count로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeFortCoreRefreshCase} from './native-fort-core-refresh-support.mjs';
// 빈 결과도 CPP와 같은 전체 BYTE 표기로 보존한다.
function hex(bytes) { return bytes.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP Native Core 갱신23사례의 현재 포인터/기술 bit·다이스 하한·진단 후 변경/부분 실패가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-fort-core-refresh-cpp-20261205.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-fort-core-refresh-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.sha256);let current,name,count=0;
    for(const line of bytes.toString('utf8').trimEnd().split('\n')){const row=line.split('\t');if(row[0]==='case'){name=row[1];current=nativeFortCoreRefreshCase(name);count++;assert.equal(current.trace?Buffer.from(current.trace).toString('hex'):'-',row[2],name+' trace');}else if(['player','cache','current'].includes(row[0]))assert.equal(hex(current[row[0]]),row[1],name+' '+row[0]);else if(row[0]==='saved'){assert.equal(row[1]==='-',current.failed,name+' CoreData 저장 도달');if(!current.failed){assert.equal(row[1].length/2,276,name+' CPP CoreData 전체 길이');assert.equal(row[1].slice(0,20),hex(current.player),name+' 고정 Player 접두');}}else if(row[0]==='outer')assert.equal(row[1]!=='-',current.failed,name+' 공개 부모 실패');else assert.fail('미등록 CPP 관측 행:'+row[0]);} // CoreData의 seed/SP 본문 바이트 대조는 후속 writer 단위에 남긴다.
    assert.equal(count,23);
});
