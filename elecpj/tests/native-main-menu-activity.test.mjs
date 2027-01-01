// Native 메인 활동의 생성/같은 HUD 재합성/교체와 표시 시계 대여를 확인한다. 창이나 게임은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { prepareNativeMainMenuActivity, nativeMainMenuActivityNow } from '../../webpj/www/editor/native-main-menu-activity.js';

test('Native 메인 활동은 HUD 세대당 한 번 벽시각+45로 만들고 재합성에서는 기한을 유지한다', () => {
    let now = 100, calls = 0; // 실제 getter가 선택된 위치에서만 조회됐는지 확인하는 독립 시각 입력이다.
    const current = new Uint32Array(36); current[0] = 3;
    const activity = { armed: false, deadline: 0, pointer: { x: 99, y: 88 } }, app = { _clientLocal: { state: () => ({ current }) }, _campaignProduction: { ui: {} },
        _mainMenuActivity: activity, _gameClock: { wallSeconds: () => { calls++; return now; } }, _frameSeconds: 2 };
    assert.equal(prepareNativeMainMenuActivity(app), true); assert.equal(calls, 1); assert.deepEqual(activity, { armed: true, deadline: 145, pointer: { x: 0, y: 0 } });
    now = 300; assert.equal(prepareNativeMainMenuActivity(app), false); assert.equal(calls, 1); assert.equal(activity.deadline, 145);
    assert.equal(nativeMainMenuActivityNow(app), 300); assert.equal(calls, 2);
    app._campaignProduction = { ui: {} }; assert.equal(nativeMainMenuActivityNow(app), 2); assert.equal(calls, 2);
    assert.equal(prepareNativeMainMenuActivity(app), true); assert.equal(activity.deadline, 345); assert.equal(calls, 3);
});

test('다른 Native 상태나 미설치 HUD의 메뉴 생성은 시각 조회 전에 거부한다', () => {
    const app = { _clientLocal: { state: () => ({ current: new Uint32Array(36) }) }, _gameClock: { wallSeconds: () => assert.fail('잘못된 상태의 시각 소비') } };
    assert.throws(() => prepareNativeMainMenuActivity(app), /수명 누락/u); assert.equal(nativeMainMenuActivityNow(app), undefined);
});
