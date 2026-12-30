// 일반 State7 후반의 실제 Zone/Clock/옵션과 외부 부모 확정을 구분해 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {generalBattleBeginInput,generalBattleBeginScene,runGeneralBattleBegin} from './general-battle-login-begin-support.mjs';
import {RawLocalMissionState} from '../../webpj/www/core/raw-local-mission-state.js';

test('Zone 없는 client는 미션 명단·서버 시각/밀도를 합성하지 않고 현재7에서 즉시8만 요청한다',()=>{
    const s=generalBattleBeginScene(generalBattleBeginInput(0));try{const before=s.snapshot();s.run();const after=s.snapshot();assert.equal(after.request.consumed,true);assert.equal(after.registered5,false);assert.deepEqual(after.clock,before.clock);assert.deepEqual(after.random,before.random);assert.deepEqual(after.density,before.density);assert.equal(after.known,0);assert.equal(after.ui,2);assert.equal(after.activityEnd,110.25);assert.equal(s.context.local.state().current[0],7);assert.equal(s.context.local.state().immediate[0],8);assert.equal(s.context.local.state().immediate[1],20);assert.equal(s.context.local.state().next[32],77);assert.equal(s.context.local.state().immediate[32],88);assert.equal(s.session.localConnectionReady(),false);}finally{s.dispose();}
});

test('실제 소유 Zone 설치/반납 뒤 서버 시각 등록·표본 보존과 현재 Player/Core·밀도 난수가 이어진다',()=>{
    const s=generalBattleBeginScene(generalBattleBeginInput(2));try{const before=s.snapshot();s.run();const after=s.snapshot();assert.equal(after.server,true);assert.equal(after.boss,true);assert.equal(after.request.zoneToken,0);assert.deepEqual(after.copies,[{token:1,bytes:null}]);assert.equal(s.context.local.state().current[32],0);assert.equal(s.context.local.state().next[32],0);assert.equal(s.context.local.state().immediate[32],88);assert.equal(after.registered5,true);assert.deepEqual(after.clock,[0x12345678,1,13,0,0,14.25]);assert.equal(after.samples,before.samples);assert.notDeepEqual(after.random,before.random);assert.equal(after.known,0);assert.equal(after.owner,1);assert.equal(after.templateOwner,1);}finally{s.dispose();}
});

test('Zone 설치 복귀 뒤 현재 token을 반납하며 최초 token·취소 소유권을 임의로 같이 지우지 않는다',()=>{
    const moved=runGeneralBattleBegin(32);assert.equal(moved.error,'none');assert.equal(moved.result.request.zoneToken,1);assert.notEqual(moved.result.copies[0].bytes,null);assert.equal(moved.result.copies[1].bytes,null);
    const invalid=runGeneralBattleBegin(43);assert.equal(invalid.error,'range');assert.equal(invalid.result.request.consumed,false);assert.notEqual(invalid.result.copies[0].bytes,null);assert.notEqual(invalid.result.copies[1].bytes,null);assert.equal(invalid.result.registered5,false);assert.equal(Buffer.from(invalid.result.state,'hex').readUInt32LE(432+128),999);assert.equal(invalid.events.at(-1),'serve:6801');
    const other=runGeneralBattleBegin(41);assert.equal(other.result.request.zoneToken,2);assert.equal(other.result.copies[0].bytes,null);assert.equal(other.result.copies[1].bytes,'010203');
});

test('중간 실패는 소비·PlayerKnown·UI·기한·즉시8의 실제 접두만 보존한다',()=>{
    const renderer=runGeneralBattleBegin(25);assert.equal(renderer.error,'hook:renderer');assert.equal(renderer.result.request.consumed,true);assert.equal(renderer.result.known,renderer.input.known);assert.equal(renderer.result.ui,0);
    const ui=runGeneralBattleBegin(26);assert.equal(ui.result.known,0);assert.equal(ui.result.ui,2);assert.equal(ui.result.activityEnd,ui.input.activityEnd);
    const unselected=runGeneralBattleBegin(38);assert.equal(unselected.error,'none');const density=generalBattleBeginScene(generalBattleBeginInput(38));try{density.owner.core.processState.server=true;assert.throws(()=>density.run(),RangeError);const result=density.snapshot();assert.equal(result.request.consumed,true);assert.equal(result.activityEnd,110.25);assert.deepEqual(density.events,['renderer','ui:2','wall']);assert.equal(Buffer.from(result.state,'hex').readUInt32LE(288),8);}finally{density.dispose();}
});

test('복구/일반 선택은 UI 복귀 뒤 현재 표식을 재조회하고 선택한 진행 창만 연다',()=>{
    const changed=runGeneralBattleBegin(39);assert.equal(changed.error,'none');assert.equal(changed.result.saved,true);assert.deepEqual(changed.events,['renderer','ui:2','wall','reconnect','progress:ReconnectStarting:0','palette']);
    const changedBack=runGeneralBattleBegin(40);assert.equal(changedBack.result.saved,true);assert.equal(changedBack.events.at(-2),'progress:ReconnectStarting:0');
});

test('실제 외부 State 부모가7을 확정한 다음 같은 즉시8에서 접속 요청과 다음9를 예약한다',()=>{
    const s=generalBattleBeginScene(generalBattleBeginInput(0));try{const local=s.context.local,b=local.state(),calls=[];b.current[0]=0;b.next[0]=7;b.next[31]=6801;b.phase[0]=6;
        const globals={player:s.owner.playerState,missionPost:false,get savedGame(){return local.savedGame().value;},get connectEnd(){return local.connectEnd().value;},set connectEnd(value){local.connectEnd().value=value;}}; // 원문 현재 기한/복구 표식을 같은 Client에 빌린다.
        const parent=new RawLocalMissionState(b,globals,{logState:(value)=>calls.push(['state',value]),wallSeconds:()=>100.25,progress:(kind,value)=>calls.push([kind,value]),connectServer:(address,port)=>{assert.equal(b.phase[0],7);calls.push(['connect',address.length,port]);}});
        parent.pollStarting(()=>s.run());assert.equal(b.phase[0],8);assert.equal(b.old[0],7);assert.equal(b.current[0],0);assert.equal(b.next[0],9);assert.equal(b.immediate[0],0);assert.equal(local.connectEnd().value,130.25);assert.deepEqual(calls,[['state',7],['state',8],['Connecting',0],['connect',20,6801]]);assert.equal(s.owner.playerState.playerKnown,0);assert.equal(s.session.localConnectionReady(),false);
    }finally{s.dispose();}
});

// CPP 실제 Login 몸체의 전체 입력/출력/효과와 관측 도구의 불변 출처다.
const fixture=new URL('./fixtures/general-battle-begin-cpp-20261205.jsonl',import.meta.url),data=fs.readFileSync(fixture),metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sha=(value)=>createHash('sha256').update(value).digest('hex');
test('CPP44사례의 전체 관측과 직접 몸체/접근 공개 도구 해시가 보존된다',()=>{
    assert.equal(rows.length,44);assert.equal(metadata.cases,44);assert.equal(sha(data),metadata.sha256);assert.match(metadata.exposureHeaderSha256,/^[a-f0-9]{64}$/u);assert.deepEqual(rows.map((row)=>row.id),Array.from({length:44},(_,index)=>index));
    for(const [name,hash] of Object.entries(metadata.sources)){assert.match(hash,/^[a-f0-9]{64}$/u);if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name);} // CPP 해시는 실행 빌드 출처이며 다른 OS의 원문 개행 차이를 제품 변경으로 세지 않는다.
});
// 관측 행마다 Login State7 후반 비교 시험을 만든다.
for(const row of rows)test('CPP 실제 일반 Login State7 후반 '+row.id,()=>{
    assert.deepEqual(runGeneralBattleBegin(row.id),{input:row.input,result:row.result,error:row.error,events:row.events});
}); // State720/Player1620/동맹324/Core·이름·옵션·표본2240BYTE와 token/장치·부분 실패를 마스킹 없이 비교한다.
