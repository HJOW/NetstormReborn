// 비동기 호스트 State의 같은 캡처 프레임·공통 확정·입력/패킷 순서와 앱 수명 취소를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm } from '../www/netstorm.js';
import { ClientLocalStateGlobals } from '../www/core/client-local-state-globals.js';
import { ClientTimeSource } from '../www/core/client-time-source.js';
import { ClientFrameClock } from '../www/core/client-frame-clock.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../www/core/raw-local-mission-state.js';

// 성공/실패를 검사 쪽에서 결정하는 비동기 외부 장치다. 상태 확정/프레임 결과는 실제 제품 코드가 수행한다.
function deferred() {
    let resolve, reject;
    const promise = new Promise((yes, no) => { resolve = yes; reject = no; });
    return { promise, resolve, reject };
}

// 실제 Client 시계와 앱 프레임을 사용하고 DOM 표시/예약 및 외부 입력 사건만 관찰한다.
function scene(poll, fixed = false, networkPump = () => false) {
    const events = [], view = { setTimeout }, document = { hidden: false, defaultView: view };
    const app = new Netstorm({ fixedFrameMs: fixed ? 25 : 0, platform: { extensions: { 'state.poll': (current) => { events.push('Poll'); return poll(current); }, 'network.pump': networkPump, 'input.frame': () => { events.push('입력'); return true; } } } });
    const local = new ClientLocalStateGlobals(), source = new ClientTimeSource({ hostMilliseconds: () => 1000, hostUnixSeconds: () => 1700000000 });
    source.enableFixed({ frameMilliseconds: 25 });
    app._root = { ownerDocument: document }; app._canvas = { remove: () => {} }; app._clientLocal = local; app._gameClock = new ClientFrameClock(source, local.gameTicks());
    app._render = (now) => events.push(['그리기', now]); app._startFrameLoop = () => events.push('예약');
    app._clientGuide = { run: () => events.push('Guide'), dispose: () => {} };
    return { app, local, events, document, source };
}

test('입력의 실제 LAN 준비는 같은 캡처/Guide/입력을 보존하고 Renderer 없이 완료 뒤쪽만 한 번 실행한다', async () => {
    const device = deferred(), s = scene(() => false); let preparing = true;
    s.app.platform.extensions.register('input.pending', () => preparing ? device.promise : null);
    s.app._onFrameAfterConnectionHealth = () => s.events.push('후반');
    const pending = s.app._onFrame(100); assert.equal(s.app._stateFrame.stage, 'input');
    assert.equal(s.app._gameClock.time().number, 1); assert.ok(!s.events.includes('후반'));
    s.app._onFrame(125); assert.equal(s.app._gameClock.time().number, 1);
    assert.equal(s.events.filter(event => Array.isArray(event) && event[0] === '그리기').length, 0);
    preparing = false; device.resolve(); assert.equal(await pending, true);
    assert.equal(s.events.filter(event => event === 'Poll').length, 1); assert.equal(s.events.filter(event => event === 'Guide').length, 1);
    assert.equal(s.events.filter(event => event === '입력').length, 1); assert.equal(s.events.filter(event => event === '후반').length, 1);
});

test('입력 준비 중 같은 World가 교체되면 완료한 이전 입력의 뒤쪽을 새 World에서 실행하지 않는다', async () => {
    const device = deferred(), s = scene(() => false);
    s.app.platform.extensions.register('input.pending', () => device.promise); s.app._onFrameAfterConnectionHealth = () => assert.fail('교체한 World의 이전 입력 재개');
    const pending = s.app._onFrame(100); s.app._campaignWorld = {};
    device.resolve(); assert.equal(await pending, false); assert.equal(s.app._gameClock.time().number, 1); assert.equal(s.app._stateFrame, null);
    assert.equal(s.events.filter(event => event === 'Guide').length, 1); assert.equal(s.events.filter(event => event === '입력').length, 1);
});

// 같은 실제 Player/메타 전역의 큰 부모를 비동기 공통 실행기에 연결한다.
test('실제 Raw 상태34→35 확정 뒤에만 같은 캡처 프레임의 패킷·Guide·입력을 한 번 실행한다', async () => {
    const device = deferred(), s = scene((app) => machine.pollAsync(() => assert.equal(app._clientLocal, s.local)).then(() => true));
    const state = s.local.state(), machine = new RawLocalMissionState(state, { player: {}, metamap: false }, {
        logState: (value) => s.events.push(['State', value]),
        parentState: (selected) => selected === 34 ? device.promise.then(() => { state.immediate[0] = 35; return LocalMissionParentResult.Commit; }) : (state.next[0] = 35, LocalMissionParentResult.Commit),
    });
    state.phase[0] = 4; state.next[0] = 34;
    s.app._campaignWorld = { session: () => ({ connectionCallbackActive: () => false, pumpLocalConnection: () => { assert.equal(state.phase[0], 35); s.events.push('패킷'); } }) };
    const pending = s.app._onFrame(100), captured = { ...s.app._gameClock.time() };
    assert.equal(state.current[0], 34); assert.equal(state.phase[0], 4); assert.equal(captured.number, 1);
    assert.equal(s.app._onFrame(125), pending); assert.equal(s.app._onFrame(150), pending);
    assert.deepEqual(s.app._gameClock.time(), captured); assert.equal(s.events.filter((event) => event === 'Poll').length, 1);
    assert.ok(!s.events.includes('패킷') && !s.events.includes('Guide') && !s.events.includes('입력'));
    device.resolve(); assert.equal(await pending, true);
    assert.equal(state.phase[0], 35); assert.equal(state.old[0], 34); assert.equal(state.next[0], 35);
    assert.deepEqual(s.app._gameClock.time(), captured);
    assert.deepEqual(s.events.filter((event) => typeof event === 'string' && event !== '예약'), ['Poll', '패킷', 'Guide', '입력']);
    assert.deepEqual(s.events.filter(Array.isArray).at(-1), ['그리기', 100]);
    await s.app._onFrame(175); assert.equal(s.app._gameClock.time().number, 2);
});

test('이미 완료된 Promise도 표시 프레임을 하나 더 기다리지 않고 매 호출의 같은 게임 프레임을 끝낸다', async () => {
    const s = scene(() => Promise.resolve(true));
    // 동일 호스트의 짧은 완료가 캡처 수나 입력 횟수를 절반으로 낮추지 않는지 확인한다.
    for (let frame = 1; frame <= 8; frame += 1) {
        await s.app._onFrame(frame * 25); assert.equal(s.app._gameClock.time().number, frame);
    }
    assert.equal(s.events.filter((event) => event === '입력').length, 8);
});

test('실제 rAF 예약은 대기 표시와 완료 꼬리 사이에도 하나만 남고 다음 프레임을 중복 캡처하지 않는다', async () => {
    const device = deferred(), s = scene(() => calls++ === 0 ? device.promise : Promise.resolve(true)), callbacks = [];
    let calls = 0;
    // 브라우저 예약/실행 경계만 제어하고 제품의 예약 함수와 안전 프레임 본문을 그대로 쓴다.
    s.document.defaultView.requestAnimationFrame = (body) => { callbacks.push(body); return callbacks.length; };
    s.app._startFrameLoop = Netstorm.prototype._startFrameLoop;
    s.app._startFrameLoop(); assert.equal(callbacks.length, 1); callbacks[0](100);
    const pending = s.app._stateFrame.promise;
    assert.equal(callbacks.length, 2); callbacks[1](125); assert.equal(callbacks.length, 3);
    device.resolve(true); await pending;
    assert.equal(callbacks.length, 3); assert.equal(s.app._frameHandle, 3); assert.equal(s.app._gameClock.time().number, 1);
    callbacks[2](150); await s.app._stateFrame.promise;
    assert.equal(s.app._gameClock.time().number, 2); assert.equal(callbacks.length, 4);
    assert.equal(s.events.filter((event) => event === 'Guide').length, 2);
});

test('비동기 false는 완료 때의 현재 World만 Poll하고 교체한 새 World에 패킷을 보낸다', async () => {
    const device = deferred(), s = scene(() => device.promise);
    const current = { session: () => ({ connectionCallbackActive: () => false, pumpLocalConnection: () => s.events.push('새 패킷') }) };
    s.app._campaignWorld = { session: () => ({ connectionCallbackActive: () => false, pollLocalConnectionState: () => { s.events.push('기존 State'); s.app._campaignWorld = current; }, pumpLocalConnection: () => assert.fail('이전 패킷') }) };
    const pending = s.app._onFrame(100); assert.ok(!s.events.includes('기존 State'));
    device.resolve(false); await pending;
    assert.deepEqual(s.events.filter((event) => typeof event === 'string' && event !== '예약'), ['Poll', '기존 State', '새 패킷', 'Guide', '입력']);
});

test('호스트 Poll 뒤 예약된 비동기 로컬 상태는 같은 프레임에서 완료한 뒤 패킷과 입력을 진행한다', async () => {
    const device = deferred(), s = scene(() => false), state = s.local.state();
    const world = { session: () => ({ connectionCallbackActive: () => false, pollLocalConnectionState: () => assert.fail('동기 LAN Poll'), pumpLocalConnection: () => s.events.push('패킷') }) };
    s.app._campaignWorld = world; state.next[0] = 9;
    s.app.platform.extensions.register('state.pollLocalConnection', (app, current) => { assert.equal(app, s.app); assert.equal(current, world); s.events.push('로컬 Poll'); return device.promise; });
    const pending = s.app._onFrame(100), captured = { ...s.app._gameClock.time() };
    assert.equal(s.app._stateFrame.stage, 'localState'); assert.ok(!s.events.includes('패킷'));
    assert.equal(s.app._onFrame(125), pending); assert.deepEqual(s.app._gameClock.time(), captured);
    device.resolve(true); assert.equal(await pending, true);
    assert.deepEqual(s.events.filter((event) => typeof event === 'string' && event !== '예약'), ['Poll', '로컬 Poll', '패킷', 'Guide', '입력']);
    assert.deepEqual(s.app._gameClock.time(), captured);
});

test('거절·잘못된 완료·꼬리 오류는 원래 프레임 문맥으로 한 번 보고하고 다음 프레임에서 재시도한다', async () => {
    const original = console.error, reports = [];
    console.error = (...args) => reports.push(args);
    try {
        // 실제 거절 값의 진릿값을 성공 여부로 사용하지 않으며 불리언 형식도 검사한다.
        for (const input of [new Error('실제 부모 거절'), null, undefined, 7]) {
            const device = deferred(), s = scene(() => device.promise), pending = s.app._runFrameSafely(123);
            if (input === 7) device.resolve(input); else device.reject(input);
            assert.equal(await pending, false); assert.equal(s.app._stateFrame, null); assert.ok(!s.events.includes('Guide'));
            const report = reports.at(-1); assert.equal(report[1].phase, 'frame'); assert.equal(report[1].frameTime, 123);
            if (input === 7) assert.match(report[2].message, /불리언/u); else assert.equal(report[2], input);
            device.resolve(true);
        }
        const stop = new Error('프레임 꼬리 실패'), s = scene(() => Promise.resolve(true));
        s.app._clientGuide.run = () => { throw stop; };
        assert.equal(await s.app._onFrame(200), false); assert.equal(reports.at(-1)[2], stop);
        s.app._clientGuide.run = () => s.events.push('복구 Guide');
        assert.equal(await s.app._onFrame(225), true); assert.equal(s.app._gameClock.time().number, 2);
        assert.equal(reports.length, 5);
    } finally { console.error = original; }
});

test('기다림 중 Client/시계/루트/세대/Canvas 교체는 이전 프레임 꼬리를 실행하지 않는다', async () => {
    // 각 장기 물리의 독립 교체가 이전 Promise 완료를 새 앱 프레임으로 위장하지 못하게 한다.
    for (const change of [(app) => { app._clientLocal = new ClientLocalStateGlobals(); }, (app) => { app._gameClock = {}; }, (app) => { app._root = { ownerDocument: { hidden: false } }; }, (app) => { app._loadGeneration += 1; }, (app) => { app._canvas = {}; }]) {
        const device = deferred(), s = scene(() => device.promise), pending = s.app._onFrame(100);
        change(s.app); device.resolve(true); assert.equal(await pending, false);
        assert.equal(s.app._stateFrame, null); assert.ok(!s.events.includes('Guide') && !s.events.includes('입력'));
    }
});

test('Poll의 동기 접두에서 Client 교체/종료 뒤 Promise를 반환해도 이전 캡처로 새 수명을 선택하지 않는다', async () => {
    // 기다림 객체를 만들기 전의 정리도 Poll 앞에서 보관한 실제 캡처 수명으로 판정한다.
    for (const change of [(app) => { app._clientLocal = new ClientLocalStateGlobals(); }, (app) => app.destroy()]) {
        const device = deferred(), s = scene((app) => { change(app); return device.promise; });
        assert.equal(await s.app._onFrame(100), false); assert.equal(s.app._stateFrame, null);
        assert.deepEqual(s.events, ['Poll']); device.reject(new Error('이전 접두의 늦은 거절'));
        await new Promise(setImmediate); assert.deepEqual(s.events, ['Poll']);
    }
});

test('숨김·모드·종료 대기가 풀린 뒤에는 Poll과 시계를 반복하지 않고 완료 꼬리만 진행한다', async () => {
    // 표시/입력의 기존 세 대기 이유를 각각 독립적으로 유지한다.
    for (const reason of ['hidden', 'mods', 'quit']) {
        const device = deferred(), s = scene(() => device.promise), pending = s.app._onFrame(100);
        if (reason === 'hidden') s.document.hidden = true;
        if (reason === 'mods') s.app._mods = { pending: true, beforeInput: () => {}, afterFrame: () => {} };
        if (reason === 'quit') s.app._hostQuitPending = true;
        device.resolve(true); await new Promise(setImmediate); assert.ok(!s.events.includes('Guide'));
        s.document.hidden = false; s.app._mods = null; s.app._hostQuitPending = false;
        assert.equal(s.app._onFrame(200), pending); assert.equal(await pending, true);
        assert.equal(s.app._gameClock.time().number, 1); assert.equal(s.events.filter((event) => event === 'Poll').length, 1);
    }
});

test('실제 destroy는 완료 전 고정 프레임 기다림을 풀고 늦은 거절이 새 앱을 재개하지 못하게 한다', async () => {
    const device = deferred(), s = scene(() => device.promise, true), stepping = s.app.stepFixedFrames(2);
    assert.equal(s.app._fixedFrameCount, undefined); s.app.destroy();
    assert.equal(await stepping, 0); assert.equal(s.app._stateFrame, null);
    device.reject(new Error('반납 뒤 OS 거절')); await new Promise(setImmediate);
    assert.ok(!s.events.includes('Guide') && !s.events.includes('입력'));
});

test('고정 프레임 직접 실행도 비동기 Poll의 실제 완료 뒤에만 개수를 센다', async () => {
    const device = deferred(); let calls = 0;
    const s = scene(() => ++calls === 1 ? device.promise : Promise.resolve(true), true), stepping = s.app.stepFixedFrames(2);
    assert.equal(calls, 1); assert.equal(s.app._gameClock.time().number, 1); assert.equal(s.app._fixedFrameCount, undefined);
    device.resolve(true); assert.equal(await stepping, 2); assert.equal(calls, 2);
    assert.equal(s.app._gameClock.time().number, 2); assert.equal(s.app._gameClock.time().game, 0.05);
});

test('slot4 대기는 Poll/소리/메타 Pump를 반복하지 않고 같은 캡처의 Guide/입력부터 재개한다', async () => {
    const state = deferred(), packets = deferred(), calls = [], s = scene(() => state.promise, false, () => { calls.push('메타'); return packets.promise; });
    s.app._clientSoundPlayer = { recount: () => calls.push('소리') };
    const pending = s.app._onFrame(100); state.resolve(true); await new Promise(setImmediate);
    assert.equal(s.app._stateFrame.stage, 'network'); assert.deepEqual(calls, ['소리', '메타']);
    let done = false; pending.then(() => { done = true; });
    s.app._onFrame(125); await new Promise(setImmediate); assert.equal(done, false); assert.ok(!s.events.includes('Guide'));
    packets.resolve(true); assert.equal(await pending, true);
    assert.equal(s.app._gameClock.time().number, 1); assert.equal(s.events.filter((event) => event === 'Poll').length, 1);
    assert.deepEqual(calls, ['소리', '메타']); assert.equal(s.events.filter((event) => event === '입력').length, 1);
});

test('slot4 false/거절은 실제 현재 World 분배와 원래 실패 문맥을 유지한다', async () => {
    const device = deferred(), s = scene(() => true, false, () => device.promise);
    s.app._campaignWorld = { session: () => ({ connectionCallbackActive: () => false, pumpLocalConnection: () => s.events.push('World') }) };
    const pending = s.app._onFrame(100); assert.ok(!s.events.includes('World'));
    device.resolve(false); await pending; assert.deepEqual(s.events.filter((event) => typeof event === 'string' && event !== '예약'), ['Poll', 'World', 'Guide', '입력']);
    const original = console.error, reports = [], stop = new Error('실제 slot4 Run 실패');
    console.error = (...args) => reports.push(args);
    try {
        const broken = scene(() => Promise.resolve(true), false, () => Promise.reject(stop));
        assert.equal(await broken.app._onFrame(200), false); assert.equal(reports.length, 1);
        assert.equal(reports[0][2], stop); assert.equal(reports[0][1].frameTime, 200); assert.ok(!broken.events.includes('Guide'));
    } finally { console.error = original; }
});

test('고정 프레임 개수는 연속된 slot2·slot4 대기를 모두 마쳐야 증가한다', async () => {
    const state = deferred(), packets = deferred(), s = scene(() => state.promise, true, () => packets.promise), stepping = s.app.stepFixedFrames(1);
    state.resolve(true); await new Promise(setImmediate); assert.equal(s.app._fixedFrameCount, undefined);
    packets.resolve(true); assert.equal(await stepping, 1); assert.equal(s.app._gameClock.time().number, 1);
});

// 입력에서 선택된 실제 접속 Promise를 기다리는 동안 같은 캡처 프레임을 유지한다.
test('입력 뒤 연결 대기는 Guide/입력/시계 재실행 없이 같은 주변음 꼬리로 돌아온다', async () => {
    for (const mode of ['complete', 'replace', 'reject']) { // 완료와 실제 소유자 교체·OS 거절을 같은 경계에서 검사한다.
        const device = deferred(), s = scene(() => true), error = new Error('실제 listener 실패');
        s.app.platform.extensions.register('battle.pollConnectionHealth', () => { s.events.push('연결'); return device.promise; });
        s.app._runAmbientFrame = () => s.events.push('주변음');
        const pending = s.app._onFrame(250), captured = { ...s.app._gameClock.time() };
        assert.equal(s.app._onFrame(275), pending); assert.equal(s.events.filter(value => value === '입력').length, 1); assert.equal(s.events.includes('주변음'), false);
        if (mode === 'replace') s.app._clientLocal = new ClientLocalStateGlobals();
        if (mode === 'reject') { s.app._reportFrameError = value => { assert.equal(value, error); s.events.push('실패'); }; device.reject(error); } else device.resolve();
        assert.equal(await pending, mode === 'complete'); assert.deepEqual(s.app._gameClock.time(), captured);
        assert.equal(s.events.filter(value => value === '연결').length, 1); assert.equal(s.events.filter(value => value === '입력').length, 1);
        assert.equal(s.events.includes('주변음'), mode === 'complete');
    }
});
