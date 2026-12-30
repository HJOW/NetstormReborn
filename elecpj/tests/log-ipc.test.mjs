// 로그 전송의 출처/형식/크기와 main 치명 오류의 기록→종료 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { EventEmitter } from 'node:events';
import { createRequire } from 'node:module';
// CommonJS 모듈을 불러오기 위한 require 함수이다.
const require = createRequire(import.meta.url);
// main 프로세스의 로그 요청 처리기와 콘솔 로그 처리기를 만드는 함수이다.
const { makeLogRequestHandler, makeConsoleLogHandler } = require('../main/log-ipc.js');
// main 프로세스의 치명 오류 기록 설치 함수이다.
const { installCrashLogging } = require('../main/crash-logging.js');

test('로그 요청은 최상위 앱의 제한된 값만 받으며 CEF 진단도 문맥을 보존한다', () => {
    const records = [], log = { record: (...args) => records.push(args) }, event = {};
    const blocked = makeLogRequestHandler({ log, isTrustedSender: () => false });
    assert.equal(blocked(event, { get level() { return assert.fail('권한 검증 전 읽기 금지'); } }).ok, false);
    const allowed = makeLogRequestHandler({ log, isTrustedSender: () => true });
    // 경로 지정·알 수 없는 필드/등급·큰 문맥은 기록 전에 거부한다.
    for (const record of [{ level: 'error', scope: '../file', message: 'x' }, { level: 'error', scope: 'frame', message: 'x', path: '/x' }, { level: 'bad', scope: 'frame', message: 'x' }, { level: 'error', scope: 'frame', message: 'x', context: 'a'.repeat(150000) }]) assert.equal(allowed(event, record).ok, false);
    assert.deepEqual(records, []);
    assert.equal(allowed(event, { level: 'error', scope: 'frame', message: '원인', error: { stack: 'stack' }, context: { phase: 'tick' } }).ok, true);
    assert.equal(records[0][3].error.stack, 'stack');
    makeConsoleLogHandler(log)({ level: 'warning', message: 'CEF warning', sourceId: 'netstorm-app://game/a.js', lineNumber: 12, frame: { url: 'netstorm-app://game/' } });
    assert.equal(records[1][0], 'warning'); assert.equal(records[1][3].context.line, 12);
});

test('처리되지 않은 main 오류는 동기 기록 뒤 종료하고 자기 핸들러만 해제한다', () => {
    // 두 실제 Node 사건 각각의 독립 설치를 검사하며 현재 검사 프로세스를 종료하지 않는다.
    for (const event of ['uncaughtException', 'unhandledRejection']) {
        const runtime = new EventEmitter(), actions = [], error = new Error('fatal-probe');
        const dispose = installCrashLogging({ runtime, log: { record: (...args) => actions.push(['record', ...args]) }, exit: (code) => actions.push(['exit', code]) });
        runtime.emit(event, error, 'runtime');
        assert.equal(actions[0][0], 'record'); assert.equal(actions[0][1], 'fatal'); assert.equal(actions[0][4].error, error);
        assert.deepEqual(actions[1], ['exit', 1]); dispose();
        assert.equal(runtime.listenerCount('uncaughtException'), 0); assert.equal(runtime.listenerCount('unhandledRejection'), 0);
    }
});
