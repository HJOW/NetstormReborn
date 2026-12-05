// CPP 실제 Login 완료의24사례/26호출을 전체 현재 물리와 실제 metadata 요청까지 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {gunzipSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import {generalCompletionCase} from './general-battle-completion-support.mjs';
import {generalBattleBeginInput,generalBattleCompletionScene} from './general-battle-completion-scene.mjs';

// 압축은 원문 관측 바이트의 가역 보관이며 입력/결과의 필드를 생략하지 않는다.
test('CPP 일반 Login 완료24사례/26호출의 Core·모든35섹션·Player·현재 시계/스펠·metadata·부분 실패가 같다',()=>{
    const archive=fs.readFileSync(new URL('./fixtures/general-battle-completion-cpp-20261206.jsonl.gz',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/general-battle-completion-cpp-20261206.jsonl.gz.json',import.meta.url),'utf8')),data=gunzipSync(archive),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');assert.equal(sha(archive),meta.archiveSha256);assert.equal(sha(data),meta.sha256);
    const rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line));let at=0;
    for(let id=0;id<24;id++){const actual=generalCompletionCase(id);for(const row of actual)assert.deepEqual(row,rows[at++],'사례'+id+' 호출'+row.pass);} // 반복과 재시도는 같은 실제 owner에서 계속한 결과를 비교한다.
    assert.equal(at,26);assert.equal(rows.length,26);assert.equal(meta.cases,24);assert.equal(meta.calls,26);assert.equal(meta.bytes,data.length);assert.equal(meta.archiveBytes,archive.length);
    for(const[name,hash]of Object.entries(meta.sources))if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name); // 실제 관측/독립 입력 원문의 출처도 고정한다.
});

// 실제 타이머가 보유한 콜백도 반납 뒤 낡은 World/Core/Template에 접근하지 못한다.
test('실제 일반 Login 타이머의 완료 콜백은 Front/Session 반납 뒤 거부된다',()=>{
    const s=generalBattleCompletionScene(generalBattleBeginInput(0)),invoke=s.front.timer.hooks.initializeGeneral;
    s.dispose();assert.throws(()=>invoke(),/반납/u);
});
