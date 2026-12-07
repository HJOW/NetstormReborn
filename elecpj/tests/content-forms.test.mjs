// 실제 CPP 장기 ContentForms(정렬 부착)·ContentLifetime(너겟 수입/삭제)·NoticeContent(부모 통지·pin 수명)를 같은 공개 Storage API로 대조한다. (2026-12-07 WB04-E1823)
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
import { createRuntimePin } from '../../webpj/www/core/runtime-pin.js';
import { BRIDGE_LIFECYCLE_EFFECT } from '../../webpj/www/core/bridge-lifecycle.js';

// 새 CPP 관측 파일만 읽고 기존 fixture는 덮어쓰지 않는다. 장면 구성은 asset-deletion.test.mjs와 같은 규약이며 E1820에서 복제했다.
const file = new URL('./fixtures/content-forms-cpp-20261207.tsv', import.meta.url);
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

test('CPP 장기 Content 본체 fixture의 바이트와 28관측을 검증한다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256);
    assert.equal(rows.length, metadata.rows);
    assert.equal(rows.length, 28);
    assert.deepEqual(['attach', 'nugget', 'bind'].map(kind => rows.filter(row => row[0] === kind).length), [13, 10, 5]);
});

// 예외 문구의 플랫폼 차이는 따로 두고 반환·예외 유무·효과 전체·부분 상태를 대조한다.
function compare(row, result, error, trace, state) {
    assert.deepEqual([String(result), Boolean(error), trace, String(state)], [row[2], row[3] !== '-', decode(row[4]), row[5]], `${row[0]}/${row[1]}: ${error}`);
}

// 장기 Content 현재 전역(커서·로컬 Player·내용물 번호)과 효과 기록 장치를 최초 연결한다(첫 공통 해제 앞).
function bindContent(s, env, failCursor = false) {
    s.storage.bindContentDevices({
        cursor: env.cursor, localOwner: env.localOwner, contentType: env.contentType,
        effects: {
            cancelCursor: () => { s.trace += 'cancelCursor;'; if (failCursor) throw new Error('cursor boom'); },
            localNotice: code => { s.trace += `localNotice:${code};`; },
            remoteNotice: player => { s.trace += `remoteNotice:${player};`; },
            sound: (x, y) => { s.trace += `sound:${Math.trunc(x)},${Math.trunc(y)};`; },
        },
    });
}
// 생성된 내용물 Form의 내용물 번호 필드(+18)와 PAID 바이트를 쓴다.
function makeContent(owner, contentTypeWord, paid = 0) {
    const form = owner.factory.create(6, 2), raw = owner.pool.allocated(form);
    raw[18] = contentTypeWord & 0xff; raw[19] = (contentTypeWord >>> 8) & 0xff; raw[22] = paid;
    return form;
}
// 형제 순서·부모 머리·Form 상태를 CPP ContentState와 같은 순서로 기록한다.
function contentState(owner, parent, form) {
    const f = owner.pool.slot(form), p = owner.pool.slot(parent);
    return [p[11], f[11], f[16] | (f[17] << 8), f[23], f[20] | (f[21] << 8), p[6] | (p[7] << 8), owner.baseDestroy.preDepth, owner.baseDestroy.postDepth, read(f, 0)].join(',');
}
const newEnv = () => ({ cursor: { value: 0 }, localOwner: { value: 1 }, contentType: { value: 6 } });

// 정렬 부착·부모 통지(빈 표/파생 표/대여 pin 변형)와 Unpop·피해 재부착을 같은 공개 contentForms로 대조한다.
for (const row of rows.filter(row => row[0] === 'attach')) {
    test(`CPP 장기 Content 정렬 ${row[1]}`, () => {
        const s = scene(), owner = s.storage, mode = row[1], env = newEnv();
        try {
            bindContent(s, env);
            const derived = mode.includes('derived');
            // 서버 번호 부모/Form은 flags0으로 만들어 실제 Pop 전송과 공통 깊이를 선택한다.
            const serverSide = mode === 'attach_server';
            const parent = serverSide ? owner.createAsset(typeFor(owner, 0x50eb98), 0) : asset(owner, derived ? 0x504198 : 0x50eb98, 1, 100, 100);
            const form = serverSide ? (() => { const sid = owner.factory.create(6, 0); const raw = owner.pool.allocated(sid); raw[18] = 71; raw[19] = 0; return sid; })() : makeContent(owner, 71);
            let runtime = null;
            if (derived && mode !== 'attach_derived_none') {
                runtime = {};
                if (mode !== 'attach_derived_nonotice') runtime.notice = (p, f, reason) => { s.trace += `notice:${p}:${f}:${reason};`; if (mode === 'attach_derived_throw') throw new Error('content boom'); };
                if (mode !== 'attach_derived_nopin') runtime.pin = () => { s.trace += 'pin;'; return mode === 'attach_derived_pin_null' ? null : createRuntimePin({ label: 'content' }, () => { s.trace += 'unpin:content;'; }); };
                owner.bindContentRuntime(runtime);
            }
            let damaged = -1;
            s.trace = '';
            const error = capture(() => {
                owner.contentForms.attach(form, parent, serverSide ? 0 : 0x10);
                s.trace += 'attached;';
                if (mode === 'attach_two') { const second = makeContent(owner, 72); owner.contentForms.attach(second, parent, 0x10); s.trace += `second:${read(owner.pool.slot(second), 12)};`; }
                if (mode === 'unpop_derived' || mode === 'unpop_plain') owner.contentForms.unpop(form);
                if (mode === 'damage_zero') damaged = owner.contentForms.damage(form, 0, 7.5);
                if (mode === 'damage_pos') damaged = owner.contentForms.damage(form, 3, 7.5);
            });
            assert.ok(runtime === null || typeof runtime === 'object');
            compare(row, bits(damaged) >>> 0, error, s.trace, contentState(owner, parent, form));
            if (/boom/.test(decode(row[3]))) assert.equal(error, decode(row[3]));
        } finally { s.use?.release(); owner.dispose(); }
    });
}

// 너겟 수입/삭제: 로컬/원격/이미 지급/부모 dead/커서/비너겟/예외를 같은 공개 destroyAsset로 대조한다.
for (const row of rows.filter(row => row[0] === 'nugget')) {
    test(`CPP 장기 Content 너겟 수명 ${row[1]}`, () => {
        const s = scene(), owner = s.storage, mode = row[1], env = newEnv();
        try {
            if (mode !== 'no_devices') bindContent(s, env, mode === 'nugget_cursor_fail');
            const nugget = owner.gameAux.nuggetType, remote = mode === 'nugget_remote' || mode === 'nugget_remote_nonboss';
            const parent = asset(owner, 0x50eb98, remote ? 2 : 1, 100, 100), form = makeContent(owner, mode === 'non_nugget' ? 71 : nugget, mode === 'nugget_paid' ? 1 : 0);
            if (mode === 'nugget_remote_nonboss') owner.authority.boss = false;
            let result = false;
            s.trace = '';
            const error = capture(() => {
                owner.contentForms.attach(form, parent, 0x10);
                s.trace += 'attached;';
                if (mode === 'nugget_parent_dead') owner.pool.allocated(parent)[11] |= 2;
                if (mode === 'nugget_cursor' || mode === 'nugget_cursor_fail') env.cursor.value = form;
                result = owner.destroyAsset(mode === 'root_plain' ? parent : form, 0x10);
            });
            compare(row, Number(result), error, s.trace, contentState(owner, parent, form) + ',' + owner.pool.slot(form)[22]);
            if (/boom/.test(decode(row[3]))) assert.equal(error, decode(row[3]));
        } finally { s.use?.release(); owner.dispose(); }
    });
}

// 부모 통지 대여 등록의 누락/중복 계약이다.
test('CPP 장기 Content 대여 등록의 누락·중복 계약', () => {
    const s = scene(), owner = s.storage;
    try {
        const checks = {
            rt_null: () => owner.bindContentRuntime(null), rt_first: () => owner.bindContentRuntime({}),
            rt_dup: () => owner.bindContentRuntime({}), forms_getter: () => owner.contentForms, life_getter: () => owner.contentLifetime,
        };
        for (const row of rows.filter(row => row[0] === 'bind')) assert.equal(Boolean(capture(checks[row[1]])), row[3] === 'ERR', row[1]);
        assert.equal(owner.contentForms, owner.contentForms);
        assert.equal(owner.contentLifetime, owner.contentLifetime);
    } finally { s.use?.release(); owner.dispose(); }
});
