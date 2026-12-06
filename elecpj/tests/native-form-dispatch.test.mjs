// 실제 CPP Form 분배기의 등록·함수 값 보관·현재 선택/VT 분배를 독립 입력으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { SquidHash } from '../../webpj/www/core/squid-hash.js';
import { SquidUnpop } from '../../webpj/www/core/squid-unpop.js';
import { RawSquidDestroy, SQUID_DESTROY_EFFECT } from '../../webpj/www/core/squid-destroy.js';
import { SquidFormDispatch } from '../../webpj/www/core/squid-form-dispatch.js';
// 새 수집도 원문/출처의 실제 해시를 함께 검사한다.
const file = process.env.NETSTORM_FORM_DISPATCH_ORACLE || new URL('./fixtures/native-form-dispatch-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_FORM_DISPATCH_METADATA || new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 첫 실제 예외를 보존하며 앞서 기록된 효과를 되돌리지 않는다.
const capture = work => { try { work(); return ''; } catch (cause) { return cause.message; } };
// 실제 Pool/공통 삭제기를 소유하며 외부 장치는 선택 기록 후 실패하거나 입력 선택값을 제공한다.
class Input {
    // 같은 실제 물리와 공통 삭제 장치다.
    pool = new SidPool(32768);
    types = Array.from({ length: 188 }, () => ({}));
    destroy = new RawSquidDestroy(this.pool, new SquidUnpop(this.pool, new SquidHash(), new Uint8Array(65536)), this.types);
    // 선택 함수의 실제 순서와 전체 반환값이다.
    trace = '';
    selected = 0;
    // 호출된 장치만 원문 순서로 기록한다.
    note(value) { this.trace += value + ';'; }
    // typed WORD와 Native DWORD를 서로 다른 입력으로 제공한다.
    assets(kind, prefix) { const hooks = { emit: event => { this.note(prefix + ' emit ' + Object.values(SQUID_DESTROY_EFFECT).indexOf(event.effect) + '/' + event.sid + '/' + event.flags); throw new Error(prefix + ' emit'); } }; if (kind !== 'raw') hooks.selected = () => { this.note(prefix + ' word'); return 0x4321; }; if (kind !== 'word') hooks.selectedRaw = () => { this.note(prefix + ' raw'); return prefix === 'first' ? 0x81234567 : 0xf123abcd; }; return hooks; }
    // 실제 루트 함수의 선택을 기록하고 게임 삭제 성공을 합성하지 않는다.
    root(prefix) { return (sid, flags, hooks) => { this.note(prefix + ' root ' + sid + '/' + flags); if (hooks.selectedRaw) this.selected = hooks.selectedRaw(); else if (hooks.selected) this.selected = hooks.selected(); throw new Error(prefix + ' root'); }; }
}

test('CPP Native/typed Form 분배의 최초·현재 자산 계약과 조기 호출0이 같다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 잘못된 등록은 외부 가상 함수를 실행하기 전에 실패한다.
    for (const [, patch, mode, failure, trace] of rows.filter(row => row[0] === 'guard')) { const input = new Input(); if (Number(patch)) input.destroy.bindPatchDiagnostics({}); const assets = input.assets('both', 'first'); if (mode === 'ctorMissingEmit') assets.emit = null; if (mode === 'ctorMissingSelection') assets.selected = assets.selectedRaw = null; if (mode === 'ctorRaw') assets.selected = null;
        const error = capture(() => { const dispatch = new SquidFormDispatch(input.pool, mode === 'ctorWrongPool' ? new Input().destroy : input.destroy, assets, input.root('first')); if (mode.startsWith('set')) { const next = input.assets('both', 'next'); let root = input.root('next'); if (mode === 'setMissingEmit') next.emit = null; if (mode === 'setMissingSelection') next.selected = next.selectedRaw = null; if (mode === 'setMissingDestroy') root = null; dispatch.setAssets(next, root); } }); assert.deepEqual([error, input.trace], [decode(failure), decode(trace)], patch + '/' + mode);
    }
});

test('CPP 기존/신규 Form 훅은 함수 존재와 현재 WORD/DWORD 선택·값 복사를 보존한다', () => {
    // 이전 훅의 모양은 그대로 두고 교체한 현재 함수만 선택한다.
    for (const row of rows.filter(value => value[0] === 'select')) { const [, patch, initial, replacement, mutate, ...expected] = row, input = new Input(); if (Number(patch)) input.destroy.bindPatchDiagnostics({}); const assets = input.assets(initial, 'first'), dispatch = new SquidFormDispatch(input.pool, input.destroy, assets, input.root('first')), old = dispatch.hooks(); if (Number(mutate)) assets.emit = assets.selected = assets.selectedRaw = null; let beforeWord = 0, beforeRaw = 0, afterWord = 0, afterRaw = 0, newWord = 0, newRaw = 0;
        const firstError = capture(() => { if (old.selected) beforeWord = old.selected(); if (old.selectedRaw) beforeRaw = old.selectedRaw(); }), next = input.assets(replacement, 'next'); dispatch.setAssets(next, input.root('next')); if (Number(mutate)) next.emit = next.selected = next.selectedRaw = null; const current = dispatch.hooks(), wordError = capture(() => { if (old.selected) afterWord = old.selected(); }), rawError = capture(() => { if (old.selectedRaw) afterRaw = old.selectedRaw(); }), newError = capture(() => { if (current.selected) newWord = current.selected(); if (current.selectedRaw) newRaw = current.selectedRaw(); });
        assert.deepEqual([Number(Boolean(old.selected)), Number(Boolean(old.selectedRaw)), Number(Boolean(current.selected)), Number(Boolean(current.selectedRaw)), beforeWord, beforeRaw, afterWord, afterRaw, newWord, newRaw, firstError, wordError, rawError, newError, input.trace], [...expected.slice(0, 10).map(Number), ...expected.slice(10, 15).map(decode)], patch + '/' + initial + '/' + replacement + '/' + mutate);
    }
});

test('CPP Native 현재 VT/typed TYPE와 최초 루트 보존·자산/종속 효과 분배가 같다', () => {
    // DEAD 입력은 실제 공통 삭제의 조기 복귀를 사용하며 다른 선택은 실제 등록 오류/관측 장치로 구분한다.
    for (const [, patch, table, type, action, failure, trace, selected, result, state] of rows.filter(row => row[0] === 'route')) { const input = new Input(); if (Number(patch)) input.destroy.bindPatchDiagnostics({}); const dispatch = new SquidFormDispatch(input.pool, input.destroy, input.assets('both', 'first'), action === 'rootUnbound' ? null : input.root('first')); dispatch.setAssets(input.assets('both', 'next'), input.root('next')); const sid = input.pool.allocate(), raw = input.pool.allocated(sid); new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(0, Number(table), true); raw[10] = Number(type); raw[11] = 2; let output = false;
        const error = capture(() => { if (action === 'root' || action === 'rootUnbound') { output = dispatch.destroy(sid, 0x80000001); return; } const hooks = dispatch.hooks(); if (action === 'unpop') { hooks.unpopForm(sid); return; } const effect = { pre: SQUID_DESTROY_EFFECT.preDestroy, post: SQUID_DESTROY_EFFECT.postDestroy, release: SQUID_DESTROY_EFFECT.releaseDependent, dependent: SQUID_DESTROY_EFFECT.destroyDependent, transmit: SQUID_DESTROY_EFFECT.transmit, clear: SQUID_DESTROY_EFFECT.clearSelection }[action]; hooks.emit({ effect, sid, parent: 0, flags: 0x80000001 }); }); assert.deepEqual([error, input.trace, input.selected, Number(output), input.pool.slot(sid)[11]], [decode(failure), decode(trace), Number(selected), Number(result), Number(state)], patch + '/' + table + '/' + type + '/' + action);
    }
});
