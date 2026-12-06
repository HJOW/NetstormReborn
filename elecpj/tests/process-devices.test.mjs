// CPP 공개 장기 선택 장치/현재 DWORD와 같은 지연 공통 삭제기를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
// 관측 BYTE/출처를 함께 검증하며 독립 입력 경로를 명시할 수 있다.
const file = process.env.NETSTORM_PROCESS_DEVICES_ORACLE || new URL('./fixtures/process-devices-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_PROCESS_DEVICES_METADATA || new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 첫 실제 오류를 보존하며 이후 정상 재시도도 같은 공개 API로 실행한다.
const capture = work => { try { work(); return ''; } catch (cause) { return cause.message; } };

test('CPP 장기 선택은 최초 계약/현재 전체 DWORD·재시도·대여 반납·같은 BaseDestroy를 보존한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 실제188칸 물리·표시 입력과 지연 getter를 사용하며 선택되지 않을 외부 장치는 호출되면 실패한다.
    for (const [, mode, expectedFirst, expectedRetry, expectedEager, expectedQuery, expectedValue, expectedNextQuery, expectedNextValue, expectedTrace, expectedBaseError, same, samePool, diagnostics, native, borrowed, expectedTransport] of rows) {
        const types = Array.from({ length: 188 }, () => ({ maxHitPoints: 100, flags1: 0, flags2: 0, zOrder: 0 })), owner = new RawSurfaceStorage(types, types.map(() => new FrameCodeTable([])), types.map(() => ({ frameCount: 0 }))); owner.links.bridgeType = 0; let trace = '', value = 0x81234567, transport = 0, throwQuery = mode === 'queryThrow', before, lease, base;
        owner.bindDisplayDevices({ view: () => { trace += 'V;'; return { cameraX: 32, cameraY: 64, zoom: 65536, viewport: { left: 0, top: 0, right: 1024, bottom: 768 } }; }, suppressed: () => { trace += 'unexpected suppressed;'; throw new Error('unexpected suppressed'); }, invalidate: () => { trace += 'unexpected invalidate;'; throw new Error('unexpected invalidate'); } });
        if (mode !== 'noNative') owner.bindTransmissionDevices({ broadcast: () => { transport += 1; throw new Error('unexpected broadcast'); }, connected: () => { transport += 1; throw new Error('unexpected connected'); }, send: () => { transport += 1; throw new Error('unexpected send'); } });
        const canonical = { selected: () => { trace += 'S;'; if (mode === 'queryRebind') trace += 'rebind ' + capture(() => owner.bindProcessDevices(canonical)) + ';'; if (throwQuery) throw new Error('selected failure'); return value; }, clearSelection: () => { trace += 'C;'; throw new Error('unexpected clear'); } }, devices = { ...canonical };
        try {
            if (mode === 'enabled' || mode === 'baseEnabledFirst') owner.enablePatchDestroyDiagnostics(); if (['baseFirst', 'baseBeforeEnabled', 'baseEnabledFirst'].includes(mode)) before = owner.baseDestroy; if (mode === 'baseBeforeEnabled') owner.enablePatchDestroyDiagnostics(); if (mode === 'processesFirst') void owner.processes; if (mode === 'borrowed') lease = owner.acquirePrepared(); if (mode === 'noSelected' || mode === 'retry') devices.selected = null; if (mode === 'noClear') devices.clearSelection = null;
            const bindingStart = trace.length, first = capture(() => { owner.bindProcessDevices(devices); if (mode === 'repeat') owner.bindProcessDevices(devices); }), retry = mode === 'retry' ? capture(() => owner.bindProcessDevices(canonical)) : ''; if (mode === 'copy') devices.selected = devices.clearSelection = null; const eager = trace.slice(bindingStart); let firstValue = 0, nextValue = 0;
            const queryError = capture(() => { firstValue = owner.currentProcessSelection(); }); value = 0xf123abcd; throwQuery = false; if (mode === 'preparedReturn') owner.acquirePrepared().release(); const nextError = capture(() => { nextValue = owner.currentProcessSelection(); }); lease?.release(); const baseError = capture(() => { base = owner.baseDestroy; });
            assert.deepEqual([first, retry, eager, queryError, firstValue, nextError, nextValue, trace, baseError, Number(Boolean(base && (before ? before === base : base === owner.baseDestroy))), Number(Boolean(base && base.pool === owner.pool)), Number(Boolean(base?.hasPatchDiagnostics)), Number(owner.usesNativeTransmissionDevices()), Number(owner.borrowed), transport], [decode(expectedFirst), decode(expectedRetry), decode(expectedEager), decode(expectedQuery), Number(expectedValue), decode(expectedNextQuery), Number(expectedNextValue), decode(expectedTrace), decode(expectedBaseError), Number(same), Number(samePool), Number(diagnostics), Number(native), Number(borrowed), Number(expectedTransport)], mode);
        } finally { lease?.release(); owner.dispose(); }
    }
});
