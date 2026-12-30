// 파일 저장 IPC의 불허 호출/연산이 저장 장치를 만지지 않고 오류를 반환하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
// main 프로세스의 저장 IPC 요청 처리기를 만드는 함수이다.
const { makeStorageRequestHandler } = createRequire(import.meta.url)('../main/storage-ipc.js');

test('미신뢰 프레임과 불허 필드/연산은 파일 저장소를 호출하지 않는다', () => {
    const calls = [], handler = makeStorageRequestHandler({ isTrustedSender: (event) => event.trusted, store: { getItem: (key) => { calls.push(['get', key]); return null; }, setItem: (...args) => calls.push(['set', ...args]), removeItem: (key) => calls.push(['remove', key]) } });
    const untrusted = { trusted: false }; handler(untrusted, { op: 'getItem', key: 'netstorm.settings' });
    assert.equal(untrusted.returnValue.ok, false); assert.deepEqual(calls, []);
    // 문자열이 아닌 값·경로/알 수 없는 API·배열은 실행하지 않는다.
    for (const request of [null, [], { op: 'readFile', key: 'netstorm.settings' }, { op: 'setItem', key: 'netstorm.settings', value: {} }, { op: 'getItem', key: 'netstorm.settings', path: 'secret' }, { op: 'getItem', key: {} }]) {
        const event = { trusted: true }; handler(event, request); assert.equal(event.returnValue.ok, false); assert.deepEqual(calls, []);
    }
    const allowed = { trusted: true }; handler(allowed, { op: 'getItem', key: 'netstorm.settings' });
    assert.deepEqual(allowed.returnValue, { ok: true, value: null }); assert.deepEqual(calls, [['get', 'netstorm.settings']]);
});

test('파일 실패는 동기 오류 응답이고 전송할 수 없는 예외 객체를 노출하지 않는다', () => {
    const handler = makeStorageRequestHandler({ isTrustedSender: () => true, store: { getItem() { throw new Error('읽기 실패'); } } }), event = {};
    handler(event, { op: 'getItem', key: 'netstorm.settings' });
    assert.deepEqual(event.returnValue, { ok: false, error: '읽기 실패' });
    assert.equal(JSON.parse(JSON.stringify(event.returnValue)).error, '읽기 실패');
});
