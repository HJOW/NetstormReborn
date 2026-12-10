// 호스트 초기화가 등록된 경우의 확인 토큰·중복 실행/실패와 웹 기본 경로 보존을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm } from '../www/netstorm.js';

// 호스트 없는 기본 저장소를 일부러 제공하지 않아 호스트 분기에서 웹 삭제가 일어나면 실패한다.
function makeApp(reset) {
    const actions = [], app = new Netstorm({ platform: { extensions: { 'settings.resetAll': reset } } });
    app._root = { ownerDocument: { defaultView: { alert: () => actions.push('alert'), location: { reload: () => actions.push('reload') }, get localStorage() { throw new Error('웹 저장소 접근 금지'); } } } };
    app.destroy = () => actions.push('destroy'); return { app, actions };
}

test('호스트 초기화도 확인 창 토큰 없이 실행되지 않으며 중복 비동기 요청을 합친다', async () => {
    let calls = 0, release;
    const pending = new Promise((resolve) => { release = resolve; });
    const { app, actions } = makeApp(() => { calls += 1; return pending; });
    const warn = console.warn; console.warn = () => {};
    try { assert.equal(app._openTell('Patch1101.ResetAllConfirmed'), false); } finally { console.warn = warn; }
    assert.equal(calls, 0);
    app._resetAllArmed = true; assert.equal(app._openTell('Patch1101.ResetAllConfirmed'), true);
    app._resetAll(); await Promise.resolve(); assert.equal(calls, 1); release(); await pending; await Promise.resolve();
    assert.deepEqual(actions, []);
});

test('호스트 실패는 안내하고 웹 삭제/재로딩/종료로 대체하지 않는다', async () => {
    const { app, actions } = makeApp(() => { throw new Error('host-denied'); });
    const error = console.error; console.error = () => {};
    try { await app._resetAll(); } finally { console.error = error; }
    assert.deepEqual(actions, ['alert']); assert.equal(app._hostResetPending, false);
});

test('호스트 초기화 대기는 프레임·메뉴·키·포인터의 Native 접근을 막고 실패 뒤 입력을 연다', async t => {
    let reject; const waiting = new Promise((resolve, fail) => { reject = fail; }), { app, actions } = makeApp(() => waiting), errors = [];
    t.mock.method(console, 'error', (...args) => errors.push(args));
    const pending = app._resetAll(); await Promise.resolve();
    app._canvas = {}; app._startFrameLoop = () => actions.push('frame-scheduled'); app.options.onMenuCommand = () => assert.fail('초기화 중 메뉴 실행');
    app._onFrame(100); app._onMenuCommand({ name: 'Tell' }, 'Test'); app._onPointerDown({});
    let prevented = false; app._onKeyDown({ preventDefault: () => { prevented = true; } });
    assert.equal(prevented, true); assert.deepEqual(errors, []); assert.deepEqual(actions, ['frame-scheduled']);
    reject(new Error('reset-failed')); await pending; assert.equal(app._hostResetPending, false); assert.equal(errors.length, 1); assert.equal(actions.at(-1), 'alert');
});

test('이전 앱의 초기화 실패는 새 앱의 대기 플래그나 안내를 변경하지 않는다', async t => {
    let reject; const waiting = new Promise((resolve, fail) => { reject = fail; }), { app, actions } = makeApp(() => waiting);
    t.mock.method(console, 'error', () => {});
    const pending = app._resetAll(); await Promise.resolve(); app._loadGeneration++; app._root = {}; app._hostResetPending = true;
    reject(new Error('old-reset-failed')); await pending;
    assert.equal(app._hostResetPending, true); assert.deepEqual(actions, []);
});
