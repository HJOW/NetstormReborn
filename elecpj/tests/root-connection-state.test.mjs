// R 연결표의 원문 번호/진단/부분 쓰기를 명시 실제 장치 계약으로 검사한다. 아직 소켓은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRootConnectionState } from '../src/root/connection-state.js';
import { findFreeRootTransceiver, pendingRootTransceiver, readRootTransceiver, initializeRootPending, registerRootPending, unregisterRootPending, closeRootPending, closeAllRootPending, receiveRootConnectionEnded } from '../src/root/connection-lifecycle.js';

test('서버 연결 번호는 일반0 제외/대기 하위와 특이한 상위 negative 관문을 구별한다', () => {
    const state = createRootConnectionState(); state.transceivers[0] = 9; assert.equal(findFreeRootTransceiver(state), 1); state.transceivers.fill(1); assert.equal(findFreeRootTransceiver(state), 0); assert.equal(readRootTransceiver(state, 0), 1); assert.throws(() => readRootTransceiver(state, 256), /물리 범위/u);
    state.pending[1] = 44; assert.equal(pendingRootTransceiver(state, -1), 44); assert.equal(readRootTransceiver(state, -1), 0); assert.equal(readRootTransceiver(state, -0x80000000), 0); const events = []; state.assertions = 1;
    assert.throws(() => readRootTransceiver(state, -32, { assertion: (...args) => events.push(args) }), /물리 범위/u); assert.deepEqual(events, [['smModeFlags & (smROOT|smDIAG)','c:\\ns\\r\\r.cpp',195]]); state.modeFlags = 16; events.length = 0; assert.throws(() => readRootTransceiver(state, -32), /물리 범위/u);
});

test('서버 대기 초기화는 최초 표만 지우고 등록은 slot→sender→현재 개수→진단 순서다', () => {
    const state = createRootConnectionState(), events = []; state.pendingCount = 5; state.pending.fill(77); initializeRootPending(state); assert.equal(state.pendingCount, 5); assert.ok(state.pending.every((value) => value === 0)); state.pending[0] = 99; initializeRootPending(state); assert.equal(state.pending[0], 99);
    registerRootPending(state, 42, { sender: (token,id) => { events.push(['sender',token,id,state.pending[1]]); state.pendingCount = 31; }, assertion: (...args) => events.push(['assert',...args]) });
    assert.equal(state.pendingCount, 32); assert.deepEqual(events, [['sender',42,0xffffffff,42],['assert','numPending <= zaMAX_PENDING-1','c:\\ns\\zacket\\zacket.cpp',1204]]);
    state.pending.fill(1, 1); const before = state.pending.slice(); registerRootPending(state, 500); assert.deepEqual(state.pending, before); assert.equal(state.pendingCount, 32);
});

test('서버 등록 sender 실패와 승격의 진단 복귀는 앞선 슬롯/개수 쓰기만 보존한다', () => {
    const state = createRootConnectionState(); assert.throws(() => registerRootPending(state, 42), /미연결/u); assert.equal(state.pending[1], 42); assert.equal(state.pendingCount, 1);
    const events = []; state.pending[0] = 55; state.pendingCount = 1; unregisterRootPending(state, 0, { assertion: (expression,file,line) => events.push([expression,line]) }); assert.deepEqual(events, [['id < 0',1175],['numPending >= 1',1181]]); assert.equal(state.pending[0], 0); assert.equal(state.pendingCount, 0);
    events.length = 0; unregisterRootPending(state, -2, { assertion: (expression,file,line) => events.push([expression,line]) }); assert.equal(state.pendingCount, 0xffffffff); assert.deepEqual(events, [['pending[-id] != NULL',1176],['numPending >= 1',1181]]);
});

test('서버 대기 close는 callback 뒤 같은 칸0과 현재 개수를 쓰며 실패 앞의 효과를 되돌리지 않는다', () => {
    const state = createRootConnectionState(); state.pending[1] = 42; state.pendingCount = 2;
    closeRootPending(state, -1, { close: (token) => { assert.equal(token,42); state.pending[1] = 55; state.pendingCount = 8; } }); assert.equal(state.pending[1],0); assert.equal(state.pendingCount,7);
    state.pending[1] = 66; assert.throws(() => closeRootPending(state,-1,{close:()=>{throw new Error('close IO');}}), /close IO/u); assert.equal(state.pending[1],66); assert.equal(state.pendingCount,7);
    state.pendingCount = 0; const events = []; closeRootPending(state, -32, { assertion: (...args) => events.push(args) }); assert.equal(events[0][2],1191); assert.equal(state.pending[1],66);
});

test('서버 전체 대기 close는0칸 포함 현재 슬롯을 읽고 개수/초기화는 보존한다', () => {
    const state = createRootConnectionState(), events = []; state.pending[0] = 10; state.pending[1] = 20; state.pending[2] = 30; state.pendingCount = 4; state.pendingInitialized = 1;
    closeAllRootPending(state,{close:(token)=>{events.push(token);if(token===10){state.pending[0]=99;state.pending[1]=0;state.pending[3]=40;}}}); assert.deepEqual(events,[10,30,40]); assert.ok(state.pending.every((value)=>value===0)); assert.equal(state.pendingCount,4); assert.equal(state.pendingInitialized,1);
});

test('서버 연결 종료는 현재 일반/대기/복합 Challenge와 비복귀 exit를 분배한다', () => {
    const state = createRootConnectionState(), events = [], hooks = { close:(token)=>events.push(['close',token]), endParticipant:(token,id)=>events.push(['end',token,id]), exit:(code)=>events.push(['exit',code]) };
    state.transceivers[1]=22; state.pending[1]=33; state.pendingCount=2; state.challengeStateCount=3; state.challenges[1]=44;
    receiveRootConnectionEnded(state,1,hooks); receiveRootConnectionEnded(state,-1,hooks); receiveRootConnectionEnded(state,0x102,hooks); receiveRootConnectionEnded(state,0,hooks); receiveRootConnectionEnded(state,0x302,hooks);
    assert.deepEqual(events,[['close',22],['close',33],['end',44,2]]); assert.equal(state.transceivers[1],0); assert.equal(state.pendingCount,1); assert.equal(state.challenges[1],44);
    state.exitRequested=1; assert.throws(()=>receiveRootConnectionEnded(state,1,hooks),/exit 장치가 정상 복귀/u); assert.deepEqual(events.at(-1),['exit',0]); state.exitRequested=0; state.challengeStateCount=100; assert.throws(()=>receiveRootConnectionEnded(state,51<<8,hooks),/물리 범위/u);
});
