// 이관 IPC의 호출자·인수 검증과 제한된 상태/배치 응답을 Electron 없이 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
// 메인 전용 검증기는 순수한 요청과 목록 장치만 받는다.
const require = createRequire(import.meta.url), { makeEditorImportHandler, makeEditorImportStatusHandler } = require('../main/editor-import-ipc.js');

// 파일 경로 없이 같은 장치의 상태/시작/다음/취소만 선택해야 한다.
test('편집 이관 IPC: 같은 장치의 제한된 상태·배치 연산', () => {
    const calls = [], catalog = {
        needsImport: () => { calls.push('status'); return true; },
        startImport: (request) => { calls.push(['start', request]); return { done: false, completed: 4, total: 5 }; },
        stepImport: () => { calls.push('next'); return { done: false, completed: 5, total: 5 }; },
        cancelImport: () => { calls.push('cancel'); return null; },
    };
    const hooks = { getCatalog: () => catalog, isTrustedSender: (event) => event.trusted }, status = makeEditorImportStatusHandler(hooks), invoke = makeEditorImportHandler(hooks), event = { trusted: true };
    status(event); assert.deepEqual(event.returnValue, { ok: true, value: true });
    assert.deepEqual(invoke(event, { op: 'start', request: { userName: '사제' } }), { ok: true, value: { done: false, completed: 4, total: 5 } });
    assert.equal(calls[1][1].userName, '사제'); assert.equal(calls[1][1].refresh, true);
    assert.deepEqual(invoke(event, { op: 'next' }).value, { done: false, completed: 5, total: 5 });
    assert.deepEqual(invoke(event, { op: 'cancel' }), { ok: true, value: null }); assert.equal(calls.at(-1), 'cancel');
});

// 검증 실패는 장치 생성보다 앞서 거부한다. 임의 경로·다중 인수·미신뢰 프레임은 진행 상태를 만지지 못한다.
test('편집 이관 IPC: 불신 호출자와 잘못된 요청은 장치 접근 전에 거부', () => {
    let created = 0;
    const hooks = { getCatalog: () => { created++; throw new Error('호출되면 안 됨'); }, isTrustedSender: (event) => event.trusted }, invoke = makeEditorImportHandler(hooks), status = makeEditorImportStatusHandler(hooks);
    // 모든 요청은 별도로 검증하므로 앞선 실패 뒤에도 장치를 생성하지 않는다.
    for (const input of [null, [], {}, { op: 'read' }, { op: 'next', path: '../outside' }, { op: 'cancel', request: {} }, { op: 'start' }, { op: 'start', request: { path: 'd/a.fort' } }, { op: 'start', request: { refresh: 1 } }]) assert.equal(invoke({ trusted: true }, input).ok, false);
    assert.equal(invoke({ trusted: false }, { op: 'next' }).ok, false); assert.equal(invoke({ trusted: true }, { op: 'next' }, 0).ok, false);
    const extra = { trusted: true }; status(extra, {}); assert.equal(extra.returnValue.ok, false);
    const untrusted = { trusted: false }; status(untrusted); assert.equal(untrusted.returnValue.ok, false); assert.equal(created, 0);
});

// 실제 원인 객체는 그대로 기록하고 예외/로깅 오류를 성공이나 빈 목록으로 바꾸지 않는다.
test('편집 이관 IPC: 원래 오류 기록과 메시지 상한', () => {
    const error = new Error('거부'.repeat(2000)), logged = [], hooks = { getCatalog: () => { throw error; }, isTrustedSender: () => true, onError: (actual) => { logged.push(actual); throw new Error('기록 오류'); } };
    const invoke = makeEditorImportHandler(hooks), event = {};
    assert.equal(invoke(event, { op: 'next' }).error.length, 2048); makeEditorImportStatusHandler(hooks)(event);
    assert.equal(event.returnValue.ok, false); assert.equal(event.returnValue.error.length, 2048); assert.deepEqual(logged, [error, error]);
});
