// 실제 C++ 판독 결과와 전체 200행 물리·부분 실패를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import crypto from 'node:crypto';
import fs from 'node:fs';
import { BuildReplayState, readBuildReplay } from '../../webpj/www/core/raw-build-replay.js';

// C++ 관측 도구와 같은 독립 FILE 입력이다.
const cases = new Map([
    ['empty', ''], ['valid', 'gun (1.25, -2.5) canon=-3 rotation=257 delta=0.5\n'],
    ['two', 'RLlabel (0, 0) canon=0 rotation=0 delta=1\nwind (12, 7) canon=19 rotation=3 delta=2.5\n'],
    ['name', 'alpha'], ['partial-x', 'alpha (1.5,'], ['partial-y', 'alpha (1.5, -2.25) canon='],
    ['partial-canon', 'alpha (1, 2) canon=-3 rotation='], ['partial-rotation', 'alpha (1, 2) canon=-3 rotation=4 delta='],
    ['bad-name', 'abcdefghijklmnopqrst (1, 2) canon=3 rotation=4 delta=5\n'],
    ['bad-comma', 'alpha (1 2) canon=3 rotation=4 delta=5'], ['exponent', 'alpha (1e+2, -0.125) canon=+12 rotation=-5 delta=1e-3'],
    ['whitespace', '  alpha\t( 1 ,\n 2 ) canon=3 rotation=4 delta=5\r\n'],
    ['prefix', 'alpha (1, 2) canon=3 rotation=4 delta=5\nnext (6,'], ['nonfinite', 'alpha (inf, -inf) canon=3 rotation=4 delta=nan'],
    ['hex', 'alpha (0x1.8p+2, -0x1p-1) canon=3 rotation=4 delta=0x1p+0'],
    ['broken-exponent', 'alpha (1e+, 2) canon=3 rotation=4 delta=5'], ['broken-hex', 'alpha (0x1p+, 2) canon=3 rotation=4 delta=5'],
    ['nan-payload', 'alpha (nan(foo), 2) canon=3 rotation=4 delta=5'], ['large-integer', 'alpha (1, 2) canon=4294967297 rotation=-2147483649 delta=5'],
    ['float-midpoint', 'alpha (1.000000059604644775390625, 1.000000059604644775390626) canon=3 rotation=4 delta=1.000000178813934326171875'],
    ['float-limits', 'alpha (7.006492321624085354618647916449580656401e-46, 3.40282356779733661637539395458142568448e38) canon=3 rotation=4 delta=-0'],
    ['signed-nan', 'alpha (-nan, +inf) canon=0 rotation=0 delta=nan'],
    ['integer-overflow', 'alpha (1, 2) canon=999999999999999999999 rotation=-999999999999999999999 delta=5'],
    ['hex-no-exponent', 'alpha (0x12, 0x.8) canon=0 rotation=0 delta=1'],
    ['negative-zero', 'alpha (-0.0, -1e-9999) canon=0 rotation=0 delta=1e9999'],
    ['unterminated-nan', 'alpha (nan(foo, 2) canon=0 rotation=0 delta=5'],
]);
// 정확히 200행과 그 뒤 부분 입력은 별개의 원문 경계를 검사한다.
const lines = 'x (1, 2) canon=3 rotation=4 delta=5\n'.repeat(200);
cases.set('limit', lines); cases.set('overflow', lines + 'z');
// C++ 판독기가 낸 기대 결과 자료이다.
const fixture = JSON.parse(fs.readFileSync(new URL('./fixtures/build-replay-reader-cpp-20261214.json', import.meta.url), 'utf8'));

// 정상/예외 접두와 미작성 tail까지 C++에서 실제 관측한 바이트와 비교한다.
test('건설 기록 판독은 C++ FILE의 부분 쓰기·EOF·200행 경계와 일치한다', () => {
    assert.equal(fixture.cases.length, cases.size);
    // 관측 후 제품 C++이나 관측 입력이 바뀌면 이전 결과를 새 기준으로 가장하지 않는다.
    for (const [file, sha] of Object.entries(fixture.sources_sha256)) {
        const source = fs.readFileSync(new URL('../../' + file, import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
        assert.equal(crypto.createHash('sha256').update(source, 'utf8').digest('hex'), sha, file);
    }
    // 기대 사례마다 같은 입력을 판독해 결과를 비교한다.
    for (const expected of fixture.cases) {
        assert.ok(cases.has(expected.name));
        const state = new BuildReplayState(new Uint8Array(8016).fill(0xa5)); let assertions = 0, now = 0, result = 'ok';
        try {
            readBuildReplay(new TextEncoder().encode(cases.get(expected.name)), state, {
                now: () => { now += 1; return 123.5; },
                assertion: (expression, file, line) => { assert.deepEqual([expression, file, line], ['i < NUM_EVENTS', '.\\Recorder.cpp', 0x69]); assertions += 1; },
            });
        } catch (error) { if (!(error instanceof RangeError)) throw error; result = 'range'; }
        assert.equal(result, expected.result, expected.name); assert.equal(assertions, expected.assertions, expected.name); assert.equal(now, expected.now, expected.name);
        assert.equal(state.current, expected.current, expected.name); assert.equal(state.count, expected.count, expected.name);
        assert.equal(Buffer.from(state.raw.subarray(8000, 8008)).toString('hex'), expected.previous, expected.name);
        assert.equal(crypto.createHash('sha256').update(state.raw.subarray(0, 8000)).digest('hex'), expected.events_sha256, expected.name);
    }
});

// 외부 진단과 시계가 실패해도 그 전에 끝난 원문 쓰기는 되돌리지 않는다.
test('건설 기록 판독은 진단·시계 예외의 부분 상태와 호출 순서를 보존한다', () => {
    const bytes = new TextEncoder().encode('x (1, 2) canon=3 rotation=4 delta=5\n');
    const state = new BuildReplayState(new Uint8Array(8016).fill(0xa5)); const clockError = new Error('시계 실패');
    assert.throws(() => readBuildReplay(bytes, state, { now: () => { throw clockError; } }), error => error === clockError);
    assert.equal(state.current, 0); assert.equal(state.count, 1); assert.equal(state.events[0].x, 1);
    assert.equal(Buffer.from(state.raw.subarray(8000, 8008)).toString('hex'), 'a5a5a5a5a5a5a5a5');
    const full = new BuildReplayState(new Uint8Array(8016).fill(0xa5)); const assertionError = new Error('진단 실패');
    assert.throws(() => readBuildReplay(new TextEncoder().encode(lines), full, { assertion: () => { throw assertionError; }, now: () => assert.fail('진단 실패 뒤 시계') }), error => error === assertionError);
    assert.equal(full.current, 0xa5a5a5a5); assert.equal(full.count, 0xa5a5a5a5); assert.equal(full.events[199].x, 1);
});
