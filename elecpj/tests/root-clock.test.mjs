// R 시계의 CPP 공개 계약/경계값을 독립 장치 입력으로 대조한다. 새 원본 CPU 관측이나 실제 서버 기동 검사로 세지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRootClockState, RootClock, truncateRootSeconds } from '../src/root/clock.js';
import { RootRandom } from '../src/root/random.js';
import { CrtRandom } from '../../webpj/www/core/random.js';

test('서버 clock/random 생성은 장치를 호출하지 않고 Client/서버의 현재 상태를 분리한다', () => {
    const state = createRootClockState(), other = createRootClockState(), clock = new RootClock(state), random = new RootRandom(), client = new CrtRandom(500); // 독립 owner들의 최초값이다.
    assert.equal(clock.state(), state); assert.equal(state.history.length, 10); assert.notEqual(state.history, other.history); assert.equal(random.state(), 1); assert.equal(client.state, 500);
    assert.equal(random.next(), 41); assert.equal(random.state(), 2745024); assert.equal(client.state, 500); random.seed(0); assert.equal(random.next(), 38); assert.equal(random.state(), 2531011);
});

test('서버 wall/game은 DWORD 모듈러와 나머지 나눗셈을 사용하고 별도 시각을 캡처한다', () => {
    const inputs = [[0, 999, 0, 0], [0xffffffff, 0xfffffff1, 0x12345678, 1009], [0x32c85780, 11, 0xffffffef, 0xffffffff]]; // 감김/epoch/동기 경계다.
    // BigInt 모듈러로 기대 밀리초를 독립 계산한 뒤 원문 double 나눗셈만 적용한다.
    for (const [base, now, origin, sync] of inputs) {
        const state = createRootClockState(); Object.assign(state, { baseSeconds: base, originMilliseconds: origin, synchronizationMilliseconds: sync }); let reads = 0;
        const clock = new RootClock(state, { milliseconds: () => { reads++; return now; } }), seconds = (subtract) => { const value = Number(BigInt.asUintN(32, BigInt(base) * 1000n + BigInt(now) - BigInt(origin) - BigInt(subtract))); return (value % 1000) / 1000 + Math.floor(value / 1000); };
        assert.equal(clock.captureWall(), seconds(0)); assert.equal(clock.captureGame(), seconds(sync)); assert.equal(reads, 2); assert.equal(state.frameNumber, 0);
    }
});

test('서버 중첩 정지는 최초/마지막만 캡처하며 signed IsPaused와 nonzero CaptureGame을 구별한다', () => {
    const state = createRootClockState(); let now = 1000, reads = 0;
    const clock = new RootClock(state, { milliseconds: () => { reads++; return now; } }); // 실제 캡처 수를 센다.
    clock.pause(); now = 1500; clock.pause(); assert.equal(reads, 1); assert.equal(state.pausedGame, 1); assert.equal(clock.captureGame(), 1); clock.resume(); assert.equal(reads, 1);
    now = 5000; clock.resume(); assert.equal(state.pausedTotal, 4); assert.equal(reads, 2); now = 6000; assert.equal(clock.captureGame(), 2); assert.equal(clock.isPaused(), false);
    state.pauseDepth = 0x80000000; assert.equal(clock.isPaused(), false); assert.equal(clock.captureGame(), 1); state.pauseDepth = 0xffffffff; clock.pause(); assert.equal(state.pauseDepth, 0);
    const before = { ...state }; clock.resetAccumulator(); assert.equal(state.pausedTotal, 0); assert.equal(state.pausedGame, before.pausedGame); assert.equal(state.frameNumber, before.frameNumber);
});

test('서버 보정/정지 진단은 paused 경로 앞에 오고 복귀 후 현재 전역을 다시 읽는다', () => {
    const state = createRootClockState(); Object.assign(state, { synchronizationMilliseconds: 1, pausedTotal: 2, pauseDepth: 1, pausedGame: 3 }); const events = [];
    const clock = new RootClock(state, {}, (...args) => { events.push(args); state.pausedGame = 7; }); // 복귀형 원문 진단이 바꾼 현재 값을 사용한다.
    assert.equal(clock.captureGame(), 7); assert.deepEqual(events, [['serverDiffMils == 0.0 || timeStoppedAccumulator == 0.0', 'c:\\ns\\zacket\\fulltime.cpp', 77]]);
    assert.throws(() => new RootClock(state).captureGame(), /assertion/u);
});

test('서버 Tick은 game/wall 두 캡처와10칸 history·분자10의9간격 통계를 보존한다', () => {
    const state = createRootClockState(); let milliseconds = 1000, reads = 0;
    const clock = new RootClock(state, { milliseconds: () => { reads++; return milliseconds; } }); // 같은 시각 입력에서도 실제 별도 조회를 요구한다.
    // 0..11의 실제 순차 프레임으로 최초값과 평균 활성 경계를 지난다.
    for (let frame = 0; frame <= 11; frame++) { milliseconds = 1000 + frame * 100; clock.tick(); if (!frame) assert.equal(state.instantaneousFps, 0); }
    assert.equal(reads, 24); assert.equal(state.frameNumber, 12); assert.equal(state.firstGame, 1); assert.equal(state.wall, 2.1); assert.equal(state.delta, 2.1 - 2); assert.equal(state.initializationFlags, 1);
    assert.equal(state.instantaneousFps, 1 / (2.1 - 2)); assert.equal(state.averageFps, 10 / (2.1 - 1.2)); assert.equal(state.averageFrameSeconds, 1 / (10 / (2.1 - 1.2)));
    milliseconds = 500; clock.tick(); assert.equal(state.instantaneousFps, -1); assert.equal(state.averageFps, -1); assert.equal(state.averageFrameSeconds, -1);
});

test('서버 history의 signed 음수 인덱스 실패는 앞선 시각/delta/초기화 효과만 보존한다', () => {
    const state = createRootClockState(); state.frameNumber = 0x80000001; state.game = 9; state.history.fill(77);
    const clock = new RootClock(state, { milliseconds: () => 1000 }); // 잘못된 슬롯을 정상 인덱스로 감싸지 않는다.
    assert.throws(() => clock.tick(), /history 음수/u); assert.equal(state.game, 1); assert.equal(state.wall, 1); assert.equal(state.delta, -8); assert.equal(state.firstGame, 1); assert.deepEqual([...state.history], Array(10).fill(0)); assert.equal(state.frameNumber, 0x80000001);
});

test('서버 정수 초/전송 바인딩은 저장 wall과 새 지역 캡처를 구별한다', () => {
    const cases = [[NaN, 0], [Infinity, 0], [-(2 ** 63), 0], [2 ** 63, 0], [-1.9, 0xffffffff], [2 ** 32 + 1.9, 1]]; // signed64/lowDWORD 경계다.
    // 경계값마다 초 절단 결과가 signed 64비트 변환 뒤 하위 DWORD와 같은지 확인한다.
    for (const [value, expected] of cases) assert.equal(truncateRootSeconds(value), expected);
    const state = createRootClockState(); state.wall = 12.9; let reads = 0; const clock = new RootClock(state, { milliseconds: () => { reads++; return 23999; } }), hooks = {};
    clock.bind(hooks); assert.equal(hooks.now(), 12); assert.equal(reads, 0); assert.equal(hooks.captureNow(), 23); assert.equal(reads, 1); assert.equal(state.wall, 12.9);
});

test('서버 Initialize는 초 경계 뒤 원점/epoch/Tick만 갱신하고 우선순위를 정상/실패에서 돌려준다', async () => {
    const state = createRootClockState(), events = []; let second = 4, millis = 1000;
    state.frameNumber = 12; state.initializationFlags = 1; state.history.fill(0.2); state.pausedTotal = 0.1;
    const devices = { priority: { get: () => { events.push('getPriority'); return 'normal'; }, set: (value) => events.push('priority:' + value) }, utcSecond: () => { events.push('second'); return second; },
        yield: async () => { events.push('yield'); second++; }, milliseconds: () => { events.push('milliseconds'); return millis++; }, unixSeconds: () => { events.push('unix'); return 0x32c85780 + 2; } }; // OS 대신 명시 외곽 입력이며 실제 우선순위를 바꾸지 않는다.
    const clock = new RootClock(state, devices); await clock.initialize(); assert.equal(state.originMilliseconds, 1000); assert.equal(state.baseSeconds, 2); assert.equal(state.frameNumber, 13); assert.equal(state.pausedTotal, 0.1); assert.equal(state.history[3], 0.2);
    assert.deepEqual(events, ['getPriority', 'priority:high', 'second', 'second', 'yield', 'second', 'milliseconds', 'unix', 'milliseconds', 'milliseconds', 'priority:normal']);
    state.frameNumber = 0x80000001; await assert.rejects(() => clock.initialize(), /history 음수/u); assert.equal(events.at(-1), 'priority:normal');
});
