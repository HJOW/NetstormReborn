// 실제 커서·진단 객체와 보호 장치 사이의 수명 및 권한을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createBuildRecordRuntime} from '../src/platform/build-record-runtime.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientSubscriberGlobals} from '../../webpj/www/core/client-subscriber-globals.js';
import {ClientTraceGlobals} from '../../webpj/www/core/client-diagnostics.js';

// 시계·진단 및 실제 Client 저장 객체를 갖춘 독립 장면이다.
function scene(){
    const calls=[],gameplay=new ClientGameplayGlobals(new ClientSubscriberGlobals()),trace=new ClientTraceGlobals();let now=1,paused=false;
    const app={_clientGameplay:gameplay,_clientTrace:trace,_gameClock:{time:()=>({game:now}),paused:()=>paused},_surfaceStorage:{boardTargetState:{invalid:{x:-10000,y:-10000}}}};
    const host={buildReplay:{startRecord:()=>{calls.push('open');return{token:'one',displayName:'0.rec'};},appendRecord:(token,bytes)=>{calls.push([token,Buffer.from(bytes).toString('latin1')]);return true;},stopRecord:token=>{calls.push(['close',token]);return true;}}};
    return{app,gameplay,trace,calls,runtime:createBuildRecordRuntime(host),setTime:value=>{now=value;},setPause:value=>{paused=value;}};
}

// 다른 special 보조값이 아니라 실제 player 권한만 선택하며 레이블 실패 좌표를 읽는다.
test('동일 Client 권한·기록·현재 실패 좌표와 반납을 잇는다',()=>{
    const s=scene(),{app,gameplay,runtime,calls}=s;runtime.ready(app);assert.equal(gameplay.cursor.recorder,1);
    gameplay.specialAuxiliary=1;assert.equal(runtime.key(app,{code:0x10750000}),false);assert.deepEqual(calls,[]);
    gameplay.player.special=1;s.setPause(true);assert.equal(runtime.key(app,{code:0x10750000}),false);s.setPause(false);
    assert.equal(runtime.key(app,{code:0x10750000}),true);s.setTime(2);runtime.record(app,1,'tower',1,2,0,0);runtime.label(app,'tag');
    assert.match(calls[1][1],/tower .*delta=1\.000000\n$/u);assert.match(calls[2][1],/RLtag \(-10000\.000000, -10000\.000000\)/u);
    runtime.dispose(app);assert.deepEqual(calls.at(-1),['close','one']);assert.equal(gameplay.cursor.recorder,0);runtime.dispose(app);
});

// 다른 Client가 공개될 때 이전 수명을 잘못 사용하지 않는다.
test('같은 앱의 Client 교체와 준비 전 호출을 거부한다',()=>{
    const s=scene();assert.throws(()=>s.runtime.key(s.app,{code:0x10750000}),/수명/u);s.runtime.ready(s.app);
    const previous=s.app._clientTrace;s.app._clientTrace=new ClientTraceGlobals();assert.throws(()=>s.runtime.ready(s.app),/교체/u);assert.throws(()=>s.runtime.dispose(s.app),/수명/u);
    s.app._clientTrace=previous;s.runtime.dispose(s.app);s.runtime.ready(s.app);s.runtime.dispose(s.app);
});

// 파일 장치 부재는 실제 기록이 선택될 때만 실패하고 Client 생성 자체는 유지한다.
test('기록 장치는 실제 시작 시 요구한다',()=>{
    const s=scene(),runtime=createBuildRecordRuntime({});runtime.ready(s.app);assert.equal(s.gameplay.cursor.recorder,1);
    s.gameplay.player.special=1;assert.throws(()=>runtime.key(s.app,{code:0x10750000}),/보호 장치 미연결/u);
    assert.equal(s.gameplay.cursor.recording,0);runtime.dispose(s.app);
});
