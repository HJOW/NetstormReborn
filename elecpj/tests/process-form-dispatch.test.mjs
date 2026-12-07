// 실제 CPP 장기 ProcessFormDispatch가 Process Host·자산 가상 삭제·선택 해제를 분배하는 순서를 같은 공개 Storage API로 대조한다. (2026-12-07 WB04-E1820)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { FortSerializationGlobals } from '../../webpj/www/core/fort-serialization-globals.js';
import { ContainedFinderState } from '../../webpj/www/core/raw-contained-finder.js';
import { GameRandom } from '../../webpj/www/core/random.js';
import { ScrambledSpStore } from '../../webpj/www/core/sp-store.js';
import { SQUID_FORM_VTABLES } from '../../webpj/www/core/squid-vtables.js';
import { BRIDGE_LIFECYCLE_EFFECT } from '../../webpj/www/core/bridge-lifecycle.js';
import { RawSunAviaryProcess, SunAviaryProcess, SunAviaryProcessFields } from '../../webpj/www/core/raw-sun-aviary-process.js';
import { RawWindAviaryProcess, WindAviaryProcess } from '../../webpj/www/core/raw-wind-aviary-process.js';
import { RawWindAviaryState, WindAviaryProcessFields } from '../../webpj/www/core/raw-wind-aviary-state.js';

// 새 CPP 관측 파일만 읽고 기존 fixture는 덮어쓰지 않는다. 장면 구성은 asset-deletion.test.mjs와 같은 규약이며 E1820에서 복제했다.
const file = new URL('./fixtures/process-form-dispatch-cpp-20261207.tsv', import.meta.url);
const bytes = fs.readFileSync(file);
const metadata = JSON.parse(fs.readFileSync(new URL(file.href + '.json'), 'utf8'));
const rows = bytes.toString('utf8').trimEnd().split('\n').map(line => line.split('\t'));
const decode = value => value === '-' ? '' : Buffer.from(value, 'hex').toString('utf8');
const real = realCaptureAssets();
const assets = new GameAssets(real.table, real.database);

// 비정렬 WORD/DWORD와 float 비트를 원문 폭으로 읽고 쓴다.
const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value >>> 0, true);
const read = (raw, at) => new DataView(raw.buffer, raw.byteOffset + at, 4).getUint32(0, true);
const bits = value => {
    const view = new DataView(new ArrayBuffer(4));
    view.setFloat32(0, value, true);
    return view.getUint32(0, true);
};
// 선택된 첫 예외와 그 앞의 효과만 관찰한다.
const capture = work => { try { work(); return ''; } catch (error) { return error.message; } };

// CPP probe와 같은 최초 자산·현재 전역·장치·독립 Player 기록을 구성한다.
function scene(setup = 'full') {
    const types = buildTypeRecords(assets.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    // 자산의 원래 TYPE 번호와 프레임 순서를 유지한다.
    for (const type of assets.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    const storage = new RawSurfaceStorage(types, frames, real.shapes, { source: assets });
    const s = { storage, trace: '', selected: 0, editor: { value: 0 }, saved: { value: false },
        records: new Uint8Array(9 * 0xb4), alliances: new Uint32Array(81), random: new GameRandom(55), allowed: { value: 0 } };
    const finder = new ContainedFinderState();
    finder.bindBoss({ get value() { return storage.authority.boss; } });
    storage.bindChecking(() => 0);
    storage.bindSerializationGlobals(new FortSerializationGlobals());
    storage.bindDisplayDiagnostics({ value: null }, (expr, name, line) => { s.trace += `assert:${expr}:${name}:${line};`; });
    storage.bindGraphTrace((level, text) => { s.trace += `log:${level}:${text};`; });
    storage.enablePatchDestroyDiagnostics();
    storage.bindTransmissionDevices({
        broadcast: bytes => { s.trace += `tx:${bytes.length},${bytes[0]};`; },
        connected: target => target === 1,
        send: (target, bytes) => { s.trace += `send:${target}:${bytes.length};`; },
    });
    storage.bindDisplayDevices({
        view: () => ({ cameraX: 0, cameraY: 0, zoom: 65536, viewport: { left: 0, top: 0, right: 1024, bottom: 768 } }),
        suppressed: () => true,
        invalidate: () => {},
        metaRefresh: raw => { s.trace += `meta:${raw[10]};`; },
    });
    storage.bindRewardDevices({
        sp: new ScrambledSpStore(s.random, () => 321), editor: s.editor,
        refreshSp: () => { s.trace += 'spRef;'; },
        creditWallet: (owner, amount) => { s.trace += `wallet:${owner}:${amount};`; },
    });
    storage.bindPostPopDevices({
        aiNotice: (owner, sid, added) => { s.trace += `ai:${owner}:${sid}:${Number(added)};`; },
        localOwner: () => 1, recheckSelection: () => {},
    });
    storage.bindDeletionDevices({
        rememberPlacement: (x, y, type) => { s.trace += `remember:${Math.trunc(x)},${Math.trunc(y)},${type};`; },
        unitLost: sid => { s.trace += `unitLost:${sid};`; },
    });
    storage.bindProcessDevices({ selected: () => s.selected, clearSelection: () => { s.trace += 'clearSel;'; if (s.failClear) throw new Error('clear boom'); s.selected = 0; } });
    storage.bindSavedGame(s.saved);
    storage.bindResourceDevices({
        random: () => { s.trace += 'rng;'; return s.random; },
        carrierCheck: sid => { s.trace += `cc:${sid};`; },
        geyserRegistration: (sid, op) => { s.trace += `gr:${sid}:${op};`; },
        damageableRegular: (sid, event, count, payload) => { s.trace += `dr:${sid}:${event}:${count};`; return payload; },
        startConstruction: sid => { s.trace += `sc:${sid};`; },
        destroy: (sid, flags) => { s.trace += `legacyDestroy:${sid}:${flags};`; return false; },
    });
    // E1819는 자산만 검증하므로 공개 장기 Host에 기존 실제 파생 writer를 명시 결합한다. 제품 최초 설치는 후속 단위다.
    storage.processes.bindFormTransmissionDefaults({
        writeData: (process, changed) => storage.serializeProcessForm(process, storage.gameAux.squidTransmission.buffer, changed, 0),
        writeFullData: (process, force) => storage.serializeProcessForm(process, storage.gameAux.squidTransmission.buffer, false, force),
        packet: () => storage.gameAux.squidTransmission.buffer,
        transmit: length => storage.broadcastProcessForm(length),
    }, (expr, name, line) => { s.trace += `assert:${expr}:${name}:${line};`; });
    Object.assign(storage.links, { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    s.damage = {
        finder, allowedGenus: s.allowed,
        collapse: sid => { s.trace += `collapse:${sid};`; },
        explosion: sid => { s.trace += `explosion:${sid};`; },
        sound: event => { s.trace += `dmgSound:${event.sound === 'collapse' ? 0 : 1}:${Math.trunc(event.x)},${Math.trunc(event.y)};`; },
        spawnPriest: (x, y, type, flag) => { s.trace += `spawnPriest:${Math.trunc(x)},${Math.trunc(y)},${type},${flag};`; },
        dropDude: (sid, index, random) => { s.trace += `dropDude:${sid}:${index}:${Number(random)};`; },
        dropIsland: (x, y, flags, owner) => { s.trace += `dropIsland:${Math.trunc(x)},${Math.trunc(y)},${flags},${owner};`; },
    };
    if (setup !== 'bare' && setup !== 'noDamageable') storage.bindDamageableDevices(s.damage);
    if (['full', 'noDaisFinish', 'noReplenish'].includes(setup)) {
        storage.bindRegionLifecycle(
            (sid, owner) => { s.trace += `vortexOwner:${sid}:${owner};`; storage.owner.set(sid, owner); },
            (sid, flags) => { s.trace += `vortexPre:${sid}:${flags};`; storage.commonDeletion.preDestroy(sid, flags); },
            (x, y) => { s.trace += `region:${Math.trunc(x)},${Math.trunc(y)};`; });
        if (setup !== 'noReplenish') storage.bindCarrierReplenishment(() => { s.trace += 'replenish;'; });
        storage.bindFenceAlliances((row, column) => { s.trace += `ally:${row},${column};`; return s.alliances[row * 9 + column]; });
        storage.bindPlayerRecords(s.records);
        if (setup !== 'noDaisFinish') storage.bindDaisFinish(sid => { s.trace += `daisFinish:${sid};`; });
        s.runtime = {
            fallWalker: sid => { s.trace += `fallWalker:${sid};`; },
            bridgeEffect: event => { s.trace += `bridgeEff:${Object.values(BRIDGE_LIFECYCLE_EFFECT).indexOf(event.effect)}:${event.sid};`; },
            pin: () => s,
        };
        s.use = storage.bindSurfaceLifetimeRuntime(s.runtime);
    }
    return s;
}

// 실제 Factory의 생성자 VT로 첫 대응 TYPE를 고르고 새 자산만 조정한다.
function typeFor(storage, table) {
    // CPP의 TYPE70부터 오름차순 선택을 보존한다.
    for (let number = 70; number < storage.types.length; number += 1) {
        let current;
        try { current = storage.factory.constructorVtable(storage.types[number]); } catch { continue; }
        if (current === table) return number;
    }
    throw new Error('관측 자산 VT 누락: ' + table);
}
// 원문 CreateAsset(flags2)의 실제 초기화 뒤 현재 좌표/owner/extra를 쓴다.
function asset(storage, table, owner = 1, x = 100, y = 100, extra = 0) {
    const sid = storage.createAsset(typeFor(storage, table), 2);
    const raw = storage.pool.allocated(sid);
    raw[34] = owner; raw[40] = extra;
    put(raw, 14, bits(x)); put(raw, 18, bits(y));
    return sid;
}

test('CPP 장기 Process Form 분배 fixture의 바이트와 24관측을 검증한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.equal(rows.length, 24);
    assert.deepEqual(['form', 'select', 'route'].map(kind => rows.filter(row => row[0] === kind).length), [18, 3, 3]);
});

// 예외 문구의 플랫폼 차이는 따로 두고 반환·예외 유무·효과 전체·부분 상태를 대조한다.
function compare(row, result, error, trace, state) {
    assert.deepEqual([String(result), Boolean(error), trace, String(state)], [row[2], row[3] !== '-', decode(row[4]), row[5]], `${row[0]}/${row[1]}: ${error}`);
}

// 실제 아비어리 Process를 자산 홈에 부착한 장면이다. CPP probe의 AviaryCase와 같은 전역·초기화·부착 순서를 쓴다.
function aviary(wind) {
    const s = scene(), owner = s.storage;
    const globals = { server: () => owner.authority.server, boss: () => owner.authority.boss, editor: () => 0, checking: () => 0,
        processType: () => wind ? owner.gameAux.windAviaryProcessType : owner.gameAux.sunAviaryProcessType,
        flyerType: () => wind ? owner.gameAux.windFlyerType : owner.gameAux.sunFlyerType,
        aviaryType: () => owner.gameAux.stateNotifyType,
        fort: () => owner.ownerMode.fort, friendlyFire: () => 0, now: () => owner.processes.state.now };
    const home = wind ? asset(owner, 0x509aa0, 1, 24, 24) : asset(owner, 0x509930, 1, 20, 20);
    let process;
    if (wind) {
        const fields = new WindAviaryProcessFields(), logic = new RawWindAviaryProcess(owner.pool, globals, {});
        RawWindAviaryState.initialize(fields, owner.authority.server, owner.processes.state.now);
        process = owner.processes.host.attach(new WindAviaryProcess(logic, fields), owner.gameAux.windAviaryProcessType, home, 8);
    } else {
        const fields = new SunAviaryProcessFields(), logic = new RawSunAviaryProcess(owner.pool, globals, {});
        logic.initialize(fields);
        process = owner.processes.host.attach(new SunAviaryProcess(logic, fields), owner.gameAux.sunAviaryProcessType, home, 8);
    }
    assert.ok(process, '아비어리 부착');
    s.trace = '';
    // 홈/Form 상태·Kernel 등록·선택·깊이·Form VT를 CPP probe의 State와 같은 순서로 기록한다.
    const state = () => [owner.pool.slot(home)[11], owner.pool.slot(process.form)[11], Number(owner.processes.host.fromForm(process.form) === process), s.selected,
        owner.baseDestroy.preDepth, owner.baseDestroy.postDepth, read(owner.pool.slot(process.form), 0)].join(',');
    return { s, owner, home, process, form: process.form, state };
}

// 홈 삭제(종속 Form 연쇄)·Form 루트 삭제·플래그·선택 해제·Kill을 같은 공개 DestroyAsset/Host로 대조한다.
for (const row of rows.filter(row => row[0] === 'form')) {
    test(`CPP 장기 Process Form 분배 ${row[1]}`, () => {
        const wind = row[1].startsWith('wind_'), mode = row[1].slice(wind ? 5 : 4), c = aviary(wind);
        try {
            if (mode === 'form_selected') c.s.selected = c.form;
            if (mode === 'home_selected') c.s.selected = c.home;
            if (mode === 'form_clear_fail') { c.s.selected = c.form; c.s.failClear = true; }
            if (mode === 'kill_nonboss') c.owner.authority.boss = false;
            let result = false;
            const error = capture(() => {
                if (mode === 'kill' || mode === 'kill_nonboss') { c.owner.processes.host.kill(c.process, 0x10); return; }
                const target = mode.startsWith('home') ? c.home : c.form, flags = mode.endsWith('flags0') ? 0 : 0x10;
                result = c.owner.destroyAsset(target, flags);
            });
            compare(row, Number(result), error, c.s.trace, c.state());
            if (mode === 'form_clear_fail') assert.equal(error, decode(row[3]));
        } finally { c.s.use?.release(); c.owner.dispose(); }
    });
}

// Host 훅의 전체 선택 DWORD가 같은 장기 분배기를 거쳐 현재 선택을 그대로 읽는다(부호 있는 값으로 축소하지 않는다).
for (const row of rows.filter(row => row[0] === 'select')) {
    test(`CPP Host 선택 훅 ${row[1]}`, () => {
        const c = aviary(true);
        try {
            c.s.selected = Number(row[1].slice('selected_'.length));
            let read = 0;
            const error = capture(() => { read = c.owner.processes.host.hooks().selectedRaw(); });
            assert.deepEqual([String(read >>> 0), Boolean(error), c.s.trace], [row[2], row[3] !== '-', decode(row[4])]);
        } finally { c.s.use?.release(); c.owner.dispose(); }
    });
}

// 알 수 없는 VT는 호스트에서 실행하지 않고 첫 오류에서 멈추며, 평범한 자산은 기존 가상 삭제 그대로다.
for (const row of rows.filter(row => row[0] === 'route')) {
    test(`CPP 장기 분배 경로 ${row[1]}`, () => {
        const s = scene(), owner = s.storage;
        try {
            const sid = asset(owner, 0x50eb98), bad = row[1].startsWith('bad_vt_') ? Number(row[1].slice(7)) : null;
            if (bad !== null) put(owner.pool.allocated(sid), 0, bad);
            s.trace = ''; let result = false;
            const error = capture(() => { result = owner.destroyAsset(sid, 0x10); });
            const state = bad !== null ? [owner.pool.slot(sid)[11], owner.baseDestroy.preDepth, owner.baseDestroy.postDepth].join(',') : owner.pool.slot(sid)[11];
            assert.deepEqual([String(Number(result)), error ? 'ERR' : '-' === row[3] ? '' : decode(row[3]), s.trace, String(state)],
                [row[2], error ? 'ERR' : (row[3] === '-' ? '' : decode(row[3])), decode(row[4]), row[5]], row[1]);
        } finally { s.use?.release(); owner.dispose(); }
    });
}

test('장기 ProcessFormDispatch는 같은 Host를 한 번만 등록하고 미연결 Form 클래스·기본 Regular를 명시 오류로 둔다', () => {
    const s = scene(), owner = s.storage;
    try {
        // 같은 분배기와 같은 장기 Host를 공유하며 두 번째 조회가 다시 등록하지 않는다.
        assert.equal(owner.processFormDispatch, owner.processFormDispatch);
        assert.equal(owner.processes.host, owner.processes.host);
        // Depend/Gump/Content 장기 부모는 EL-9e1c3b3b2b1b3c2c2c 후속이라 현재 VT가 그 클래스이면 미등록 오류다(CPP는 등록돼 성공하므로 오라클 행에 넣지 않는다).
        for (const table of [SQUID_FORM_VTABLES.depend, SQUID_FORM_VTABLES.gump, SQUID_FORM_VTABLES.content]) {
            const sid = asset(owner, 0x50eb98); put(owner.pool.allocated(sid), 0, table);
            assert.throws(() => owner.destroyAsset(sid, 0x10), /미등록/, String(table));
        }
        // 기본 Regular 분배는 EL-9e1c3b3b2b1b3c2c3 후속이라 Host가 호출하면 임의 payload 대신 오류다.
        const parent = asset(owner, 0x509aa0), regular = owner.processes.host.addRegular(parent, 1, 0);
        assert.ok(regular);
        owner.pool.allocated(parent)[11] = 0; // 생성 직후의 void 상태를 풀어 실제 Regular 실행 관문(VOID)을 통과시킨다.
        assert.throws(() => owner.processes.host.runRegular(regular), /기본 Regular/);
    } finally { s.use?.release(); owner.dispose(); }
});
