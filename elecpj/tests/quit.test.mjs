// 정상 종료의 신뢰 경계·응답 순서·창 준비 수명과 데스크톱 확인 문구를 검사한다. 실제 Electron은 별도 smoke가 맡는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { createQuitExtensions, presentQuitConfirmation } from '../src/platform/quit.js';

// 실제 메인 처리기를 Node 검사에 연결한다.
const require = createRequire(import.meta.url), { createQuitGate } = require('../main/quit-gate.js');

// OS 대신 관측 가능한 한 창과 수동 종료 스케줄러다.
function fixture(flush = () => {}) {
    const calls = [], scheduled = [], contents = { isDestroyed: () => false }, sender = { trusted: true, sender: contents };
    const gate = createQuitGate({ isTrustedSender: (event) => event.trusted, flush, quit: () => calls.push('quit'), sendRequest: (target) => calls.push(target), schedule: (callback) => scheduled.push(callback), onError: (error) => calls.push(error.message) });
    return { gate, calls, scheduled, contents, sender };
}

test('종료 IPC는 최상위 호출자·무인수/불리언 계약을 먼저 검사한다', () => {
    let flushes = 0; const { gate, sender } = fixture(() => { flushes += 1; }); // 잘못된 요청은 디스크/종료에 닿지 않는다.
    assert.throws(() => gate.ready({ trusted: false }, true), /허용/);
    // 불리언이 아닌 값들로 ready를 호출하면 모두 거부되는지 확인한다.
    for (const value of [null, 1, 'true', undefined]) assert.throws(() => gate.ready(sender, value), /불리언/);
    assert.throws(() => gate.ready(sender, true, 'extra'), /불리언/);
    assert.throws(() => gate.commit({ trusted: false }), /허용/);
    assert.throws(() => gate.commit(sender, 'extra'), /인수/); assert.equal(flushes, 0);
});

test('자기 창의 정리 요청은 준비 이후에만 보내고 flush/응답 뒤 종료를 한 번 예약한다', async () => {
    let release; const waiting = new Promise((resolve) => { release = resolve; }), { gate, calls, scheduled, contents, sender } = fixture(() => waiting);
    assert.equal(gate.request(contents), false); gate.ready(sender, true); assert.equal(gate.request(contents), true); assert.equal(calls[0], contents);
    assert.equal(gate.request({ isDestroyed: () => false }), false);
    gate.ready({ trusted: true, sender: {} }, false); assert.equal(gate.request(contents), true); // 다른 등록 반납은 자기 창을 지우지 않는다.
    const first = gate.commit(sender), second = gate.commit(sender); assert.equal(first, second); await Promise.resolve(); assert.equal(scheduled.length, 0);
    release(); assert.equal(await first, true); assert.equal(scheduled.length, 1); assert.equal(calls.includes('quit'), false);
    assert.equal(gate.request(contents), false); scheduled[0](); assert.equal(calls.at(-1), 'quit');
    assert.equal(await gate.commit(sender), true); assert.equal(scheduled.length, 1);
});

test('flush 실패는 승인하지 않고 다음 명시 종료에서 다시 시도한다', async () => {
    let failed = true; const { gate, sender, scheduled, contents } = fixture(() => { if (failed) throw new Error('FLUSH_PROBE'); });
    gate.ready(sender, true); await assert.rejects(gate.commit(sender), /FLUSH_PROBE/); assert.equal(scheduled.length, 0); assert.equal(gate.request(contents), true);
    failed = false; await gate.commit(sender); assert.equal(scheduled.length, 1);
});

test('preload 종료 알림은 사건/인수를 노출하지 않고 자기 구독만 반납한다', async () => {
    const listeners = new Map(), invocations = []; let host, argumentCount = -1; // 격리 VM에는 Electron의 최소 대역만 준다.
    const ipcRenderer = { on: (channel, callback) => { if (!listeners.has(channel)) listeners.set(channel, new Set()); listeners.get(channel).add(callback); }, removeListener: (channel, callback) => { const entries = listeners.get(channel); entries?.delete(callback); if (!entries?.size) listeners.delete(channel); }, invoke: async (...args) => { invocations.push(args); return true; } };
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (name, value) => { assert.equal(name, 'netstormHost'); host = value; } } }), console });
    assert.throws(() => host.onCloseRequested(1), /콜백/);
    const off = host.onCloseRequested(function () { argumentCount = arguments.length; }); // 실제 bridge 구독 콜백이다.
    let otherCalls = 0; const otherOff = host.onCloseRequested(() => { otherCalls += 1; }); // 두 번째 구독도 독립된 소유자다.
    // 닫기 요청 채널의 모든 리스너를 신뢰할 수 없는 인수와 함께 호출한다.
    for (const callback of listeners.get('netstorm:request-close')) callback({ secret: true }, 'untrusted-argument');
    assert.equal(argumentCount, 0); assert.equal(otherCalls, 1); assert.equal(invocations.length, 1);
    assert.deepEqual(invocations.at(-1), ['netstorm:close-ready', true]); off(); off(); assert.equal(invocations.length, 1); assert.equal(listeners.get('netstorm:request-close').size, 1);
    otherOff(); await Promise.resolve(); assert.equal(listeners.size, 0); assert.deepEqual(invocations.at(-1), ['netstorm:close-ready', false]);
});

test('6언어 종료 확인은 원문 QuitApp,99/DoNothing,0을 보존하고 영어 원문을 유지한다', async () => {
    const original = '<h2>original</h2>\n$Button=Quit,QuitApp,99\n$Button=Keep Playing,DoNothing,0\n', calls = [], extensions = createQuitExtensions({ quit: async () => calls.push('quit') });
    assert.equal(presentQuitConfirmation(original, 'quitabandon', 'english'), original);
    // 영어 외 언어마다 종료 확인 창의 명령은 유지되고 실패 문구가 번역되는지 확인한다.
    for (const language of ['korean', 'japanese', 'german', 'french', 'spanish']) {
        for (const target of ['quitabandon', 'quiteditmode']) {
            const body = presentQuitConfirmation(original, target, language); // 같은 명령을 쓰는 두 종류의 언어별 확인 창이다.
            assert.match(body, /\$Button=[^\n,]+,QuitApp,99\n/u); assert.match(body, /\$Button=[^\n,]+,DoNothing,0\n/u);
            assert.equal(body.split('$Button=').length, 3); assert.notEqual(extensions['presentation.quitFailure'](language), extensions['presentation.quitFailure']('english'));
        }
    }
    assert.equal(presentQuitConfirmation(original, 'other', 'korean'), original);
    assert.equal(extensions['presentation.menuLabel']('Quit Game', 'Quit Game', 'korean'), '게임 종료');
    assert.equal(extensions['presentation.menuLabel']('Quit', 'dejar de fumar', 'spanish'), 'Salir');
    assert.equal(extensions['presentation.menuLabel']('Other', 'translated', 'korean'), 'translated');
    await extensions['application.quit'](); assert.deepEqual(calls, ['quit']); assert.throws(() => createQuitExtensions({}), /호스트/);
});
