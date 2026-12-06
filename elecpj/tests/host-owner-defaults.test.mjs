// 실제 CPP 공개 Host 기본 owner 등록/선택 결과를 같은 객체·입력으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { SquidHash } from '../../webpj/www/core/squid-hash.js';
import { SquidUnpop } from '../../webpj/www/core/squid-unpop.js';
import { RawSquidDestroy, SQUID_DESTROY_EFFECT } from '../../webpj/www/core/squid-destroy.js';
import { SquidFactory } from '../../webpj/www/core/squid-factory.js';
import { typeConstructorAddress } from '../../webpj/www/core/squid-constructors.js';
import { Kernel, PROCESS_CAPACITY } from '../../webpj/www/core/kernel.js';
import { RegularProcess, createProcessHostRuntime } from '../../webpj/www/core/squid-process.js';
import { RawProcessHostStorage } from '../../webpj/www/core/raw-process-host-storage.js';
// 원문 BYTE/출처를 함께 검증하며 새 수집을 대조할 때도 해시 검사를 생략하지 않는다.
const file = process.env.NETSTORM_HOST_OWNER_ORACLE || new URL('./fixtures/host-owner-defaults-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(process.env.NETSTORM_HOST_OWNER_METADATA || new URL(file.href + '.json'), 'utf8')), rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t')), decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
// 내장 Form 생성자 네 주소만 실제 제품 메타데이터에서 제공한다. 기대 출력은 만들지 않는다.
const formTypes = () => Array.from({ length: 188 }, (_, type) => ({ ...([1, 2, 3, 6].includes(type) ? { constructorAddress: typeConstructorAddress(type) } : {}) }));
// 첫 예외의 원문만 기록하며 부분 효과를 되돌리거나 빈 성공으로 바꾸지 않는다.
const capture = work => { try { work(); return ''; } catch (cause) { return cause.message; } };

test('CPP Host Lifecycle/Factory 최초 등록·실패 재시도·값 보관·지연 Kernel과 기본 인계가 같다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 각 사례는 실제 owner를 독립 생성하며 조기 외부 장치 선택은 예외로 기록한다.
    for (const row of rows.filter(value => value[0] === 'guard')) {
        const [, group, mode, first, retry, device, host, rebind, external, sameHost, kernelMatch, now, expectedCalls] = row, owner = new RawProcessHostStorage(new SidPool(32768), formTypes()); let calls = 0, before, kernel, current; const forbidden = () => { calls += 1; throw new Error('unselected owner device'); }; let destroy = forbidden, regular = forbidden, assets = forbidden, factory = forbidden, depth = forbidden;
        try {
            if (mode === 'hostFirst') before = owner.host; if (mode === 'missingFirst' || mode === 'retry') { destroy = factory = null; } if (mode === 'missingSecond') { regular = depth = null; } if (mode === 'missingThird') assets = null;
            const bind = () => { if (group === 'lifecycle') owner.bindLifecycleDefaults(destroy, regular, assets); else owner.bindFormFactoryDefaults(factory, depth); };
            const firstError = capture(() => { bind(); if (mode === 'repeat') bind(); }); let retryError = '', deviceError = '', rebindError = '';
            if (mode === 'retry') { destroy = factory = forbidden; retryError = capture(bind); } if (mode === 'copy') { destroy = regular = assets = factory = depth = null; }
            if (mode === 'devices') { kernel = new Kernel(PROCESS_CAPACITY); deviceError = capture(() => owner.bindDevices(kernel, { game: 17.5 })); }
            const hostError = capture(() => { current = owner.host; }); if (current) rebindError = capture(() => { if (group === 'lifecycle') current.bindDefaultLifecycle(forbidden, forbidden, forbidden); else current.bindDefaultFormFactory(forbidden, forbidden); });
            assert.deepEqual([firstError, retryError, deviceError, hostError, rebindError, Number(owner.hasDevices()), Number(Boolean(current && (before ? before === current : current === owner.host))), Number(kernel ? owner.usesKernel(kernel) : false), owner.state.now, calls], [decode(first), decode(retry), decode(device), decode(host), decode(rebind), Number(external), Number(sameHost), Number(kernelMatch), Number(now), Number(expectedCalls)], group + '/' + mode);
        } finally { owner.dispose(); }
    }
});

test('CPP Host NoWorld·현재 대여·반납 후 기본 선택/전체 DWORD·예외 호출 수명이 같다', () => {
    // 실제 Pool·삭제기·공장을 쓰며 외부 효과는 선택 기록 후 예외를 전달한다.
    for (const row of rows.filter(value => value[0] === 'select')) {
        const [, action, mode, failure, expectedTrace, expectedResult, expectedActive] = row, pool = new SidPool(32768), other = new SidPool(32768), types = formTypes(), actual = new RawSquidDestroy(pool, new SquidUnpop(pool, new SquidHash(), new Uint8Array(65536)), types), wrong = new RawSquidDestroy(other, new SquidUnpop(other, new SquidHash(), new Uint8Array(65536)), types), actualFactory = new SquidFactory(pool, types), wrongFactory = new SquidFactory(other, types), owner = new RawProcessHostStorage(pool, types), runtime = createProcessHostRuntime({ destroy: actual }); let trace = '', use, result = 0;
        const note = text => { trace += text + ':' + runtime.activeCalls + ';'; }, emit = (source, event) => { note(source + ' emit ' + Object.values(SQUID_DESTROY_EFFECT).indexOf(event.effect) + '/' + event.sid + '/' + event.flags); throw new Error(source + ' emit'); }, assertion = (source, expression, file, line) => { note(source + ' assert ' + expression + '/' + file + '/' + line); if (action === 'killAssertThrow') throw new Error(source + ' assertion'); if (action === 'depthValue') owner.state.sharedRegularType = 52; };
        try {
            owner.state.assertion = (expression, file, line) => assertion('base', expression, file, line);
            if (mode !== 'none') {
                owner.bindLifecycleDefaults(() => { note('base destroy'); if (mode === 'wrong') return wrong; throw new Error('base destroy'); }, () => { note('base regular'); throw new Error('base regular'); }, () => { note('base assets'); return { selectedRaw: () => { note('base selected'); return 0xf123abcd; }, emit: event => emit('base', event) }; });
                owner.bindFormFactoryDefaults(() => { note('base factory'); if (mode === 'wrong') return wrongFactory; if (['regular', 'depthValue', 'killDead', 'killValid'].includes(action)) return actualFactory; throw new Error('base factory'); }, () => { note('base depth'); if (action === 'depthValue') return 0x10000; throw new Error('base depth'); });
            }
            if (['regular', 'depthValue', 'killDead', 'killValid'].includes(action)) runtime.factory = actualFactory; runtime.regular = () => { note('current regular'); throw new Error('current regular'); }; runtime.asset = { selectedRaw: () => { note('current selected'); return 0x81234567; }, emit: event => emit('current', event) }; runtime.postPopDepth = () => { note('current depth'); if (action === 'depthValue') return 0x10000; throw new Error('current depth'); }; runtime.assertion = (expression, file, line) => assertion('current', expression, file, line);
            if (['current', 'returned', 'empty', 'changed'].includes(mode)) { if (mode === 'empty') { runtime.regular = null; runtime.asset = {}; runtime.postPopDepth = runtime.assertion = null; } use = owner.bind(runtime); if (mode === 'changed') { runtime.destroy = wrong; runtime.factory = wrongFactory; } if (mode === 'returned') use.release(); }
            const host = owner.host, parent = pool.allocate(), raw = pool.allocated(parent); raw.fill(0); raw[9] = 0;
            const error = capture(() => {
                if (action === 'factory') host.hooks().unpopForm(0);
                if (action === 'depth') host.addSharedRegular(parent, 0x12345678, 1.25);
                if (action === 'destroy') { const form = pool.allocate(), target = pool.allocated(form); new DataView(target.buffer, target.byteOffset, target.byteLength).setUint32(0, host.formVtable, true); host.hooks().emit({ effect: SQUID_DESTROY_EFFECT.postDestroy, sid: form, parent: 0, flags: 0 }); }
                if (action === 'selected') { const hooks = host.hooks(); if (!hooks.selectedRaw) throw new Error('selectedRaw absent'); result = hooks.selectedRaw(); }
                if (action === 'regular') { const process = host.addRegular(parent, 0x12345678, 1.25, 0x50); process.runFrame(); result = process.count; }
                if (action === 'depthValue') { const process = host.addSharedRegular(parent, 0x12345678, 1.25); result = pool.slot(process.form)[10]; }
                if (action === 'killDead' || action === 'killValid') { const process = host.addRegular(parent, 1, 1.25, 0x50); if (action === 'killDead') pool.allocated(process.form)[11] |= 2; host.kill(process, 0x80000001); }
                if (action === 'assetEmit') host.hooks().emit({ effect: SQUID_DESTROY_EFFECT.transmit, sid: parent, parent: 0, flags: 0xf1234567 });
                if (action === 'kill' || action === 'killAssertThrow') host.kill(new RegularProcess(1, 1.25), 0x80000001);
            }); use?.release();
            assert.deepEqual([error, trace, result, runtime.activeCalls], [decode(failure), decode(expectedTrace), Number(expectedResult), Number(expectedActive)], action + '/' + mode);
        } finally { use?.release(); owner.dispose(); }
    }
});
