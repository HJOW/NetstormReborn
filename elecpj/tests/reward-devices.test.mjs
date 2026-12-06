// 공개 CPP 장기 HP/SP 장치와 실제 보상 상태의 현재 전역 alias를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { GameRandom } from '../../webpj/www/core/random.js';
import { ScrambledSpStore } from '../../webpj/www/core/sp-store.js';
// 새 수집에도 원문 BYTE/출처의 해시를 적용한다.
const file = process.env.NETSTORM_REWARD_DEVICES_ORACLE || new URL('./fixtures/reward-devices-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_REWARD_DEVICES_METADATA || new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 첫 실제 오류만 기록하며 이후 같은 상태/owner를 유지한다.
const capture = work => { try { work(); return ''; } catch (cause) { return cause.message; } };
// CPP와 같은 현재 필드를 같은 순서로 읽고 기대값을 계산하지 않는다.
const snapshot = state => [state.currentFixedSpA(), state.currentFixedSpB(), state.currentHalfHealthMode()].map(Number).concat([state.currentPercent(), state.currentGeyserPool(), Number(state.currentPriestQuarterHp()), state.currentPriestType(), state.currentAltarType(), state.currentDaisType(), state.currentSilentType(), state.currentAliasType(), state.currentNuggetType(), state.currentChecking()]).join(',');

test('CPP 장기 보상 장치는 최초 계약·현재 전역/쓰기 alias·재대여와 SP/난수 미소비를 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 실제188칸 Storage/SP를 사용하며 조기 SP 초기화·외부 함수 선택은 실패한다.
    for (const [, mode, expectedBefore, expectedFirst, expectedRetry, expectedEager, expectedQuery, one, expectedSecond, two, same, expectedWritten, expectedEffects, initialized, rng, native, borrowed] of rows) {
        const types = Array.from({ length: 188 }, () => ({})), owner = new RawSurfaceStorage(types, types.map(() => new FrameCodeTable([])), types.map(() => ({ frameCount: 0 }))), random = new GameRandom(0x12345678); let effects = '', checking = 0x12345678, another = 0x87654321, lease, original; const sp = new ScrambledSpStore(random, () => { effects += 'seed;'; throw new Error('unexpected SP initialization'); }), editor = { value: 0 }; owner.bindChecking(() => checking);
        if (mode !== 'noNative') owner.bindTransmissionDevices({ broadcast: () => { effects += 'transport;'; throw new Error('unexpected transport'); }, connected: () => { effects += 'connected;'; throw new Error('unexpected connected'); }, send: () => { effects += 'send;'; throw new Error('unexpected send'); } });
        const before = capture(() => { void owner.rewardState; }), canonical = { sp, editor, refreshSp: () => { effects += 'refresh;'; throw new Error('unexpected refresh'); }, creditWallet: () => { effects += 'wallet;'; throw new Error('unexpected wallet'); } }, devices = { ...canonical };
        try {
            if (mode === 'borrowed') lease = owner.acquirePrepared(); if (mode === 'processesFirst') void owner.processes; if (mode === 'noSp' || mode === 'retry') devices.sp = null; if (mode === 'noEditor') devices.editor = null; if (mode === 'noRefresh') devices.refreshSp = null; if (mode === 'noWallet') devices.creditWallet = null;
            const first = capture(() => { owner.bindRewardDevices(devices); if (mode === 'repeat') owner.bindRewardDevices(devices); }), retry = mode === 'retry' ? capture(() => owner.bindRewardDevices(canonical)) : ''; if (mode === 'copy') devices.sp = devices.editor = devices.refreshSp = devices.creditWallet = null; const eager = effects; let firstSnapshot = '', secondSnapshot = '', identity = false, written = 0;
            const query = capture(() => { original = owner.rewardState; firstSnapshot = snapshot(original); }); owner.ownerMode.fort = owner.ownerMode.battle = true; editor.value = 0x80000000; const aux = owner.gameAux; aux.refundPercent = 0x80000001; aux.resourcePool = 0x80000123 | 0; aux.priestQuarterHp = true; aux.priestType = 0x80000001; aux.altarType = 0x40000002; aux.daisType = 0x20000003; aux.rainBlockerType = 0x10000004; aux.growingRainBlockerType = 0x10005; aux.nuggetType = 0xf0000006; checking = 0xf123abcd; if (mode === 'checkingRebind') owner.bindChecking(() => another); if (mode === 'preparedReturn') owner.acquirePrepared().release(); if (mode === 'generalReturn') owner.acquire().release();
            const second = capture(() => { const current = owner.rewardState; identity = current === original; secondSnapshot = snapshot(current); current.storeGeyserPool(0x87654321 | 0); written = aux.resourcePool; }); lease?.release(); assert.deepEqual([before, first, retry, eager, query, firstSnapshot || '-', second, secondSnapshot || '-', Number(identity), written, effects, Number(sp.initialized), random.state, Number(owner.usesNativeTransmissionDevices()), Number(owner.borrowed)], [decode(expectedBefore), decode(expectedFirst), decode(expectedRetry), decode(expectedEager), decode(expectedQuery), one, decode(expectedSecond), two, Number(same), Number(expectedWritten), decode(expectedEffects), Number(initialized), Number(rng), Number(native), Number(borrowed)], mode);
        } finally { lease?.release(); owner.dispose(); }
    }
});
