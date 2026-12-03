// R 메인/예약의 현재값·호출 순서를 실제 RootClock과 명시 Challenge/전송/파일 장치 계약으로 검사한다. 실제 서버 통신 검사가 아니다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { RootClock, createRootClockState } from '../src/root/clock.js';
import { createRootConnectionState } from '../src/root/connection-state.js';
import { RootMainLoop, createRootMainLoopState } from '../src/root/main-loop.js';
import { requestRootSchedule, bindRootSchedule } from '../src/root/main-schedule.js';

// 실제 장기 시계/연결/요청 전역을 빌린다. 아직 이식하지 않은 전송/Challenge/파일은 명시 외곽 계약으로만 제공한다.
function scene() {
    const clockState = createRootClockState(), clock = new RootClock(clockState, { milliseconds: () => 61000 }), connections = createRootConnectionState(), state = createRootMainLoopState(), events = [], network = { marker: 1 };
    const routing = { broadcastText: (text) => events.push(['broadcast', text]), setLoginBlocked: (value) => events.push(['block', value]) }, files = { checkNews: () => events.push(['news']), checkBlacklist: () => events.push(['blacklist']) },
        store = { bindNetwork: (hooks) => { assert.equal(hooks, network); events.push(['bind']); return hooks; } }, challenges = { tick: (token) => { events.push(['challenge', token]); return 60; } }, transport = { pump: async (wait, hooks) => { assert.equal(hooks, network); events.push(['pump', wait]); } };
    const hooks = { network, log: (level, text) => events.push(['log', level, text]), reloadRootServers: () => events.push(['roots']), stdout: (text) => events.push(['stdout', text]), lanLaunch: async () => events.push(['lan']), moduleDirectory: () => 'embedded/',
        initialize: async (first) => events.push(['initialize', first]), shutdown: async () => events.push(['shutdown']), yield: async () => events.push(['yield']) };
    const modules = { clock, connections, routing, files, store, challenges, transport }, loop = new RootMainLoop(modules, state, hooks); return { modules, loop, clockState, clock, connections, state, routing, files, store, challenges, transport, hooks, events };
}

test('서버 Step은 슬롯별 현재 token과 조건부 두번째 Tick·전송/파일/예약 순서를 지킨다', async () => {
    const s = scene(), counts = new Map(); s.connections.challenges[1] = 10; s.connections.challenges[2] = 20; s.connections.challenges[3] = 30;
    s.challenges.tick = (token) => { s.events.push(['challenge',token]); counts.set(token, (counts.get(token) ?? 0) + 1); if (token === 10) { s.connections.challenges[1] = 11; s.connections.challenges[2] = 21; return counts.get(token) === 1 ? 5 : 9; } if (token === 21) return 20; return counts.get(token) === 1 ? 9 : 7; };
    s.state.scheduledAt = 61; s.state.goingDown = 1; await s.loop.step();
    assert.equal(s.clockState.frameNumber, 1); assert.equal(s.clockState.game, 61); assert.deepEqual(s.events, [['challenge',10],['challenge',10],['challenge',21],['challenge',30],['challenge',30],['bind'],['pump',7],['news'],['roots'],['blacklist']]); assert.equal(s.state.stopRequests, 1); assert.equal(s.state.scheduledAt, 0);
});

test('서버 Step 대기 중 재진입은 거부하고 실패한 전송 뒤 파일/예약 성공을 합성하지 않는다', async () => {
    const s = scene(); let release; s.transport.pump = () => new Promise((resolve) => { release = resolve; }); const pending = s.loop.step();
    await assert.rejects(() => s.loop.step(), /Step 재진입/u); assert.equal(s.clockState.frameNumber, 1); assert.equal(s.state.watcherFlags, 0); release(); await pending; assert.equal(s.state.watcherFlags, 1);
    s.events.length = 0; s.transport.pump = async () => { throw new Error('transport failure'); }; s.state.scheduledAt = 1; await assert.rejects(() => s.loop.step(), /transport failure/u); assert.equal(s.clockState.frameNumber, 2); assert.equal(s.state.scheduledAt, 1); assert.deepEqual(s.events, [['bind']]);
});

test('서버 파일 감시는 최초 표식/엄격한60초와 뉴스 실패 앞의 시각 쓰기를 보존한다', () => {
    const s = scene(); s.state.watcherFlags = 2; s.state.lastFilePoll = 99; s.clockState.game = 60; s.loop.pollFiles(); assert.equal(s.state.watcherFlags, 3); assert.equal(s.state.lastFilePoll, 0); assert.deepEqual(s.events, []);
    s.clockState.game = 61; s.loop.pollFiles(); assert.deepEqual(s.events, [['news'],['roots'],['blacklist']]); assert.equal(s.state.lastFilePoll, 61); s.events.length = 0;
    s.clockState.game = 121; s.loop.pollFiles(); assert.deepEqual(s.events, []); s.clockState.game = 122; s.files.checkNews = () => { throw new Error('news failure'); }; assert.throws(() => s.loop.pollFiles(), /news failure/u); assert.equal(s.state.lastFilePoll, 122); assert.deepEqual(s.events, []);
});

test('서버 예약 요청은 즉시 절삭/기존 예약/로그인 차단 callback 뒤 현재 선택을 보존한다', async () => {
    const s = scene(); s.clockState.game = 100; s.state.stopRequests = 0xffffffff; s.state.goingDown = 9; s.state.lastWarning = 7;
    await requestRootSchedule(s.clockState, s.state, s.routing, 1, 0.9, s.hooks.log); assert.equal(s.state.stopRequests, 0); assert.equal(s.state.goingDown, 9); assert.equal(s.state.lastWarning, 7); assert.deepEqual(s.events, [['log',0,'Starting shutdown in 0 minutes\n'],['broadcast','~r~3~EServer is going down NOW!!!\n']]);
    s.events.length = 0; s.routing.setLoginBlocked = (value) => { s.events.push(['block',value]); s.clockState.game = 103; s.state.goingDown = 0; }; const hooks = {}; bindRootSchedule(hooks, s.clockState, s.state, s.routing, s.hooks.log); assert.deepEqual(s.events, []); await hooks.schedule(1, 601);
    assert.equal(s.state.scheduledAt, 701); assert.equal(s.state.lastWarning, 103); assert.equal(s.events[2][1], '~r~3~EServer is resetting in 10 minutes.\n'); const before = s.events.slice(); await requestRootSchedule(s.clockState, s.state, s.routing, 0, 0, null); assert.deepEqual(s.events, before);
});

test('서버 예약 감시는300/60초 엄격 경계·분+1·안내 뒤 현재 시각과 도달 요청만 변경한다', async () => {
    const s = scene(); s.state.scheduledAt = 1000; s.clockState.game = 300; await s.loop.pollSchedule(); assert.deepEqual(s.events, []);
    s.clockState.game = 301; s.hooks.log = (level,text) => { s.events.push(['log',level,text]); s.clockState.game = 302; }; await s.loop.pollSchedule(); assert.deepEqual(s.events, [['broadcast','~r~3~EServer is resetting in 12 minutes.\n'],['log',29,'~r~3~EServer is resetting in 12 minutes.\n']]); assert.equal(s.state.lastWarning, 302);
    s.events.length = 0; s.state.lastWarning = 640; s.clockState.game = 700; await s.loop.pollSchedule(); assert.deepEqual(s.events, []); s.clockState.game = 701; await s.loop.pollSchedule(); assert.equal(s.events[0][1], '~r~3~EServer is resetting in 5 minutes.\n');
    s.events.length = 0; s.state.goingDown = 1; s.state.stopRequests = 0xffffffff; s.clockState.game = 1000; await s.loop.pollSchedule(); assert.equal(s.state.scheduledAt, 0); assert.equal(s.state.stopRequests, 0); assert.deepEqual(s.events, []);
});

test('서버 Run은 같은 owner로 두 cycle을 실행하고 전체 Step 뒤에만 reset/stop을 읽는다', async () => {
    const s = scene(), original = s.connections.challenges; let frames = 0; s.transport.pump = async (wait) => { s.events.push(['pump',wait]); frames++; if (frames === 1) s.state.resetRequests = 1; else s.state.stopRequests = 1; };
    assert.equal(await s.loop.run(true), 0); assert.equal(s.connections.challenges, original); assert.equal(s.clockState.frameNumber, 2); assert.equal(s.state.resetRequests, 0); assert.equal(s.state.stopRequests, 1); assert.deepEqual(s.events.filter((event) => event[0] === 'initialize'), [['initialize',true],['initialize',false]]); assert.equal(s.events.filter((event) => event[0] === 'shutdown').length, 2); assert.equal(s.events.filter((event) => event[0] === 'yield').length, 2); assert.ok(s.events.findIndex((event) => event[0] === 'lan') < s.events.findIndex((event) => event[0] === 'initialize'));
    const second = scene(); let release; second.hooks.initialize = () => new Promise((resolve) => { release = resolve; }); const pending = second.loop.run(false); await assert.rejects(() => second.loop.run(false), /Run 재진입/u); second.state.stopRequests = 1; release(); assert.equal(await pending, 0); assert.equal(second.events.filter((event) => event[0] === 'stdout').length, 1); assert.equal(second.clockState.frameNumber, 0);
});

test('비동기 Tick의 조건부 두 호출과 예약 안내의 완료/실패를 기다려 다음 효과를 실행한다', async () => {
    const s=scene();s.connections.challenges[1]=10;let count=0;s.challenges.tick=async(token)=>{await Promise.resolve();s.events.push(['async-tick',token,++count]);return count===1?5:7;};await s.loop.step();assert.deepEqual(s.events.slice(0,4),[['async-tick',10,1],['async-tick',10,2],['bind'],['pump',7]]);
    s.events.length=0;s.clockState.game=301;s.state.scheduledAt=1000;s.routing.broadcastText=async(text)=>{await Promise.resolve();s.events.push(['done',text]);s.clockState.game=305;};await s.loop.pollSchedule();assert.equal(s.events[0][0],'done');assert.equal(s.events[1][0],'log');assert.equal(s.state.lastWarning,305);
    s.events.length=0;s.clockState.game=700;s.routing.broadcastText=async()=>{throw new Error('actual broadcast IO');};await assert.rejects(()=>s.loop.pollSchedule(),/actual broadcast IO/u);assert.equal(s.state.lastWarning,305);assert.deepEqual(s.events,[]);
});

test('예약 요청은 실제 비동기 차단/안내 뒤 현재 시각을 읽고 실패 뒤 요청/로그를 성공 처리하지 않는다',async()=>{
    const s=scene();s.clockState.game=100;s.routing.setLoginBlocked=async()=>{await Promise.resolve();s.clockState.game=103;s.state.goingDown=0;s.events.push('blocked');};s.routing.broadcastText=async(text)=>{await Promise.resolve();s.events.push(['done',text]);};await requestRootSchedule(s.clockState,s.state,s.routing,1,601,s.hooks.log);assert.equal(s.state.scheduledAt,701);assert.equal(s.state.lastWarning,103);assert.equal(s.events[1],'blocked');assert.equal(s.events[2][1],'~r~3~EServer is resetting in 10 minutes.\n');assert.equal(s.events[3][0],'log');
    const failure=scene();failure.routing.broadcastText=async()=>{throw new Error('broadcast IO');};await assert.rejects(()=>requestRootSchedule(failure.clockState,failure.state,failure.routing,1,0,failure.hooks.log),/broadcast IO/u);assert.equal(failure.state.stopRequests,0);assert.equal(failure.state.resetRequests,0);assert.equal(failure.events.length,1);
});
