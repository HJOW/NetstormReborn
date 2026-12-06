// 공개 CPP 공통 삭제의 현재 선택 폭/우선순위를 실제 삭제와 부분 실패로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { SquidHash } from '../../webpj/www/core/squid-hash.js';
import { SquidUnpop } from '../../webpj/www/core/squid-unpop.js';
import { RawSquidDestroy, SQUID_DESTROY_EFFECT } from '../../webpj/www/core/squid-destroy.js';
// 새 수집에서도 실제 원문 BYTE/출처 해시를 검증한다.
const file = process.env.NETSTORM_DESTROY_SELECTION_ORACLE || new URL('./fixtures/destroy-selection-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_DESTROY_SELECTION_METADATA || new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 첫 실제 오류만 반환하고 이미 끝난 가상 효과/물리 쓰기는 보존한다.
const capture = work => { try { work(); return ''; } catch (cause) { return cause.message; } };

test('CPP typed/PATCH 삭제는 현재 raw DWORD를 우선하고 선택 해제·첫 오류·실제 Pool 반납이 같다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 같은 실제 Pool/공통 삭제와 WORD·DWORD·둘 다/없음, 전체 비트·전송 뒤 교체를 독립 구성한다.
    for (const [, patch, kind, valueIndex, flags, mode, expectedSid, expectedValue, failure, expectedTrace, slot, pre, post, free, deletions] of rows) {
        const pool = new SidPool(32768), types = Array.from({ length: 188 }, () => ({})); types[70].name = 'selection'; const destroy = new RawSquidDestroy(pool, new SquidUnpop(pool, new SquidHash(), new Uint8Array(65536)), types), sid = pool.allocate(), raw = pool.allocated(sid), hooks = {}; raw.fill(0); new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(0, 0x501dd0, true); raw[10] = 70; raw[11] = 4; const value = [0, sid, (0x10000 | sid) >>> 0, (0xf0000000 | sid) >>> 0, 0xffffffff][Number(valueIndex)]; let trace = ''; const note = text => { trace += text + ';'; };
        if (Number(patch)) destroy.bindPatchDiagnostics({ assertion: (expression, file, line) => { note('assert ' + expression + '/' + file + '/' + line); }, trace: (level, text) => { note('log ' + level + '/' + text); }, loadedCostTypes: types });
        if (kind === 'word' || kind === 'both') hooks.selected = () => { note('word query'); if (mode === 'queryThrow') throw new Error('selected failure'); return (kind === 'both' ? sid : value) & 0xffff; };
        if (kind === 'raw' || kind === 'both') hooks.selectedRaw = () => { note('raw query'); if (mode === 'queryThrow') throw new Error('selected failure'); return value; };
        hooks.emit = event => { note('emit ' + Object.values(SQUID_DESTROY_EFFECT).indexOf(event.effect) + '/' + event.sid + '/' + event.parent + '/' + event.flags); if (event.effect === SQUID_DESTROY_EFFECT.preDestroy) destroy.completePreDestroy(); if (event.effect === SQUID_DESTROY_EFFECT.postDestroy) destroy.completePostDestroy(); if (event.effect === SQUID_DESTROY_EFFECT.clearSelection && mode === 'clearThrow') throw new Error('clear failure'); if (event.effect === SQUID_DESTROY_EFFECT.transmit) { if (mode === 'transmitRebind') hooks.selectedRaw = () => { note('replacement query'); return (0x10000 | sid) >>> 0; }; if (mode === 'transmitDrop') hooks.selected = hooks.selectedRaw = null; } };
        const error = capture(() => destroy.destroy(sid, Number(flags), hooks)); assert.deepEqual([sid, value, error, trace, Buffer.from(pool.slot(sid)).toString('hex'), destroy.preDepth, destroy.postDepth, pool.freeCount, pool.deletions(false).length], [Number(expectedSid), Number(expectedValue), decode(failure), decode(expectedTrace), slot, Number(pre), Number(post), Number(free), Number(deletions)], [patch, kind, valueIndex, flags, mode].join('/'));
    }
});
