// 같은144BYTE 상태와 실제 요청 callback의 부분 쓰기·OS 대기 수명을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {runMetaLoginStateAsync} from '../src/network/meta-login-state.js';
import {RawLocalMissionState} from '../../webpj/www/core/raw-local-mission-state.js';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';

// 독립 입력을 같은 Raw 공통 실행기에 넣는다. 접속 완료와 callback 실패만 명시적으로 선택한다.
function scene(selected,{status=1,open=true,connect=async()=>false}={}) {
    const state=new ClientLocalStateGlobals().state(),trace=[];state.next[0]=selected;
    const hooks={progress:(text)=>trace.push(text),rootEndpoint:(index)=>{trace.push(['root',index]);return '127.0.0.1:1';},challengeEndpoint:(index)=>{trace.push(['challenge',index]);return '127.0.0.1:2;Local;0';},connect:(...args)=>{trace.push(['connect',...args]);return connect(...args);},status:(id)=>{trace.push(['status',id]);return status;},open:(id)=>{trace.push(['open',id]);return open;},disconnect:(id)=>trace.push(['close',id]),rootLogin:(id)=>trace.push(['rootLogin',id]),challengeLogin:()=>trace.push(['challengeLogin'])};
    const same=(value)=>{if(state.current[0]!==value)throw new Error('현재 명령 교체');}; // 각 즉시 부모도 자기 선택 당시 명령을 따로 보유한다.
    const machine=new RawLocalMissionState(state,{player:{}},{logState:(value)=>trace.push(['state',value]),parentState:(value)=>runMetaLoginStateAsync(state,value,hooks,()=>same(value))});hooks.request=(value)=>machine.request(value);
    return{state,hooks,trace,machine,poll:()=>machine.pollAsync(()=>{})};
}

test('Root/Challenge 접속은 실제 준비를 기다리고 false 반환도 원문의 다음22/26을 확정한다',async()=>{
    for(const selected of [21,25]) { // 서로 다른 endpoint getter와 TCP 선택을 독립 확인한다.
        let release;const gate=new Promise((resolve)=>{release=resolve;}),s=scene(selected,{connect:()=>gate}),pending=s.poll();
        assert.equal(s.state.phase[0],0);assert.equal(s.state.current[0],selected);assert.equal(s.state.next[0],0);
        release(false);await pending;assert.equal(s.state.phase[0],selected);assert.equal(s.state.next[0],selected===21?22:26);
        assert.deepEqual(s.trace.find((row)=>row[0]==='connect'),['connect',selected===21?'127.0.0.1:1':'127.0.0.1:2;Local;0',0,selected===25?1:0]);
    }
});

test('접속 준비 중 현재 명령 교체와 OS 거절은 다음 예약/공통 확정을 앞당기지 않는다',async()=>{
    let release;const gate=new Promise((resolve)=>{release=resolve;}),s=scene(25,{connect:()=>gate}),pending=s.poll();s.state.current[0]=20;release(true);
    await assert.rejects(pending,/교체/u);assert.equal(s.state.phase[0],0);assert.equal(s.state.current[0],20);assert.equal(s.state.next[0],0);
    const failed=scene(21,{connect:async()=>{throw new Error('OS 실패');}});await assert.rejects(failed.poll(),/OS 실패/u);assert.equal(failed.state.phase[0],0);assert.equal(failed.state.next[0],0);
});

test('TCP10/11의 pending·닫힘·음수 상태와 즉시 Root23/Challenge27은 서로 다른 패킷을 선택한다',async()=>{
    for(const selected of [22,26])for(const [status,open] of [[0,true],[-1,true],[1,false],[1,true]]) { // 같은 상태값에서도 논리 open을 별도로 검사한다.
        const s=scene(selected,{status,open});await s.poll();const success=status>0&&open;
        assert.deepEqual(s.trace.filter((row)=>row[0]==='status'||row[0]==='open'),[['status',selected===22?10:11],['open',selected===22?10:11]]);
        if(success){assert.equal(s.state.phase[0],selected===22?23:27);assert.equal(s.state.old[0],selected);assert.deepEqual(s.trace.filter((row)=>row[0]==='rootLogin'||row[0]==='challengeLogin'),selected===22?[['rootLogin',10]]:[['challengeLogin']]);}
        else if(status===0&&open){assert.equal(s.state.next[0],selected);assert.equal(s.state.phase[0],selected);}
        else{assert.ok(s.trace.some((row)=>row[0]==='close'));assert.equal(s.state.phase[0],selected===22?20:26);assert.equal(s.state.next[0],selected===22?3:38);}
    }
});

test('20의 다음3과24의 즉시25 및27 무효과는 실제 다섯 상태 꼬리를 보존한다',async()=>{
    const failed=scene(20);failed.state.next[35]=0xdeadbeef;await failed.poll();assert.equal(failed.state.next[0],3);assert.equal(failed.state.phase[35],0xdeadbeef);
    const transition=scene(24);transition.hooks.challengeEndpoint=()=>{throw new Error('실제 다음 부모 실패');};await assert.rejects(transition.poll(),/다음 부모/u);assert.equal(transition.state.phase[0],24);assert.equal(transition.state.current[0],25);
    const waiting=scene(27);await waiting.poll();assert.equal(waiting.state.phase[0],27);assert.equal(waiting.state.next[0],0);assert.deepEqual(waiting.trace,[['state',27]]);
});
