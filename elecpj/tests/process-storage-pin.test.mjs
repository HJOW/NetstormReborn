// 공개 Clear/Reclaim의 실제 CPP shared_ptr 보유 수·첫 예외·재대여를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { SquidHash } from '../../webpj/www/core/squid-hash.js';
import { SquidUnpop } from '../../webpj/www/core/squid-unpop.js';
import { RawSquidDestroy, SQUID_DESTROY_EFFECT } from '../../webpj/www/core/squid-destroy.js';
import { BaseProcess } from '../../webpj/www/core/kernel.js';
import { createProcessHostRuntime } from '../../webpj/www/core/squid-process.js';
import { createRuntimePin } from '../../webpj/www/core/runtime-pin.js';
import { RawProcessHostStorage } from '../../webpj/www/core/raw-process-host-storage.js';
// 원문 관측/출처를 함께 읽고 새 수집 입력도 같은 BYTE 해시로 검증한다.
const file = process.env.NETSTORM_STORAGE_PIN_ORACLE || new URL('./fixtures/process-storage-pin-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_STORAGE_PIN_METADATA || new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 첫 실제 오류만 기록하며 앞서 수행한 효과를 되돌리지 않는다.
const capture = work => { try { work(); return ''; } catch (cause) { return cause.message; } };
// 실제 Kernel 가상 소멸에서 관측 장치만 호출한다.
class FinalAction extends BaseProcess {
    // 실제 삭제 시 호출할 입력 장치다.
    #action;
    // 호출 장치는 이 객체의 실제 소멸까지 보관한다.
    constructor(action) { super(); this.#action = action; }
    // 단일 Clear 또는 최종 물리 반납에서만 효과를 실행한다.
    destroy() { this.#action(); }
}

test('CPP Clear/Reclaim은 실제 owner를 정상/첫 예외까지 보유하고 호출 수·재대여를 복구한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 각 실제 Pool/Kernel/삭제기와 발급 Runtime pin의 호출 순서를 독립 CPP 입력에 맞춘다.
    for (const [, action, mode, first, second, expectedTrace, expectedPins, expectedEffects, expectedActive, expectedReferences, expectedSize, expectedRebind] of rows) {
        const pool = new SidPool(32768), types = Array.from({ length: 188 }, () => ({})), destroy = new RawSquidDestroy(pool, new SquidUnpop(pool, new SquidHash(), new Uint8Array(65536)), types), owner = new RawProcessHostStorage(pool, types), runtime = createProcessHostRuntime({ destroy }), resource = { value: 7 }; let holders = 0, pins = 0, effects = 0, trace = '', use, previous;
        const note = text => { trace += text + '/' + runtime.activeCalls + '/' + (1 + holders) + ';'; };
        try {
            if (mode !== 'noRuntime') use = owner.bind(runtime); if (mode === 'guard') previous = use.clearForState();
            const effect = () => { effects += 1; note('effect'); if (mode === 'guard') note('guard ' + capture(() => use.returnForState(previous))); if (mode === 'replacePin') runtime.pin = () => { note('replacement pin'); throw new Error('replacement pin'); }; if (mode === 'emitThrow') throw new Error('emit failure'); };
            if (action === 'clear') owner.kernel.add(new FinalAction(effect));
            else if (mode !== 'noEmit') runtime.asset.emit = event => { assert.deepEqual(event, { effect: SQUID_DESTROY_EFFECT.destroyDependent, sid: 0xf123, parent: 0, flags: 0 }); effect(); };
            if (mode !== 'noPin') runtime.pin = () => { pins += 1; note('pin'); if (mode === 'pinThrow') throw new Error('pin failure'); if (mode === 'emptyPin') return null; holders += 1; return createRuntimePin(resource, () => { holders -= 1; }); };
            const invoke = () => { if (action === 'clear') use.clearForState(); else owner.reclaimForAllocation(0xf123); }, error = capture(invoke), nextError = mode === 'replacePin' ? capture(invoke) : '', observed = trace, size = owner.kernel.size, references = 1 + holders, active = runtime.activeCalls; use?.release(); const rebind = capture(() => { owner.bind(runtime).release(); });
            assert.deepEqual([error, nextError, observed, pins, effects, active, references, size, rebind], [decode(first), decode(second), decode(expectedTrace), Number(expectedPins), Number(expectedEffects), Number(expectedActive), Number(expectedReferences), Number(expectedSize), decode(expectedRebind)], action + '/' + mode);
        } finally { use?.release(); owner.dispose(); }
    }
});
