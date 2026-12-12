// 확대 선택의 IPC 허용 범위와 실제 sandbox preload 전달을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import { createRequire } from 'node:module';

// 메인 핸들러는 창을 만들지 않는 독립 함수다.
const require = createRequire(import.meta.url), { makeDisplayHandler } = require('../main/display-ipc.js');

test('확대 IPC는 신뢰된 불리언 요청만 저장하고 오류를 전달한다', () => {
    const calls = []; let fail = false, enabled = false;
    const store = { getUpscale: () => { calls.push('read'); return enabled; }, setUpscale: value => { calls.push(['write', value]); if (fail) throw new Error('디스크 오류'); enabled = value; } };
    const handler = makeDisplayHandler({ store, current: {}, getWindow: () => assert.fail('창 접근'), isTrustedSender: event => event.trusted });
    // 미신뢰 발신자와 여분 필드·다른 값 형식은 저장소에 닿지 않는다.
    for (const [trusted, request] of [[false, { op: 'readUpscale' }], [false, { op: 'writeUpscale', enabled: true }], [true, { op: 'readUpscale', path: 'x' }], [true, { op: 'writeUpscale', enabled: 1 }], [true, { op: 'writeUpscale', enabled: false, path: 'x' }]]) {
        const event = { trusted }; handler(event, request); assert.equal(event.returnValue.ok, false); assert.deepEqual(calls, []);
    }
    const event = { trusted: true }; handler(event, { op: 'readUpscale' }); assert.deepEqual(event.returnValue, { ok: true, value: false });
    handler(event, { op: 'writeUpscale', enabled: true }); assert.deepEqual(event.returnValue, { ok: true, value: true });
    handler(event, { op: 'readUpscale' }); assert.deepEqual(event.returnValue, { ok: true, value: true });
    fail = true; handler(event, { op: 'writeUpscale', enabled: false }); assert.deepEqual(event.returnValue, { ok: false, error: '디스크 오류' }); assert.equal(enabled, true);
    assert.deepEqual(calls, ['read', ['write', true], 'read', ['write', false]]);
});

test('preload는 고정 확대 연산만 전달하고 실패를 예외로 알린다', () => {
    const calls = []; let host, result = { ok: true, value: false };
    const ipcRenderer = { sendSync: (...args) => { calls.push(args); return result; } };
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (_name, value) => { host = value; } } }), console });
    assert.equal(Object.isFrozen(host.display), true); assert.equal(host.display.readUpscale(), false); result = { ok: true, value: true }; assert.equal(host.display.writeUpscale(true), true);
    assert.deepEqual(JSON.parse(JSON.stringify(calls)), [['netstorm:display', { op: 'readUpscale' }], ['netstorm:display', { op: 'writeUpscale', enabled: true }]]);
    result = { ok: false, error: '저장 실패' }; assert.throws(() => host.display.writeUpscale(false), /저장 실패/u); assert.equal(host.display.sendSync, undefined);
});
