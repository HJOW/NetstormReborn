// CPP 공개 본문이 계산한 실제 부분 상태/로그 순서와 장기 canonical 등록을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {receiveChallengeLoginReply,installClientChallengeReplyReceiver} from '../src/network/client-challenge-login-reply.js';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientSubscriberGlobals} from '../../webpj/www/core/client-subscriber-globals.js';
import {RawLocalMissionState} from '../../webpj/www/core/raw-local-mission-state.js';
import {SocketPacketDispatch} from '../src/network/socket-packet-dispatch.js';

test('CPP1Dh 7관측의 성공·0코드·버전 거부·장치 실패·짧은 물리에서 전체 current와 subscriber/로그가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/challenge-reply-cpp-20261205.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/challenge-reply-cpp-20261205.tsv.json',import.meta.url),'utf8'));
    assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);
    for(const row of bytes.toString('utf8').split('\n').filter(Boolean)) { // 빈 마지막 행만 제외하고 마지막 빈 로그 열의 탭은 보존한다.
        const [name,hex,failed,subscriberValue,currentValue,traceValue]=row.split('\t'),state=new ClientLocalStateGlobals().state(),subscriber={value:0x12345678};state.current.fill(0xa5a5a5a5);let trace='',error=false;
        try{receiveChallengeLoginReply(Buffer.from(hex,'hex'),state,subscriber,{log:(text)=>{trace+='log:'+text;if(name==='log-failure')throw new Error('선택된 로그 실패');},version:(major,minor)=>{trace+='version:'+major+':'+minor+';';if(name==='version-failure')throw new Error('선택된 버전 실패');return name!=='denied';},run:()=>{trace+='run:'+state.current[0]+':'+state.current[14]+';';if(name==='run-failure')throw new Error('선택된 Run 실패');}});}catch{error=true;}
        assert.equal(Number(error),Number(failed),name);assert.equal(subscriber.value,Number(subscriberValue),name);assert.equal(Buffer.from(state.current.buffer,state.current.byteOffset,state.current.byteLength).toString('hex'),currentValue,name);assert.equal(Buffer.from(trace).toString('hex'),traceValue,name);
    }
});

test('canonical1Dh는 NULL 연결/다른 phase에서도 실제 subscriber를 쓰고 거부 버전12의 같은 Raw Run을 실행한다',()=>{
    const local=new ClientLocalStateGlobals(),state=local.state(),subscribers=new ClientSubscriberGlobals(),events=[],machine=new RawLocalMissionState(state,{player:{}},{logState:(value)=>events.push(['state',value])}),dispatch=new SocketPacketDispatch({now:()=>0,record:()=>{},terminate:()=>{},close:()=>{},release:()=>{}}),menu={showNativePacketTell:(value)=>events.push(['tell',value]),runNativePacketState:()=>machine.run()};
    const client={localStateGlobals:()=>local,gameplayGlobals:()=>({subscribers:()=>subscribers}),menu:()=>menu,configuration:()=>({getInt:()=>0}),writeDiagnosticLog:(level,text)=>events.push([level,text])};
    state.phase[0]=4;installClientChallengeReplyReceiver(client,dispatch);assert.equal(dispatch.registration(0x1d).canonicalReceive.nativeEntry,0x004b8ac0);
    dispatch.invokeDirect(0x1d,0,null,Buffer.from('011d0d000b004e000403020106','hex'));
    assert.equal(subscribers.mySubscriber().value,0x01020304);assert.equal(state.phase[0],12);assert.equal(state.phase[14],0);assert.equal(state.old[0],4);assert.deepEqual(events.slice(-2),[['tell','MetaVerDiff(11.78)'],['state',12]]);
});
