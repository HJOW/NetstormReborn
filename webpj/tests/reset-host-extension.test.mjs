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
