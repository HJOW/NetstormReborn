// CPP 공개 장기 저장소의 기본 전송 등록/복사/지연 Host 인계를 실제 객체로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { Kernel, PROCESS_CAPACITY } from '../../webpj/www/core/kernel.js';
import { RawProcessHostStorage } from '../../webpj/www/core/raw-process-host-storage.js';
// 고정 CPP 원문/출처를 함께 읽으며 독립 입력은 실제 getter/함수 표만 사용한다.
const file = new URL('./fixtures/host-transmission-defaults-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');

test('CPP Host 기본 전송의 최초 계약/실패 재시도·값 복사/지연 실제 장치/동일 Host가 같다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 각 독립 사례는 실제 Pool/Kernel/Host를 사용하며 조기 장치 호출은 실패한다.
    for (const [, mode, first, retry, deviceError, hostError, rebind, expectedExternal, expectedSame, expectedKernel, expectedNow, expectedCalls] of rows) { const pool = new SidPool(32768, { server: true }), types = Array.from({ length: 188 }, () => ({})), owner = new RawProcessHostStorage(pool, types); let calls = 0; const forbidden = () => { calls += 1; throw new Error('unselected transmission device'); }, canonical = { writeData: forbidden, writeFullData: forbidden, packet: forbidden, transmit: forbidden }, table = { ...canonical }, canonicalAssertion = forbidden; let assertion = canonicalAssertion, before = null, kernel, current, firstFailure, retryFailure = '', deviceFailure = '', hostFailure, rebindFailure = '';
        const capture = action => { try { action(); return ''; } catch (cause) { return cause.message; } }; // 첫 실제 예외를 원문으로 관측하며 장치 호출 성공을 합성하지 않는다.
        try {
            if (mode === 'hostFirst') before = owner.host; if (mode === 'missingData') table.writeData = null; if (mode === 'missingFull' || mode === 'retry') table.writeFullData = null; if (mode === 'missingPacket') table.packet = null; if (mode === 'missingTransmit') table.transmit = null; if (mode === 'missingAssertion') assertion = null;
            firstFailure = capture(() => { owner.bindFormTransmissionDefaults(table, assertion); if (mode === 'repeat') owner.bindFormTransmissionDefaults(table, assertion); });
            if (mode === 'retry') retryFailure = capture(() => owner.bindFormTransmissionDefaults(canonical, canonicalAssertion));
            if (mode === 'copy') { table.writeData = table.writeFullData = table.packet = table.transmit = null; assertion = null; }
            if (mode === 'devices') { kernel = new Kernel(PROCESS_CAPACITY); deviceFailure = capture(() => owner.bindDevices(kernel, { game: 17.5 })); }
            hostFailure = capture(() => { current = owner.host; }); const same = Boolean(current && (before ? before === current : current === owner.host)); if (current) rebindFailure = capture(() => current.bindDefaultFormTransmission(canonical, canonicalAssertion));
            assert.deepEqual([firstFailure, retryFailure, deviceFailure, hostFailure, rebindFailure, Number(owner.hasDevices()), Number(same), Number(kernel ? owner.usesKernel(kernel) : false), owner.state.now, calls], [decode(first), decode(retry), decode(deviceError), decode(hostError), decode(rebind), Number(expectedExternal), Number(expectedSame), Number(expectedKernel), Number(expectedNow), Number(expectedCalls)], mode);
        } finally { owner.dispose(); }
    }
});
