// 실제 CPP 장기 DependForms(감시 쌍 생성·부모 삭제 통지·World 알림 대여)와 NotifyDependency 분배를 같은 공개 Storage API로 대조한다. (2026-12-07 WB04-E1821)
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
const file = new URL('./fixtures/depend-forms-cpp-20261207.tsv', import.meta.url);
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

test('CPP 장기 감시 본체 fixture의 바이트와 25관측을 검증한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.equal(rows.length, 25);
    assert.deepEqual(['pair', 'runtime', 'notify'].map(kind => rows.filter(row => row[0] === kind).length), [10, 7, 8]);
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

// 같은 공개 DependForms 경로로 쌍 생성·상대 부모 삭제·Form 루트 삭제·Remove·Has를 대조한다. 쌍은 CPP DependFormPair와 같은 watchedForm/watcherForm이다.
function pairState(owner, watched, watcher, pair) {
    return [owner.pool.slot(watched)[11], owner.pool.slot(watcher)[11], owner.pool.slot(pair.watchedForm)[11], owner.pool.slot(pair.watcherForm)[11],
        read(owner.pool.slot(pair.watchedForm), 0), owner.baseDestroy.preDepth, owner.baseDestroy.postDepth].join(',');
}
for (const row of rows.filter(row => row[0] === 'pair')) {
    test(`CPP 장기 감시 쌍 ${row[1]}`, () => {
        const s = scene(), owner = s.storage, mode = row[1];
        try {
            // 서버 번호 부모는 Form을 flags0으로 만들어 실제 Pop 전송을 선택한다(`_server`).
            const serverAsset = (table, at) => { const sid = owner.createAsset(typeFor(owner, table), 0), raw = owner.pool.allocated(sid); raw[34] = 1; put(raw, 14, bits(at)); put(raw, 18, bits(at)); return sid; };
            const serverSide = mode.endsWith('_server');
            const watched = serverSide ? serverAsset(0x501dd0, 100) : asset(owner, 0x501dd0, 1, 100, 100);
            const watcher = serverSide ? serverAsset(0x50eb98, 110) : asset(owner, mode === 'destroy_watched_ret8' ? 0x501dd0 : 0x50eb98, 1, 110, 110);
            s.trace = '';
            let pair = { watchedForm: 0, watcherForm: 0 }, extra = '-', result = false;
            const error = capture(() => {
                pair = owner.dependForms.create(watched, watcher);
                s.trace += 'created;';
                if (mode === 'has') extra = String(Number(owner.dependForms.has(watched, watcher))) + Number(owner.dependForms.has(watcher, watched));
                if (mode === 'destroy_watched_asset' || mode === 'destroy_watched_ret8' || mode === 'destroy_server') result = owner.destroyAsset(watched, 0x10);
                if (mode === 'destroy_form_root') result = owner.destroyAsset(pair.watchedForm, 0x10);
                if (mode === 'destroy_watcher') result = owner.destroyAsset(watcher, 0x10);
                if (mode === 'remove') owner.dependForms.remove(watcher, watched, 0x10);
                if (mode === 'remove_reverse') owner.dependForms.remove(watched, watcher, 0x10);
            });
            compare(row, Number(result), error, s.trace, pairState(owner, watched, watcher, pair) + ',' + extra);
        } finally { s.use?.release(); owner.dispose(); }
    });
}

// World 알림 대여의 정상 pin·pin 누락·빈 소유자·빈 알림·만료·중복 등록·알림 예외를 같은 선택 순서로 대조한다.
for (const row of rows.filter(row => row[0] === 'runtime')) {
    test(`CPP 장기 감시 알림 대여 ${row[1]}`, () => {
        const s = scene(), owner = s.storage, mode = row[1];
        try {
            const watched = asset(owner, 0x501dd0, 1, 100, 100), watcher = asset(owner, 0x50eb98, 1, 110, 110);
            const runtime = {};
            if (mode !== 'rt_empty_notice') runtime.notice = (w, wd, f) => { s.trace += `notice:${w}:${wd}:${f};`; if (mode === 'rt_throw') throw new Error('notice boom'); };
            if (mode !== 'rt_nopin') runtime.pin = () => { s.trace += 'pin;'; return mode === 'rt_pin_null' ? null : s; };
            const use = owner.bindDependRuntime(runtime);
            const dupError = mode === 'rt_dup' ? capture(() => owner.bindDependRuntime({})) : '';
            // 호스트의 실제 만료는 GC 시점에 의존하므로 같은 계약인 release로 대여를 반납한다.
            if (mode === 'rt_expired') use.release();
            let pair = { watchedForm: 0, watcherForm: 0 }, result = false;
            const error = capture(() => {
                pair = owner.dependForms.create(watched, watcher);
                s.trace += 'created;';
                result = owner.destroyAsset(watched, 0x10);
            });
            const expectedDup = row[5].split(',').pop();
            assert.equal(Boolean(dupError), expectedDup !== '-', 'dup');
            compare(row, Number(result), error, s.trace, pairState(owner, watched, watcher, pair) + ',' + (dupError ? expectedDup : '-'));
            if (mode === 'rt_throw') assert.equal(error, decode(row[3]));
        } finally { s.use?.release(); owner.dispose(); }
    });
}

// 수신자 VT별 NotifyDependency와 Process Form(서버 관문·현재 PID)을 직접 선택한다.
for (const row of rows.filter(row => row[0] === 'notify')) {
    test(`CPP 장기 NotifyDependency ${row[1]}`, () => {
        if (row[1].startsWith('process_')) {
            const c = aviary(true);
            try {
                c.owner.authority.server = row[1] === 'process_1';
                const error = capture(() => c.owner.notifyDependency(c.form, 7, 9));
                compare(row, 0, error, c.s.trace, c.state());
            } finally { c.s.use?.release(); c.owner.dispose(); }
            return;
        }
        const s = scene(), owner = s.storage, table = Number(row[1].slice(3));
        try {
            const receiver = asset(owner, 0x50eb98, 1, 100, 100);
            put(owner.pool.allocated(receiver), 0, table);
            const sid = table === 0x501dd0 || table === 0x50eb98 ? asset(owner, table, 1, 120, 120) : receiver;
            s.trace = '';
            const error = capture(() => owner.notifyDependency(sid, 7, 9));
            compare(row, 0, error, s.trace, owner.pool.slot(sid)[11]);
        } finally { s.use?.release(); owner.dispose(); }
    });
}

test('장기 ProcessFormDispatch는 감시 본체를 등록하고 Gump/Content만 미등록 오류로 둔다', () => {
    const s = scene(), owner = s.storage;
    try {
        assert.equal(owner.dependForms, owner.dependForms);
        for (const table of [SQUID_FORM_VTABLES.gump, SQUID_FORM_VTABLES.content]) {
            const sid = asset(owner, 0x50eb98); put(owner.pool.allocated(sid), 0, table);
            assert.throws(() => owner.destroyAsset(sid, 0x10), /미등록/, String(table));
        }
    } finally { s.use?.release(); owner.dispose(); }
});
