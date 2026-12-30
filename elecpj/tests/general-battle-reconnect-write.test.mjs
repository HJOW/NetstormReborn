// 실제 CPP Session 저장 writer의 전체 파일 요청·전역·SP 진단과 실제 Front 타이머 인계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {gunzipSync} from 'node:zlib';
import {replayGeneralReconnectWrite,generalReconnectWriteScene} from './general-battle-reconnect-write-support.mjs';
import {GeneralBattleSessionLoginFront} from '../src/network/general-battle-session-login-front.js';
import {writeSavedState,pollSavedStateWrite,observeSavedStateWrite} from '../src/network/raw-saved-state-write.js';
// 관측 원문/가역 압축/수집·독립 입력 출처를 고정하며 제품 JS는 수정 가능하게 둔다.
const fixture=new URL('./fixtures/general-battle-reconnect-write-cpp-20261206.jsonl.gz',import.meta.url),archive=fs.readFileSync(fixture),raw=gunzipSync(archive),meta=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=raw.toString('utf8').trimEnd().split('\n').map(line=>JSON.parse(line)),sha=value=>createHash('sha256').update(value).digest('hex');
test('CPP 실제 Session writer32사례와 전체 원문/출처를 보존하며 반납 오류가 없다',()=>{
    assert.equal(rows.length,32);assert.equal(meta.cases,32);assert.equal(meta.stderr,'');assert.equal(sha(raw),meta.sha256);assert.equal(sha(archive),meta.archiveSha256);assert.deepEqual(rows.map(row=>row.id),Array.from({length:32},(_,id)=>id));
    for(const [name,hash] of Object.entries(meta.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // CPP 해시는 관측 빌드 출처이며 JS 관측/입력은 현재 BYTE로 대조한다.
});
// 관측 행마다 재접속 저장 writer 비교 시험을 만든다.
for(const row of rows)test('CPP 실제 재접속 writer '+row.id,()=>{
    assert.deepEqual(replayGeneralReconnectWrite(row),{input:row.input,result:row.result,error:row.error,events:row.events});
}); // State720/Player1620·Core/이름/복구·난수/SP/진단과976BYTE 또는 부분 파일을 마스킹 없이 비교한다.

test('실제 General Front 타이머는 값형 File 장치로 같은 Session을 저장하고 반납 뒤 콜백을 거부한다',()=>{
    const row=rows[0],s=generalReconnectWriteScene(row.input),dispatch=s.effects.transport.dispatch,lease=dispatch.registrations.bindSession(s.session);let front;
    try{
        const transport={...s.effects.transport,detachSession:()=>lease.detach(),callbacksActive:()=>dispatch.registrations.connectionCallbackActive()};front=new GeneralBattleSessionLoginFront(s.owner,{...s.effects,transport,reconnectFile:s.hooks},s.session,s.request);
        s.hooks.open=()=>assert.fail('생성 뒤 외부 서비스 그릇은 값형 File 사본을 바꾸지 않는다');const save=front.timer.hooks.saveReconnect;save();assert.deepEqual(s.snapshot(),row.result);assert.deepEqual(s.events,row.events);
        front.dispose();s.events.length=0;assert.throws(save,/반납한 일반 Login/u);assert.deepEqual(s.events,[]);
    }finally{front?.dispose();lease.detach();s.dispose();}
});

test('저장 writer 자연 관문과 잘못된 비동기 파일 장치는 조회/전역을 앞당기지 않는다',async()=>{
    assert.doesNotThrow(()=>writeSavedState({missionPost:()=>true},{}));assert.doesNotThrow(()=>writeSavedState({missionPost:()=>false,playerKnown:()=>false},{}));let diagnosed=0,closed=0;
    assert.throws(()=>writeSavedState({missionPost:()=>false,playerKnown:()=>true},{diagnose:()=>{diagnosed++;},open:()=>Promise.reject(new Error('잘못된 비동기 open')),close:()=>{closed++;}}),/동기 호출/u);await new Promise(setImmediate);assert.equal(diagnosed,1);assert.equal(closed,0);
    let ended;const failure=new Error('실제 writer 실패');assert.throws(()=>observeSavedStateWrite({observationBegin:()=>{throw new Error('관찰 시작 실패');},observationEnd:(returned)=>{ended=returned;throw new Error('관찰 끝 실패');}},()=>{throw failure;}),error=>error===failure);assert.equal(ended,false);
});

test('원문 저장 Poll의 비전투/기한·두 wall 재조회/저장 실패와 missed 주기를 보존한다',()=>{
    const deadline={value:5},events=[];pollSavedStateWrite(()=>false,deadline,()=>assert.fail('비전투 wall'),()=>assert.fail('비전투 저장'));assert.equal(deadline.value,5);
    pollSavedStateWrite(()=>true,deadline,()=>4,()=>assert.fail('미만료 저장'));assert.equal(deadline.value,5);
    const walls=[5,101.25];pollSavedStateWrite(()=>true,deadline,()=>{events.push('wall');return walls.shift();},()=>{events.push('save');deadline.value=-999;});assert.deepEqual(events,['wall','save','wall']);assert.equal(deadline.value,111.25);
    deadline.value=-100;let calls=0;pollSavedStateWrite(()=>true,deadline,()=>1000,()=>{calls++;});assert.equal(calls,1);assert.equal(deadline.value,1010);
    deadline.value=7;assert.throws(()=>pollSavedStateWrite(()=>true,deadline,()=>7,()=>{deadline.value=8;throw new Error('실제 저장 실패');}),/실제 저장 실패/u);assert.equal(deadline.value,8);
});
