// 창 반납, CDP 분리, OS 종료, 도구 반환이 서로 다른 순서로 끝날 때의 측정을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { performance } from 'node:perf_hooks';
import { EventEmitter } from 'node:events';
import { observePackagedExit } from '../tools/packaged-exit-timing.mjs';

// 실제 프로세스를 닫지 않고 종료 사건과 도구 반환을 독립적으로 진행하는 관찰 대역이다.
function fixture(t) {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    const clock = { ms: 0 }; // 호출 순서를 압축해도 서로 다른 경과 시각을 명시해 검증한다.
    t.mock.method(performance, 'now', () => clock.ms);
    const page = new EventEmitter(), browser = new EventEmitter(); // 이번 세션의 창과 검사 연결이다.
    page.context = () => ({ browser: () => browser });
    page.isClosed = () => page.listenerCount('close') === 0;
    browser.isConnected = () => browser.listenerCount('disconnected') > 0;
    const os = Promise.withResolvers(), close = Promise.withResolvers(); // 자식의 종료와 검사 연결 정리를 따로 반납한다.
    const session = { pid: 17, exited: os.promise, close: () => close.promise };
    const saved = []; // 진행 중에 디스크로 전달되는 시점별 사본이다.
    const options = { slowMs: 5000, inspect: async () => [], saveDelay: sample => saved.push(structuredClone(sample)) };
    return { page, browser, session, os, close, saved, options, clock };
}

test('배포 종료: 프로세스가 먼저 끝나도 검사 연결 반납이 늦으면 표본을 남긴다', async t => {
    const { page, browser, session, os, close, saved, options, clock } = fixture(t);
    const result = observePackagedExit(session, page, options);
    clock.ms = 15; page.emit('close');
    clock.ms = 120; os.resolve({ code: 0 });
    await os.promise;
    clock.ms = 5000; t.mock.timers.tick(5000);
    assert.equal(saved.length, 1);
    const state = saved[0].delay; // OS 종료 이전으로 오인하면 안 되는 진단이다.
    assert.ok(state.exited && state.pageClosed && state.connected && !state.closeReturned);
    clock.ms = 6100; browser.emit('disconnected');
    clock.ms = 6102; close.resolve();
    const sample = await result;
    assert.deepEqual([sample.pageClosedMs, sample.ms, sample.disconnectedMs, sample.closeMs], [15, 120, 6100, 6102]);
    assert.deepEqual(sample.alive, []);
    assert.equal(saved.length, 2);
});

test('배포 종료: 창과 CDP가 반납된 뒤 프로세스만 지연되면 OS 조회 중의 exit 시각을 보존한다', async t => {
    const { page, browser, session, os, close, saved, options, clock } = fixture(t);
    const query = Promise.withResolvers(); // 조회가 끝나기 전에 OS 종료 사건이 관측된다.
    options.inspect = pid => { assert.equal(pid, session.pid); return query.promise; };
    const result = observePackagedExit(session, page, options);
    page.emit('close');
    browser.emit('disconnected');
    clock.ms = 5000; t.mock.timers.tick(5000);
    assert.ok(!saved[0].delay.exited && saved[0].delay.pageClosed && !saved[0].delay.connected);
    clock.ms = 7020; os.resolve({ code: 0 });
    await os.promise;
    clock.ms = 7021; close.resolve();
    await close.promise;
    clock.ms = 8300; query.resolve(['17 10 handle=0']);
    const sample = await result;
    assert.deepEqual([sample.ms, sample.closeMs, sample.inspectedMs], [7020, 7021, 8300]);
    assert.deepEqual(sample.alive, ['17 10 handle=0']);
});

test('배포 종료: 빠른 반납은 지연 자료를 만들지 않고 창과 연결 관측자를 모두 지운다', async t => {
    const { page, browser, session, os, close, saved, options } = fixture(t);
    const result = observePackagedExit(session, page, options);
    os.resolve({ code: 0 });
    close.resolve();
    const sample = await result;
    t.mock.timers.tick(6000);
    assert.equal(page.listenerCount('close'), 0);
    assert.equal(browser.listenerCount('disconnected'), 0);
    assert.deepEqual(saved, []);
    assert.equal(sample.pageClosedMs, null);
    assert.equal(sample.disconnectedMs, null);
});

test('배포 종료: 정상 종료 실패와 조회·중간 기록 실패를 최종 결과에 각각 남긴다', async t => {
    const { page, session, os, close, options } = fixture(t);
    options.inspect = async () => { throw new Error('조회 오류'); };
    options.saveDelay = () => { throw new Error('기록 오류'); };
    const result = observePackagedExit(session, page, options);
    t.mock.timers.tick(5000);
    os.resolve({ code: 1 });
    close.reject(new Error('앱 종료 실패'));
    const sample = await result;
    assert.equal(sample.result.code, 1);
    assert.equal(sample.error, '앱 종료 실패');
    assert.equal(sample.inspectionError, '조회 오류');
    assert.equal(sample.recordError, '기록 오류');
});
