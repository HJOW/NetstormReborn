// 수정 없는 CPP 수신기·실제 등록/소유 복제의 전체 관측과 같은 입력/외부 효과를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {replayStateBattleStart} from './state-battle-start-support.mjs';
// 독립 관측 BYTE와 고정 출처를 읽고 JSONL 순서도 검사한다.
const fixture=new URL('./fixtures/state-battle-start-cpp-20261205.jsonl',import.meta.url),data=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(value)=>createHash('sha256').update(value).digest('hex');
// 공개 진입점의 선택·실패 위치와 외부 효과의 의미를 CPP 사례 번호와 연결한다.
const names=['observer 방향0 NULL','observer 인원0','observer 인원1','observer 인원8','진단 뒤 인원 재조회','255 진단 복귀','짧은 observer 입력','방향 DWORD 상위비트','누락 observer 진단','observer 진단 예외','Zone 기본 수신','Zone 기록','상위비트 checking 진단','관전자 phase33','진단·observer 연속 변경','실제 복제 뒤 현재 전역 변경','복제 후 예외의 실제 소유 장부','누락 복제 장치','Zone 누락 기록 장치','Zone 기록 예외','첫 연결 정리 예외','짧은 복제 observer','실제 미등록 packet 종류','NULL 복제 토큰0','비NULL 빈 복제','Zone 카운터 감김','실제 선행 할당3개','같은 Zone 수신 반복','복제 observer 진단 누락','상태 진단 누락의 앞단 실패','phase29 checking 전체 DWORD','인원8 실제583BYTE 복제','server 관문의 NULL 무접근','Zone 예약 관문의 빈 입력 무접근','Peer 직접 Run','Peer 기록','Peer 진단 뒤 현재 값','Peer 관전자 phase33','기록 중 주소·포트·Run 교체','누락 직접 Run의 앞선 효과','직접 Run 예외','기록 후 짧은 주소','기록ID 물리 부족','NUL 없는60BYTE 부분 쓰기','주소 끝 쓰기 물리 부족','59BYTE 주소와 마지막 NUL','주소 첫 NUL','Peer 상태 진단 누락','기록 DWORD 상위비트','Peer 누락 기록 장치','빈 Peer 주소','같은 Peer 수신 반복','직접 Run의 현재/다음 상태 변경','진단 뒤 기록·포트 선택','Peer NULL 물리 부족','기록 장치보다 먼저 ID 읽기'];

test('CPP56사례와 관측·재생 출처 해시가 보존된다',()=>{
    assert.equal(rows.length,56);assert.equal(names.length,56);assert.equal(metadata.cases,56);assert.equal(sha(data),metadata.sha256);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:56},(_,index)=>index));
    for(const name of ['RawStateBattleStart.cpp','RawPacketCopy.cpp','PacketRegistrationTable.cpp','RawPacketDispatch.cpp'])assert.ok(metadata.sources['cpppj/src/o/'+name]); // 실제 수신기와 소유/등록 경로를 함께 컴파일한 출처다.
    for(const [name,hash] of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // 원시 CPP/라이브러리 해시는 컴파일 출처다. OS 체크아웃의 CRLF/LF는 이식 차이로 세지 않고 고정 LF 관측/재생 입력만 직접 검사한다.
});

// CPP 관측 행마다 시험을 만들어 상태 시작의 결과, 오류, 호출 순서를 대조한다.
for(const row of rows)test('CPP 상태 시작 '+row.id+': '+names[row.id],()=>{
    assert.deepEqual(replayStateBattleStart(row),{result:row.result,error:row.error,events:row.events});
}); // 전체720BYTE 상태/600BYTE 패킷·실제 소유 할당과 현재 스칼라·호출/부분 실패를 마스킹 없이 비교한다.

test('비영 byteOffset·signed DWORD 뷰의 전체 관측과 양쪽 보호 BYTE가 보존된다',()=>{
    for(const id of [0,14,15,16,26,27,31,36,38,43,44,45,52,55]){const guards=[],makeBytes=(hex)=>{const source=Buffer.from(hex,'hex'),whole=new Uint8Array(source.length+32).fill(0xa6),view=whole.subarray(16,16+source.length);view.set(source);guards.push({whole,size:source.length});return view;},row=rows[id];assert.deepEqual(replayStateBattleStart(row,makeBytes,true),{result:row.result,error:row.error,events:row.events});for(const {whole,size} of guards){assert.deepEqual(whole.subarray(0,16),new Uint8Array(16).fill(0xa6));assert.deepEqual(whole.subarray(16+size),new Uint8Array(16).fill(0xa6));}} // 현재/다음 상태와 패킷의 실제 부분 뷰가 인접 BYTE를 침범하지 않는지 확인한다.
});
