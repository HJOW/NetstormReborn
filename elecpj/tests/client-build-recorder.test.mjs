// 실제 기록기 수명과 도달한 파일·시계 장치의 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {BuildRecorder} from '../src/editor/build-recorder.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {ClientSubscriberGlobals} from '../../webpj/www/core/client-subscriber-globals.js';
import {ClientTraceGlobals} from '../../webpj/www/core/client-diagnostics.js';

// 원본 단축키 관문과 실제 쓰기 뒤 다시 읽은 게임 시각을 분리한다.
test('기록 시작·배치·레이블·종료는 같은 장기 소유자와 장치를 사용한다',()=>{
    const cursor={recorder:0,recording:0},state={lastBuildRecordTime:0,buildRecord:null},events=[],times=[2.25,2.75,3,4.5,4.75],lease={displayName:'0.rec'};
    const recorder=new BuildRecorder(cursor,{state,gameTime:()=>{const value=times.shift();events.push(['time',value]);return value;},
        device:{open:()=>{events.push(['open']);return lease;},append:(token,bytes)=>{events.push(['append',token,Buffer.from(bytes).toString('latin1')]);return false;},close:(token)=>{events.push(['close',token]);return false;}},
        log:(text)=>events.push(['log',text])});
    assert.equal(cursor.recorder,1);
    for(const [code,options] of [[0x750000,{paused:false,special:true}],[0x90750000,{paused:false,special:true}],[0x10750000,{paused:true,special:true}],[0x10750000,{paused:false,special:false}]]) { // 선택되지 않은 관문은 장치를 호출하지 않는다.
        assert.equal(recorder.key(code,options),false);
    }
    assert.deepEqual(events,[]);assert.equal(recorder.key(0x10750000,{paused:false,special:true}),true);assert.equal(cursor.recording,1);
    assert.throws(()=>recorder.record(2,'bridge',1,2,0,0),/식별자/u);
    recorder.record(1,'bridge',1,2,0xffffffff,2);recorder.label('note',3,4);recorder.record(1,'tower',5,6,0,1);
    const lines=events.filter(item=>item[0]==='append').map(item=>item[2]);
    assert.match(lines[0],/delta=0\.500000\n$/u);assert.match(lines[1],/^RLnote .*delta=0\.000000\n$/u);assert.match(lines[2],/delta=1\.500000\n$/u);
    assert.equal(state.lastBuildRecordTime,4.75);assert.equal(recorder.key(0x38750000,{paused:false,special:true}),true);assert.equal(cursor.recording,0);
    assert.throws(()=>recorder.label('note',0,0),/파일 없음/u);
    assert.deepEqual(events.map(item=>item[0]),['time','open','log','time','append','time','append','time','append','time','log','close']);
    recorder.dispose();assert.equal(cursor.recorder,0);assert.throws(()=>recorder.record(1,'x',0,0,0,0),/식별자/u);
});

// 열기 실패는 이미 읽은 시각을 제외하고 활성 플래그와 파일을 만들지 않는다.
test('기록 파일 열기 실패는 활성으로 바꾸지 않는다',()=>{
    const cursor={recorder:0,recording:0},state={lastBuildRecordTime:0,buildRecord:null},failure=new Error('열기 실패'),recorder=new BuildRecorder(cursor,{state,gameTime:()=>7,device:{open:()=>{throw failure;}},log:()=>{}});
    assert.throws(()=>recorder.key(0x10750000,{paused:false,special:true}),error=>error===failure);assert.equal(cursor.recording,0);assert.equal(state.lastBuildRecordTime,7);
    assert.throws(()=>recorder.record(1,'x',0,0,0,0),/파일 없음/u);recorder.dispose();
});

// 최초 기록 로그 실패 뒤 재시작은 이전에 열린 파일을 새 파일 공개 뒤 반납한다.
test('시작 로그 실패 뒤 재시도는 이전 파일을 반납한다',()=>{
    const cursor={recorder:0,recording:0},state={lastBuildRecordTime:0,buildRecord:null},closed=[],files=[{displayName:'0.rec'},{displayName:'1.rec'}];let logs=0;
    const recorder=new BuildRecorder(cursor,{state,gameTime:()=>2,device:{open:()=>files[logs],close:(file)=>closed.push([file,state.buildRecord])},log:()=>{if(logs++===0)throw new Error('로그 실패');}});
    assert.throws(()=>recorder.key(0x10750000,{paused:false,special:true}),/로그 실패/u);
    assert.equal(cursor.recording,0);assert.equal(state.buildRecord,files[0]);
    assert.equal(recorder.key(0x10750000,{paused:false,special:true}),true);assert.deepEqual(closed,[[files[0],files[1]]]);
    recorder.dispose();assert.equal(state.buildRecord,null);
});

// 실제 Client의 Session 대여·반납은 기록 중인 동일 커서와 진단 소유자를 유지한다.
test('실제 Client의 World 교체는 열린 기록기 수명을 유지한다',()=>{
    const gameplay=new ClientGameplayGlobals(new ClientSubscriberGlobals()),state=new ClientTraceGlobals();state.buildRecord=null;
    const file={displayName:'0.rec'},recorder=new BuildRecorder(gameplay.cursor,{state,gameTime:()=>1,device:{open:()=>file,close:()=>{}},log:()=>{}});
    recorder.key(0x10750000,{paused:false,special:true});const lease=gameplay.acquire();lease.release();
    assert.equal(gameplay.cursor.recorder,1);assert.equal(gameplay.cursor.recording,1);assert.equal(state.buildRecord,file);
    recorder.dispose();
});
