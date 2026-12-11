// 현재 PC 이름·localhost의 동기 IPC가 신뢰된 호출만 허용하고 외부 DNS를 사용하지 않는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';

// main 전용 실제 OS 이름 장치와 같은 IPC 처리기를 빌린다.
const require = createRequire(import.meta.url), { localName } = require('../main/root-platform-devices.js'), { makeLocalNameHandler } = require('../main/local-name-ipc.js');

test('로컬 이름 IPC는 localhost와 현재 PC만 조회하고 미확인 이름은 null이다', () => {
    const handler = makeLocalNameHandler({ resolve: localName, isTrustedSender: event => event.trusted }), event = { trusted: true };
    handler(event, 'localhost'); assert.equal(event.returnValue.ok, true); assert.deepEqual([...event.returnValue.value], [127, 0, 0, 1]);
    handler(event, 'unknown-local-name-invalid'); assert.deepEqual(event.returnValue, { ok: true, value: null });
    const hostname = require('node:os').hostname(), expected = localName(hostname); handler(event, hostname); assert.deepEqual(event.returnValue, { ok: true, value: expected });
});

test('로컬 이름 IPC는 신뢰하지 않은 문서와 잘못된 입력을 조회 전에 거부한다', () => {
    let calls = 0; const handler = makeLocalNameHandler({ resolve: () => { calls += 1; return null; }, isTrustedSender: event => event.trusted }), event = { trusted: false };
    handler(event, 'localhost'); assert.equal(event.returnValue.ok, false); assert.equal(calls, 0); event.trusted = true;
    // 잘못된 이름마다 실제 이름 장치를 호출하지 않는다.
    for (const value of ['', 'a'.repeat(80), 'a\0b', 1, {}]) { handler(event, value); assert.equal(event.returnValue.ok, false); }
    assert.equal(calls, 0);
    const bad = makeLocalNameHandler({ resolve: () => Uint8Array.of(1), isTrustedSender: () => true }); bad(event, 'localhost'); assert.equal(event.returnValue.ok, false);
});
