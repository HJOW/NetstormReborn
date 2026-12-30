// 지연 생성·정확한 파일명·UTF-8/스택/원인·메모리 한도·장치 실패를 실제 독립 파일로 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { createRequire } from 'node:module';
// 시험 대상인 오류 로그 클래스와 파일 이름·값 변환 함수이다.
const { ErrorLog, logFileName, logValue } = createRequire(import.meta.url)('../main/error-log.js');

// 고유 검사 디렉터리만 반납한다. 재귀 삭제 전에 절대 부모/이름을 확인한다.
function fixture(t) {
    const parent = os.tmpdir(), root = fs.mkdtempSync(path.join(parent, 'netstorm-elec-log-'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-elec-log-')); fs.rmSync(root, { recursive: true, force: true }); });
    return root;
}

test('정상 기록은 파일을 만들지 않고 첫 오류에 활동/UTF-8/중첩 원인/스택을 동기 저장한다', (t) => {
    const root = fixture(t), clock = () => new Date(2026, 11, 1, 12, 34, 56), log = new ErrorLog({ root, clock, metadata: { host: '한글 호스트' } });
    assert.equal(logFileName(clock()), '20261201123456.log'); log.note('startup', '시작');
    assert.equal(log.currentFile, null); assert.equal(fs.existsSync(path.join(root, 'logs')), false);
    const cause = new Error('원인'), error = new Error('실패😀', { cause }); error.code = 'EUNIT';
    assert.equal(log.record('error', 'frame', '프레임 실패', { error, context: { state: 'campaign', mission: 'Tutorial1' } }), true);
    assert.equal(path.basename(log.currentFile), '20261201123456.log');
    const text = fs.readFileSync(log.currentFile, 'utf8');
    // 기대한 문구가 모두 로그에 남았는지 확인한다.
    for (const expected of ['시작', '한글 호스트', '실패😀', '원인', 'EUNIT', 'Tutorial1', 'error-log.test.mjs']) assert.ok(text.includes(expected), expected);
    assert.equal(text.charCodeAt(0), 0xfeff);
    log.note('shutdown', '종료'); assert.ok(fs.readFileSync(log.currentFile, 'utf8').includes('종료'));
    const another = new ErrorLog({ root, clock }); another.record('fatal', 'process', '다른 프로세스 기록');
    const after = fs.readFileSync(log.currentFile, 'utf8'); assert.ok(after.includes('프레임 실패')); assert.ok(after.includes('다른 프로세스 기록'));
});

test('활동/진단 값은 순환·getter·크기 한도를 지키며 장치 실패는 한 번만 보고한다', (t) => {
    const root = fixture(t), failures = [], log = new ErrorLog({ root, onFailure: (error) => failures.push(error), io: { ...fs, openSync: () => { throw new Error('write-denied'); } } });
    for (let index = 0; index < 1100; index += 1) log.note('activity', index); // 오래된 정상 기록은 최대1024개로 제한한다.
    assert.equal(log.bufferedLineCount, 1024);
    const context = {}; context.self = context; Object.defineProperty(context, 'bad', { enumerable: true, get: () => assert.fail('getter 실행 금지') });
    assert.deepEqual(logValue(context), { self: '[순환 참조]', bad: '[접근자]' });
    assert.ok(logValue('x'.repeat(10000)).length < 9000);
    assert.equal(log.record('error', 'test', 'one'), false); assert.equal(log.record('fatal', 'test', 'two'), false); assert.equal(failures.length, 1);
    assert.equal(log.currentFile, null); assert.equal(logValue(NaN), 'NaN');
    assert.throws(() => log.record('unknown', 'test', 'x'), /심각도/);
});
