// 실제 CPP 장기 Reward를 같은 보호 자산/현재 물리/독립 외부 입력으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { GameRandom } from '../../webpj/www/core/random.js';
import { ScrambledSpStore } from '../../webpj/www/core/sp-store.js';
// 원문 전체 BYTE/출처를 고정하며 새 관측도 같은 검증을 적용한다.
const file = process.env.NETSTORM_REWARD_OWNER_ORACLE || new URL('./fixtures/reward-owner-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_REWARD_OWNER_METADATA || new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 같은 최초 자산은 현재 Storage TYPE 수정과 별개다.
const real = realCaptureAssets(), assets = new GameAssets(real.table, real.database);
// 실제 로딩 순서로 만든188TYPE/프레임/셰이프를 같은 Source와 연결한다.
function storage(source = assets) {
    const types = buildTypeRecords(assets.typeTable.definitions), frames = types.map(() => new FrameCodeTable([]));
    for (const type of assets.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition); // 실제116블록을 보존한다.
    return new RawSurfaceStorage(types, frames, real.shapes, { source });
}
// 선택되지 않아야 하는 실제 송신 장치다.
function native(owner) { owner.bindTransmissionDevices({ broadcast: () => { throw new Error('unexpected transport'); }, connected: () => { throw new Error('unexpected connected'); }, send: () => { throw new Error('unexpected send'); } }); }
// 첫 예외만 기록하며 선행 상태를 되돌리지 않는다.
const capture = work => { try { work(); return ''; } catch (cause) { return cause.message; } };
// 현재 슬롯과 실제 SP에 같은 DWORD 입력을 쓴다.
const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value, true);
// 결과는 실제 공개 보상 본체가 계산한 세 필드다.
const result = value => `${Number(value.applied)},${value.cost},${value.refund}`;

test('CPP 장기 Reward는 실제 Source/SP의 오류 순서·실패 후 결합을 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    for (const [, mode, first, bind, second, initialized, rng] of rows.filter(row => row[0] === 'guard')) { // 같은 공개 getter를 결합 전후 호출한다.
        const owner = storage(mode === 'noSource' ? null : assets), random = new GameRandom(0x12345678), sp = new ScrambledSpStore(random, () => { throw new Error('unexpected seed'); });
        try {
            if (mode !== 'noNative') native(owner);
            const before = capture(() => { void owner.reward; }), bound = capture(() => { if (mode !== 'noSp') owner.bindRewardDevices({ sp, editor: { value: 0 }, refreshSp: () => { throw new Error('unexpected refresh'); }, creditWallet: () => { throw new Error('unexpected wallet'); } }); }), after = capture(() => { void owner.reward; });
            assert.deepEqual([before, bound, after, Number(sp.initialized), random.state], [decode(first), decode(bind), decode(second), Number(initialized), Number(rng)], mode);
        } finally { owner.dispose(); }
    }
});

test('CPP 실제 최초188비용과 현재 HP는 독립이며 장기 보상/Pool/장부는 재대여 뒤에도 같다', () => {
    const owner = storage(), random = new GameRandom(0x12345678), sp = new ScrambledSpStore(random, () => { throw new Error('unexpected seed'); }); native(owner); owner.bindRewardDevices({ sp, editor: { value: 0 }, refreshSp: () => { throw new Error('unexpected refresh'); }, creditWallet: () => { throw new Error('unexpected wallet'); } }); owner.gameAux.priestType = 0xffffffff;
    try {
        for (let index = 0; index < 188; index++) { owner.types[index].cost = -123.75; owner.types[index].maxHitPoints = 1234 + index; } // 현재 표만 수정한다.
        const body = owner.reward;
        for (const [, index, cost, hp] of rows.filter(row => row[0] === 'cost')) assert.deepEqual([body.typeCostUnits(Number(index)), body.typeHitPoints(Number(index))], [Number(cost), Number(hp)], index); // 기대값은 CPP 관측만 사용한다.
        owner.types[100].cost = 9999; owner.types[100].maxHitPoints = 4321; owner.acquirePrepared().release(); const [, ...expected] = rows.find(row => row[0] === 'identity');
        assert.deepEqual([Number(body === owner.reward), Number(body.pool === owner.pool), Number(body.bookkeeping === owner.postPopState), body.typeCostUnits(100), body.typeHitPoints(100), Number(sp.initialized), random.state], expected.map(Number));
    } finally { owner.dispose(); }
});

test('CPP 장기 보상은 실제 Native 가상80·현재 진단/SP/지갑·표시와 예외 뒤 부분 상태가 같다', () => {
    for (const [, mode, eager, hpError, hp, planError, planResult, refundError, refundResult, calls, resource, spBits, rng, effects, rawHex] of rows.filter(row => row[0] === 'effect')) { // 각 사례는 실제 Storage/SP를 독립 소유한다.
        const owner = storage(); native(owner); let trace = '', checking = 0; const random = new GameRandom(0x12345678), sp = new ScrambledSpStore(random, () => { trace += 'seed;'; return 0x13579bdf; }), editor = { value: 0 }, aux = owner.gameAux; aux.refundPercent = 37; aux.resourcePool = 100; aux.priestType = 0xffffffff; aux.altarType = 164; aux.daisType = 165;
        owner.bindRewardDevices({ sp, editor, refreshSp: () => { trace += 'refresh;'; if (mode === 'refreshThrow') throw new Error('refresh stopped'); }, creditWallet: (recipient, amount) => { trace += `wallet:${recipient}:${amount};`; if (mode === 'walletThrow') throw new Error('wallet stopped'); } });
        const type = owner.types[100]; type.cost = -555; type.maxHitPoints = 1000; type.flags1 = 0x10; type.flags2 = 0; const codes = Array.from({ length: 160 }, () => ({ side: 65, variant: 0, number: 0, flags: 0 })); owner.frames[100] = new FrameCodeTable(codes); const sid = owner.pool.allocate(), raw = owner.pool.allocated(sid); raw[10] = 100; raw[11] = mode === 'count7' ? 0xe4 : 0xa4; put(raw, 0, 0x501dd0); put(raw, 26, 150); put(raw, 36, 0);
        if (mode.startsWith('dais')) { put(raw, 0, 0x507950); put(raw, 36, mode === 'dais63' ? 63 : mode === 'dais64' ? 64 : mode === 'dais119' ? 119 : mode === 'dais120' ? 120 : 0); if (['daisN', 'daisM', 'daisL'].includes(mode)) { codes[0].side = mode.charCodeAt(mode.length - 1); owner.frames[100] = new FrameCodeTable(codes); } }
        if (mode === 'altarNone') put(raw, 0, 0x5076b8); if (mode === 'unknown') put(raw, 0, 0x12345678); if (mode === 'percent') aux.refundPercent = 0x80000001; if (mode === 'half') owner.ownerMode.battle = true; if (mode === 'quarter') { aux.priestType = 100; aux.priestQuarterHp = true; } if (mode === 'fixed') owner.ownerMode.fort = true; if (mode === 'editor') editor.value = 0x80000000;
        owner.bindChecking(() => checking); owner.bindDisplayDiagnostics({ value: null }, (expression, file, line) => { trace += `${expression}:${file}:${line};`; type.maxHitPoints = 777; aux.priestType = 100; aux.priestQuarterHp = true; if (mode === 'diagnosticThrow') throw new Error('diagnostic stopped'); }); if (mode === 'diagnostic' || mode === 'diagnosticThrow') { checking = 1; type.flags1 = 0; }
        try {
            const body = owner.reward, early = trace; if (mode === 'preparedReturn') owner.acquirePrepared().release(); sp.set(1, 0x42c80000); trace = ''; let points = 0, plan = { applied: false, cost: 0, refund: 0 }, refund = { ...plan }; const pointsError = capture(() => { points = body.typeHitPoints(100); }), salvage = mode === 'half' || mode === 'quarter', error = capture(() => { plan = body.plan(sid, 1, salvage); }), paidError = capture(() => { refund = body.refund(sid, 1, salvage); });
            assert.deepEqual([early, Number(Boolean(pointsError)), points, Number(Boolean(error)), result(plan), Number(Boolean(paidError)), result(refund), body.virtualCountCalls, aux.resourcePool, sp.get(1), random.state, trace, Buffer.from(owner.pool.slot(sid)).toString('hex')], [decode(eager), Number(hpError), Number(hp), Number(planError), planResult, Number(refundError), refundResult, Number(calls), Number(resource), Number(spBits), Number(rng), decode(effects), rawHex], mode);
        } finally { owner.dispose(); }
    }
});
