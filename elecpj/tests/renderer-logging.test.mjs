// 원래 renderer console/전역 오류를 유지하면서 구조화 정보·활동/실패 제한·반납을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { diagnosticValue, installRendererLogging } from '../src/platform/error-logging.js';

// DOM/실제 타이머 없이 설치/해제와 원래 콘솔 호출을 관찰하는 view다.
function fixture() {
    const handlers = new Map(), calls = [], timers = new Map();
    const view = { console: { error: (...args) => calls.push(['error', ...args]), warn: (...args) => calls.push(['warn', ...args]) }, addEventListener: (name, fn) => handlers.set(name, fn), removeEventListener: (name, fn) => { if (handlers.get(name) === fn) handlers.delete(name); }, setInterval: (fn) => { timers.set(1, fn); return 1; }, clearInterval: (id) => timers.delete(id), netstorm: { state: 'campaign', _lastCampaignMission: { name: 'Tutorial1' }, _gameClock: { time: () => ({ number: 25 }) } } };
    return { view, handlers, calls, timers };
}

test('renderer 오류/원인/상태를 보존하고 프레임 증가만으로 활동을 반복하지 않는다', async () => {
    const { view, handlers, calls, timers } = fixture(), records = [], original = view.console.error;
    const dispose = installRendererLogging({ log: (record) => { records.push(record); return Promise.resolve(); } }, view);
    const error = new Error('frame-probe', { cause: new Error('root-cause') });
    view.console.error('원래 오류', { phase: 'frame' }, error);
    assert.equal(calls[0][1], '원래 오류'); assert.equal(records.at(-1).error.cause.message, 'root-cause');
    assert.equal(records.at(-1).context.mission, 'Tutorial1'); assert.ok(records.at(-1).error.stack.includes('renderer-logging.test.mjs'));
    handlers.get('error')({ message: 'window-probe', error, filename: 'game.js', lineno: 7, colno: 2 });
    assert.equal(records.at(-1).scope, 'renderer.uncaught'); assert.equal(records.at(-1).context.line, 7);
    handlers.get('unhandledrejection')({ reason: 'reject-probe' }); assert.equal(records.at(-1).error, 'reject-probe');
    const count = records.length; timers.get(1)(); assert.equal(records.length, count);
    view.netstorm._gameClock.time = () => ({ number: 99 }); timers.get(1)(); assert.equal(records.length, count);
    view.netstorm.state = 'mainMenu'; timers.get(1)(); assert.equal(records.length, count + 1);
    dispose(); dispose(); assert.equal(view.console.error, original); assert.equal(timers.size, 0); assert.equal(handlers.size, 0);
    const circular = {}; circular.self = circular; assert.equal(diagnosticValue(circular).self, '[깊이/순환 한도]');
    await Promise.resolve();
});

test('로그 전송 실패는 원래 console로 한 번만 알리고 후속 원래 오류도 남긴다', async () => {
    const { view, calls } = fixture();
    const dispose = installRendererLogging({ log: () => Promise.reject(new Error('bridge-down')) }, view);
    view.console.error('one'); view.console.error('two'); await Promise.resolve(); await Promise.resolve();
    assert.equal(calls.filter((call) => call[0] === 'error').length, 2);
    assert.equal(calls.filter((call) => call[0] === 'warn').length, 1); dispose();
});
