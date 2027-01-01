// 원본1024관측의 실제 CRT·두 연속 호출·signed rand·재진입·소진·중단을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { generateSubscriberId, bindSubscriberIdCrtRandom } from '../../webpj/www/editor/raw-subscriber-id-generate.js';
import { CrtRandom } from '../../webpj/www/core/random.js';

// 부모 후보를 계산하지 않고 원본 장치 입력의 각 rand 응답만 준비한다.
function scripted(profile, ordinal) {
    if (ordinal <= 100) return (profile & 1) ? 0xffffffff : 0x7fffffff;
    const index = ordinal - 101, attempt = Math.trunc(index / 32), bit = 31 - index % 32;
    if (profile === 8) return [49, 50, 99, 100, 0xffffffff, 0xffffff9c, 0x80000000, 0x7fffffff][index % 8];
    if (profile === 9) return 0xffffffff; if (profile === 10) return 0x80000000; if (profile === 11) return 0x7fffffff; if (profile === 12) return [49, 50, 99, 100][index % 4];
    const masks = [65, 0, 64, attempt ? 65 : 0, attempt < 15 ? 0 : 65, 0xffffffff, 0x80000040, attempt < 15 ? 0x80000040 : 0x80000041];
    return masks[profile] & (1 << bit) ? 0 : 50;
}

test('독립 원본1024행의 실제 CRT 상태·연속 반환·현재 플래그·모든 외부 호출 순서가 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/subscriber-id-generate-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 1024);
    const stop = Symbol('명시 장치 중단'); // 정상 실패 DWORD와 외부 중단을 구별한다.
    for (const line of rows) { // 기대 결과는 기존 fixture 출력 열에서만 읽는다.
        const row = line.split('\t'), fields = row[1].split(','), input = fields.slice(0, 7).map(Number), mutation = fields[7], random = new CrtRandom(input[2]), globals = { initialized: input[1] }, trace = [], results = []; let calls = 0, status = 'normal';
        // mutation에 적힌 경계에 도달하면 중단, 초기화 값 변경, 난수 소비 같은 개입을 실행한다.
        const mutate = (boundary) => {
            const split = mutation.indexOf('-'); if (split < 0) return; const trigger = mutation.slice(0, split), action = mutation.slice(split + 1), base = boundary.replace(/\d+$/u, ''); if (trigger !== boundary && trigger !== base) return;
            if (action === 'stop') throw stop;
            if (action === 'init7') globals.initialized = 7; else if (action === 'init0') globals.initialized = 0; else if (action === 'initffffffff') globals.initialized = 0xffffffff; else if (action === 'crt9') random.setState(9); else if (action === 'crt0') random.setState(0); else throw new Error('미해석 변형: ' + action);
        };
        const hooks = bindSubscriberIdCrtRandom(random, { time32: () => { trace.push('T'); mutate('time1'); return input[3] | 0; }, clock: () => { trace.push('C'); mutate('clock1'); return input[4]; }, expired: (level, message) => { trace.push(`E:${level}:${message.replace('\n', '\\n')}`); mutate('expired1'); } });
        const seed = hooks.seed, next = hooks.next; hooks.seed = (value) => { trace.push('S:' + value); mutate('seed1'); seed(value); };
        hooks.next = () => { calls++; trace.push(`R:${calls}:${globals.initialized}:${random.state}`); mutate('rand' + calls); return input[0] ? scripted(input[5], calls) | 0 : next(); };
        try { for (let invocation = 0; invocation < input[6]; invocation++) { calls = 0; trace.push('I:' + (invocation + 1)); results.push(generateSubscriberId(globals, hooks)); } } catch (error) { if (error !== stop) throw error; status = 'stop'; } // 연속 호출에서 CRT/플래그를 초기화하지 않는다.
        assert.equal(status, row[2]); assert.equal(results.join(',') || '-', row[3]); assert.equal(`${globals.initialized},${random.state}`, row[4]); assert.equal(trace.join(';'), row[5]);
    }
});

test('미선택 시각 장치·실패 전 현재 플래그·seed 뒤 감김·612회 소진의 로그 경계를 보존한다', () => {
    const globals = { initialized: 1 }; let calls = 0;
    assert.equal(generateSubscriberId(globals, { next: () => { calls++; return 0; } }), 0x07ffffff); assert.equal(calls, 132); assert.equal(globals.initialized, 1);
    globals.initialized = 0; assert.throws(() => generateSubscriberId(globals, { time32: () => { globals.initialized = 7; return -1; } }), /clock/u); assert.equal(globals.initialized, 7);
    const crt = new CrtRandom(99), hooks = bindSubscriberIdCrtRandom(crt, { time32: () => 0, clock: () => 1 }); const seed = hooks.seed; hooks.seed = (value) => { globals.initialized = 0xffffffff; seed(value); }; hooks.next = null; globals.initialized = 0;
    assert.throws(() => generateSubscriberId(globals, hooks), /next/u); assert.equal(globals.initialized, 0); assert.equal(crt.state, 1);
    globals.initialized = 1; calls = 0; assert.throws(() => generateSubscriberId(globals, { next: () => { calls++; return 50; } }), /expired/u); assert.equal(calls, 612); assert.equal(globals.initialized, 1);
});
