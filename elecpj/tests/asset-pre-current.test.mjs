// 실제 CPP 공통 자산 Pre의 현재 선택/기억점/로컬 owner와 전체 부분 상태를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { SquidHash } from '../../webpj/www/core/squid-hash.js';
import { SquidUnpop } from '../../webpj/www/core/squid-unpop.js';
import { RawSquidDestroy } from '../../webpj/www/core/squid-destroy.js';
import { SquidPostPopState } from '../../webpj/www/core/squid-postpop-state.js';
import { SquidDeletionState, SquidDestroyLifecycle, SQUID_DELETION_EFFECT } from '../../webpj/www/core/squid-destroy-lifecycle.js';
// 새 관측에도 원문 BYTE/출처 해시를 적용한다.
const file = process.env.NETSTORM_ASSET_PRE_ORACLE || new URL('./fixtures/asset-pre-current-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_ASSET_PRE_METADATA || new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 첫 예외만 기록하며 이미 선택된 쓰기/장부를 되돌리지 않는다.
const capture = work => { try { work(); return ''; } catch (cause) { return cause.message; } };
// 독립 입력 DWORD와 상태 float의 실제 float32 비트를 읽고 쓴다.
const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value, true);
// float 값을 float32 저장 비트로 바꾸는 함수이다.
const floatBits = value => { const raw = new DataView(new ArrayBuffer(4)); raw.setFloat32(0, value, true); return raw.getUint32(0, true); };
// CPP 공개 이벤트 열거값이며 효과 계산/선택은 실제 본체가 수행한다.
const effects = { [SQUID_DELETION_EFFECT.clearSelection]: 0, [SQUID_DELETION_EFFECT.refund]: 1, [SQUID_DELETION_EFFECT.unitLostSound]: 2 };

test('CPP 공통 자산 Pre는 Native/typed 선택 DWORD·기억점/owner 재조회와 첫 예외의 전체 상태를 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 정상 Native/배치 분류가 없는 사례가 로그 경계에서 멈추지 않고 실제 기억/반납까지 도달했는지 관측 자체도 확인한다.
    for (const mode of ['normal', 'noPlacementKind']) { const positive = rows.find(row => row[1] === '1' && row[2] === '1' && row[3] === '1' && row[4] === mode); assert.equal(positive[5], '-'); assert.match(decode(positive[6]), /remember:/); assert.equal(positive[18], '0'); assert.equal(positive[19], '0'); }

    for (const [, native, selection, extra, mode, error, events, present, selectedAfter, queryCount, localAfter, logical, placement, x, y, pending, cost, counts, pre, post, free, rawHex] of rows) { // 네 선택 DWORD/두 abstract 상태의 실제 전체 Root 삭제를 독립 실행한다.
        const pool = new SidPool(), types = Array.from({ length: 188 }, () => ({})); types[70] = { name: 'first', cost: 50, flags2: mode === 'noPlacementKind' ? 0 : 0x30000 }; types[71] = { name: 'second', cost: 75 }; const unpop = new SquidUnpop(pool, new SquidHash(), new Uint8Array(65536)), destroy = new RawSquidDestroy(pool, unpop, types), book = new SquidPostPopState(), state = new SquidDeletionState(); let trace = '', queries = 0, local = mode === 'localHigh' || mode === 'noLocal' ? 0x10001 : 1; const sid = pool.allocate(), raw = pool.allocated(sid); put(raw, 0, 0x501dd0); raw[10] = 70; raw[11] = 4; raw[34] = 1; raw[40] = Number(extra); put(raw, 14, 0x80000000); put(raw, 18, 0x7fc12345); let selected = [0, sid, 0x10000 | sid, 0xffffffff][Number(selection)]; state.selected = sid; book.localOwner = 1; book.totalCost = 1000; book.localCounts()[70] = book.localCounts()[71] = 10; book.globalCounts()[70] = book.globalCounts()[71] = 20; book.suppressed = mode === 'suppressed';
        if (Number(native)) destroy.bindPatchDiagnostics({ assertion: (expression, file, line) => { trace += `${expression}:${file}:${line};`; }, trace: (level, text) => { trace += `log:${level}:${text};`; } });
        const hooks = {
            selectedRaw: () => { queries++; trace += `query:${selected};`; if (mode === 'queryThrows' || (mode === 'querySecondThrows' && queries === 2)) throw new Error('query stopped'); if (mode === 'queryClearsLogical') state.selected = 0; return selected; },
            localOwner: () => { trace += `local:${local};`; if (mode === 'localThrows') throw new Error('local stopped'); return local; },
            rememberPlacement: (x, y, type) => { trace += `remember:${x}:${y}:${type};`; if (mode === 'rememberThrows') throw new Error('remember stopped'); if (mode === 'rememberOpensOrdinary') { const current = pool.allocated(sid); current[40] = 0; current[10] = 71; current[34] = 2; local = 2; } },
            emit: event => { trace += `effect:${effects[event.effect]}:${event.sid}:${event.recipient};`; if (event.effect !== SQUID_DELETION_EFFECT.clearSelection) throw new Error('unselected economic/sound effect'); if (mode === 'clearThrows') throw new Error('clear stopped'); if (mode !== 'clearNoOp') selected = 0; if (mode === 'clearChangesOwner') { pool.allocated(sid)[34] = 2; local = 2; } },
            forward: () => { trace += 'forward;'; throw new Error('unselected forward'); },
        };
        if (mode === 'noRaw') hooks.selectedRaw = null; if (mode === 'noRemember') hooks.rememberPlacement = null; if (mode === 'noLocal') hooks.localOwner = null;
        const body = new SquidDestroyLifecycle(pool, types, book, state, destroy, hooks);
        if (mode === 'copy') hooks.selectedRaw = hooks.rememberPlacement = hooks.localOwner = hooks.emit = hooks.forward = null;
        const api = body.hooks(), caught = capture(() => destroy.destroy(sid, 0x02200010, api));
        assert.deepEqual([caught, trace, Number(typeof api.selectedRaw === 'function'), selected, queries, local, state.selected, state.placementType, floatBits(state.placementX), floatBits(state.placementY), Number(book.pendingPlacement), book.totalCost, [book.localCounts()[70], book.localCounts()[71], book.globalCounts()[70], book.globalCounts()[71]].join(','), destroy.preDepth, destroy.postDepth, pool.freeCount, Buffer.from(pool.slot(sid)).toString('hex')], [decode(error), decode(events), Number(present), Number(selectedAfter), Number(queryCount), Number(localAfter), Number(logical), Number(placement), Number(x), Number(y), Number(pending), Number(cost), counts, Number(pre), Number(post), Number(free), rawHex], native + '/' + selection + '/' + extra + '/' + mode);
    }
});
