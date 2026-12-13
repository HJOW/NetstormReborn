// CRT 장치 선택은 기존 기본 경로와 정수/동기 계약을 보존하고 게임 시각을 추가 조회하지 않아야 한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readClientCrtClock } from '../www/core/client-crt-clock.js';
import { createGamePlatform } from '../www/platform/game-platform.js';

test('CRT 제공자가 없으면 같은 앱의 기존 장치를 같은 위치에서 한 번 호출한다', () => {
    const app = { platform: createGamePlatform() }; let calls = 0;
    assert.equal(readClientCrtClock(app, current => { assert.equal(current, app); calls++; return 123; }), 123); assert.equal(calls, 1);
    assert.equal(readClientCrtClock({}, () => 456), 456);
});

test('독립 CRT 제공자는 현재 앱을 받고 기존 게임 밀리초를 소비하지 않는다', () => {
    let calls = 0; const app = { platform: createGamePlatform({ extensions: { 'client.crtClock': current => { assert.equal(current, app); calls++; return 77; } } }) };
    assert.equal(calls, 0); assert.equal(readClientCrtClock(app, () => assert.fail('추가 게임 시각 조회')), 77); assert.equal(calls, 1);
});

test('CRT 정수는 원문의 uint32 캐스팅을 보존하고 비정수/비동기는 거부한다', () => {
    assert.equal(readClientCrtClock({}, () => -1), 0xffffffff); assert.equal(readClientCrtClock({}, () => 0x100000001), 1);
    for (const value of [NaN, Infinity, 1.5, '1', null, undefined, Promise.resolve(1), Promise.reject(new Error('CRT 거절'))]) { // 잘못된 장치는 성공값으로 대체하지 않는다.
        assert.throws(() => readClientCrtClock({}, () => value), /CRT/u);
    }
});

test('CRT 공급원의 원래 오류는 기본값 재호출 없이 전달한다', () => {
    const error = new Error('실제 CRT 장치 오류'), app = { platform: createGamePlatform({ extensions: { 'client.crtClock': () => { throw error; } } }) };
    assert.throws(() => readClientCrtClock(app, () => assert.fail('오류 뒤 기본값 재시도')), value => value === error);
});
