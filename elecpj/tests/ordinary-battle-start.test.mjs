// 수정 없는 CPP가 출력한 전체 BYTE·현재 전역·호출 순서·부분 실패를 같은 명시 입력으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {replayOrdinaryBattleStart} from './ordinary-battle-start-support.mjs';
// 관측 원문과 불변 해시/소스 출처를 각각 읽는다.
const fixture=new URL('./fixtures/ordinary-battle-start-cpp-20261205.jsonl',import.meta.url),data=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(value)=>createHash('sha256').update(value).digest('hex');
// 각 CPP 입력이 선택한 공개 의미이며 fixture의 순서/개수도 별도로 검사한다.
const names=['미선택 장치의 client 시작','현재 server 미도착 정리·팀','실제 전투의 스펠 수/기한','비전투 스펠 기본3','Core32700 상한','Core unsigned65535','반복 Core 주소와 최종 WORD 감김','Core/통지 뒤 현재 owner·server','송신 뒤 다음 Player/옵션·server','로그·게임시각 효과 뒤 현재 예약','팀 요청 뒤 현재 Player/옵션','누락 로그의 앞선 부분 효과','세 번째 짧은 Core','Core 작성 장치 실패','짧은 Player 표','짧은 옵션 표','누락 동맹 장치','server 비전투 스펠·팀','이전 요청이 바꾼 현재 동맹','생성 뒤 외부 span 교체','생성 뒤 외부 callback 교체','누락 Core 장치','누락 Fort 통지','누락 게임 시각 장치','같은 객체의 반복 Run'];

test('CPP 관측25개와 관측·재생 입력 해시/CPP 출처 기록이 보존된다',()=>{
    assert.equal(rows.length,25);assert.equal(names.length,25);assert.equal(metadata.cases,25);assert.equal(sha(data),metadata.sha256);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:25},(_,index)=>index));
    assert.ok(metadata.sources['cpppj/src/o/RawOrdinaryBattleStart.cpp']);assert.ok(metadata.sources['cpppj/src/o/RawOrdinaryBattleStart.h']);
    for(const [name,hash] of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // 원시 CPP 해시는 컴파일 출처이며 OS 체크아웃의 CRLF/LF 차이를 제품 차이로 세지 않는다. 관측/외부 효과 입력은 LF 고정 원문을 직접 검사한다.
});

// CPP가 출력한 행마다 시험을 만들어 일반 전투 시작의 결과, 오류, 호출 순서를 대조한다.
for(const row of rows)test('CPP 일반 시작 '+row.id+': '+names[row.id],()=>{
    assert.deepEqual(replayOrdinaryBattleStart(row),{result:row.result,error:row.error,events:row.events});
}); // 각 입력의 전체 Player1620/옵션87/Core64와 현재 전역·예외/호출을 비교한다.

test('같은 실제 BYTE 표가 비영 byteOffset의 부분 뷰여도 CPP 결과와 주변 보호 BYTE가 보존된다',()=>{
    for(const id of [2,6,19]){const guards=[],makeBytes=(hex)=>{const source=Buffer.from(hex,'hex'),whole=new Uint8Array(source.length+32).fill(0xa6),view=whole.subarray(16,16+source.length);view.set(source);guards.push({whole,size:source.length});return view;},row=rows[id];assert.deepEqual(replayOrdinaryBattleStart(row,makeBytes),{result:row.result,error:row.error,events:row.events});for(const {whole,size} of guards){assert.deepEqual(whole.subarray(0,16),new Uint8Array(16).fill(0xa6));assert.deepEqual(whole.subarray(16+size),new Uint8Array(16).fill(0xa6));}} // DWORD/WORD를 읽고 쓰는 실제 세 부분 뷰의 양쪽16BYTE를 확인한다.
});
